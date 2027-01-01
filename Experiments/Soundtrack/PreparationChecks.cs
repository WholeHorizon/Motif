// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;

static class PreparationChecks {
    public static void Run(){
        static void Check(bool ok,string label){if(!ok)throw new Exception(label);}
        var root=Directory.CreateTempSubdirectory("motif-audio-tests-").FullName;
        try{
            var fixtures=Directory.CreateTempSubdirectory("motif-fixtures-").FullName;
            try{
            var mods=Directory.CreateTempSubdirectory("motif-mods-").FullName;
            var modRoot=mods;
            var owner=Guid.NewGuid();
            var current=owner;
            Dictionary<string,string> active=new();
            int adds=0,removes=0,redraws=0;
            bool refuse=false,stuck=false,conflict=false;
            string? activeTag=null;
            int Add(Guid id,string tag,Dictionary<string,string> paths){
                Check(id==owner&&paths.Count==4&&File.Exists(Path.Combine(root,"active")),"journal before IPC");
                Check(paths.Values.All(f=>Path.GetDirectoryName(Path.GetDirectoryName(f))==mods&&File.Exists(f)),"published paths must be inside the Penumbra root");
                var files=Directory.GetFiles(mods,"*",SearchOption.AllDirectories);
                Check(files.Length==4,"only final assets");
                activeTag=tag;active=paths;adds++;return refuse?9:0;
            }
            int Remove(Guid id,string tag){
                Check(id==owner&&tag==activeTag,"exact owner and tag");
                removes++;if(stuck)return 7;active.Clear();return 0;
            }
            SoundPreparation Session()=>new(root,()=>current,Add,Remove,
                key=>conflict?"other":active[key],()=>redraws++,()=>modRoot);
            var p=Session();
            static void Fake(string d,CancellationToken ct){
                foreach(string f in new[]{"beam.tmb","smirk.tmb","set.scd","match.scd"})File.WriteAllText(Path.Combine(d,f),"test");
            }
            long now=Environment.TickCount64;
            void Wait(Func<bool> goal){
                Check(SpinWait.SpinUntil(()=>{p.Tick(now+=100,true,true);return goal();},5000),"timeout "+p.Status);
            }
            void Clean()=>Check(!Directory.EnumerateFileSystemEntries(mods).Any()&&!p.Busy&&!Directory.EnumerateFileSystemEntries(root).Any(),"no leftovers");
            p.Start(owner,Fake);Wait(()=>p.Ready);
            Check(p.Watch==null&&p.ReadySince==now,"monitor opt-in and timer");
            Check(adds==1&&redraws==1,"one registration");
            var slotId=Guid.NewGuid();
            var slot=p.ReplacementPath(owner,slotId);
            Check(Path.GetDirectoryName(slot)==Path.GetDirectoryName(active.Values.First()),"spare host must be staged beside synchronized audio");
            File.WriteAllText(slot,"remapped");
            Check(p.ReplacementPath(owner,Guid.NewGuid())!=slot,"distinct spare hosts");
            try{p.ReplacementPath(Guid.NewGuid(),Guid.NewGuid());throw new Exception("wrong collection");}catch(IOException){}
            modRoot=root;
            try{p.ReplacementPath(owner,Guid.NewGuid());throw new Exception("changed root");}catch(IOException){}
            modRoot=mods;
            p.Tick(now,false,true);Clean();Check(removes==1&&redraws==2,"close restores");
            p.Start(owner,Fake);current=Guid.NewGuid();Wait(()=>!p.Busy);Clean();current=owner;
            p.Start(owner,Fake);modRoot=root;Wait(()=>!p.Busy);modRoot=mods;Clean();
            p.Start(owner,(dir,ct)=>{Fake(dir,ct);File.Delete(Path.Combine(dir,"match.scd"));});
            Wait(()=>!p.Busy);Clean();Check(adds==1,"partial copy never registered");
            p.Start(owner,(_,_)=>throw new IOException("decode failed"));Wait(()=>!p.Busy);Clean();
            Check(p.Status=="decode failed"&&adds==1,"no registration on error");
            p.Start(owner,(_,ct)=>ct.WaitHandle.WaitOne());p.Stop("cancel",true);Clean();
            p.Start(owner,Fake);refuse=true;Wait(()=>!p.Busy);refuse=false;Clean();
            Check(removes==2,"rollback on rejected IPC");
            conflict=true;p.Start(owner,Fake);Wait(()=>!p.Busy);conflict=false;Clean();
            Check(p.Status.Contains("resolve"),"resolution timeout");
            p.Start(owner,Fake);Wait(()=>p.Ready);
            var recoverySlot=p.ReplacementPath(owner,Guid.NewGuid());
            File.WriteAllText(recoverySlot,"remapped");
            stuck=true;p.Stop("close");
            Check(p.Busy&&File.Exists(Path.Combine(root,"active"))&&active.Values.All(File.Exists),"journal and files survive failed remove");
            stuck=false;p=Session();p.SlotsPending=()=>true;p.Recover();
            Check(p.Busy&&File.Exists(recoverySlot),"retain animation until Penumbra releases redirects");
            p.SlotsPending=()=>false;Wait(()=>!p.Busy);Clean();
            p.Start(owner,Fake);Wait(()=>p.Ready);current=Guid.NewGuid();Wait(()=>!p.Busy);Clean();current=owner;
            p.Start(owner,Fake);Wait(()=>p.Ready);
            var reports=new List<string>();
            p.Report=(text,warning)=>reports.Add(text);
            using(var held=File.OpenRead(active["sound/sfx/mtplay.scd"])){
                conflict=true;
                Wait(()=>!p.Ready);
                conflict=false;
                Check(p.Busy&&File.Exists(Path.Combine(root,"active")),"retain recovery while locked");
                p.RetryCleanup();
                Check(reports.Count==2&&reports[0].Contains("resolve")&&reports[1].Contains("in use")&&!reports.Any(t=>t.Contains(mods)),"both errors recorded once without paths");
                Check(p.Status.Contains("resolve")&&p.Status.Contains("in use"),"show original failure alongside file lock: "+p.Status);
            }
            Wait(()=>!p.Busy);Clean();
            Check(p.Status.Contains("resolve")&&!p.Status.Contains("Retrying"),"clear stale retry after recovery");
            Check(reports.Count==3&&!p.CleanupBlocked,"automatic recovery reported");
            p.Start(owner,Fake);Wait(()=>p.Ready);
            var readOnly=active["sound/sfx/mtplay.scd"];
            File.SetAttributes(readOnly,FileAttributes.ReadOnly);
            try{
                p.Stop("done");
                Check(p.CleanupBlocked&&p.Status.Contains("Access denied")&&!p.Status.Contains("resolve"),"permission error on next run");
                Check(File.ReadAllText(readOnly)=="test","preserve read-only asset");
            }finally{File.SetAttributes(readOnly,FileAttributes.Normal);}
            p.RetryCleanup();Clean();
            Check(!p.CleanupBlocked&&p.Status.Contains("Cleanup complete"),"manual recovery");
            // Windows can deny removal of a directory after every file has gone.
            // Recreate both normal teardown and startup recovery on disposable data.
            foreach(bool restart in new[]{false,true}){
                p.Start(owner,Fake);Wait(()=>p.Ready);
                string old=Path.GetDirectoryName(active.Values.First())!;
                string keep=Path.Combine(old,"unknown.txt");
                File.WriteAllText(keep,"keep");
                File.SetAttributes(keep,FileAttributes.Hidden);
                p.Stop("done");
                Check(p.CleanupBlocked&&File.Exists(Path.Combine(root,"active"))&&File.ReadAllText(keep)=="keep","hidden files must block retirement");
                File.Delete(keep);
                File.SetAttributes(old,FileAttributes.ReadOnly);
                try{
                    reports.Clear();
                    if(restart){p=Session();p.Report=(text,warning)=>reports.Add(text);p.Recover();}
                    else p.RetryCleanup();
                    Check(!p.Busy&&!p.CleanupBlocked&&!File.Exists(Path.Combine(root,"active")),"empty directory blocked preparation: "+p.Status);
                    Check(!Directory.EnumerateFileSystemEntries(old).Any()&&File.GetAttributes(old).HasFlag(FileAttributes.ReadOnly),"leave folder permissions intact");
                    Check(reports.Any(t=>t.Contains("empty")&&t.Contains("0x80131620"))&&!reports.Any(t=>t.Contains(mods)),"report empty directory without paths");
                    p.Start(owner,Fake);Wait(()=>p.Ready);
                    Check(Path.GetDirectoryName(active.Values.First())!=old,"use a fresh soundtrack folder");
                    p.Stop("done");Check(!p.Busy,"second set closes normally");
                }finally{if(Directory.Exists(old)){File.SetAttributes(old,FileAttributes.Normal);Directory.Delete(old);}}
                Clean();
            }
            p.Report=null!;
            string log=Path.Combine(root,"test.log");
            const string hash="A94A8FE5CCB19BA61C4C0873D391E987982FBBD3";
            string prefix="[INF] [MareSempiterne] [FileUp...anager]{2} [UploadUnverifiedFiles() uploading "+hash+"]: ";
            string begin=prefix+"Starting.\r\n",end=prefix+"2.7904902 seconds.\r\n";
            File.WriteAllText(log,begin+end);
            using(var cancel=new CancellationTokenSource()){
                string a=Path.Combine(root,"host109.pap"),b=Path.Combine(root,"direct.pap");
                File.WriteAllText(a,"test");File.WriteAllText(b,"other");
                var rows=UploadWatch.Animations(log,[a,b,a,a+".missing"],cancel.Token);
                File.AppendAllText(log,begin+end);
                Wait(()=>rows[2].State==UploadWatch.Phase.Ended&&rows[3].State==UploadWatch.Phase.Unavailable);
                Check(rows[0].Attempts==1&&rows[1].Attempts==0&&rows[1].Activity=="No upload observed","per-file events ignore history and unrelated hosts");
                Check(rows[0].Activity=="Upload attempt ended"&&!rows[0].Summary.Contains(hash),"no receipt or file identifier");
                File.AppendAllText(log,begin.Replace("UploadUnverifiedFiles","UploadStreams"));
                Wait(()=>rows[0].Activity=="Upload started");
                cancel.Cancel();
                Check(UploadWatch.Animations(log+".missing",[a],cancel.Token)[0].Activity=="Observation unavailable","missing log");
                File.Delete(a);File.Delete(b);
            }
            p.Start(owner,Fake,log);Wait(()=>p.Ready);
            var watch=p.Watch;
            Check(watch.State==UploadWatch.Phase.Waiting,"ignore history");
            const string rebuild="[INF] [MareSempiterne] [Player...actory]{2} Building character data for Player took 48.1504ms\r\n";
            File.AppendAllText(log,rebuild.Replace("MareSempiterne","Other")+rebuild+rebuild);
            Wait(()=>watch.Rebuilds==2);
            Check(watch.State==UploadWatch.Phase.Waiting,"character data alone never proves transfer");
            Check(watch.Summary.StartsWith("No matching upload observed")&&watch.Attempts==0,"no upload inference");
            File.AppendAllText(log,end+(begin+end).Replace(hash,new string('B',40))+begin[..^2]);
            Thread.Sleep(650);
            Check(watch.State==UploadWatch.Phase.Waiting,"ignore unmatched, unrelated and partial lines");
            File.AppendAllText(log,"\r\n"+prefix+"invalid seconds.\n");
            Wait(()=>watch.State==UploadWatch.Phase.Sending);
            Check(watch.Summary.StartsWith("Upload started")&&watch.Attempts==1,"upload in progress");
            File.AppendAllText(log,end);
            Wait(()=>watch.State==UploadWatch.Phase.Ended);
            File.AppendAllText(log,begin);
            Wait(()=>watch.State==UploadWatch.Phase.Sending);
            File.AppendAllText(log,end.Replace("UploadUnverifiedFiles","UploadStreams"));
            Wait(()=>watch.State==UploadWatch.Phase.Ended);
            Check(watch.Rebuilds==2,"keep local activity separate");
            Check(watch.Summary=="Upload attempt ended (server acceptance unknown) | attempts=2 ended=2 last=2.790s | local rebuilds=2","safe summary for retry and elapsed time");
            Check(!watch.Summary.Contains(hash)&&!watch.Summary.Contains(log),"no file identifiers");
            p.Stop("done",true);File.Delete(log);Clean();
            Check(p.Watch==null&&p.ReadySince==0,"clear previous attempt");
            p.Start(owner,Fake,log);Wait(()=>p.Ready);
            var unavailable=p.Watch??throw new Exception("Missing upload monitor");
            Check(unavailable.State==UploadWatch.Phase.Unavailable,"missing log cannot block prep");
            Check(unavailable.Summary.StartsWith("Upload log unavailable"),"missing log diagnostic");
            p.Stop("done",true);Clean();
            for(int cycle=0;cycle<20;cycle++){
                p.Start(owner,Fake);Wait(()=>p.Ready);
                p.Stop("done",true);Clean();
                Check(p.Watch==null&&p.ReadySince==0,"release repeated preparation state");
            }
            var original=File.ReadAllBytes("Assets/smirk.tmb");
            var beam=File.ReadAllBytes("Assets/beam.tmb");
            // A smirk-only preparation never requests the actual performance expression.
            foreach(int seconds in new[]{3,6,10,15}){
                var timer=new PerformanceClock();
                timer.Configure(seconds);
                Check(BitConverter.ToUInt16(PreloadCue.Build(beam,timer.CueFrame),182)==seconds*30,"configured start frame");
            }
            var cue=PreloadCue.Build(beam,new PerformanceClock().CueFrame);
            Check(BitConverter.ToUInt16(cue,182)==180&&BitConverter.ToUInt16(beam,182)==0,"six-second start only for preload mode");
            Check(cue.Length==beam.Length&&cue.Where((v,i)=>v!=beam[i]&&i!=182&&i!=183).Count()==0,"only cue time changed");
            try{PreloadCue.Build(original,180);throw new Exception("smirk accepted");}catch(InvalidDataException){}
            int fired=0;
            const string bossy="chara/action/facial/pose/bossy.tmb",startPath="chara/action/facial/pose/satisfied.tmb";
            void CheckPaths(){
                Check(File.ReadAllBytes(active[bossy]).SequenceEqual(original)&&
                    File.ReadAllBytes(active[startPath]).SequenceEqual(cue)&&
                    Directory.GetFiles(mods,"*",SearchOption.AllDirectories).Length==4,"same beam and original stop throughout");
            }
            void Arm(){
                p.Start(owner,(d,t)=>{
                    Fake(d,t);
                    File.WriteAllBytes(Path.Combine(d,"smirk.tmb"),original);
                    File.WriteAllBytes(Path.Combine(d,"beam.tmb"),cue);
                },cue:()=>{CheckPaths();fired++;return true;});
                Wait(()=>active.Count==4);
                CheckPaths();
                p.Tick(now+=500,true,true);
            }
            Arm();p.Stop("cancel");Clean();Check(fired==0,"cancel before cue");
            Arm();p.Tick(now+=2100,true,false);Clean();Check(fired==0,"cancel after leaving idle");
            Arm();p.Tick(now+=6000,true,true);Clean();Check(fired==0,"no late emote");
            Arm();int registrations=adds,before=redraws;var soundPath=active["sound/sfx/mtplay.scd"];
            p.Tick(now+=2100,true,true);p.Tick(now+=1000,true,true);
            Check(fired==1&&!p.Ready&&redraws==before,"one shot after verification");
            p.Tick(now+=1100,true,true);
            Check(redraws==before+1&&!p.Ready&&File.ReadAllBytes(active[bossy]).SequenceEqual(original)&&
                active["sound/sfx/mtplay.scd"]==soundPath,"redraw with stop-only smirk and unchanged bank");
            Wait(()=>p.Ready);CheckPaths();Check(adds==registrations&&fired==1&&redraws==before+1,"no repeat cue");p.Stop("done");Clean();
            Arm();conflict=true;p.Tick(now+=2100,true,true);conflict=false;Clean();
            Check(fired==1&&!p.Busy,"redirect lost before cue");
            Arm();p.Tick(now+=2100,true,true);conflict=true;p.Tick(now+=2100,true,true);conflict=false;Clean();
            Arm();p.Tick(now+=2100,true,true);p.Stop("interrupted");Clean();
            var header=File.ReadAllBytes("Assets/header.bin");
            var demo=Path.Combine(fixtures,"demo");
            Checks.DemoSet(demo);
            // Stop and play banks carry the same Motif Original. Compare against
            // the independently verified 28-second bank with the +6 dB preset.
            var baseline=File.ReadAllBytes("Assets/match.scd");
            var ogg=baseline.AsSpan(592+BitConverter.ToInt32(baseline,584),BitConverter.ToInt32(baseline,560)).ToArray();
            var expected=SetBank.Wrap(header,ogg,28000);
            var routes=new[]{SoundtrackRoute.Jingle,SoundtrackRoute.Enhanced};
            Check(routes.Select(r=>(r.Bus,r.Priority)).SequenceEqual(new (byte,byte)[]{
                (9,180),(2,220)
            }),"Run Set soundtrack choices");
            Check(SoundtrackRoute.Preferred(false)==SoundtrackRoute.Enhanced,"default to enhanced SFX");
            foreach(var route in routes){
                Check(SoundtrackRoute.Preferred(route.Bgm)==route,"remember the prepared channel");
                Check(route.Bgm==(route.Bus!=2),"channel volume controls");
                var play=SetBank.Wrap(SetBank.Route(header,route),ogg,28000);
                var stop=SetBank.Route(baseline,route);
                foreach(var (actualBank,originalBank) in new[]{(play,expected),(stop,baseline)}){
                    var reference=(byte[])originalBank.Clone();
                    reference[289]=route.Bus;
                    reference[290]=route.Priority;
                    if(route.Bgm&&originalBank==expected){
                        reference.AsSpan(292,4).Clear();
                        reference.AsSpan(304,16).Clear();
                    }
                    Check(actualBank.SequenceEqual(reference),"only route metadata changes, retain commands and audio "+route.Details);
                }
                Check(header[289]==2&&baseline[289]==2&&header[290]==180&&baseline[290]==180&&
                    BitConverter.ToUInt32(header,292)==1024,"shared banks must never be modified");
            }
            var jingle=routes.Single(r=>r.Bus==9);
            var malformed=(byte[])header.Clone();
            malformed[304]=0;
            var wrongFlags=(byte[])header.Clone();
            wrongFlags[292]=1;
            foreach(var invalid in new[]{Array.Empty<byte>(),SetBank.Route(header,jingle),new byte[640],malformed,wrongFlags,header[..304]}){
                try{SetBank.Route(invalid,jingle);throw new Exception("invalid BGM template accepted");}
                catch(InvalidDataException){}
            }
            Check(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(expected))==
                "7D0D866B4E78FBC39A8619617C44773E8BE0DB9761F6AECDA8B2F80FA7CDDEC7","B preset match");
            foreach(var bad in new[]{ogg[..^1],Array.Empty<byte>(),new byte[50]}){
                try{SetBank.Wrap(header,bad,35000);throw new Exception("invalid Ogg accepted");}catch(InvalidDataException){}
            }
            var set=System.Text.Json.JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(demo,"sets.json")))!.Sets.Single();
            var clip=set.Audio.First() with{Ms=100,InMs=0,FadeIn=0,FadeOut=0};
            var shortSet=new Set(Guid.NewGuid(),[clip]);
            var mix=Path.Combine(fixtures,"mix.wav");
            Compiler.Render(shortSet,demo,mix,CancellationToken.None);
            var encoded=SetBank.Encode(mix,CancellationToken.None);
            Check(SetBank.Wrap(header,encoded,100).Length>640,"minimum start and end frames");
            Check(encoded.SequenceEqual(SetBank.Encode(mix,CancellationToken.None)),"stable soundtrack for caching");
            try{SetBank.Encode(mix,new CancellationToken(true));throw new Exception("cancelled encode");}
            catch(OperationCanceledException){}
            try{SetBank.Wrap(header,encoded,101);throw new Exception("incorrect encoded duration accepted");}
            catch(InvalidDataException){}
            File.Delete(mix);
            foreach(var route in routes){
                p.Start(owner,(folder,ct)=>{
                    Fake(folder,ct);
                    SetBank.RenderPair(shortSet,demo,folder,header,baseline,route,ct);
                });
                Wait(()=>p.Ready);
                var bank=File.ReadAllBytes(active["sound/sfx/mtplay.scd"]);
                var quit=File.ReadAllBytes(active["sound/sfx/mtquit.scd"]);
                Check(bank[289]==route.Bus&&quit[289]==route.Bus&&bank[290]==route.Priority&&
                    quit[290]==route.Priority&&BitConverter.ToInt32(bank,416)==100,"paired routing and timing "+route.Details);
                p.Stop("done");Clean();
            }
            Console.WriteLine("PASS remembered routing, play/stop parity, both prepared soundtracks and cleanup");
            p.Start(owner,(folder,ct)=>{
                Fake(folder,ct);
                SetBank.Render(set,demo,folder,header,ct);
            });
            Wait(()=>p.Ready);
            var rendered=File.ReadAllBytes(active["sound/sfx/mtplay.scd"]);
            Check(BitConverter.ToInt32(rendered,416)==35000&&BitConverter.ToSingle(rendered,296)==BitConverter.ToSingle(expected,296),"real render");
            Check(!Directory.EnumerateFiles(Path.GetDirectoryName(active.Values.First())!).Any(f=>f.EndsWith(".wav")||f.EndsWith(".ogg")),"no intermediate audio");
            p.Stop("done");Clean();
            Directory.Delete(mods);Console.WriteLine("PASS preparation, cancellation, rollback, recovery, bank parity and bundled encoder");
            }finally{Directory.Delete(fixtures,true);}
        }finally{Directory.Delete(root,true);}
    }
}
