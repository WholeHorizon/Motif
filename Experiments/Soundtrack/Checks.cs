// SPDX-License-Identifier: AGPL-3.0-only
using Motif;
using NAudio.Wave;
using System.Text.Json;
static class Checks {
    public static void DemoSet(string dir){
        if(Directory.Exists(dir))throw new IOException("Use a new demo folder");
        Directory.CreateDirectory(dir);
        Demo.RenderOriginal(5,Path.Combine(dir,"Golden Hour.wav"));
        Demo.RenderOriginal(4,Path.Combine(dir,"Lavender Sky.wav"));
        var set=new Set(Guid.NewGuid(),[new(new("Golden Hour.wav"),15000,3000,28000,0,2),
            new(new("Lavender Sky.wav"),20000,8000,52000,2,3)]);
        File.WriteAllText(Path.Combine(dir,"sets.json"),JsonSerializer.Serialize(new Catalog(1,[set])));
        Console.WriteLine(set.Id);
    }
    static void Require(bool ok){if(!ok)throw new Exception("Render assertion failed");}
    public static void Run(){
        CountdownChecks.Run();
        PreparationChecks.Run();
        string dir=Directory.CreateTempSubdirectory("motif-render-").FullName;
        try{
            var path=Path.Combine(dir,"mix.wav");
            using(var w=new WaveFileWriter(Path.Combine(dir,"a.wav"),new WaveFormat(44100,16,1)))
                for(int i=0;i<44100;i++)w.WriteSample(i<4410?0:0.5f);
            using(var w=new WaveFileWriter(Path.Combine(dir,"b.wav"),new WaveFormat(48000,16,2)))
                for(int i=0;i<48000;i++){w.WriteSample(-0.25f);w.WriteSample(0.25f);}
            // A normal stop must not create or erase a device error.
            using(var score=new Score(new Mix(0,"",Path.Combine(dir,"a.wav"),1,0,1000),false)){
                score.OnPlaybackStopped(null,new StoppedEventArgs(null));
                Require(score.Error==null);
                score.OnPlaybackStopped(null,new StoppedEventArgs(new IOException("device lost")));
                score.OnPlaybackStopped(null,new StoppedEventArgs(null));
                Require(score.Error=="device lost");
            }
            for(int cycle=0;cycle<100;cycle++){
                using var reader=new Score(new Mix(0,"",Path.Combine(dir,"a.wav"),1,0,1000),false);
                Require(reader.Read(new float[512],0,512)>0);
            }
            using(var exclusive=File.Open(Path.Combine(dir,"a.wav"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                Require(exclusive.Length>0);
            var a=new Clip(new("a.wav"),500,100,1000,0.1f,0.1f);
            var b=new Clip(new("b.wav"),501);
            int Write(Clip[] clips,CancellationToken token=default)=>Compiler.Render(new(Guid.NewGuid(),clips),dir,path,token);
            void Reject(Clip[] clips,CancellationToken token=default){
                try{Write(clips,token);}catch(Exception e)when(e is IOException or InvalidDataException or OperationCanceledException){
                    Require(!Directory.EnumerateFiles(dir,"*.partial").Any());return;
                }
                throw new Exception("Expected rejection");
            }
            try{Write([a with{Ms=3600001}]);throw new Exception("Oversized soundtrack accepted");}
            catch(InvalidDataException ex){Require(ex.Message.Contains("one hour")&&!File.Exists(path));}
            Reject([]);Reject([a,b with{Song=new("missing.wav")}]);Reject([a with{Song=new("../a.wav")}]);
            Reject([a with{Ms=950}]);Reject([a with{FadeIn=float.NaN}]);Reject([a],new CancellationToken(true));
            Require(!File.Exists(path));
            Require(Write([a,b,a])==1501);
            Reject([a]);
            using(var r=new WaveFileReader(path)){
                Require(r.Length==Compiler.Frames(1501)*4);
                void Sample(int ms,float left,float right){
                    r.Position=Compiler.Frames(ms)*4;
                    var frame=r.ReadNextSampleFrame();
                    Require(Math.Abs(frame[0]-left)<0.002&&Math.Abs(frame[1]-right)<0.002);
                }
                Sample(0,0,0);Sample(50,.25f,.25f);Sample(200,.5f,.5f);Sample(450,.25f,.25f);
                Sample(750,-.25f,.25f);Sample(1201,.5f,.5f);
            }
            File.Delete(path);
            // The new render should match the exact suffix, including partial fades,
            // original trim and absolute rounding across the resampled second track.
            byte[] Samples(){
                using var file=new WaveFileReader(path);
                var pcm=new byte[file.Length];file.ReadExactly(pcm);return pcm;
            }
            Write([a,b,a]);var original=Samples();File.Delete(path);
            foreach(int from in new[]{51,450,500,551,1001}){
                Require(Compiler.Render(new(Guid.NewGuid(),[a,b,a],from),dir,path,default)==1501-from);
                var pcm=Samples();
                Require(pcm.Length==Compiler.Frames(1501-from)*4);
                int offset=(int)Compiler.Frames(from)*4;
                int count=Math.Min(pcm.Length,original.Length-offset);
                Require(pcm.AsSpan(0,count).SequenceEqual(original.AsSpan(offset,count)));
                File.Delete(path);
            }
            foreach(int bad in new[]{-1,1501,1502}){
                try{Compiler.Render(new(Guid.NewGuid(),[a,b,a],bad),dir,path,default);throw new Exception("Invalid playhead accepted");}
                catch(InvalidDataException){Require(!File.Exists(path));}
            }
            Write(Enumerable.Repeat(b,100).ToArray());
            using var longMix=new WaveFileReader(path);
            Require(longMix.Length==Compiler.Frames(50100)*4);
            Console.WriteLine("PASS trims, fades, mono/stereo, resampling, repeats, frame boundaries, cancellation and rejected inputs");
        }finally{Directory.Delete(dir,true);}
    }
}
