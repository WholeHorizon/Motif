// SPDX-License-Identifier: AGPL-3.0-only
#nullable disable
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

// Rendering, file staging and upload observation run off-thread. Penumbra, validation, redraw and teardown stay on the game thread.
sealed class SoundPreparation(string root,Func<Guid> context,Func<Guid,string,Dictionary<string,string>,int> add,
    Func<Guid,string,int> remove,Func<string,string> resolve,Action redraw,Func<string> modDirectory){
    readonly string journal=Path.Combine(root,"active");
    static readonly string[] names=["beam.tmb","smirk.tmb","preload.tmb","match.scd","set.scd","mix.wav","mix.wav.partial","mix.ogg"];
    Guid collection,token;
    string Tag=>"Motif.Sound."+token.ToString("N");
    string Folder=>Path.Combine(root,token.ToString("N"));
    string mods,logPath;
    string Published=>Path.Combine(mods,"Motif-Soundtrack-"+token.ToString("N"));
    public Func<bool> SlotsPending {get;set;}
    // PlayerSync may ignore PAPs outside the mod root. Keep each bound copy
    // alongside this session's published audio, never inside the source pack.
    public string ReplacementPath(Guid owner,Guid id){
        if(!Ready||owner!=collection||owner!=context()||id==Guid.Empty)
            throw new PreparationError("Restore and prepare this collection again.");
        CheckRoot();
        if(File.GetAttributes(Published).HasFlag(FileAttributes.ReparsePoint))
            throw new PreparationError("Unexpected link in temporary folder.");
        var path=Path.Combine(Published,id.ToString("N")+".pap");
        if(File.Exists(path))throw new PreparationError("Temporary movement already exists.");
        File.AppendAllText(Path.Combine(Folder,"slots"),id.ToString("N")+Environment.NewLine);
        return path;
    }
    bool staged;
    string ModRoot()=>Path.TrimEndingDirectorySeparator(Path.GetFullPath(modDirectory()));
    void CheckRoot(){
        if(!string.Equals(mods,ModRoot(),StringComparison.OrdinalIgnoreCase))
            throw new PreparationError("Penumbra folder changed. Prepare again.");
    }
    CancellationTokenSource cancel;
    Task task;
    bool restoring,registered;
    long deadline,retry;
    Dictionary<string,string> paths;
    const string SmirkPath="chara/action/facial/pose/bossy.tmb";
    long? verifiedAt,sentAt,redrawnAt;
    Func<bool> pendingCue;
    public string CueStatus{get;private set;}="";
    public UploadWatch Watch{get;private set;}
    public long ReadySince{get;private set;}
    public bool Busy=>task!=null||registered||restoring;
    public bool Ready{get;private set;}
    public string Status{get;private set;}="";
    public Action<string,bool> Report {get;set;}
    string stopReason,cleanupIssue,failure;
    public bool CleanupBlocked=>cleanupIssue!=null;
    public void RetryCleanup(){
        if(CleanupBlocked)Stop(stopReason);
    }
    // Only include controlled messages in diagnostics. OS errors can contain private paths.
    sealed class PreparationError(string text):IOException(text){}
    static string Describe(Exception e)=>e switch{
        PreparationError=>e.Message,
        {HResult:unchecked((int)0x80070020) or unchecked((int)0x80070021)}=>"File or folder in use. Close any app holding the temporary soundtrack open.",
        UnauthorizedAccessException or {HResult:unchecked((int)0x80070005)}=>"Access denied. Check folder write and delete permissions and read-only files. A folder may also be in use.",
        {HResult:unchecked((int)0x80070091)}=>"Temporary folder still contains files. Motif leaves unknown files untouched.",
        IOException or InvalidDataException when e.Message.Length<=160&&e.Message.IndexOfAny(['\\','/',':','\r','\n'])<0
            =>e.GetType().Name+" / "+e.Message,
        _=>e.GetType().Name
    };
    public void Recover(){
        if(!File.Exists(journal))return;
        var ids=File.ReadAllText(journal).Split('/');
        if(ids.Length!=2||!Guid.TryParseExact(ids[0],"N",out collection)||collection==Guid.Empty||
            !Guid.TryParseExact(ids[1],"N",out token)||token==Guid.Empty)throw new PreparationError("Invalid soundtrack recovery file.");
        registered=true;
        Stop("Recovered previous soundtrack.");
    }
    public void Start(Guid id,Action<string,CancellationToken> render,string log=null,Func<bool> cue=null){
        if(Busy||id==Guid.Empty||id!=context()||File.Exists(journal))throw new PreparationError("Check the collection and restore previous changes.");
        logPath=log;mods=ModRoot();
        if(!Directory.Exists(mods))throw new PreparationError("Penumbra folder unavailable.");
        failure=null;collection=id;token=Guid.NewGuid();retry=0;
        Directory.CreateDirectory(Folder);
        if(Directory.Exists(Published))throw new PreparationError("Temporary folder already exists.");
        paths=new(){
            ["chara/action/facial/pose/satisfied.tmb"]=Path.Combine(Published,"beam.tmb"),
            [SmirkPath]=Path.Combine(Published,"smirk.tmb"),
            ["sound/sfx/mtplay.scd"]=Path.Combine(Published,"set.scd"),
            ["sound/sfx/mtquit.scd"]=Path.Combine(Published,"match.scd")};
        cancel=new();var ct=cancel.Token;var folder=Folder;
        staged=false;
        pendingCue=cue;
        CueStatus=cue==null?"":"Waiting for redraw before the preload test.";
        task=Task.Run(()=>render(folder,ct),ct);
        Status="Compiling soundtrack…";
    }
    public void Tick(long now,bool valid,bool idle){
        if(!Busy)return;
        if(restoring){if(now>=retry)Stop(stopReason);return;}
        if(!valid){Stop("Soundtrack preparation closed.");return;}
        try{
            if(task!=null){
                if(!task.IsCompleted)return;
                task.GetAwaiter().GetResult();task=null;
                if(!idle)throw new PreparationError("Return to idle and prepare again.");
                if(context()!=collection)throw new PreparationError("Collection changed.");
                CheckRoot();
                if(!staged){
                    // Leave the intermediate WAV and Ogg in private scratch storage. Copy only
                    // finished files after rechecking the collection on the framework thread.
                    var ct=cancel.Token;
                    var ticket=Path.Combine(Folder,"ticket");
                    File.WriteAllText(ticket,collection.ToString("N")+"/"+token.ToString("N"));
                    File.Move(ticket,journal);
                    File.WriteAllText(Path.Combine(Folder,"published"),mods);
                    staged=true;

                    task=Task.Run(()=>{
                        Directory.CreateDirectory(Published);
                        foreach(string dst in paths.Values){
                            ct.ThrowIfCancellationRequested();
                            File.Copy(Path.Combine(Folder,Path.GetFileName(dst)),dst,false);
                        }

                        if(logPath!=null){
                            var watch=new UploadWatch(logPath,paths["sound/sfx/mtplay.scd"],ct);
                            Watch=watch;
                            _=Task.Run(()=>watch.Follow(ct));
                        }
                    },ct);
                    Status="Staging finished files for Penumbra…";
                    return;
                }
                if(paths.Values.Any(p=>!File.Exists(p)))throw new PreparationError("Incomplete soundtrack.");
                registered=true;
                if(add(collection,Tag,paths)!=0)throw new PreparationError("Penumbra refused the soundtrack.");
                deadline=now+10000;redraw();Status="Checking the four temporary sound and expression paths…";
                return;
            }
            if(now<retry)return;
            retry=now+500;
            if(context()!=collection)throw new PreparationError("Collection changed.");
            CheckRoot();
            if(paths.All(x=>string.Equals(resolve(x.Key)?.Replace('/','\\'),x.Value.Replace('/','\\'),StringComparison.OrdinalIgnoreCase))){
                if(pendingCue!=null){
                    verifiedAt??=now;
                    Status="Preloading. Stay idle for /beam and a second redraw.";
                    if(!idle||now-verifiedAt.Value>5000)throw new PreparationError("Preload cancelled. Stand idle and prepare again.");
                    if(now-verifiedAt.Value<2000)return;
                    var send=pendingCue;pendingCue=null;
                    if(!send())throw new PreparationError("Preload expression declined. Prepare again without preload.");
                    sentAt=now;
                    Status="Sent the preload /beam. Stay idle for the automatic redraw.";
                    return;
                }
                if(sentAt is long sent){
                    if(now-sent<2000)return;
                    // Keep the same expression and bank through redraw.
                    sentAt=null;redrawnAt=now;deadline=now+10000;
                    redraw();Status="Redrawing to interrupt the preload. Do not use /beam yet.";
                    return;
                }
                if(redrawnAt is long redrawn){
                    if(now-redrawn<10000){
                        Status="Waiting after the preload redraw. If music starts, use /smirk.";
                        return;
                    }
                    redrawnAt=null;
                    CueStatus="Preload redraw requested. Check listener transfers before starting.";
                }
                if(!Ready)ReadySince=now;
                Ready=true;Status="Ready locally.";
            }else if(Ready||verifiedAt!=null&&redrawnAt==null||now>=deadline) throw new PreparationError("Soundtrack paths did not resolve. Disable previous test packs.");
        }catch(Exception e){
            var cause=e.GetBaseException();
            failure=cause.Message;
            Report?.Invoke($"Preparation failed during {(task==null?"verification":staged?"staging":"rendering")} / {Describe(cause)} (0x{cause.HResult:X8})",true);
            Stop(failure);
        }
    }
    // Only the last, non-recursive directory removal is optional. Never
    // change permissions, follow a link or abandon files we cannot inspect.
    void RemovePublishedFolder(){
        var dir=Published;
        try{Directory.Delete(dir);}
        catch(DirectoryNotFoundException){return;}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){
            if(File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)||
               Directory.EnumerateFileSystemEntries(dir).Any())throw;
            Report?.Invoke($"Left an empty temporary soundtrack folder in place (0x{e.HResult:X8}). The next soundtrack uses a new folder.",true);
        }
    }
    public void Stop(string message,bool wait=false){
        verifiedAt=sentAt=redrawnAt=null;pendingCue=null;CueStatus="";Ready=false;
        if(!restoring)stopReason=message;
        restoring=true;Status=stopReason;
        cancel?.Cancel();
        if(task!=null){
            if(!wait&&!task.IsCompleted){Status="Cancelling soundtrack…";return;}
            try{task.GetAwaiter().GetResult();}catch(Exception){/* The user has cancelled or the error was shown by Tick. */}
            task=null;
        }
        cancel?.Dispose();cancel=null;Watch=null;ReadySince=0;
        try{
            if(registered){
                if(remove(collection,Tag) is not (0 or 1 or 2))throw new PreparationError("Penumbra removal pending.");
                registered=false;
                try{if(context()==collection)redraw();}catch{Status="Soundtrack removed. Redraw manually.";}
            }
            if(token!=Guid.Empty&&Directory.Exists(Folder)){
                var marker=Path.Combine(Folder,"published");
                if(File.Exists(marker)){
                    var cleanupRoot=mods??ModRoot();
                    if(!string.Equals(cleanupRoot,File.ReadAllText(marker),StringComparison.OrdinalIgnoreCase))
                        throw new PreparationError("Check the original Penumbra folder.");
                    mods=cleanupRoot;
                    if(Directory.Exists(Published)){
                        if(File.GetAttributes(Published).HasFlag(FileAttributes.ReparsePoint))
                            throw new PreparationError("Unexpected link in temporary folder.");
                        foreach(var name in new[]{"beam.tmb","smirk.tmb","preload.tmb","match.scd","set.scd"})
                            File.Delete(Path.Combine(Published,name));
                        // ReleaseSlots normally removes the copies first. Recover
                        // interrupted runs only after Penumbra releases redirects.
                        var ledger=Path.Combine(Folder,"slots");
                        if(File.Exists(ledger)){
                            if(SlotsPending?.Invoke()==true)throw new PreparationError("Waiting for replacement restoration.");
                            foreach(var entry in File.ReadAllLines(ledger)){
                                if(!Guid.TryParseExact(entry,"N",out var id))throw new PreparationError("Invalid slot record.");
                                File.Delete(Path.Combine(Published,id.ToString("N")+".pap"));
                            }
                            File.Delete(ledger);
                        }
                        RemovePublishedFolder();
                    }
                    File.Delete(marker);
                }
                foreach(var name in names)File.Delete(Path.Combine(Folder,name));
                File.Delete(Path.Combine(Folder,"ticket"));
                Directory.Delete(Folder);
            }
            if(File.Exists(journal)&&File.ReadAllText(journal)==collection.ToString("N")+"/"+token.ToString("N"))File.Delete(journal);
            token=Guid.Empty;restoring=false;staged=false;mods=null;
            if(CleanupBlocked){
                cleanupIssue=null;
                Status=stopReason+" Cleanup complete.";
                Report?.Invoke("Soundtrack cleanup complete",false);
            }
        }catch(Exception e){
            string issue=$"{Describe(e)} (0x{e.HResult:X8})";
            if(issue!=cleanupIssue)Report?.Invoke("Soundtrack cleanup blocked / "+issue,true);
            cleanupIssue=issue;
            Status=(failure==null?"":failure+"\n")+"Retrying soundtrack cleanup every 3 seconds. "+issue;
            if(e is IOException or UnauthorizedAccessException && e is not PreparationError)
                Status+="\n"+e.Message;
            retry=Environment.TickCount64+3000;
        }
    }
}

// The cue must follow the two-second preparation redraw. This changes
// the manual start time too. It does not guarantee that a remote redraw occurs.
static class PreloadCue {
    public static byte[] Build(byte[] beam,ushort cueFrame){
        if(beam.Length!=260||BitConverter.ToInt32(beam,8)!=8||
            BitConverter.ToUInt16(beam,182)!=0||!beam.AsSpan(172,4).SequenceEqual("C063"u8)||
            !beam.AsSpan(239).SequenceEqual("sound/sfx/mtplay.scd\0"u8))
            throw new InvalidDataException("Unexpected beam timeline.");
        var output=(byte[])beam.Clone();
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(182),cueFrame);
        return output;
    }
}
