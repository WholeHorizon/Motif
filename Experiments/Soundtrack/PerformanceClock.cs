// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
sealed class GroupStart {
    public sealed record State(int Ready,int Total,long Deadline,long Received);
    public volatile State? Latest;
    public volatile string Code="",Error="";
    public readonly bool Leader;
    volatile bool kick,cancel,complete;
    public bool Requested{get;private set;}
    public void Start(){if(!Requested){Requested=true;kick=true;}}
    public void Leave(bool started){complete=started;cancel=true;}
    public static State Read(string body,long sent,long received,State? prior){
        var parts=body.Split(' ');
        if(parts.Length!=3||!int.TryParse(parts[0],out int ready)||!int.TryParse(parts[1],out int count)||
           !int.TryParse(parts[2],out int left)||count<2||count>10||ready<1||ready>count||
           left is < -1 or >15000||left>=0&&ready!=count||received-sent>1000)
            throw new InvalidOperationException();
        long due=left<0?0:sent+(received-sent)/2+left;
        if(prior!=null){
            if(count!=prior.Total||prior.Deadline!=0&&(due==0||Math.Abs(prior.Deadline-due)>600))
                throw new InvalidOperationException();
            if(prior.Deadline!=0)due=prior.Deadline;
        }else if(left>=0)throw new InvalidOperationException();
        return new(ready,count,due,received);
    }
    public GroupStart(string url,string token,bool leader,int count,int delay,int length){
        Leader=leader;
        _=Task.Run(async()=>{
            try{
                using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
                    BaseAddress=new Uri(url),Timeout=TimeSpan.FromSeconds(2),MaxResponseContentBufferSize=256};
                http.DefaultRequestHeaders.Add("X-Dancer",Guid.NewGuid().ToString("N"));
                http.DefaultRequestHeaders.Add("X-Length",length.ToString());
                http.DefaultRequestHeaders.Add("X-Count",count.ToString());
                http.DefaultRequestHeaders.Add("X-Delay",delay.ToString());
                async Task<string> Post(string op){
                    http.DefaultRequestHeaders.Authorization=new("Bearer",token);
                    using var response=await http.PostAsync("group/"+op,null);
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                }
                if(leader){
                    var keys=(await Post("create")).Split(' ');
                    if(keys.Length!=2||!Guid.TryParseExact(keys[0],"N",out _)||!Guid.TryParseExact(keys[1],"N",out _))throw new InvalidOperationException();
                    token=keys[1];Code=keys[0];
                }
                try{
                    long expires=Environment.TickCount64+320000;
                    while(!cancel){
                        if(Environment.TickCount64>=expires)throw new InvalidOperationException();
                        var sent=Environment.TickCount64;
                        bool start=kick;kick=false;
                        var body=await Post(start?"start":"poll");
                        Latest=Read(body,sent,Environment.TickCount64,Latest);
                        await Task.Delay(200);
                    }
                }finally{if(!complete)await Post("leave");}
            }catch{Error="Group unavailable. Check the updated relay, room code, capacity and set duration. Ready up again.";}
        });
    }
}

