// SPDX-License-Identifier: AGPL-3.0-only
using System;
static class CountdownChecks {
    public static void Run(){
        static void Check(bool ok){if(!ok)throw new Exception("Countdown regression");}
        var waiting=GroupStart.Read("1 2 -1",10,20,null);
        var start=GroupStart.Read("2 2 6000",100,200,waiting);
        Check(waiting.Deadline==0&&start.Deadline==6150);
        Check(GroupStart.Read("2 2 5700",400,530,start).Deadline==6150);
        foreach(var bad in new[]{"1 2 6000","2 2 -1","2 2 1000","bad","2 3 -1"}){
            try{GroupStart.Read(bad,100,200,start);Check(false);}catch(InvalidOperationException){}
        }
        try{GroupStart.Read("2 2 500",0,100,null);Check(false);}catch(InvalidOperationException){}
        Check(RunChoices.Tour(RunExperience.Choose,false,false,false)==16);
        Check(RunChoices.Tour(RunExperience.Classic,false,false,false)==15);
        foreach(bool review in new[]{false,true}){
            Check(RunChoices.Tour(RunExperience.DanceOnly,review,false,false)==(review?20:17));
            Check(RunChoices.Tour(RunExperience.WithMusic,review,false,false)==18);
            Check(RunChoices.Tour(RunExperience.WithMusic,review,true,false)==22);
            Check(RunChoices.Tour(RunExperience.WithMusic,review,true,true)==(review?21:19));
        }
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
        var test=new DanceCheck();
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
        var pulse=new DanceStop();
        string moveCommands="";
        void Record(string cmd)=>moveCommands+=cmd+"|";
        Check(pulse.Pulse(7,()=>true,Record)=="skipped"&&moveCommands=="");
        Check(pulse.Pulse(7,()=>false,Record)=="sent"&&moveCommands=="/automove on|/automove off|");
        Check(pulse.Verify(7,()=>false,Record)=="off"&&!pulse.Pending);
        moveCommands="";
        try{pulse.Pulse(7,()=>false,cmd=>{if(cmd.EndsWith("on"))throw new InvalidOperationException();Record(cmd);});}
        catch(InvalidOperationException){}
        Check(moveCommands=="/automove off|"&&pulse.Pending);
        Check(pulse.Verify(7,()=>true,Record)=="still active"&&moveCommands=="/automove off|/automove off|");
        pulse.Pulse(7,()=>false,Record);
        Check(pulse.Verify(8,()=>true,_=>throw new Exception())=="cancelled");
        Check(pulse.Pulse(0,()=>false,_=>throw new Exception())=="skipped");
        pulse.Pulse(7,()=>false,Record);
        Check(pulse.Pulse(7,()=>false,_=>throw new Exception())=="skipped");
        bool autorun=true;
        Check(pulse.Verify(7,()=>autorun,cmd=>{Check(cmd=="/automove off");autorun=false;})=="stopped"&&!autorun);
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