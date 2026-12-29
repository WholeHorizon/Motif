// SPDX-License-Identifier: AGPL-3.0-only
#nullable disable
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Text;

// PlayerSync logs elapsed time even when a transfer may have failed.
// Track each file independently. Never infer an audience receipt from a timer.
sealed class UploadWatch {
    public enum Phase { Waiting, Sending, Ended, Unavailable }
    // Single writer. Publish the phase and counters together, including fast start/end pairs.
    sealed record Snapshot(Phase State,int Attempts=0,int Ended=0,string Last="none");
    volatile Snapshot snapshot=new(Phase.Waiting);
    Phase phase {
        get=>snapshot.State;
        set=>snapshot=snapshot with{State=value};
    }
    public int Attempts=>snapshot.Attempts;
    public string Summary {
        get {
            var s=snapshot;
            string status=s.State switch {
                Phase.Waiting=>"No matching upload observed",
                Phase.Sending=>"Upload started",
                Phase.Ended=>"Upload attempt ended (server acceptance unknown)",
                _=>"Upload log unavailable"
            };
            return $"{status} | attempts={s.Attempts} ended={s.Ended} last={s.Last} | local rebuilds={Rebuilds}";
        }
    }
    public Phase State=>phase;
    readonly FileStream stream;
    string marker,streamMarker;
    UploadWatch[] targets;
    UploadWatch(){}
    void Identify(string path,CancellationToken ct){
        using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
        string id=Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(file));
        ct.ThrowIfCancellationRequested();
        marker="[UploadUnverifiedFiles() uploading "+id+"]: ";
        streamMarker="[UploadStreams() uploading "+id+"]: ";
    }
    // Capture the offset before Penumbra applies the redirects. One reader for the whole set.
    public static UploadWatch[] Animations(string log,string[] paths,CancellationToken ct){
        var rows=Array.ConvertAll(paths,_=>new UploadWatch());
        if(rows.Length==0)return rows;
        try{
            var reader=new UploadWatch(log,rows);
            _=Task.Run(async ()=>{
                try{
                    for(int i=0;i<rows.Length&&!ct.IsCancellationRequested;i++){
                        try{rows[i].Identify(paths[i],ct);}
                        catch(Exception){rows[i].phase=Phase.Unavailable;}
                    }
                    await reader.Follow(ct).ConfigureAwait(false);
                }finally{
                    reader.stream.Dispose();
                    if(!ct.IsCancellationRequested)foreach(var row in rows)row.phase=Phase.Unavailable;
                }
            });
        }catch(Exception){foreach(var row in rows)row.phase=Phase.Unavailable;}
        return rows;
    }
    UploadWatch(string log,UploadWatch[] rows){
        targets=rows;
        stream=new(log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        try{stream.Seek(0,SeekOrigin.End);}catch{stream.Dispose();throw;}
    }
    public string Activity=>phase switch{
        Phase.Sending=>"Upload started",
        Phase.Ended=>"Upload attempt ended",
        Phase.Unavailable=>"Observation unavailable",
        _=>"No upload observed"
    };
    int rebuilds;
    public int Rebuilds=>Volatile.Read(ref rebuilds);
    readonly StringBuilder line=new();
    readonly byte[] buffer=new byte[16384];
    bool discard;

    public UploadWatch(string log,string bank,CancellationToken ct){
        try{
            // Match the file identifier PlayerSync uses for its cache.
            Identify(bank,ct);
            stream=new(log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            stream.Seek(0,SeekOrigin.End);
        }catch(Exception){stream?.Dispose();phase=Phase.Unavailable;}
    }
    public async Task Follow(CancellationToken ct){
        if(stream==null)return;
        using(stream){
            try{
                while(!ct.IsCancellationRequested){
                    if(stream.Length<stream.Position){phase=Phase.Unavailable;return;}
                    int count=stream.Read(buffer,0,buffer.Length);
                    Consume(buffer,count);
                    if(count<buffer.Length)await Task.Delay(500,ct).ConfigureAwait(false);
                }
            }catch(OperationCanceledException)when(ct.IsCancellationRequested){}
            catch(Exception){phase=Phase.Unavailable;}
        }
    }
    void Consume(byte[] bytes,int count){
        for(int i=0;i<count;i++){
            char c=(char)bytes[i];
            if(c=='\n'){
                if(!discard)Observe(line.ToString().TrimEnd('\r'));
                line.Clear();discard=false;
            }else if(line.Length<2048)line.Append(c);
            else discard=true;
        }
    }
    void Observe(string text){
        const string source="[INF] [MareSempiterne] ";
        int plugin=text.IndexOf(source,StringComparison.Ordinal);
        if(plugin<0)return;
        var entry=text.AsSpan(plugin+source.Length);
        // A rebuild is general local activity. It does not establish file transfer.
        if(entry.StartsWith("[Player",StringComparison.Ordinal)&&entry.Contains("Building character data for Player took ",StringComparison.Ordinal)){
            Interlocked.Increment(ref rebuilds);
            return;
        }
        if(!entry.StartsWith("[FileUp",StringComparison.Ordinal))return;
        if(targets!=null){
            foreach(var row in targets)if(row.marker!=null)row.Match(text,plugin);
        }else Match(text,plugin);
    }
    void Match(string text,int plugin){
        string match=text.Contains(marker,StringComparison.Ordinal)?marker:streamMarker;
        int pos=text.IndexOf(match,plugin,StringComparison.Ordinal);
        if(pos<0)return;
        string result=text[(pos+match.Length)..];
        if(result=="Starting.")snapshot=snapshot with{State=Phase.Sending,Attempts=snapshot.Attempts+1};
        else if(phase==Phase.Sending&&result.EndsWith(" seconds.",StringComparison.Ordinal)&&
            double.TryParse(result[..^9],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var seconds)&&
            double.IsFinite(seconds)&&seconds>=0)snapshot=new(Phase.Ended,Attempts,snapshot.Ended+1,seconds.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+"s");
    }
}
