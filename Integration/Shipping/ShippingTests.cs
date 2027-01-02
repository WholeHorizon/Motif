// SPDX-License-Identifier: AGPL-3.0-only
// Load the actual release build. Never construct the live plugin or invoke game services.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;

static class ShippingTests {
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static Type plugin;
    static Assembly image;
    static int passed;
    static FieldInfo Field(object obj,string name) => obj.GetType().GetField(name,Flags)
        ?? throw new MissingFieldException(name);
    static void Set(object obj,string name,object value) => Field(obj,name).SetValue(obj,value);
    static object Get(object obj,string name) => Field(obj,name).GetValue(obj);
    static object Empty(Type type) => RuntimeHelpers.GetUninitializedObject(type);
    static object Init(object obj,string name) {
        var value=Empty(Field(obj,name).FieldType);
        Set(obj,name,value);
        return value;
    }
    static void Expect(bool ok,string reason) {
        if(!ok) throw new Exception(reason);
    }
    static void Main() {
        string root=Environment.CurrentDirectory;
        string dev=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "XIVLauncher","addon","Hooks","dev");
        AssemblyLoadContext.Default.Resolving+=(context,name)=>{
            foreach(var dir in new[]{root,dev}){
                string file=Path.Combine(dir,name.Name+".dll");
                if(File.Exists(file))return context.LoadFromAssemblyPath(file);
            }
            return null;
        };
        image=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(root,"Motif.dll"));
        var version=JsonDocument.Parse(File.ReadAllText("Motif.json")).RootElement.GetProperty("AssemblyVersion").GetString();
        Expect(image.GetName().Version.ToString()==version,"Wrong plugin image");
        plugin=image.GetType("Motif.Plugin",true);
        Expect(plugin.GetField("testSlots",Flags)==null && plugin.GetField("testPose",Flags)==null &&
            plugin.GetNestedType("SlotSimulator",BindingFlags.NonPublic)==null &&
            plugin.GetMethod("TimelineFor",Flags).ReturnType.GetElementType()?.FullName==
            "FFXIVClientStructs.FFXIV.Client.Game.Control.ActionTimelineSequencer","Unexpected fixture or timeline binding in Motif.dll");
        typeof(ShippingTests).GetMethod(nameof(ExerciseCues),BindingFlags.Static|BindingFlags.NonPublic)
            .MakeGenericMethod(plugin.GetNestedType("StageCue"),plugin.GetNestedType("OutfitCue")).Invoke(null,null);
        CheckIndependentPaths();
        foreach(bool slots in new[]{false,true})
            foreach(string scenario in new[]{"complete","timeout","declined","context","actor","cancel","long","changed","expired","lateArm","beforeExpiry"})
                Run(slots,scenario);
        Console.WriteLine($"Shipping Soundcheck {version}: {passed} passed");
    }
    // Use the shipping PlayerSync lookup with disjoint paths and monitoring off.
    static void CheckIndependentPaths(){
        var p=Empty(plugin);
        var plan=Init(p,"pendingPair");
        Init(p,"soundSlots");
        var history=new Queue<string>();
        Set(p,"history",history);
        Set(p,"animationRows",Array.CreateInstance(Field(p,"animationRows").FieldType.GetElementType(),0));
        var item=Field(p,"nativeItems").FieldType.GetElementType();
        Set(p,"nativeItems",Array.CreateInstance(item,0));
        Set(plan,"<Items>k__BackingField",Array.CreateInstance(item,2));
        var host=plugin.GetNestedType("Host",BindingFlags.NonPublic);
        var sources=Array.CreateInstance(host,2);
        var used=Array.CreateInstance(host,1);
        sources.SetValue(Activator.CreateInstance(host,(ushort)216,"dance16","Dance",false),0);
        sources.SetValue(Activator.CreateInstance(host,(ushort)149,"sp05","Songbird",true),1);
        used.SetValue(sources.GetValue(1),0);
        Set(plan,"<Sources>k__BackingField",sources);
        Set(plan,"<Used>k__BackingField",used);
        const string first="chara/human/c0101/animation/a0001/bt_common/emote/dance16_loop.pap";
        string second=first.Replace("c0101","c1101");
        Set(p,"slotA",new Dictionary<string,string>{{first,"dance.pap"}});
        Set(p,"slotB",new Dictionary<string,string>{{second.Replace("emote/dance16","emote_sp/sp05"),"bird.pap"}});
        plugin.GetMethod("StartAnimationWatch",Flags).Invoke(p,new object[]{new string[][]{[first],[second]}});
        Expect(history.Any(s=>s.Contains("Emote 216 / direct"))&&history.Any(s=>s.Contains("Emote 149 / dance copy")),
            "Transfer details must resolve each host on its own path");
        Console.WriteLine("PASS independent animation transfer paths");
    }
    // Bind once outside the measurement so the inner loop calls the real DLL without reflection.
    static void ExerciseCues<S,W>() where S:class {
        const int count=600,frames=108000;
        var stage=new S[count];
        var outfits=new W[count];
        var say=Enum.Parse(plugin.GetNestedType("StageKind"),"Say");
        var remove=Enum.Parse(plugin.GetNestedType("OutfitAction"),"Remove");
        for(int i=0;i<count;i++){
            stage[i]=(S)Activator.CreateInstance(typeof(S),i*3000,say,"test");
            outfits[i]=(W)Activator.CreateInstance(typeof(W),i*3000,remove,(byte)4,Guid.Empty,"");
        }
        long bytes=0,ticks=0;
        for(int pass=0;pass<5;pass++){
            var cursor=Activator.CreateInstance(plugin.GetNestedType("StageCursor"),new object[]{0});
            Set(cursor,"Armed",true);
            var run=Activator.CreateInstance(plugin.GetNestedType("WardrobeRun"),7UL,true,0);
            var advance=cursor.GetType().GetMethod("Advance").CreateDelegate<Func<S[],int,long,bool,S>>(cursor);
            var tick=run.GetType().GetMethod("Tick").CreateDelegate<Action<W[],int,bool,ulong,Func<string>,Func<W,string,bool>>>(run);
            int sent=0,worn=0,captured=0,reset=0;
            Func<string> capture=()=>{captured++;return "original";};
            Func<W,string,bool> apply=(cue,state)=>ReferenceEquals(cue,outfits[worn++])&&state=="original";
            var start=System.Diagnostics.Stopwatch.GetTimestamp();
            long before=GC.GetAllocatedBytesForCurrentThread();
            for(int frame=0;frame<frames;frame++){
                int at=frame*1000/60;
                var due=advance(stage,at,at,true);
                if(due!=null)Expect(ReferenceEquals(due,stage[sent++]),"Stage cue order");
                tick(outfits,at,true,7,capture,apply);
            }
            if(pass>0){
                bytes+=GC.GetAllocatedBytesForCurrentThread()-before;
                ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
            }
            var finish=run.GetType().GetMethod("Finish").CreateDelegate<Func<ulong,Func<string,bool>,bool>>(run);
            bool Reset(string state){reset++;return state=="original";}
            Expect(sent==count&&worn==count&&captured==1&&finish(7,Reset)&&finish(7,Reset)&&reset==1,"Cue delivery or cleanup");
        }
        // Allow runtime overhead but reject recurring allocations per frame.
        Expect(bytes<1024*1024,"Recurring allocations in cue dispatch: "+bytes);
        Console.WriteLine($"Cue simulation 432000 frames, 2400 per lane, 4 restores, {bytes} allocated bytes, {ticks*1000.0/System.Diagnostics.Stopwatch.Frequency:F2} ms");
    }
    static void Run(bool slots,string scenario){
        string label=(slots?"slots":"packs")+" / "+scenario;
        var p=Empty(plugin);
        var clock=Activator.CreateInstance(image.GetType("PerformanceClock",true));
        var check=Activator.CreateInstance(image.GetType("DanceCheck",true),
            new object[]{new Func<int,long,bool>((_,_)=>false)});
        Set(p,"danceCheck",check);
        Set(p,"soundClock",clock);
        Set(p,"history",new Queue<string>());
        Set(p,"visible",true);
        Set(p,"page",10);
        Set(p,"checkSeconds",1);
        Init(p,"prefs");Init(p,"work");
        Set(p,"animationRows",Array.CreateInstance(Field(p,"animationRows").FieldType.GetElementType(),0));
        if(slots){
            Init(p,"pendingPair");
            Init(Init(p,"lab"),"Ticket");
            Set(p,"labConsent",true);
        }else Init(p,"preparedRun");
        var lifecycle=Init(p,"performance");
        Set(lifecycle,"Phase",slots?10:22);
        var move=Field(p,"checkList").FieldType.GetElementType();
        int count=scenario=="long"?301:2;
        var moves=Array.CreateInstance(move,count);
        for(int i=0;i<count;i++)
            moves.SetValue(Activator.CreateInstance(move,1000+i,"Fixture",0,4000,false,0),i);
        void Call(string name,params object[] args) => plugin.GetMethod(name,Flags).Invoke(p,args);
        bool Active() => (bool)check.GetType().GetProperty("Active").GetValue(check);
        string deadline=slots?"SlotLimit":"Due";
        long Limit() => (long)Get(lifecycle,deadline);
        long now=10000;
        if(scenario=="lateArm"){
            Set(lifecycle,deadline,now);
            Call("BeginDanceCheck",moves,false,7UL,now);
            Expect(!Active()&&Limit()==now,label+" revived expired preparation");
            Console.WriteLine("PASS "+label);passed++;return;
        }
        Set(lifecycle,deadline,now+120000L);
        Call("BeginDanceCheck",moves,false,7UL,now);
        long budget=now+300000+count*4000L;
        Expect(Active()&&Limit()==budget,label+" arm budget");
        var sent=new List<ushort>();
        Action<long> validate=_=>{if(scenario=="context")throw new IOException("Collection changed.");};
        Func<ushort,bool> send=id=>{sent.Add(id);return scenario!="declined";};
        void Tick(int live,ulong actor=7){
            Set(p,"live",live);
            Call("AdvanceDanceCheck",now,actor,validate,send);
        }
        if(slots){
            Tick(0); Set(lifecycle,"Phase",11); Tick(0);
            Expect(Active()&&sent.Count==0,label+" request during redraw");
            Set(lifecycle,"Phase",12); Set(p,"slotReady",true);
        }
        if(scenario=="expired")now=budget;
        if(scenario=="beforeExpiry"){
            now=budget-1;Tick(0);
            Expect(Active()&&sent.SequenceEqual(new ushort[]{1000}),label+" blocked early");
            now=budget;Tick(1000);
            Expect(!Active()&&Limit()==budget&&sent.Count==1,label+" accepted late confirmation");
            Console.WriteLine("PASS "+label);passed++;return;
        }
        if(scenario=="changed") Init(p,slots?"pendingPair":"preparedRun");
        Tick(0,scenario=="actor"?8UL:7UL);
        if(scenario is "complete" or "long"){
            for(int i=0;i<count;i++){
                int host=1000+i;
                if(i>0)Tick(host-1);
                Expect(sent.Count==i+1&&sent[i]==host,label+" wrong request");
                now+=20; Tick(host);
                now+=999; Tick(host);
                Expect(Active()&&Limit()==budget,label+" early completion");
                now++; Tick(host);
            }
            Expect(!Active()&&Limit()==now+300000,label+" completion deadline");
            Expect((long)Get(lifecycle,slots?"Due":"SlotLimit")==0,label+" changed other deadline");
            Expect(((Queue<string>)Get(p,"history")).Any(x=>x.Contains("audience unconfirmed")),label+" evidence");
        }else{
            if(scenario=="timeout"){now+=3000;Tick(0);}
            if(scenario=="cancel")Call("ResetCheck");
            int expected=scenario is "timeout" or "declined" or "cancel"?1:0;
            Expect(!Active()&&Limit()==budget&&sent.Count==expected,label+" interrupted");
            now+=5000;Tick(0);
            Expect(sent.Count==expected&&Limit()==budget,label+" restarted after stop");
        }
        string snapshot=(string)plugin.GetMethod("SupportReport",Flags).Invoke(p,null);
        Expect(!snapshot.Contains("Collection changed.")&&!snapshot.Contains("Fixture"),label+" leaked detail");
        if(scenario=="timeout"||scenario=="declined"||scenario=="cancel"){
            string outcome=scenario=="cancel"?"cancelled":scenario;
            Expect(snapshot.Contains("Soundcheck: "+outcome),label+" missing outcome");
        }
        if(scenario=="timeout"){
            int retained=((Queue<string>)Get(p,"history")).Count;
            for(int i=0;i<300;i++)Call("Diagnostic","Fixture","Event "+i,false,null);
            string after=(string)plugin.GetMethod("SupportReport",Flags).Invoke(p,null);
            Expect(after.Contains($"Earlier events no longer in history: {retained+50}"+Environment.NewLine),label+" rollover count");
            Expect(after.Contains("First issue: Soundcheck timeout")&&after.Contains("Host #1000 ")&&
                !after.Contains("Fixture | Event 0")&&after.Contains("Recent events (250/250)"),label+" early failure lost");
        }
        if(scenario=="long"){
            Expect(snapshot.Contains("Soundcheck: confirmed locally")&&snapshot.Contains("audience unconfirmed"),label+" local status");
            Expect(snapshot.Contains("Host #1000 ")&&snapshot.Contains("Host #1300 ")&&snapshot.Contains("hosts=301"),label+" missing retained hosts");
        }
        Console.WriteLine("PASS "+label);
        passed++;
    }
}