#nullable restore
// XIV owns the soundtrack. Only the movement clock starts at the deadline.
// Use the original deadline even when a framework tick arrives slightly late.
enum RunExperience { DanceOnly, WithMusic, Classic }
static class RunChoices {
    public static RunExperience DefaultMode(bool hasMusic)=>hasMusic?RunExperience.WithMusic:RunExperience.DanceOnly;
    // Only choose the route. Applying temporary mods still needs confirmation.
    public static bool PlanReplacements(bool sharedEmote,bool priority,bool enabled)=>
        sharedEmote||priority&&enabled;
    // Persistent Spotlight keys distinguish setup, review and prepared audio.
    public static int Tour(RunExperience mode,bool ready,bool countdown)=>mode switch{
        RunExperience.DanceOnly=>17,
        RunExperience.WithMusic=>!ready?18:!countdown?22:19,
        _=>15
    };
    public static bool Allowed(RunExperience mode,bool hasMusic,bool busy)=>
        !busy&&(mode==RunExperience.DanceOnly||
        mode==RunExperience.Classic||hasMusic&&mode==RunExperience.WithMusic);
    public static bool NeedsFinish(bool rehearsal,int expected,int live)=>!rehearsal&&expected>0&&expected==live;
    public static bool CanReturn(ulong owner,ulong actor,int sent,int expected,int current,bool confirmed,bool looping)=>
        owner!=0&&owner==actor&&sent>0&&sent==expected&&current==sent&&confirmed&&looping;
    public static bool Silent(RunExperience mode)=>mode==RunExperience.DanceOnly;
}
// A shared soundtrack needs its own facial stop cue first. Retain only
// identity and timing across ticks, never a pointer to the character.
sealed class DanceEnding {
    public readonly ulong Actor;
    public readonly int Dance;
    public readonly bool Natural;
    public DanceEnding(ulong actor,int dance,bool natural){
        Actor=actor;Dance=dance;Natural=natural;
    }
    // Each retry has a fresh timestamp. The restoration deadline alone
    // cannot tell us when the last declined cue was attempted.
    long lastStop,nextIdleCheck;
    public int StopAttempts{get;private set;}
    public int IdleDeferrals{get;private set;}
    public void RecordStop(long now){lastStop=now;StopAttempts++;}
    public string StopTiming(long now)=>StopAttempts==0?"stopCue=none":$"stopAttempt={StopAttempts} stopAgoMs={now-lastStop}";
    public enum Decision { Wait, Finish, Discard }
    public Decision Check(ulong actor,int current,bool looping,bool active,long now,PerformanceClock clock){
        if(active||Actor==0||Actor!=actor||current!=Dance||!looping||
            clock.State!=PerformanceClock.Stage.Restoring||now>=clock.Deadline)return Decision.Discard;
        return clock.StopPending||clock.Deadline-now>1150||now<nextIdleCheck?Decision.Wait:Decision.Finish;
    }
    // Only a blocked eligibility check may be repeated. Keep restoration
    // on schedule and reserve the last 100 ms for a final check and cleanup.
    public bool DeferIdle(long now,PerformanceClock clock){
        long lastCheck=clock.Deadline-100;
        if(StopAttempts==0||clock.State!=PerformanceClock.Stage.Restoring||clock.StopPending||now>=lastCheck)return false;
        nextIdleCheck=Math.Min(now+75,lastCheck);
        IdleDeferrals++;
        return true;
    }
    // XIV standing pose index 0 is the base stance, with no emote row.
    public static ushort IdleEmote(byte pose)=>pose switch{
        1=>91,2=>92,3=>107,4=>108,5=>218,6=>219,_=>0
    };
}
sealed class SoundtrackSeek {
    public int? Target {get;private set;}
    public void Select(int at)=>Target=at;
    public bool CanRestart(int end)=>Target is int at&&at>=0&&end-at>=100;
    public void Clear()=>Target=null;
}
sealed class PerformanceClock {
    // Avoid sending a second request while XIV is
    // processing the first, or starting a countdown during that window.
    long checkUntil;
    public bool Checking(long now)=>now<checkUntil;
    ushort manualHost;
    public bool TestHost(long now,bool idle,ushort host,Func<ushort,bool> send){
        if(!CheckDance(now,idle,host,send))return false;
        manualHost=host;
        return true;
    }
    public void ClearHostTest()=>manualHost=0;
    public (ushort Id,bool Confirmed)? ObserveHost(long now,int live){
        if(manualHost==0||live!=manualHost&&Checking(now))return null;
        var host=manualHost;
        ClearHostTest();
        return (host,live==host);
    }
    public bool CheckDance(long now,bool canSwitch,ushort host,Func<ushort,bool> send,bool previousConfirmed=false){
        if(State!=Stage.Idle||!canSwitch||host==0||(!previousConfirmed&&Checking(now))||!send(host))return false;
        checkUntil=now+3000;
        return true;
    }
    public int Seconds{get;private set;}=6;
    public int DelayMs=>Seconds*1000;
    public ushort CueFrame=>(ushort)(Seconds*30);
    public void Configure(int seconds){
        if(State!=Stage.Idle)throw new InvalidOperationException("Countdown already running.");
        Seconds=seconds is 3 or 6 or 10 or 15?seconds:6;
    }
    public enum Stage { Idle, Dressing, Counting, Performing, Restoring }
    public Stage State{get;private set;}
    public long Deadline{get;private set;}
    public bool Active=>State is Stage.Dressing or Stage.Counting or Stage.Performing;
    public bool LocalRedraw(int index)=>index==0&&Active;
    public string RedrawMessage=>State==Stage.Performing
        ? "Local redraw during Performing. Shared audio may have stopped. Check sound and compare outfit effects with and without animated glow. Playback unconfirmed."
        : "Local redraw during "+State+" (audio unconfirmed)";
    public int Remaining(long now)=>(int)Math.Clamp(Deadline-now,0,DelayMs);
    public bool Dress(long now){
        if(State!=Stage.Idle||Checking(now))return false;
        State=Stage.Dressing;
        Deadline=now+1500;
        return true;
    }
    public bool Dressed(long now,Func<bool> send){
        if(State!=Stage.Dressing||now<Deadline)return true;
        if(!send())return false;
        State=Stage.Counting;
        Deadline=now+DelayMs;
        return true;
    }
    public bool Begin(long now,Func<bool> send){
        if(State!=Stage.Idle||Checking(now)||!send())return false;
        Deadline=now+DelayMs;
        State=Stage.Counting;
        return true;
    }
    public bool StartDue(long now){
        if(State!=Stage.Counting||now<Deadline)return false;
        State=Stage.Performing;
        return true;
    }
    public enum StopResult { Waiting, Accepted, Exhausted, Cancelled }
    int retries;
    public bool StopPending=>retries!=0;
    long retryAt;
    public StopResult RetryStop(long now,bool eligible,Func<bool> send){
        if(retries==0)return StopResult.Waiting;
        if(!eligible||now>=Deadline){retries=0;return StopResult.Cancelled;}
        if(now<retryAt)return StopResult.Waiting;
        if(send()){
            retries=0;
            Deadline=now+1500;
            return StopResult.Accepted;
        }
        retryAt=now+500;
        return --retries==0?StopResult.Exhausted:StopResult.Waiting;
    }
    // A redraw interrupts a queued expression. A playing bank needs /smirk.
    public bool Stop(long now,Action cancel,Func<bool> stop){
        if(!Active)return true;
        bool dressing=State==Stage.Dressing;
        bool queued=State==Stage.Counting&&now<Deadline;
        State=Stage.Restoring;
        Deadline=now+1500;
        if(queued)cancel();
        if(dressing||queued||stop())return true;
        retries=2;
        retryAt=now+250;
        return false;
    }
    public bool Finish(long now,bool force=false){
        if(State!=Stage.Restoring||(!force&&now<Deadline))return false;
        State=Stage.Idle;Deadline=0;retries=0;return true;
    }
}

