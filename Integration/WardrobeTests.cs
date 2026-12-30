// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Collections.Generic;
using System.Text.Json;
using Xunit;
using static Motif.Plugin;
namespace Motif.Integration;
public class WardrobeTests {
 static readonly OutfitCue Gloves=new(0,OutfitAction.Remove,5);
 static readonly OutfitCue Coat=new(0,OutfitAction.Remove,4);
 static readonly OutfitCue Look=new(3000,OutfitAction.Design,0,Guid.NewGuid(),"Finale");
 static readonly OutfitCue Reset=new(4000,OutfitAction.Restore);
 [Theory]
 [InlineData(true)]
 [InlineData(false)]
 public void OptionalRestore(bool restore){
 var run=new WardrobeRun(7,restore,0);
 int captures=0,resets=0;
 var events=new List<string>();
 void Step(int at)=>run.Tick([Gloves,Coat,Look],at,true,7,()=>{captures++;return "start";},(cue,state)=>{Assert.Equal("start",state);events.Add(cue.Label);return true;});
 Step(0);Step(1);Step(3000);Step(3000);
 Assert.Equal(new[]{"Remove Hands","Remove Body","Wear Finale"},events);
 Assert.Equal(1,captures);
 bool Restore(string state){resets++;return state=="start";}
 Assert.True(run.Finish(7,Restore));Assert.True(run.Finish(7,Restore));
 Assert.Equal(restore?1:0,resets);
 }
 [Fact]public void SeekReconstructsAndSkipsExpiredCues(){
 var run=new WardrobeRun(7,true,3100);
 var events=new List<OutfitAction>();
 void Step(int at)=>run.Tick([Gloves,Look,Reset],at,true,7,()=>"outfit",(c,_)=>{events.Add(c.Action);return true;});
 Step(3100);run.Seek(1);Step(1);Step(4001);
 Assert.Equal(new[]{OutfitAction.Remove,OutfitAction.Design,OutfitAction.Restore,OutfitAction.Remove,OutfitAction.Restore},events);
 run.Seek(4100);Step(4100);Assert.Equal(5,events.Count);
 Assert.True(run.Finish(7,_=>throw new Exception()));
 }
 [Theory]
 [InlineData(1000,1)]
 [InlineData(1001,0)]
 public void LateCueBoundary(int ms,int expected){
 int calls=0;
 new WardrobeRun(7,false,0).Tick([Gloves],ms,true,7,()=>"s",(_,_)=>{calls++;return true;});
 Assert.Equal(expected,calls);
 }
 [Fact]public void NoWrongActorOrInactiveWrites(){
 var run=new WardrobeRun(7,true,0);
 run.Tick([Gloves],0,false,7,()=>throw new Exception(),null);
 run.Skip(1000);run.Tick([Gloves],1100,true,7,()=>"s",null);
 run.Tick([Look],3000,true,7,null,(_,_)=>true);
 Assert.Throws<InvalidOperationException>(()=>run.Tick([Reset],4000,true,8,null,null));
 Assert.False(run.Finish(8,_=>throw new Exception()));
 }
 [Fact]public void LockOrMissingStateDisablesOnlyWardrobe(){
 foreach(bool missing in new[]{true,false}){
 var run=new WardrobeRun(7,true,0);
 Assert.Throws<InvalidOperationException>(()=>run.Tick([Gloves],0,true,7,()=>missing?null:"s",(_,_)=>false));
 run.Tick([Look],3000,true,7,null,null);
 Assert.True(run.Finish(7,null));
 }}
 [Theory]
 [InlineData(5,"Item rejected")]
 [InlineData(6,"Appearance locked")]
 [InlineData(2,"Character unavailable")]
 [InlineData(1,"No change")]
 public void DistinguishFailure(int code,string reason)=>Assert.Equal(reason,WardrobeResult(code));
 [Fact]public void SavedRemovalClearsOnlyTheSelectedSlot(){
 foreach(byte slot in new byte[]{3,4,5,7,8,9,10,11,12,14}){
 var cue=JsonSerializer.Deserialize<OutfitCue>($"{{\"At\":3206,\"Action\":0,\"Slot\":{slot}}}");
 var request=cue.ClearRequest();
 Assert.Equal(slot,request.Slot);
 Assert.Equal(0UL,request.Item);
 }
 Assert.Throws<InvalidOperationException>(()=>Look.ClearRequest());
 Assert.Throws<InvalidOperationException>(()=>Reset.ClearRequest());
 Assert.Throws<InvalidOperationException>(()=>(Gloves with{Slot=1}).ClearRequest());
 }
 [Fact]public void LegsAt3206(){
 var run=new WardrobeRun(7,true,0);
 OutfitCue[] cues=[new(3206,OutfitAction.Remove,7)];
 int calls=0;
 bool Send(OutfitCue cue,string state){Assert.Equal("Remove Legs",cue.Label);calls++;return true;}
 run.Tick(cues,16,true,7,()=>"start",Send);
 run.Tick(cues,3205,true,7,null,Send);Assert.Equal(0,calls);
 run.Tick(cues,3210,true,7,null,Send);Assert.Equal(1,calls);
 Assert.True(run.Finish(7,s=>s=="start"));
 }
 const string Opening="""{"Equipment":{"Body":{"ItemId":345,"Stain":3,"Stain2":5},"LFinger":{"ItemId":45},"RFinger":{"ItemId":68},"Legs":{"ItemId":4294967160}}}""";
 [Fact]public void SlotRestoreUsesOpeningGearAndDyes(){
 var restore=new OutfitCue(55,OutfitAction.RestoreSlot,4);
 Assert.True(restore.Valid(100));
 Assert.Equal(new WornItem(345,3,5),WardrobePiece(restore,Opening,null));
 Assert.Equal(new WornItem(0,0,0),ReadWorn(Opening,7));
 Assert.Equal(45UL,ReadWorn(Opening,14).Item);
 Assert.Equal(68UL,ReadWorn(Opening,12).Item);
 Assert.Throws<KeyNotFoundException>(()=>ReadWorn(Opening,8));
 Assert.Throws<ArgumentOutOfRangeException>(()=>ReadWorn(Opening,1));
 Assert.False((restore with{Slot=0}).Valid(100));
 }
 [Theory]
 [InlineData(false)]
 [InlineData(true)]
 public void EquipChecksLiveSlotWithoutArmingCleanupForSkippedCue(bool overwrite){
 var cue=new OutfitCue(10,OutfitAction.Equip,4,Name:"Jacket"){ItemId=542,Primary=9,Secondary=23,OverwriteOccupied=overwrite};
 Assert.True(cue.Valid(100));
 Assert.Equal(!overwrite,cue.Label.Contains("if empty"));
 Assert.Equal(cue,JsonSerializer.Deserialize<OutfitCue>(JsonSerializer.Serialize(cue)));
 Assert.False((cue with{ItemId=0}).Valid(100));
 var run=new WardrobeRun(7,true,0);
 int writes=0,resets=0;
 run.Tick([cue],10,true,7,()=>Opening,(c,s)=>{writes++;return true;});
 Assert.Equal(overwrite?1:0,writes);
 Assert.Equal(overwrite?10:-1,run.LastApplied);
 Assert.True(run.Finish(7,s=>{resets++;return true;}));
 Assert.Equal(writes,resets);
 }
 [Fact]public void RemoveThenEquipUsesCurrentSlotAndKeepsOpeningSnapshot(){
 var cue=new OutfitCue(10,OutfitAction.Equip,4,Name:"Jacket"){ItemId=542,Primary=9,Secondary=23};
 var run=new WardrobeRun(7,true,0);
 var current=Opening;
 var pieces=new List<WornItem>();
 run.Tick([Coat,cue],10,true,7,()=>current,(c,s)=>{
 pieces.Add(WardrobePiece(c,s,()=>current));
 current="""{"Equipment":{"Body":{"ItemId":0}}}""";return true;});
 Assert.Equal(new WornItem[]{new(0,0,0),new(542,9,23)},pieces);
 Assert.True(run.Finish(7,s=>s==Opening));
 }
 [Fact]public void UnreadableSlotFailsClosed(){
 var run=new WardrobeRun(7,true,0);
 var cue=new OutfitCue(10,OutfitAction.Equip,4,Name:"Jacket"){ItemId=542};
 Assert.Throws<KeyNotFoundException>(()=>run.Tick([cue],10,true,7,()=>"{}",(c,s)=>throw new Exception("unexpected write")));
 Assert.True(run.Failed);
 }
 [Fact]public void ReplaceRetainsSelectedOrLiveDyes(){
 var replace=new OutfitCue(10,OutfitAction.Replace,4,Name:"Jacket"){ItemId=542,Primary=9,Secondary=23};
 Assert.Equal(new WornItem(542,9,23),WardrobePiece(replace,null,null));
 var keep=replace with{KeepDyes=true};
 Assert.Equal(new WornItem(542,3,5),WardrobePiece(keep,null,()=>Opening));
 Assert.Equal(keep,JsonSerializer.Deserialize<OutfitCue>(JsonSerializer.Serialize(keep)));
 Assert.Equal(new WornItem(0,0,0),WardrobePiece(Coat,null,null));
 Assert.False((replace with{ItemId=0}).Valid(100));
 Assert.False((replace with{Slot=0}).Valid(100));
 var set=Routine.New("Fixture") with{Moves=[new(1,"Dance",0,5000)],Wardrobe=[replace,Gloves with{At=10}]};
 Assert.True(set.Valid());
 Assert.False((set with{Wardrobe=[replace,Coat with{At=10}]}).Valid());
 }
 [Fact]public void MiniPlayerGroupsChangesAndTracksSuccess(){
 OutfitCue[] cues=[Gloves,Coat,Look,Reset];
 var run=new WardrobeRun(7,true,0);
 var group=MiniWardrobe(cues,0,run,false,false,"");
 Assert.Contains("2 changes",group.Text);Assert.Contains("Remove Hands",group.Detail);Assert.Contains("Remove Body",group.Detail);
 run.Tick(cues,0,true,7,()=>"s",(_,_)=>true);
 var next=MiniWardrobe(cues,0,run,false,false,"");
 Assert.Equal(3000,next.Due);Assert.Contains("Wear Finale",next.Text);
 run.Tick(cues,4000,true,7,null,(_,_)=>true);
 Assert.Contains("Wardrobe now",MiniWardrobe(cues,4010,run,false,false,"").Text);
 Assert.Contains("No more",MiniWardrobe(cues,6500,run,false,false,"").Text);
 run.Seek(0);Assert.Equal(0,MiniWardrobe(cues,0,run,false,false,"").Due);
 }
 [Fact]public void MiniPlayerDoesNotPromiseDisabledOrFailedChanges(){
 OutfitCue[] cues=[Look];
 Assert.Empty(MiniWardrobe([],0,null,false,false,"").Text);
 Assert.Contains("off",MiniWardrobe(cues,0,null,false,false,"").Text);
 Assert.Contains("preview",MiniWardrobe(cues,0,null,true,false,"").Text);
 Assert.Contains("complete",MiniWardrobe(cues,4000,null,true,false,"").Text);
 var run=new WardrobeRun(7,true,0);
 Assert.Contains("paused",MiniWardrobe(cues,0,run,false,true,"").Text);
 Assert.Throws<InvalidOperationException>(()=>run.Tick(cues,3000,true,7,()=>"s",(_,_)=>false));
 Assert.Equal("locked",MiniWardrobe(cues,3000,run,false,false,"locked").Detail);
 }
 [Theory]
 [InlineData(3,"Head")]
 [InlineData(5,"Hands")]
 [InlineData(8,"Feet")]
 [InlineData(9,"Ears")]
 [InlineData(10,"Neck")]
 [InlineData(11,"Wrists")]
 public void ReadEachSlot(byte slot,string key){
 var state=JsonSerializer.Serialize(new{Equipment=new Dictionary<string,object>{{key,new{ItemId=37,Stain=8}}}});
 Assert.Equal(new WornItem(37,8,0),ReadWorn(state,slot));
 }
 [Fact]public void BadRequestCannotReplaceEquipment(){
 Assert.Throws<InvalidOperationException>(()=>WardrobePiece(Look,null,null));
 Assert.Throws<InvalidOperationException>(()=>WardrobePiece(new(0,OutfitAction.Replace,5),null,null));
 }
 [Theory]
 [InlineData(0,"Success")]
 [InlineData(3,"Character is not human")]
 [InlineData(4,"Design missing")]
 [InlineData(7,"Invalid outfit")]
 [InlineData(8,"Could not read outfit")]
 [InlineData(42,"Glamourer error 42")]
 public void WardrobeFeedback(int status,string expected)=>Assert.Equal(expected,WardrobeResult(status));
 [Fact]public void ValidateAndRoundTrip(){
 var set=Routine.New("Fixture") with{Moves=[new(1,"Dance",0,5000)],Wardrobe=[Gloves,Coat,Look,Reset]};
 Assert.True(set.Valid());
 Assert.Equal(set.Wardrobe,JsonSerializer.Deserialize<Routine>(JsonSerializer.Serialize(set)).Wardrobe);
 Assert.False((set with{Wardrobe=[Gloves,Gloves]}).Fits());
 Assert.False((set with{Wardrobe=[Look,Gloves]}).Fits());
 Assert.False((set with{Wardrobe=[Look,Reset with{At=3000}]}).Fits());
 Assert.False((Gloves with{Slot=1}).Valid(5000));
 Assert.False((Look with{Design=Guid.Empty}).Valid(5000));
 Assert.False(Reset.Valid(4000));
 }}
