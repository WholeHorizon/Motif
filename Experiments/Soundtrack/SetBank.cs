// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using NAudio.Wave;
using OggVorbisEncoder;
using System.Threading;
using System.Buffers.Binary;

// Only offer known routes. Both cues must use the same selection even if
// the UI resets while the audio worker is still encoding.
sealed class SoundtrackRoute {
    public readonly string Label,Hint;
    public readonly byte Bus,Priority;
    public bool Bgm=>Bus!=2;
    public string Details=>$"{Label} / bus={Bus} priority={Priority}";
    SoundtrackRoute(string label,byte bus,byte priority,string hint){
        Label=label;Bus=bus;Priority=priority;Hint=hint;
    }
    public static readonly SoundtrackRoute Enhanced=new("SFX / Priority 220",2,220,
        "Use XIV Sound Effects. Each listener controls their own volume.");
    public static readonly SoundtrackRoute Jingle=new("BGM / Jingle",9,180,
        "Use XIV Background Music. Other music may also play.");
    public static SoundtrackRoute Preferred(bool useBgm)=>useBgm?Jingle:Enhanced;
}

static class SetBank {
    // Layout of the two hash-checked Motif templates only.
    internal static byte[] Route(byte[] template,SoundtrackRoute route){
        const int sound=0x120;
        if(template.Length<sound+32||!template.AsSpan().StartsWith("SEDBSSCF"u8)||
           BinaryPrimitives.ReadInt32LittleEndian(template.AsSpan(0x50))!=sound||
           template[sound]!=1||template[sound+1]!=2||template[sound+2]!=180)
            throw new InvalidDataException("Unexpected soundtrack layout. Check your Motif installation.");
        var copy=(byte[])template.Clone();
        copy[sound+1]=route.Bus;
        copy[sound+2]=route.Priority;
        // Keep track offsets stable. Jingle drops the optional ducking
        // descriptor on play. The stop bank has no ducking descriptor.
        if(route.Bgm){
            uint flags=BinaryPrimitives.ReadUInt32LittleEndian(copy.AsSpan(sound+4));
            if(flags==0x400u&&copy[sound+16]==16&&copy[sound+17]==0&&copy[sound+18]==1&&copy[sound+19]==1){
                copy.AsSpan(sound+4,4).Clear();
                copy.AsSpan(sound+16,16).Clear();
            }else if(flags!=0||template.Length==640)
                throw new InvalidDataException("Unexpected soundtrack ducking layout.");
        }
        return copy;
    }
    internal static void RenderPair(Set set,string library,string folder,byte[] header,byte[] stop,SoundtrackRoute route,CancellationToken token){
        Render(set,library,folder,Route(header,route),token);
        token.ThrowIfCancellationRequested();
        File.WriteAllBytes(Path.Combine(folder,"match.scd"),Route(stop,route));
    }
    // Use the local mix at its original sample rate. Each run owns its codec state.
    internal static byte[] Encode(string wav,CancellationToken token){
        token.ThrowIfCancellationRequested();
        using var input=new WaveFileReader(wav);
        var format=input.WaveFormat;
        if(format.Encoding!=WaveFormatEncoding.Pcm||format.BitsPerSample!=16||
           format.Channels!=2||format.SampleRate!=Compiler.Rate||input.Length%4!=0||input.Length==0)
            throw new InvalidDataException("Expected a 44.1 kHz stereo PCM mix.");
        var samples=input.ToSampleProvider();
        var info=VorbisInfo.InitVariableBitRate(2,Compiler.Rate,0.5f);
        var state=ProcessingState.Create(info);
        // A single logical stream per bank. Stable serial keeps identical renders cacheable.
        var stream=new OggStream(0x4D544631);
        using var output=new MemoryStream();
        void Pages(bool flush){
            while(stream.PageOut(out var page,flush)){
                token.ThrowIfCancellationRequested();
                output.Write(page.Header);
                output.Write(page.Body);
            }
        }
        void Drain(){
            while(state.PacketOut(out var packet)){
                token.ThrowIfCancellationRequested();
                stream.PacketIn(packet);
                Pages(false);
            }
        }
        stream.PacketIn(HeaderPacketBuilder.BuildInfoPacket(info));
        stream.PacketIn(HeaderPacketBuilder.BuildCommentsPacket(new Comments()));
        stream.PacketIn(HeaderPacketBuilder.BuildBooksPacket(info));
        Pages(true);
        const int block=4096;
        var buffer=new float[block*2];
        float[][] channels=[new float[block],new float[block]];
        // OggVorbisEncoder 1.2.2 consumes half a long block as pre-roll.
        // Supply zeros here so the first frame of the dance survives encoding.
        state.WriteData(channels,info.CodecSetup.BlockSizes[1]/2);
        int count;
        while((count=samples.Read(buffer,0,buffer.Length))>0){
            token.ThrowIfCancellationRequested();
            for(int i=0;i<count/2;i++){
                channels[0][i]=buffer[2*i];
                channels[1][i]=buffer[2*i+1];
            }
            state.WriteData(channels,count/2);
            Drain();
        }
        state.WriteEndOfStream();
        Drain();
        Pages(true);
        token.ThrowIfCancellationRequested();
        return output.ToArray();
    }
    public static byte[] Wrap(byte[] header,byte[] ogg,int ms){
        if(header.Length!=640||ms<100||ms>3600000)throw new InvalidDataException("Unsupported soundtrack length.");
        int pos=0,seq=0,serial=0;
        bool eos=false;
        long frames=0;
        var seek=new List<int>();
        while(pos<ogg.Length){
            var page=ogg.AsSpan(pos);
            if(eos||page.Length<27||!page.StartsWith("OggS"u8)||page[4]!=0||
               BitConverter.ToInt32(page[18..])!=seq)throw new InvalidDataException("Invalid Ogg page.");
            int start=27+page[26],next=start;
            if(start>page.Length)throw new InvalidDataException("Incomplete Ogg table.");
            for(int i=27;i<start;i++)next+=page[i];
            if(next>page.Length)throw new InvalidDataException("Incomplete Ogg audio.");
            if(seq==0){
                serial=BitConverter.ToInt32(page[14..]);
                if(page[5]!=2||next-start<16||!page[start..].StartsWith("\u0001vorbis"u8)||
                   page[start+11]!=2||BitConverter.ToInt32(page[(start+12)..])!=44100)
                    throw new InvalidDataException("Expected 44.1 kHz stereo Vorbis.");
            }
            if(BitConverter.ToInt32(page[14..])!=serial)throw new InvalidDataException("Unexpected second stream.");
            frames=BitConverter.ToInt64(page[6..]);
            if(seq==0||frames>0)seek.Add(pos);
            eos=(page[5]&4)!=0;seq++;pos+=next;
        }
        if(!eos||frames!=Compiler.Frames(ms))throw new InvalidDataException("Encoded length differs from the set.");
        int offset=checked(640+4*seek.Count);
        byte[] b=new byte[checked(offset+ogg.Length+15)&~15];
        header.CopyTo(b,0);
        void Put(int i,int value)=>BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(i),value);
        Put(16,b.Length);Put(416,ms);Put(576,ogg.Length);Put(600,offset-608);Put(624,offset-640);
        BinaryPrimitives.WriteSingleLittleEndian(b.AsSpan(296),(float)(BitConverter.ToSingle(header,296)*Math.Pow(10,6d/20)));
        for(int i=0;i<seek.Count;i++)Put(640+4*i,seek[i]);
        ogg.CopyTo(b,offset);
        return b;
    }
    public static void Render(Set set,string library,string folder,byte[] header,CancellationToken token){
        token.ThrowIfCancellationRequested();
        string wav=Path.Combine(folder,"mix.wav");
        try{
            int ms=Compiler.Render(set,library,wav,token);
            var bank=Wrap(header,Encode(wav,token),ms);
            token.ThrowIfCancellationRequested();
            File.WriteAllBytes(Path.Combine(folder,"set.scd"),bank);
        }finally{File.Delete(wav);}
    }
}