// Tie temporary slots to this exact plan. Losing a plan must never silently
// fall back to playing the original emote IDs during a countdown.
#nullable enable
sealed class SoundSlots<T> where T:class {
    public T? Plan{get;private set;}
    public bool Bound=>Plan!=null;
    public void Bind(T plan)=>Plan=plan??throw new ArgumentNullException(nameof(plan));
    public void Clear()=>Plan=null;
    public bool Owns(T? pending)=>Bound&&ReferenceEquals(Plan,pending);
    public bool Valid(T? pending,int phase,bool live){
        if(!Bound)return pending==null&&phase==0&&!live;
        return Owns(pending)&&(live?phase==14:phase is 0 or 10 or 11 or 12);
    }
    public bool CanStart(T? pending,int phase,bool ready,bool confirmed,long now,long limit,bool countdownStarted,int delayMs=6000)=>
        Owns(pending)&&phase==12&&ready&&confirmed&&now<limit&&
        (countdownStarted||limit-now>delayMs+500);
}


// A local emote confirmation is evidence of playback only. Give paired
// clients time to request each PAP, without claiming they received it.
sealed class DanceCheck(Func<int,long,bool> canFinishStanding) {
    // Input is already in playback order after the start offset and replacement mapping.
    public static T[] Unique<T>(T[] moves,Func<T,int> key,Func<int,bool> reserved){
        var seen=new System.Collections.Generic.HashSet<int>();
        var list=new System.Collections.Generic.List<T>();
        foreach(var move in moves){
            int id=key(move);
            if(id is >0 and <=65535&&seen.Add(id)&&!reserved(id))list.Add(move);
        }
        return list.ToArray();
    }
    public const int DefaultSeconds=4,MinSeconds=1,MaxSeconds=30,Timeout=3000;
    public static int SavedSeconds(int seconds)=>seconds is >=MinSeconds and <=MaxSeconds?seconds:DefaultSeconds;
    int hold;
    public long ExtraTimeMs=>(long)count*(hold+Timeout);
    public int RemainingSeconds(long now)=>phase==Phase.Playing?(int)((Math.Clamp(due-now,0L,hold)+999)/1000):0;
    public float Progress(long now)=>!Active?0f:
        (Index+(phase==Phase.Playing?1f-Math.Clamp(due-now,0L,hold)/(float)hold:0f))/count;
    int count,prior;
    bool allowStanding;
    long due;
    enum Phase { Off, Ready, Waiting, Playing }
    Phase phase;
    public int Index{get;private set;}
    public bool Active=>phase!=Phase.Off;
    public string Status{get;private set;}="";
    public void Arm(int hosts,int seconds=DefaultSeconds){
        if(seconds<MinSeconds||seconds>MaxSeconds)throw new ArgumentOutOfRangeException(nameof(seconds));
        hold=seconds*1000;
        if(hosts<1)throw new ArgumentOutOfRangeException(nameof(hosts));
        Outcome="not completed";count=hosts;Index=0;allowStanding=false;phase=Phase.Ready;Status="Ready to check the next dance.";
    }
    // Fixed labels for reports. Status can contain exception details and stays local.
    public string Outcome{get;private set;}="not completed";
    public void Stop(string reason){phase=Phase.Off;Status=reason;}
    void Fail(string outcome,string reason){Outcome=outcome;Stop(reason);}
    public void Tick(long now,int live,bool idle,ushort target,Func<ushort,bool> send){
        if(!Active)return;
        if(phase==Phase.Ready){
            if(Index==0 ? !idle : live!=prior&&!(allowStanding&&idle)){Fail("not idle","Stand idle and restart soundcheck.");return;}
        }else if(phase==Phase.Waiting){
            if(live==target){
                phase=Phase.Playing;due=now+hold;prior=target;allowStanding=false;
                Status=$"Dance {Index+1} of {count}";
            }else if(now>=due||live!=prior&&live!=0&&!(allowStanding&&idle))
                Fail(now>=due?"timeout":"unexpected movement",$"Dance {Index+1} was unconfirmed. Check it manually.");
            return;
        }else{
            // A short emote can finish before the selected hold. Keep the full
            // interval and accept standing pose changes through the handoff.
            allowStanding=canFinishStanding(target,now-(due-hold));
            if(live!=prior&&!(allowStanding&&idle)){Fail("hold interrupted","Dance interrupted. Check the remaining dances manually.");return;}
            prior=live;
            if(now<due)return;
            if(++Index==count){
                Stop($"Checked {count} locally. Cancel the last dance in XIV and check listener transfers.");
                return;
            }
            // Caller resolves the next host from the verified plan on the next tick.
            phase=Phase.Ready;return;
        }
        if(target==0||!send(target)){Fail("declined",$"Dance {Index+1} declined. Check it manually.");return;}
        phase=Phase.Waiting;prior=live;due=now+Timeout;
        Status=$"Waiting for dance {Index+1} of {count}.";
    }
}

// This is a user's persistent XIV preference. Never write on read, setup,
// song changes, redraw or cleanup. Reject unknown scales instead of guessing.
sealed class EffectsVolume(Func<uint?> read,Action<uint> write){
    public int? Read(){
        try{var level=read();return level is <=100?(int)level.Value:null;}
        catch{return null;}
    }
    public bool Change(int level){
        if(level is <0 or >100||Read() is not int previous)return false;
        if(previous==level)return true;
        try{write((uint)level);return true;}catch{return false;}
    }
}
