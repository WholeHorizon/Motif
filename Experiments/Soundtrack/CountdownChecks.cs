// SPDX-License-Identifier: AGPL-3.0-only
using System;
static class CountdownChecks {
    public static void Run(){
        static void Check(bool ok){if(!ok)throw new Exception("Countdown regression");}
        Check(RunChoices.DefaultMode(true)==RunExperience.WithMusic);
        Check(RunChoices.DefaultMode(false)==RunExperience.DanceOnly);
        Check(!RunChoices.PlanReplacements(false,false,true));
        Check(RunChoices.PlanReplacements(true,false,false));
        Check(RunChoices.PlanReplacements(false,true,true));
        Check(!RunChoices.PlanReplacements(false,true,false));
        // A full room still needs an observed waiting state before a countdown.
        var full=GroupStart.Read("2 2 -1",0,100,null);
        Check(full.Ready==2&&full.Deadline==0);
        Check(GroupStart.Read("2 2 500",100,200,full).Deadline==650);
        var waiting=GroupStart.Read("1 2 -1",10,20,null);
        var start=GroupStart.Read("2 2 6000",100,200,waiting);
        Check(waiting.Deadline==0&&start.Deadline==6150);
        Check(GroupStart.Read("2 2 5700",400,530,start).Deadline==6150);
        foreach(var bad in new[]{"1 2 6000","2 2 -1","2 2 1000","bad","2 3 -1"}){
            try{GroupStart.Read(bad,100,200,start);Check(false);}catch(InvalidOperationException){}
        }
        try{GroupStart.Read("2 2 500",0,100,null);Check(false);}catch(InvalidOperationException){}
        Check(RunChoices.Tour(RunExperience.Classic,false,false)==15);
        Check(RunChoices.Tour(RunExperience.DanceOnly,false,false)==17);
        Check(RunChoices.Tour(RunExperience.WithMusic,false,false)==18);
        Check(RunChoices.Tour(RunExperience.WithMusic,true,false)==22);
        Check(RunChoices.Tour(RunExperience.WithMusic,true,true)==19);
        var seek=new SoundtrackSeek();
        Check(!seek.CanRestart(8000));
        seek.Select(7900);Check(seek.Target==7900&&seek.CanRestart(8000));
        seek.Select(7901);Check(!seek.CanRestart(8000));
        seek.Select(9100);Check(!seek.CanRestart(8000));
        seek.Select(0);Check(seek.CanRestart(8000));
        seek.Clear();Check(seek.Target==null);
        // Test original and routed IDs in performance order. Exclude faces and invalid IDs.
        var direct=DanceCheck.Unique(new[]{103,103,216,119,103},x=>x,_=>false);
        Check(string.Join(",",direct)=="103,216,119");
        var mixed=DanceCheck.Unique(new[]{216,174,103,174,999,0,65536,118},x=>x,id=>id==999);
        Check(string.Join(",",mixed)=="216,174,103,118");
        Check(DanceCheck.Unique(Array.Empty<int>(),x=>x,_=>false).Length==0);
        var test=new DanceCheck((id,elapsed)=>id is 45 or 211&&elapsed>=1500);
        var hosts=new ushort[]{216,174,119,118};
        var sent=new System.Collections.Generic.List<ushort>();
        bool SendHost(ushort id){sent.Add(id);return true;}
        test.Arm(hosts.Length);
        int observed=108;
        for(int i=0;i<hosts.Length;i++){
            long t=5000*i;
            test.Tick(t,observed,i==0,hosts[test.Index],SendHost);
            test.Tick(t+1,0,true,hosts[test.Index],SendHost);
            observed=hosts[i];
            test.Tick(t+100,observed,false,hosts[test.Index],SendHost);
            test.Tick(t+4099,observed,false,hosts[test.Index],SendHost);
            Check(test.Active&&test.Index==i&&sent.Count==i+1&&sent[i]==hosts[i]);
            test.Tick(t+4100,observed,false,hosts[test.Index],SendHost);
        }
        Check(!test.Active&&test.Status.Contains("locally"));
        test.Arm(1);test.Tick(0,103,false,216,SendHost);Check(!test.Active&&sent.Count==4);
        test.Arm(1);test.Tick(0,0,true,216,_=>false);Check(!test.Active);
        test.Arm(1);test.Tick(0,0,true,216,SendHost);test.Tick(3000,0,true,216,SendHost);
        Check(!test.Active&&sent.Count==5);
        test.Arm(2);test.Tick(0,0,true,216,SendHost);test.Tick(10,216,false,216,SendHost);
        test.Tick(310,0,true,216,SendHost);Check(!test.Active&&sent.Count==6);
        test.Arm(1);test.Stop("cancel");test.Tick(1,0,true,216,SendHost);
        Check(!test.Active&&sent.Count==6&&test.Status=="cancel");
        test.Arm(2);test.Tick(0,108,true,216,SendHost);test.Tick(1,216,false,216,SendHost);
        test.Tick(4001,216,false,216,SendHost);test.Tick(4002,103,false,174,SendHost);
        Check(!test.Active&&sent.Count==7);
        test.Arm(2);test.Tick(0,0,true,216,SendHost);test.Tick(1,103,false,216,SendHost);
        Check(!test.Active&&sent.Count==8);
        Console.WriteLine("PASS automatic soundcheck, four hosts, interruption, timeout, decline and cancel");
        foreach(ushort once in new ushort[]{45,211}){
            sent.Clear();
            test.Arm(2,8);
            test.Tick(0,108,true,once,SendHost);
            test.Tick(16,once,false,once,SendHost);
            test.Tick(4298,0,true,once,SendHost);
            test.Tick(4410,108,true,once,SendHost);
            test.Tick(8015,0,true,once,SendHost);
            Check(test.Active&&test.Index==0&&test.RemainingSeconds(8015)==1&&sent.Count==1);
            test.Tick(8016,0,true,once,SendHost);
            Check(test.Index==1&&sent.Count==1);
            test.Tick(8017,108,true,216,SendHost);
            test.Tick(8020,107,true,216,SendHost);
            test.Tick(8030,216,false,216,SendHost);
            Check(test.Active&&sent.Count==2&&sent[1]==216);
            test.Tick(16030,216,false,216,SendHost);
            Check(!test.Active&&test.Status.Contains("locally"));
        }
        foreach(var (id,delay,live) in new[]{(45,1499,0),(211,4298,77),(216,4300,108),(216,4300,0)}){
            test.Arm(1,8);
            test.Tick(0,0,true,(ushort)id,SendHost);
            test.Tick(50,id,false,(ushort)id,SendHost);
            test.Tick(50+delay,live,live is 0 or 108,(ushort)id,SendHost);
            Check(!test.Active&&test.Status.Contains("interrupted"));
        }
        Console.WriteLine("PASS one-shot soundcheck holds, standing handoffs and manual cancellation");
        foreach(int seconds in new[]{1,2,4,8,15,23,30}){
            var clock=new PerformanceClock();int played=0;
            test.Arm(2,seconds);
            Check(test.ExtraTimeMs==2L*(seconds*1000+3000));
            bool Auto(ushort id)=>clock.CheckDance(10+played*(seconds*1000L+11),true,id,_=>{played++;return true;},test.Index>0);
            test.Tick(10,108,true,216,Auto);
            test.Tick(20,216,false,216,Auto);
            long end=20+seconds*1000;
            Check(test.RemainingSeconds(20)==seconds&&test.Progress(20)==0);
            test.Tick(end-1,216,false,216,Auto);
            Check(test.Index==0&&test.RemainingSeconds(end-1)==1);
            test.Tick(end,216,false,216,Auto);
            Check(test.Progress(end)==.5f);
            test.Tick(end+1,216,false,174,Auto);
            Check(played==2&&!clock.CheckDance(end+2,true,119,_=>true));
            test.Tick(end+2,174,false,174,Auto);
            test.Tick(end+2+seconds*1000,174,false,174,Auto);
            Check(!test.Active&&test.RemainingSeconds(end)==0);
        }
        foreach(int bad in new[]{0,-1,31,int.MaxValue}){
            try{test.Arm(2,bad);throw new Exception("Invalid soundcheck length accepted");}
            catch(ArgumentOutOfRangeException){Check(!test.Active);}
        }
        Console.WriteLine("PASS configurable host timing, fast handoffs, progress, preparation budget and limits");
        foreach(int value in new[]{1,4,11,30})Check(DanceCheck.SavedSeconds(value)==value);
        foreach(int value in new[]{-1,0,31,int.MaxValue})Check(DanceCheck.SavedSeconds(value)==4);
        foreach(var mode in Enum.GetValues<RunExperience>()){
            Check(!RunChoices.Allowed(mode,true,true));
            Check(RunChoices.Allowed(mode,true,false));
            Check(RunChoices.Silent(mode)==(mode==RunExperience.DanceOnly));
            Check(RunChoices.Allowed(mode,false,false)==(mode!=RunExperience.WithMusic));
        }
        Check(RunChoices.NeedsFinish(false,174,174)&&!RunChoices.NeedsFinish(true,174,174));
        Check(!RunChoices.NeedsFinish(false,174,108)&&!RunChoices.NeedsFinish(false,0,0));
        // Stop on a confirmed Box Step replacement may end only the loop Motif sent.
        Check(RunChoices.NeedsFinish(false,173,173)&&RunChoices.CanReturn(7,7,173,173,173,true,true));
        Check(!RunChoices.CanReturn(7,7,173,173,108,true,true));
        Check(!RunChoices.CanReturn(7,7,173,173,173,false,true));
        Check(RunChoices.CanReturn(1,1,174,174,174,true,true));
        Check(!RunChoices.CanReturn(1,2,174,174,174,true,true));
        Check(!RunChoices.CanReturn(0,0,174,174,174,true,true));
        Check(!RunChoices.CanReturn(1,1,0,174,174,true,true));
        Check(!RunChoices.CanReturn(1,1,174,174,108,true,true));
        Check(!RunChoices.CanReturn(1,1,174,216,174,true,true));
        Check(!RunChoices.CanReturn(1,1,174,174,174,false,true));
        Check(!RunChoices.CanReturn(1,1,174,174,174,true,false));
        // Reproduce both exits with a still-looping character. Never take
        // over a different dance or compete with the PlayerSync stop request.
        Check(DanceEnding.IdleEmote(0)==0&&DanceEnding.IdleEmote(7)==0);
        ushort[] standing={91,92,107,108,218,219};
        for(byte pose=1;pose<=standing.Length;pose++)Check(DanceEnding.IdleEmote(pose)==standing[pose-1]);
        foreach(bool natural in new[]{false,true}){
            var ending=new DanceEnding(7,216,natural);
            Check(ending.StopTiming(7000)=="stopCue=none");
            var clock=new PerformanceClock();
            Check(clock.Begin(0,()=>true)&&clock.StartDue(6000));
            Check(ending.Natural==natural&&ending.Check(7,216,true,false,7000,clock)==DanceEnding.Decision.Discard);
            Check(clock.Stop(7000,()=>throw new Exception(),()=>{ending.RecordStop(7000);return true;}));
            Check(ending.StopTiming(7350)=="stopAttempt=1 stopAgoMs=350");
            Check(ending.Check(7,216,true,false,7349,clock)==DanceEnding.Decision.Wait);
            Check(ending.Check(7,216,true,false,7350,clock)==DanceEnding.Decision.Finish);
            Check(ending.Check(8,216,true,false,7350,clock)==DanceEnding.Decision.Discard);
            Check(ending.Check(7,119,true,false,7350,clock)==DanceEnding.Decision.Discard);
            Check(ending.Check(7,216,false,false,7350,clock)==DanceEnding.Decision.Discard);
            Check(ending.Check(7,216,true,true,7350,clock)==DanceEnding.Decision.Discard);
            Check(ending.Check(7,216,true,false,8500,clock)==DanceEnding.Decision.Discard);
            Check(clock.Finish(8500));
            ending=new DanceEnding(7,216,natural);
            Check(clock.Begin(9000,()=>true)&&clock.StartDue(15000));
            Check(!clock.Stop(15500,()=>throw new Exception(),()=>{ending.RecordStop(15500);return false;}));
            Check(ending.Check(7,216,true,false,15900,clock)==DanceEnding.Decision.Wait);
            Check(clock.RetryStop(15900,true,()=>{ending.RecordStop(15900);return true;})==PerformanceClock.StopResult.Accepted);
            Check(ending.StopTiming(16250)=="stopAttempt=2 stopAgoMs=350");
            Check(ending.Check(7,216,true,false,15901,clock)==DanceEnding.Decision.Wait);
            Check(ending.Check(7,216,true,false,16250,clock)==DanceEnding.Decision.Finish);
        }
        Console.WriteLine("PASS manual and natural dance ending ownership, standing poses and stop cue timing");
        // A shared stop can block the standing emote at +359 ms. A denied
        // check must leave the original loop intact until XIV allows idle.
        foreach(bool natural in new[]{true,false})
        foreach(bool recovers in new[]{true,false}){
            int dance=natural?119:216;
            var clock=new PerformanceClock();
            var ending=new DanceEnding(7,dance,natural);
            int stopCues=0,requests=0,local=0,idleChecks=0;
            Check(clock.Begin(0,()=>true)&&clock.StartDue(6000));
            Check(!ending.DeferIdle(7000,clock)); // Dance only has no stop cue.
            Check(clock.Stop(7000,()=>throw new Exception(),()=>{stopCues++;ending.RecordStop(7000);return true;}));
            DanceEnding.Decision Tick(long now)=>ending.Check(7,dance,true,false,now,clock);
            for(long now=7359;now<8500;now+=16){
                if(Tick(now)!=DanceEnding.Decision.Finish)continue;
                idleChecks++;
                if(recovers&&now>=7800){requests++;break;}
                if(!ending.DeferIdle(now,clock)){Check(now>=8400);local++;break;}
                // Clamp the next sample at 100 ms before restoration.
                Check(Tick(now+1)==(now+1<8400?DanceEnding.Decision.Wait:DanceEnding.Decision.Finish));
                Check(ending.Check(8,dance,true,false,now+1,clock)==DanceEnding.Decision.Discard);
                Check(ending.Check(7,174,true,false,now+1,clock)==DanceEnding.Decision.Discard);
                Check(ending.Check(7,dance,false,false,now+1,clock)==DanceEnding.Decision.Discard);
                Check(ending.Check(7,dance,true,true,now+1,clock)==DanceEnding.Decision.Discard);
            }
            Check(stopCues==1&&idleChecks is >1 and <=16);
            Check(recovers?requests==1&&local==0:requests==0&&local==1);
            Check(Tick(8500)==DanceEnding.Decision.Discard);
            Check(clock.Finish(8500)&&!ending.DeferIdle(8501,clock));
        }
        Console.WriteLine("PASS shared idle deferral, actor and loop changes, bounded checks and unchanged redraw deadline");
        uint? setting=45;int writes=0;
        var effects=new EffectsVolume(()=>setting,value=>{setting=value;writes++;});
        Check(effects.Read()==45&&effects.Change(45)&&writes==0);
        Check(!effects.Change(-1)&&!effects.Change(101)&&writes==0);
        Check(effects.Change(0)&&setting==0&&effects.Change(100)&&setting==100&&writes==2);
        setting=null;Check(effects.Read()==null&&!effects.Change(30)&&writes==2);
        setting=101;Check(effects.Read()==null&&!effects.Change(30)&&writes==2);
        Check(!new EffectsVolume(()=>throw new Exception(),_=>{}).Change(10));
        Check(!new EffectsVolume(()=>20,_=>throw new Exception()).Change(10));
        var slots=new SoundSlots<object>();
        var first=new object();var other=new object();
        Check(slots.Valid(null,0,false)&&!slots.Valid(first,0,false));
        slots.Bind(first);
        foreach(var phase in new[]{0,10,11,12})Check(slots.Valid(first,phase,false));
        Check(slots.Valid(first,14,true)&&!slots.Valid(first,14,false)&&!slots.Valid(null,0,false)&&!slots.Valid(other,12,false));
        Check(!slots.CanStart(first,12,true,true,1000,7500,false)&&slots.CanStart(first,12,true,true,1000,7501,false));
        Check(!slots.CanStart(first,12,true,true,0,15500,false,15000)&&slots.CanStart(first,12,true,true,0,15501,false,15000));
        Check(slots.CanStart(first,12,true,true,7000,7501,true)&&!slots.CanStart(first,12,true,true,7501,7501,true));
        Check(!slots.CanStart(first,11,true,true,10,120000,false)&&!slots.CanStart(first,12,false,true,10,120000,false));
        Check(!slots.CanStart(first,12,true,false,10,120000,false)&&!slots.CanStart(other,12,true,true,10,120000,false));
        slots.Clear();Check(!slots.Owns(first)&&slots.Valid(null,0,false));
        var manual=new PerformanceClock();
        int manualSends=0;
        bool Request(ushort host){manualSends++;return host==109;}
        Check(!manual.TestHost(0,false,109,Request)&&manualSends==0);
        Check(manual.TestHost(1,true,109,Request)&&!manual.TestHost(2,true,109,Request)&&manualSends==1);
        Check(manual.ObserveHost(100,174)==null&&manual.ObserveHost(200,109)==(109,true));
        Check(manual.ObserveHost(300,109)==null&&manual.Checking(300));
        Check(manual.TestHost(3001,true,109,Request)&&manual.ObserveHost(6001,174)==(109,false));
        Check(!manual.TestHost(6002,true,174,Request)&&manual.ObserveHost(6003,174)==null);
        Check(manual.TestHost(6004,true,109,Request));manual.ClearHostTest();
        Check(manual.ObserveHost(6100,109)==null&&manualSends==4);
        var pre=new PerformanceClock();
        int checks=0;
        bool Dance(ushort host){checks++;return host==118;}
        Check(!pre.CheckDance(1,false,118,Dance)&&!pre.CheckDance(1,true,0,Dance)&&checks==0);
        Check(!pre.CheckDance(1,true,174,Dance)&&pre.CheckDance(1,true,118,Dance)&&checks==2);
        Check(!pre.CheckDance(3000,true,118,Dance)&&!pre.Begin(3000,()=>true)&&checks==2);
        Check(pre.Begin(3001,()=>true)&&!pre.CheckDance(3002,true,118,Dance));
        Check(pre.StartDue(9001)&&!pre.CheckDance(9002,true,118,Dance)&&checks==2);
        var outfit=new PerformanceClock();int outfitBeams=0;
        bool Beam(){outfitBeams++;return true;}
        Check(!outfit.LocalRedraw(0));
        Check(outfit.Dress(100)&&!outfit.Dress(101)&&outfit.Active&&!outfit.StartDue(1000));
        Check(outfit.LocalRedraw(0)&&!outfit.LocalRedraw(1)&&!outfit.RedrawMessage.Contains("may have stopped"));
        Check(outfit.Dressed(1599,Beam)&&outfitBeams==0&&outfit.Dressed(1600,Beam)&&outfitBeams==1);
        Check(outfit.Dressed(1601,Beam)&&outfitBeams==1&&!outfit.StartDue(7599)&&outfit.StartDue(7600));
        Check(outfit.LocalRedraw(0)&&!outfit.LocalRedraw(1)&&outfit.RedrawMessage.Contains("Shared audio may have stopped")&&outfit.Active);
        var declined=new PerformanceClock();
        Check(declined.Dress(0)&&!declined.Dressed(1500,()=>false));
        Check(declined.Stop(1510,()=>throw new Exception(),()=>throw new Exception()));
        var retry=new PerformanceClock();
        int attempts=0;
        bool Reject(){attempts++;return false;}
        bool Accept(){attempts++;return true;}
        void Decline(){
            Check(retry.Begin(0,()=>true)&&retry.StartDue(6000));
            Check(!retry.Stop(7000,()=>throw new Exception(),Reject));
        }
        Decline();
        Check(retry.RetryStop(7249,true,Reject)==PerformanceClock.StopResult.Waiting&&attempts==1);
        Check(retry.RetryStop(7250,true,Reject)==PerformanceClock.StopResult.Waiting&&attempts==2);
        Check(retry.RetryStop(7749,true,Reject)==PerformanceClock.StopResult.Waiting&&attempts==2);
        Check(retry.RetryStop(7750,true,Accept)==PerformanceClock.StopResult.Accepted&&attempts==3);
        Check(retry.RetryStop(8250,true,Accept)==PerformanceClock.StopResult.Waiting&&attempts==3);
        Check(!retry.Finish(9249)&&retry.Finish(9250));
        Decline();
        retry.RetryStop(7250,true,Reject);
        Check(retry.RetryStop(7750,true,Reject)==PerformanceClock.StopResult.Exhausted);
        retry.RetryStop(8300,true,Accept);
        Check(attempts==6&&retry.Finish(8500));
        Decline();
        Check(retry.RetryStop(7100,false,Accept)==PerformanceClock.StopResult.Cancelled);
        retry.RetryStop(7300,true,Accept);
        Check(attempts==7&&retry.Finish(8500));
        Decline();
        Check(retry.RetryStop(8500,true,Accept)==PerformanceClock.StopResult.Cancelled&&attempts==8&&retry.Finish(8500));
        Decline();
        Check(retry.Finish(7010,true)&&retry.RetryStop(7400,true,Accept)==PerformanceClock.StopResult.Waiting&&attempts==9);
        var c=new PerformanceClock();
        int beams=0,redraws=0,stops=0;
        bool Send(){beams++;return true;}
        bool Stop(){stops++;return true;}
        void Cancel()=>redraws++;
        foreach(int seconds in new[]{3,6,10,15,0}){
            int duration=(seconds==0?6:seconds)*1000;
            var timer=new PerformanceClock();
            timer.Configure(seconds);
            Check(timer.Begin(100,()=>true)&&timer.Remaining(100)==duration);
            try{timer.Configure(3);throw new Exception("active change");}catch(InvalidOperationException){}
            Check(!timer.StartDue(99+duration)&&timer.StartDue(100+duration));
            var dressed=new PerformanceClock();
            dressed.Configure(seconds);
            Check(dressed.Dress(0)&&dressed.Dressed(1500,()=>true)&&dressed.Deadline==1500+duration);
        }
        Check(c.CueFrame==180&&!c.Begin(0,()=>false)&&!c.Active);
        Check(c.Begin(100,Send)&&!c.Begin(200,Send)&&beams==1);
        Check(c.Remaining(100)==6000&&c.Remaining(6099)==1&&!c.StartDue(6099));
        Check(c.StartDue(6100)&&!c.StartDue(6120)&&c.Deadline==6100);
        Check(c.Stop(7000,Cancel,Stop)&&c.Stop(7001,Cancel,Stop)&&stops==1&&redraws==0);
        Check(!c.Begin(7002,Send)&&!c.Finish(8499)&&c.Finish(8500));
        Check(c.Begin(9000,Send)&&c.Stop(14999,Cancel,Stop)&&!c.StartDue(15000)&&redraws==1&&stops==1);
        Check(c.Finish(15000,true)&&c.Begin(16000,Send)&&c.StartDue(22037)&&c.Deadline==22000);
        Check(!c.Stop(22100,Cancel,()=>false)&&c.Finish(23600));
        Check(c.Begin(24000,Send)&&c.Stop(30000,Cancel,Stop)&&stops==2&&redraws==1);
        Console.WriteLine("PASS countdown boundaries, cancellation, declined emotes, late ticks, single stop and retry");
    }
}
