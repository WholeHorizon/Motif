// SPDX-License-Identifier: AGPL-3.0-only
// Motif by Cilian. See LICENSE and NOTICE.txt.
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System.Security.Cryptography;
using System.Collections.Concurrent;
using System.Buffers.Binary;
using V=System.Numerics.Vector2;
using C=System.Numerics.Vector4;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;
using System.Net.Http;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Game.Command;
#if !MOTIF_INTEGRATION
using GearRow=Lumina.Excel.Sheets.Item;
using EmoteRow=Lumina.Excel.Sheets.Emote;
using LoopModel=FFXIVClientStructs.FFXIV.Client.Graphics.Scene.CharacterBase;
using LoopControl=FFXIVClientStructs.Havok.Animation.Playback.Control.Default.hkaDefaultAnimationControl;
using ChatInput=FFXIVClientStructs.FFXIV.Client.System.String.Utf8String;
#endif
using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
[assembly:System.Reflection.AssemblyVersion("0.12.14.0")]
namespace Motif;
// Scan results describe a file and its targets. Multiple race variants may refer to one physical file.
// Keep per-user edits in MovementLink so a rescan cannot erase a nickname or explicit ID.
public record MusicSwitch(string Group,string On,string Off,string[] Paths);
public record Dance(string Name,string File,float Seconds,string Group,string Option,string Motion,string Races,bool Likely){public string[] Paths {get;init;}=[];
 public MusicSwitch[] Music {get;init;}=[];
 public bool OtherAudio {get;init;}}
// Mix is also a persisted format. Duration and Start are seconds, while Length and End are milliseconds.
// Preserve existing field names and defaults when extending assignments.json.
public record Mix(int Id,string Name,string Audio,float Duration,float Start,int Length,bool Disabled=false,int End=0){
 public float[] Markers {get;init;}=Array.Empty<float>();
 public float Gain {get;init;}=1; public float FadeIn {get;init;} public float FadeOut {get;init;}
 public string Label {get;init;}="";
}
public record Pack(string Key,string Title,List<Dance> Items,bool Hidden=false,string Error="");
public record Exclusion(string Pack,string Group=null,string Option=null);
public static class Management {
 public static string Greeting(string name){
 var first=name?.Split(' ',StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
 return string.IsNullOrWhiteSpace(first)?"Welcome back.":"Welcome, "+first+"!";
 }
 public static bool Excluded(HashSet<Exclusion> hidden,string pack,Dance d)=>
 hidden.Contains(new(pack,d.Group))||hidden.Contains(new(pack,d.Group,d.Option));
 public static bool SameFile(string a,string b)=>string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
 public static int Uses(List<Mix> mixes,string path)=>mixes.Count(m=>SameFile(m.Audio,path));
 // Import, recovery and deletion must agree about which files belong to the library.
 static readonly HashSet<string> AudioExtensions=new(StringComparer.OrdinalIgnoreCase){".mp3",".wav",".flac",".ogg",".m4a"};
 internal static bool AudioFile(string file)=>AudioExtensions.Contains(Path.GetExtension(file));
 internal static void ValidateCopy(string home,string file){
 var dir=new FileInfo(file).Directory;
 if(dir?.Parent==null||!Guid.TryParseExact(dir.Name,"N",out _)||!SameFile(dir.Parent.FullName,Path.GetFullPath(home))||
 !AudioFile(file)||
 (Plugin.ReadAttributes(dir)&FileAttributes.ReparsePoint)!=0||(Plugin.ReadAttributes(dir.Parent)&FileAttributes.ReparsePoint)!=0||
 (Plugin.ReadAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new Exception("Only standard Motif library copies can be deleted.");
 }
 public static void DeleteCopy(string home,string file,List<Mix> mixes){
 ValidateCopy(home,file);
 if(Uses(mixes,file)>0)throw new Exception("A saved performance still uses this track.");
 File.Delete(file);
 }
}
public enum QuickStyle { Full, Songs, Variety }
public record QuickOptions(int Minutes,int Seconds,int Minimum,bool Music,bool Stars,bool Standard,bool Trim,bool Fade,Guid Playlist,QuickStyle Style=QuickStyle.Full);
public sealed record SongEdit(string Title="",string Artist="",string Album="",string Notes="");
public sealed record DanceVariation(string Name,int EmoteId,string SourceKey,int InMs,int OutMs);
public class Preferences {
 public List<DanceVariation> DanceVariations {get;set;}=[];
 // Retain fields written by other versions through saves and portable restores.
 [System.Text.Json.Serialization.JsonExtensionData]
 public Dictionary<string,JsonElement> AdditionalSettings {get;set;}
 public bool RestoreOnStop {get;set;}=true;
 public bool RestoreOnFinish {get;set;}=true;
 public string ThemeKey{get;set;}="classic";
 public string Workspace{get;set;}="Harmony";
 public bool LightTheme{get;set;}
 public bool CompactSpacing{get;set;}
 public bool CollapseNav{get;set;}
 public string Navigation{get;set;}="Auto";
 public int TourId{get;set;}=-1;
 public int TourStep{get;set;}
 public bool HideFirstSet{get;set;}
 public string SeenRelease{get;set;}="";
 public bool HideAnnouncements{get;set;}
 public Dictionary<string,SongEdit> SongEdits {get;set;}=new();
 public QuickOptions Quick {get;set;}
 public bool HideEmptyCues {get;set;}
 public bool HideEmptyWardrobe {get;set;}
 public int StudioOpacity {get;set;}=100;
 public bool MovementCommandFallback {get;set;}
 public bool CompactPerformance {get;set;}
 public int PerformanceCountdown {get;set;}=6;
 public bool PlayerSyncBgm {get;set;}
 public HashSet<Guid> PoseSharingSets {get;set;}=[];
 public HashSet<Guid> ChatCueSets {get;set;}=[];
 public bool ShowMotifLive {get;set;}
 public int SoundcheckSeconds {get;set;}=4; public bool ShowMovementLab {get;set;} public bool GuidedSets {get;set;}=true; public bool AutoMini {get;set;} public bool LockMini {get;set;} public int MiniOpacity {get;set;}=100;
 public float Volume {get;set;}=.65f;
 public HashSet<string> Favorites {get;set;}=new();
 public HashSet<Exclusion> Exclusions {get;set;}=new();
 public List<string> Removed {get;set;}=new();
 public string Root {get;set;}="";
 public List<string> Hidden {get;set;}=new();
 public bool All {get;set;}
 
}
// Read mod metadata without applying it. A candidate path must stay inside its source mod.
// The scan can run on a worker. Keep game object access and ImGui out of this path.
public static class Catalog {
 static string Field(JsonElement e,string k,string fallback="")=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(k,out var p)?p.ToString():fallback;
 static string Clean(string s)=>s.Replace("##","# #").Replace('\n',' ').Replace('\r',' ').Trim();
 public static List<Pack> Read(string root,string[] hidden){
 var packs=new List<Pack>();
 foreach(var dir in Directory.EnumerateDirectories(root)){
 var key=Path.GetFileName(dir);
 if(hidden.Contains(key,StringComparer.OrdinalIgnoreCase)){packs.Add(new(key,key,new(),true));continue;}
 try{
 if((Plugin.ReadAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
 string meta=Path.Combine(dir,"meta.json");if(!File.Exists(meta))continue;
 var rows=new List<Dance>();string title=key;
 var music=new List<MusicSwitch>();bool otherAudio=false;
 void Files(JsonElement opt,string group,string label){
 if(opt.ValueKind!=JsonValueKind.Object||!opt.TryGetProperty("Files",out var files)||files.ValueKind!=JsonValueKind.Object)return;
 var batch=new Dictionary<string,HashSet<string>>(StringComparer.OrdinalIgnoreCase);
 foreach(var pair in files.EnumerateObject()){
 if(!pair.Name.EndsWith(".pap",StringComparison.OrdinalIgnoreCase)||pair.Value.ValueKind!=JsonValueKind.String)continue;
 string relative=pair.Value.GetString();
 if(!relative.EndsWith(".pap",StringComparison.OrdinalIgnoreCase)||Path.IsPathRooted(relative)||relative.Contains(':'))continue;
 // One malformed option must not discard the remaining mappings in the pack.
 if(relative.IndexOfAny(Path.GetInvalidPathChars())>=0)continue;
 string path;
 try{path=Path.GetFullPath(relative,dir);}
 catch(Exception e) when(e is ArgumentException or NotSupportedException or PathTooLongException){continue;}
 if(!path.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))continue;
 if(!batch.TryGetValue(path,out var targets))batch[path]=targets=new(StringComparer.OrdinalIgnoreCase);
 targets.Add(pair.Name);
 }
 foreach(var item in batch){
 var targets=item.Value;
 var codes=targets.Select(x=>System.Text.RegularExpressions.Regex.Match(x,@"(?i)/human/(c\d{4})/").Groups[1].Value).Where(x=>x!="").Distinct().ToArray();
 string motion=string.Join(", ",targets.Select(x=>Path.GetFileNameWithoutExtension(x)).Distinct());
 bool likely=title.Contains("dance",StringComparison.OrdinalIgnoreCase)||targets.Any(x=>x.Contains("dance",StringComparison.OrdinalIgnoreCase))||label.Contains("dance",StringComparison.OrdinalIgnoreCase)||group.Contains("dance",StringComparison.OrdinalIgnoreCase);
 rows.Add(new(title,item.Key,0,Clean(group),Clean(label),Clean(motion),string.Join(" ",codes),likely){Paths=targets.ToArray()});
 }
 }
 foreach(var file in new[]{meta}.Concat(Directory.EnumerateFiles(dir,"*.json").Where(x=>Path.GetFileName(x).Equals("default_mod.json",StringComparison.OrdinalIgnoreCase)||Path.GetFileName(x).StartsWith("group_",StringComparison.OrdinalIgnoreCase)))){
 var raw=File.ReadAllText(file);
 if(file!=meta&&!raw.Contains(".pap",StringComparison.OrdinalIgnoreCase)&&!raw.Contains(".scd",StringComparison.OrdinalIgnoreCase))continue;
 raw=System.Text.RegularExpressions.Regex.Replace(raw,@"[\x00-\x08\x0B\x0C\x0E-\x1F]","");
 using var doc=JsonDocument.Parse(raw,new JsonDocumentOptions{AllowTrailingCommas=true,CommentHandling=JsonCommentHandling.Skip});
 var top=doc.RootElement;
 if(file==meta)title=Clean(Field(top,"Name",key));
 Files(top,"Default","Base");
 if(top.TryGetProperty("DefaultData",out var def))Files(def,"Default","Base");
 if(Field(top,"Files").Contains(".scd",StringComparison.OrdinalIgnoreCase)||Field(top,"DefaultData").Contains(".scd",StringComparison.OrdinalIgnoreCase))otherAudio=true;
 void Group(JsonElement g){
 string group=Field(g,"Name","Variants");
 if(top.TryGetProperty("PageNames",out var pages)){string page=Field(pages,Field(g,"Page","0"));if(page!="")group=page+" / "+group;}
 if(g.TryGetProperty("Options",out var opts)&&opts.ValueKind==JsonValueKind.Array)
 {
 var choices=opts.EnumerateArray().ToArray();
 foreach(var opt in choices)Files(opt,group,Field(opt,"Name","Variant"));
 // Only automate a dedicated, unambiguous music group. Sound effects can share a pack.
 var audio=choices.Where(o=>o.ValueKind==JsonValueKind.Object&&o.TryGetProperty("Files",out var f)&&f.ValueKind==JsonValueKind.Object&&f.ToString().Contains(".scd",StringComparison.OrdinalIgnoreCase)).ToArray();
 if(audio.Length==0)return;
 var type=Field(g,"Type");
 if(audio.Length==1&&System.Text.RegularExpressions.Regex.IsMatch(group,@"^(music|bgm|music\s*\[\s*bgm\s*\])$",System.Text.RegularExpressions.RegexOptions.IgnoreCase)){
 var on=Field(audio[0],"Name");var off=choices.FirstOrDefault(o=>Field(o,"Name").Equals("Off",StringComparison.OrdinalIgnoreCase));
 if((type=="Single"&&choices.Length==2&&on.Equals("On",StringComparison.OrdinalIgnoreCase)&&off.ValueKind==JsonValueKind.Object||type=="Multi"&&choices.Length==1&&System.Text.RegularExpressions.Regex.IsMatch(on,@"(?i)^(?!.*\b(no|mute|off|disable|without)\b)(on|song|bgm|music|.+ music)$"))
 &&!Field(g,"Options").Contains(".pap",StringComparison.OrdinalIgnoreCase)){
 var keys=audio[0].GetProperty("Files").EnumerateObject().Select(f=>f.Name).Where(k=>k.EndsWith(".scd",StringComparison.OrdinalIgnoreCase)).ToArray();
 if(keys.Length>0){music.Add(new(group,on,Field(off,"Name"),keys));return;}
 }}
 otherAudio=true;
 }
 }
 if(top.TryGetProperty("Groups",out var groups)&&groups.ValueKind==JsonValueKind.Array){foreach(var g in groups.EnumerateArray())Group(g);}else Group(top);
 }
 if(rows.Count>0)packs.Add(new(key,title,rows.Select(d=>d with{Music=music.ToArray(),OtherAudio=otherAudio}).ToList()));
 }catch(Exception ex){packs.Add(new(key,key,new(),false,ex.Message));}
 }
 return packs.OrderBy(p=>p.Title,StringComparer.OrdinalIgnoreCase).ToList();
 }
}

// Loop discovery is best effort. An unknown duration must remain distinguishable from a measured loop.
// The editor offers a fallback when a source cannot be measured.
public static class Engine {
 public static float Duration(string path){
 using var f=File.OpenRead(path);
 byte[] b=new byte[Math.Min(16384,f.Length)];f.ReadExactly(b);
 return ReadLoopSeconds(b);
 }
 // Mixed Havok tagfiles can serialize an accessory before the character.
 // Match the root bone map immediately before the clip, including its packed
 // transform count on both sides. A later duration alone is not evidence.
 static bool BodyBinding(ReadOnlySpan<byte> header,ReadOnlySpan<byte> tracks){
 ReadOnlySpan<byte> rootMap=[8,2,4,6,8,10,12,14];
 int map=header.LastIndexOf(rootMap);
 if(map<2)return false;
 var count=header.Slice(map-2,2);
 // Havok stores a positive count with six bits in the first byte.
 if((count[0]&0x81)!=0x80||!tracks.StartsWith(count))return false;
 int remaining=((count[0]&126)>>1)+(count[1]<<6);
 foreach(byte part in header[(map+1)..])if(part<128)remaining--;
 return remaining==0;
 }
 public static float ReadLoopSeconds(ReadOnlySpan<byte> data){
 if(!data.StartsWith("pap "u8)||data.Length<80)return 0;
 int end=BinaryPrimitives.ReadInt32LittleEndian(data.Slice(22,4));
 if(end>64&&end<data.Length)data=data[..end];
 int pos=data.IndexOf("hka"u8);
 if(pos<0)return 0;
 bool multiple=BinaryPrimitives.ReadUInt16LittleEndian(data[8..])>1;
 float fallback=0;
 for(int i=64;i<data.Length-8;i++){
 if(data[i]!=8||data[i+2]!=142)continue;
 bool primary=data[i+1]==72;
 if(!primary&&(!multiple||data[i+1]!=74))continue;
 var header=data[..i];
 int offset=0;
 if(data[i+3]==0&&data[i+4]==2&&header.IndexOf("InterleavedUncompressedAnimation"u8)>=0)offset=5;
 else if(data[i+3]==0&&data[i+4]==8&&header.IndexOf("hkaQuantizedAnimation"u8)>=0)offset=5;
 else if(data[i+3]==223&&data[i+4]==0&&data[i+5]==10&&header.IndexOf("hkaPredictiveCompressedAnimation"u8)>=0)offset=6;
 else if(data[i+3]==255&&data[i+4]==4&&data[i+5]==6&&header.IndexOf("hkaSplineCompressedAnimation"u8)>=0)offset=6;
 if(offset==0||i+offset+4>data.Length)continue;
 float duration=BinaryPrimitives.ReadSingleLittleEndian(data.Slice(i+offset,4));
 float seconds=duration>=.25f&&duration<=3600?duration:0;
 if(!multiple||BodyBinding(header,data[(i+offset+4)..]))return seconds;
 if(primary&&fallback==0)fallback=seconds;
 }
 return fallback;
 } public static int Position(Mix m,long ms)=> (int)(m.Start*1000)+(int)((ms%Math.Max(1L,(long)Math.Round(m.Duration*1000)))%(m.Length-(int)(m.Start*1000)));
}
// Start here for Dalamud integration. Tick advances game and playback state. Draw renders the UI.
// See CONTRIBUTING.md for the paths from editor to playback and from host to listener.
public sealed partial class Plugin:IDalamudPlugin {
 // Resolve only the external operation here. The caller owns policy, validation,
 // scheduling and cleanup in both builds. Never cache a game pointer across ticks.
#if MOTIF_INTEGRATION
 readonly TestDialogs picker=new();
 unsafe LoopModel* AnimationDrawObject(Character* actor)=>testModel;
 IEnumerable<WorldRow> WorldList()=>fixtureWorlds;
 IEnumerable<EmoteRow> EmoteList()=>fixtureRows;
 IEnumerable<EmoteRow> MotionList()=>MotionRows;
 bool GearAvailable()=>fixtureGear!=null;
 FixtureGearSheet GearItems()=>fixtureGear;
 IEnumerable<GearRow> DyeList()=>fixtureStains;
 bool GearIconsAvailable()=>iconFixture!=null;
 FixtureIcon ResolveGearIcon(ushort icon)=>iconFixture(icon);
 FixtureApi WardrobeApi=>fixtureApi;
 ulong WardrobeActor()=>fixtureActor?.Id??0;
 static unsafe GameDouble* EmoteService()=>testGame;
 static unsafe GameDouble* UnlockService()=>testGame;
 static unsafe CueUiDouble* ChatService()=>cueUI;
 bool HasCueActor()=>cueActor;
 void CopyText(string value)=>CopyTestCode(value);
 bool PreviewDance(ushort id)=>previewSend(id);
 bool HostUnlocked(ushort id)=>testUnlock(id);
 unsafe ref SlotSimulator TimelineFor(Character* actor)=>ref testSlots;
 bool TryTimelineRow(uint id,out SlotSimulator row)=>testSlots.TryGetRow(id,out row);
 long FollowerTime()=>simulatedNow;
 string FollowerClock(nint address,int id,out int at,out int length,int goal=-1,int expected=0)=>
 SimulatedClock(address,id,out at,out length,goal,expected);
 internal static FileAttributes ReadAttributes(string path)=>TestAttributes(path);
 internal static FileAttributes ReadAttributes(DirectoryInfo dir)=>TestAttributes(dir.FullName);
 WasapiOut OpenEndpoint(NAudio.CoreAudioApi.MMDevice endpoint)=>TestOutput(endpoint);
 void DisposeEndpoint(NAudio.CoreAudioApi.MMDevice endpoint)=>ReleaseDevice(endpoint);
#else
 readonly Dalamud.Interface.ImGuiFileDialog.FileDialogManager picker=new();
 unsafe FFXIVClientStructs.FFXIV.Client.Graphics.Scene.DrawObject* AnimationDrawObject(Character* actor)=>actor->DrawObject;
 IEnumerable<Lumina.Excel.Sheets.World> WorldList()=>sheets.GetExcelSheet<Lumina.Excel.Sheets.World>();
 IEnumerable<EmoteRow> EmoteList()=>sheets.GetExcelSheet<EmoteRow>();
 IEnumerable<EmoteRow> MotionList()=>EmoteList();
 bool GearAvailable()=>sheets!=null;
 Lumina.Excel.ExcelSheet<GearRow> GearItems()=>sheets.GetExcelSheet<GearRow>();
 IEnumerable<Lumina.Excel.Sheets.Stain> DyeList()=>sheets.GetExcelSheet<Lumina.Excel.Sheets.Stain>();
 bool GearIconsAvailable()=>textures!=null;
 Dalamud.Interface.Textures.TextureWraps.IDalamudTextureWrap ResolveGearIcon(ushort icon)=>
 textures.GetFromGameIcon(new Dalamud.Interface.Textures.GameIconLookup(icon)).GetWrapOrDefault();
 IDalamudPluginInterface WardrobeApi=>pi;
 ulong WardrobeActor()=>objects.LocalPlayer?.GameObjectId??0;
 static unsafe FFXIVClientStructs.FFXIV.Client.Game.Control.EmoteManager* EmoteService()=>
 FFXIVClientStructs.FFXIV.Client.Game.Control.EmoteManager.Instance();
 static unsafe FFXIVClientStructs.FFXIV.Client.Game.UI.UIState* UnlockService()=>
 FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance();
 static unsafe FFXIVClientStructs.FFXIV.Client.UI.UIModule* ChatService()=>
 FFXIVClientStructs.FFXIV.Client.UI.UIModule.Instance();
 bool HasCueActor()=>objects.LocalPlayer!=null;
 void CopyText(string value)=>ImGui.SetClipboardText(value);
 bool PreviewDance(ushort id)=>SendDance(id);
 bool HostUnlocked(ushort id)=>Available(id);
 unsafe ref FFXIVClientStructs.FFXIV.Client.Game.Control.ActionTimelineSequencer TimelineFor(Character* actor)=>
 ref actor->Timeline.TimelineSequencer;
 bool TryTimelineRow(uint id,out Lumina.Excel.Sheets.Emote row)=>
 sheets.GetExcelSheet<Lumina.Excel.Sheets.Emote>().TryGetRow(id,out row);
 long FollowerTime()=>Environment.TickCount64;
 string FollowerClock(nint address,int id,out int at,out int length,int goal=-1,int expected=0)=>
 LoopClock(address,id,out at,out length,goal,expected);
 internal static FileAttributes ReadAttributes(string path)=>File.GetAttributes(path);
 internal static FileAttributes ReadAttributes(DirectoryInfo dir)=>dir.Attributes;
 WasapiOut OpenEndpoint(NAudio.CoreAudioApi.MMDevice endpoint)=>
 new WasapiOut(endpoint,NAudio.CoreAudioApi.AudioClientShareMode.Shared,true,60);
 void DisposeEndpoint(NAudio.CoreAudioApi.MMDevice endpoint)=>endpoint.Dispose();
#endif
 readonly IDalamudPluginInterface pi;readonly ICommandManager commands;readonly IObjectTable objects;readonly IFramework framework;
 readonly string home,settings;
 string root="",source="",message="";
 int page=6,id,live,blocked,length;float seconds,start;
 bool visible,preview; Dance dance; Mix playing;
  Preferences prefs=new();string prefsPath;
 List<Pack> packs=new();Task<List<Pack>> scan;List<Mix> mixes=new();
 string pack="",group="",option="",search="",librarySearch="";
 int offset;bool all;float end;string[] tracks=Array.Empty<string>();
 void SavePrefs(){if(prefsLocked)return;prefs.Volume=master;prefs.All=all;SaveProfileFile(prefsPath,JsonSerializer.Serialize(prefs));}
 string scanningRoot;
 void Scan(){if(scan!=null)return;if(string.IsNullOrWhiteSpace(root)){message="Choose your Penumbra mods folder in Settings, then select Save and scan.";return;}if(!Path.IsPathFullyQualified(root)||!Directory.Exists(root)){message="Check your mods folder in Settings. Choose an existing folder.";return;}message="";measured=new(StringComparer.OrdinalIgnoreCase);var folder=Path.GetFullPath(root);scanningRoot=folder;var skip=prefs.Hidden.ToArray();scan=Task.Run(()=>Catalog.Read(folder,skip));Reset();}
 void Reset(){wizardGame=false;pack=group=option=search="";offset=0;dance=null;}

 void Go(int n){
 if(n==12&&!prefs.ShowMotifLive)return;
 if(playlistSound!=null)ClosePlaylistSound();if(n==6&&page!=6)NextGreeting();if(n==9&&!prefs.ShowMovementLab)return;if(n!=4)editingSong=null;if(n!=10){runSetup=compatChoice=compatConsent=false;EndCast();}warnDraft=null;if(n!=12&&!Listening)LeaveLive();listDelete=Guid.Empty;listIssue="";if(n!=6)pendingOpen=Guid.Empty;if(n!=9||PairMode)RestoreLab("Left Movement Lab.");ReleaseItem();if(n!=11)returnToSet=false;if(n!=10){EndSetAudio();ghost=null;}if(n!=9)CancelTest();if(page==7&&n!=7)EndListen();if(n==7&&page!=2)StartStudio();page=n;deleteCard=Guid.Empty;adding=false;picks.Clear();dragRow=-1;message="";pending=null;removing=purging=null;if(n==1||n==4||n==6||n==8||n==10)Tracks();}
 static void Text(string value)=>ImGui.TextUnformatted(value);
 static void Accent(string s)=>ImGui.TextColored(new System.Numerics.Vector4(.78f,.67f,1,1),s.Replace("%","%%"));
 static bool Btn(string s)=>ImGui.Button(s);
 static void Same()=>ImGui.SameLine();
 static bool Has(string s,string q)=>s.Contains(q,StringComparison.OrdinalIgnoreCase);
 List<(string Label,Action Pick,Exclusion Hide)> cached; (string,string,string,string,bool) filter;
  bool wizardGame;
 void PickStandard(GameEmote e){
 Reset();wizardGame=true;edit=null;id=e.Id;seconds=Math.Clamp(blockSec,.25f,3600);message="";
 dance=new Dance(e.Name,"",0,e.Category,"Standard emote",e.Command,"",false);
 }
 void Browse(){
 if(Btn("Mod packs")&&wizardGame){Reset();message="";}Same();
 if(Btn("Standard emotes")&&!wizardGame){Reset();wizardGame=true;message="";standardFind=standardCategory="";}
 if(wizardGame){
 StandardPage(true);
 if(dance==null)return;
 Accent(dance.Name+"   /   ID "+id);
 ImGui.TextWrapped("Loop seconds starts with the fallback duration. Enter the timing you want for this emote. Active Penumbra replacements still apply.");
 }else{
 if(scan!=null){Text("Indexing installed packs...");return;}if(packs.Count==0){ImGui.TextWrapped("Open Settings, choose the Penumbra mods folder and select Save and scan. Then return here with Create.");if(Btn("Open Settings"))Go(5);return;}
 if(ImGui.Checkbox("All animations",ref all)){Reset();SavePrefs();}Same();Text(all?"Includes non-dance PAP files":"Dance matches only");
 if(ImGui.InputText("Search options",ref search,200)){offset=0;group=option="";dance=null;}
 if(pack!=""){
 if(Btn("< Packs"))Reset();
 else {Same();if(Btn("Groups")){group=option="";offset=0;dance=null;}if(group!=""){Same();if(Btn("Options")){option="";offset=0;dance=null;}}}
 Text(string.Join("  /  ",new[]{pack,group,option}.Where(x=>x!="")));
 }
 var state=(pack,group,option,search,all);
 var rows=cached;
 if(rows==null||filter!=state){
 rows=new List<(string Label,Action Pick,Exclusion Hide)>();
 foreach(var p in packs){
 if(p.Hidden||p.Error!=""||prefs.Hidden.Contains(p.Key)||(pack!=""&&pack!=p.Key))continue;
 bool whole=search==""||Has(p.Title,search)||Has(p.Key,search);
 var shown=p.Items.Where(d=>!Management.Excluded(prefs.Exclusions,p.Key,d)&&(all||DanceMatch(MovementKey(p,d),d))&&(whole||Has(d.Group,search)||Has(d.Option,search)||Has(d.Motion,search)||Has(d.Races,search))).ToList();
 if(shown.Count==0)continue;
 if(pack==""){
 rows.Add(($"{p.Title}   ({shown.Count})",()=>{pack=p.Key;offset=0;},new Exclusion(p.Key)));continue;}
 var groups=shown.GroupBy(d=>d.Group).ToArray();
 if(group==""&&(groups.Length>1||p.Items.Any(x=>x.Group!=shown[0].Group))){
 foreach(var g in groups)rows.Add(($"{g.Key}   ({g.Select(x=>x.Option).Distinct().Count()} options)",()=>{group=g.Key;offset=0;},new Exclusion(p.Key,g.Key)));continue;}
 var subset=shown.Where(d=>group==""||d.Group==group).ToArray();
 var opts=subset.GroupBy(d=>d.Option).ToArray();
 if(option==""&&(opts.Length>1||p.Items.Any(x=>x.Group==shown[0].Group&&x.Option!=shown[0].Option))){
 foreach(var o in opts)rows.Add(($"{o.Key}   ({o.Count()} variants)",()=>{option=o.Key;offset=0;},new Exclusion(p.Key,o.First().Group,o.Key)));continue;}
 foreach(var d in subset.Where(x=>option==""||x.Option==option)){
 string race=d.Races.Length>42?"Multiple races":d.Races;
 rows.Add(($"{d.Option}  /  {d.Motion}   {race}",()=>{
 // A scanned mod can be removed or locked before the user selects it.
 var key=MovementKey(p,d);dance=d;id=EffectiveId(key,d);seconds=0;
 if(links.TryGetValue(key,out var saved)&&saved.Seconds>0)seconds=saved.Seconds;
 else try{seconds=Engine.Duration(d.File);}
 catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
 message="Cannot read this animation. Rescan your mods or enter loop seconds.";return;}
 message=seconds>0?"":"Unknown duration. Enter loop seconds."; },null));
 }
 }
 cached=rows;filter=state;
 }
 if(offset>=rows.Count)offset=0;
 Text(rows.Count==0?"No matches. Try All animations or clear search.":$"{offset+1} - {Math.Min(offset+30,rows.Count)} of {rows.Count}");
 if(offset>0){Same();if(Btn("Previous"))offset-=30;}
 if(offset+30<rows.Count){Same();if(Btn("More >"))offset+=30;}
 bool open=ImGui.BeginChild("catalog",Pt(0,195),true,ImGuiWindowFlags.HorizontalScrollbar);
 try{if(open)for(int i=offset;i<Math.Min(offset+30,rows.Count);i++){
 var row=rows[i];if(row.Hide!=null){
 if(ImGui.SmallButton("Hide##"+i)){if(row.Hide.Group==null){prefs.Hidden.Add(row.Hide.Pack);SavePrefs();Scan();}
 else{prefs.Exclusions.Add(row.Hide);SavePrefs();cached=null;InvalidateLibrary();dance=null;message="Hidden. Restore in Settings.";if(row.Hide.Option==null)group=option="";else option="";}break;}Same();}
 if(ImGui.Selectable(row.Label+"###row"+i)){ImGui.SetScrollY(0);row.Pick();break;}
 }}finally{ImGui.EndChild();}
 if(dance==null){ImGui.TextWrapped(pack==""?"Choose a pack name to open it. Hide only removes it from this browser. Restore hidden items in Settings.":group==""?"Select the group or variant you enabled in Penumbra.":"Choose the active option, then select a matching loop. Use the buttons above to go back.");return;}
 Accent(dance.Name+" / "+dance.Option+" / "+dance.Motion);
 if(ImGui.CollapsingHeader("Variant details")){Text(dance.Races);Text(dance.File);}
 ImGui.TextWrapped("The emote ID tells Motif which movement starts the music. If it is missing or incorrect, perform the dance in XIV and click Detect movement while dancing.");
 if(Btn("Detect movement")){if(live>0){id=live;message="";}else message="Start the dance in XIV first. Your current ID was kept.";}Same();ImGui.SetNextItemWidth(145*s);ImGui.InputInt("Emote ID",ref id);}
 ImGui.InputFloat("Loop seconds",ref seconds);ImGui.TextWrapped("Use the duration of one full animation loop in seconds. Keep the estimate if it looks right. Next takes you to music selection.");
 if(MainButton("Next  >")){custom="";gain=1;fadeIn=fadeOut=0;if(id>0&&id<=65535&&seconds>=.25f&&seconds<=3600){length=0;Go(1);}else message="Capture a nonzero ID and enter a valid loop length.";}
 }

 WasapiOut output;Score score;bool paused,repeat,muted,free;double baseTime;float gain=1,fadeIn,fadeOut;
 readonly ITextureProvider textures;
 static float Level(float level,bool mute)=>mute?0:Math.Clamp(level,0,1);
 void Volume(){
 float level=Level(master,muted);
 if(score!=null)score.Master=level;
 if(airGain!=null)airGain.Volume=level;
 }
 // This also runs during a track change or seek. Stopping the audio device does not necessarily
 // mean the user left a broadcast. The caller decides which higher-level state to retain.
 void Stop(){
 if(sequence!=null)Diagnostic("Playback","Audio session closing");
#if SOUNDTRACK_LAB
 if(soundClock.Active)StopPerformance();
 // CloseSoundtrack owns this outfit until the stop cue has resolved.
 if(!ReferenceEquals(sequence,soundPlan))
#endif
 FinishOutfit(sequence);
 silentClock=false;ReleasePose();EndRate("Playback stopped.");sequence=null;hearing=false;CancelTest();queue=null;studioListen=selectionListen=false;
 var old=output;var provider=score;output=null;score=null;playing=null;paused=preview=false;
 if(old!=null){try{old.Stop();}finally{DisposeAudio(old,provider);}}
 }
 // Ask Windows for the default render endpoint without constructing NAudio's COM coclass.
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IRenderDevices {
 void EnumAudioEndpoints(int flow,uint mask,out IntPtr collection);
 void GetDefaultAudioEndpoint(NAudio.CoreAudioApi.DataFlow flow,NAudio.CoreAudioApi.Role role,[MarshalAs(UnmanagedType.IUnknown)] out object endpoint);
 }
 static System.Reflection.ConstructorInfo EndpointConstructor(Type type)=>
 type.GetConstructors(System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
 .Single(c=>{var parameters=c.GetParameters();return parameters.Length==1&&parameters[0].ParameterType.Name=="IMMDevice";});
 static NAudio.CoreAudioApi.MMDevice DefaultRender(){
 var type=Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"),true);
 var devices=(IRenderDevices)Activator.CreateInstance(type);
 try{
 devices.GetDefaultAudioEndpoint(NAudio.CoreAudioApi.DataFlow.Render,NAudio.CoreAudioApi.Role.Multimedia,out var endpoint);
 // Bundled NAudio 2 exposes no public constructor for an existing IMMDevice.
 var ctor=EndpointConstructor(typeof(NAudio.CoreAudioApi.MMDevice));
 return (NAudio.CoreAudioApi.MMDevice)ctor.Invoke(new object[]{endpoint});
 }finally{Marshal.ReleaseComObject(devices);}
 }
 bool directEndpoint;
 NAudio.CoreAudioApi.MMDevice ownedEndpoint;
 static WasapiOut StandardAudio()=>new WasapiOut(NAudio.CoreAudioApi.AudioClientShareMode.Shared,true,60);
 WasapiOut OpenAudio(Func<WasapiOut> standard,bool audience=false){
 if(!directEndpoint){
 try{return standard();}
 catch(InvalidCastException){directEndpoint=true;Diagnostic("Audio","WASAPI fallback to direct endpoint");}
 }
 var endpoint=DefaultRender();
 try{
 var device=OpenEndpoint(endpoint);
 if(audience)audienceEndpoint=endpoint;else ownedEndpoint=endpoint;
 return device;
 }catch{DisposeEndpoint(endpoint);throw;}
 }
 void DisposeAudio(WasapiOut device,Score engine){
 var endpoint=ownedEndpoint;ownedEndpoint=null;
 try{device.Dispose();}finally{try{endpoint?.Dispose();}finally{engine.Dispose();}}
 }

 // Each callback belongs to one decoder. A late callback cannot fault its replacement.
 string fault=>score?.Error;
 string StopReason()=>fault??(score?.Completed==true?null:"Playback ended early. Check your Windows playback device and retry.");
 // Preview and normal playback share the decoder. Keep the preview flag intact so an edit
 // cannot accidentally become an emote-triggered performance.
 void Begin(Mix m,bool test,double seek=0,bool forceRepeat=false,bool playlist=false){
 Stop();
 var engine=new Score(m,m.Id!=-1&&(playlist?repeatMode==2:!test||repeat||forceRepeat),seek);
 WasapiOut device=null;try{device=OpenAudio(StandardAudio);}catch{engine.Dispose();throw;}
 try{
 device.Init(new SampleToWaveProvider16(engine));
 engine.Master=Level(master,muted);
 }catch{DisposeAudio(device,engine);throw;}
 EventHandler<StoppedEventArgs> stopped=engine.OnPlaybackStopped;
 device.PlaybackStopped+=stopped;
#if MOTIF_INTEGRATION
 testStopped=stopped;
#endif
 output=device;score=engine;playing=m;preview=test;baseTime=seek;
 try{device.Play();}catch{output=null;playing=null;score=null;DisposeAudio(device,engine);throw;}
 }
 float TimeNow(){
 if(playing==null||output==null||output.PlaybackState==PlaybackState.Stopped)return 0;
 double sec=baseTime+output.GetPosition()/(double)output.OutputWaveFormat.AverageBytesPerSecond;
 return (float)(score.Loop?sec%playing.Duration:Math.Min(sec,playing.Duration));
 }
 void Seek(float t){
 if(playing==null||!preview)return;
 bool hold=paused,studio=studioListen,sel=selectionListen;var keep=queue;Begin(playing,true,t,sel,keep!=null);queue=keep;studioListen=studio;selectionListen=sel;if(hold){output.Pause();paused=true;}
 }
 void Skip(int dir){
 if(queue!=null){QueueNext(dir,true);return;}
 if(IdlePlaylist is Playlist list){
 int at=-1;
 if(!shuffle&&list.Items.Length>0){
 int found=Array.FindIndex(list.Items,x=>Management.SameFile(Resolve(x),recent?.Audio));
 at=found<0?(dir>0?0:list.Items.Length-1):(found+dir+list.Items.Length)%list.Items.Length;
 }
 StartQueue(list,at);return;
 }
 if(playing==null&&page==8){message="Choose Play beside a playlist.";return;}
 LibrarySkip(dir);
 }
 void LibrarySkip(int dir){
 var queue=Visible().ToArray();if(queue.Length==0){message="No matching tracks.";return;}
 PlayFile(LibraryChoice(queue,playing?.Audio??recent?.Audio,dir));
 }
 // The argument is the observed emote ID, not a time. A running set owns cue selection.
 // Letting the single-emote player react too would replace the soundtrack on each transition.
 void Advance(int now){
 live=now;
 if(playlistSound!=null){blocked=live;return;}
 if(live!=blocked)blocked=0;if(hearing){AudioTick();SequenceTick();sequence?.Trial?.Update(Environment.TickCount64,head,paused);return;}
 if(playing!=null&&output.PlaybackState==PlaybackState.Stopped){
 var reason=StopReason();if(queue!=null&&reason==null){QueueNext(1,false);return;}
 bool next=preview&&free&&playing.Id==0&&reason==null;
 blocked=live;Stop();
 if(reason!=null)message="Audio stopped. "+reason;
 else if(next)LibrarySkip(1);
 return;
 }
 if(preview){if(queue!=null||playing.Id!=0||free||live==0||live==blocked)return;Stop();}
 if(playing!=null&&Sound.Interrupt(playing.Id,live,false))Stop();
 if(live!=0&&blocked==0&&playing==null&&mixes.Find(m=>m.Id==live&&!m.Disabled) is Mix m)Begin(m,false);
 }
 // Framework thread boundary. Read the current actor here and never queue native pointers for later.
 // Loss of the local player ends any work that depends on its identity.
 unsafe void Tick(IFramework _){
#if SOUNDTRACK_LAB
 SoundtrackTick();
#endif

 PollBackup();if(backupJob!=null||reloadNeeded)return;
 try{
 var player=objects.LocalPlayer;
#if SOUNDTRACK_LAB
 if(player==null&&danceCheck.Active&&labPhase!=PerformanceLifecycle.SlotsRedraw)ResetCheck();
#endif
 if(!setSpeed)RateTick();else if(paused||!visible||sequence==null||page!=10)EndRate("Set inactive.");if(player==null){EndBridge(true);EndCast();LeaveLive();ReleasePose();LabTick(Environment.TickCount64,false);CancelTest();if(playing!=null||hearing)Stop();live=blocked=0;return;}
 if(!visible){EndCast();if(!Listening)LeaveLive();}if(visible||Listening)LiveTick();int observedEmote=((Character*)player.Address)->EmoteController.EmoteId;if(poseBlock!=null)PoseTick(observedEmote,player.Address,Environment.TickCount64);else if((labPhase>=PerformanceLifecycle.SlotsApplying||PairMode
#if SOUNDTRACK_LAB
 ||danceCheck.Active
#endif
 )&&playing==null&&!hearing){live=blocked=observedEmote;}else Advance(observedEmote);LabTick(Environment.TickCount64,true);
#if SOUNDTRACK_LAB
 TickDanceCheck();
#endif
 MovementTick();BridgeTick();CastTick();
 }catch(Exception e){EndBridge(true);EndCast();RestoreLab("Framework error.");blocked=live;Stop();message=e.Message;}
 }



 // Session-only support history. Callers supply fixed labels and numeric state only.
 // Never forward exception messages, UI status strings or user-supplied names.
 // Keep two nonempty runs, one aggregate per numeric game host. Nothing here
 // retains a sequence, a file watcher, player data, or unbounded event lists.
 sealed class HostEvidence(int id){
 public readonly int Id=id;
 public string Route="no replacement recorded",Upload="not monitored",Check="not run",Test="not run";
 public string Method="none",LastCue="none",FirstIssue="";
 public int Native,Commands,Missing,Confirmed,Retries,Cues;
 public void Issue(string reason,string position){
 if(FirstIssue.Length==0)FirstIssue=$"{reason} | {position} | {Route} | method={Method}";
 }
 public void Cue(string kind,int index,int at,int live){
 string position=$"cue {index} at {Stamp(at)} | live={live}";
 LastCue=kind+" | "+position;
 switch(kind){
 case "cue":Cues++;break;
 case "confirmed":Confirmed++;break;
 case "retry":Retries++;break;
 case "idle":case "recovered":case "one-shot complete":break;
 default:Issue(kind,position);break;
 }
 }
 public void Write(StringBuilder text){
 text.AppendLine($"Host #{Id} | {Route} | native={Native} command={Commands} missing={Missing} | last method={Method}");
 if(FirstIssue.Length!=0)text.AppendLine("  First issue: "+FirstIssue);
 text.AppendLine($"  Soundcheck: {Check} | Individual test: {Test} | Upload: {Upload}");
 text.AppendLine($"  Performance: cues={Cues} locally confirmed={Confirmed} retries={Retries} | Last: {LastCue}");
 }
 }
 sealed class HostRun(int number){
 public readonly int Number=number;
 public readonly Dictionary<int,HostEvidence> Rows=new();
 public void Write(StringBuilder text,bool issuesOnly){
 int issues=Rows.Values.Count(x=>x.FirstIssue.Length!=0);
 text.AppendLine($"Run {Number} | hosts={Rows.Count} with issues={issues} | audience unconfirmed");
 foreach(var row in Rows.Values.OrderByDescending(x=>x.FirstIssue.Length!=0).ThenBy(x=>x.Id))
 if(!issuesOnly||row.FirstIssue.Length!=0)row.Write(text);
 }
 }
 HostRun currentHosts,previousHosts;
 void TrackHost(int id,Action<HostEvidence> update){
 if(id is <1 or >65535)return;
 try{
 lock(history){
 if(currentHosts?.Number!=reportRun){
 previousHosts=currentHosts;
 currentHosts=new HostRun(reportRun);
 }
 var rows=currentHosts.Rows;
 if(!rows.TryGetValue(id,out var row))rows[id]=row=new HostEvidence(id);
 update(row);
 reportRevision++;
 }
 }catch{} // Recording a diagnostic must never change a movement request.
 }
 void HostCue(int id,string kind,int cue,int at,int liveId)=>
 TrackHost(id,row=>row.Cue(kind,cue,at,liveId));
 void HostRequest(int id,string method,bool dispatched){
 TrackHost(id,row=>{
 row.Method=method;
 if(method=="native")row.Native++;
 else if(method=="command")row.Commands++;
 else row.Missing++;
 if(!dispatched)row.Issue(method=="missing command"?method:method+" declined","set "+Stamp(head)+" | "+row.LastCue);
 });
 }
 const int ReportLimit=250;
 readonly Queue<string> history=new();
 long runEpoch=Environment.TickCount64,lastEventTime;
 int reportRun;
 string lastEvent="",reportPreview="",reportStatus="";
 bool detailedEvents,showReport,issuesOnly,confirmClear;
 long reportRevision,previewRevision,eventsDropped;
 bool PreviewStale=>previewRevision!=System.Threading.Interlocked.Read(ref reportRevision);
 void RefreshReport(){
 // Capture the revision first so events arriving during rendering cannot go unnoticed.
 previewRevision=System.Threading.Interlocked.Read(ref reportRevision);
 reportPreview=SupportReport();reportStatus="";confirmClear=false;
 }
 void Diagnostic(string area,string result,bool warning=false,int? at=null){
 try{
 long now=Environment.TickCount64;
 string key=area+" | "+result;
 lock(history){
 if(lastEvent==key&&now-lastEventTime<1000)return;
 lastEvent=key;lastEventTime=now;
 string line=$"Run {reportRun}  +{Stamp((int)Math.Min(int.MaxValue,now-runEpoch))}  set {Stamp(Math.Max(0,at??head))}  {(warning?"WARN":"INFO")}  {key}";
 if(history.Count==ReportLimit){history.Dequeue();eventsDropped++;}
 reportRevision++;
 history.Enqueue(line);
 if(warning)setLog?.Warning("Motif | "+line);
 else setLog?.Information("Motif | "+line);
 }
 }catch{} // A logger failure must never alter playback or rollback.
 }
 void BeginReportRun(){
 lock(history){reportRun++;runEpoch=Environment.TickCount64;lastEvent="";}
 Diagnostic("Run Set",Guided?"Opened Guided":"Opened Studio");
 }
 string SupportReport(){
 var text=new StringBuilder();
 text.AppendLine($"Motif {typeof(Plugin).Assembly.GetName().Version} | Dalamud assembly {typeof(IPluginLog).Assembly.GetName().Version} | Windows {Environment.OSVersion.Version}");
 text.AppendLine($"Captured {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC | {(Guided?"Guided":"Studio")} | Detailed logging {(detailedEvents?"on":"off")}");
 try{
 var versions=pi.InstalledPlugins.Where(x=>x.IsLoaded).ToDictionary(x=>x.InternalName,x=>x.Version);
 foreach(string name in new[]{"Penumbra","Glamourer","MareSempiterne","SimpleHeels","LightlessSync","Proteus"})
 text.AppendLine((name=="MareSempiterne"?"PlayerSync":name)+" | "+(versions.TryGetValue(name,out var version)?version.ToString():"not detected"));
 }catch{text.AppendLine("Plugin versions unavailable");}
 text.AppendLine("Local events only. Listener downloads and playback are unconfirmed.");
 lock(history){
 if(currentHosts!=null){
 text.AppendLine(issuesOnly?"Host summary | issues only | local evidence only":"Host summary | issues first | local evidence only");
 currentHosts.Write(text,issuesOnly);
 previousHosts?.Write(text,issuesOnly);
 }
 text.AppendLine($"Recent events ({history.Count}/{ReportLimit}) | elapsed and set times in mm:ss.mmm");
 if(eventsDropped>0)text.AppendLine($"Earlier events no longer in history: {eventsDropped}");
 foreach(string line in history)text.AppendLine(line);
 }
 return text.ToString();
 }
 void ReportAction(Action action,string success){
 try{action();reportStatus=success;}catch{reportStatus="Could not complete that action. Try copying the preview or saving a file.";}
 }
 void Diagnostics(){
 if(Btn(showReport?"Close diagnostics":"Diagnostics")){
 showReport=!showReport;
 if(showReport)RefreshReport();else{reportPreview="";confirmClear=false;}
 }
 FocusItem("diagnostics");
 if(!showReport)return;
 ImGui.TextWrapped("The preview shows the last two runs with host activity and up to 250 recent events. Ask an observer to confirm playback. Nothing is uploaded automatically.");
 if(ImGui.Checkbox("Show only hosts with issues",ref issuesOnly))RefreshReport();
 if(ImGui.Checkbox("Detailed cue logging for this session",ref detailedEvents))RefreshReport();
 Explain("Include extra emote timing on the next run. Refresh after reproducing the issue.");
 bool stale=PreviewStale;
 Tint(stale?"New activity. Refresh preview to include it.":"Copy and Save use this preview.",stale?Amber:Mint);
 if(Btn("Refresh preview"))RefreshReport();
 JoinRow(190);if(Btn("Copy diagnostic report"))ReportAction(()=>CopyText(reportPreview),"Report copied.");
 JoinRow(170);if(Btn("Save report")){
 string name="Motif-report-"+Guid.NewGuid().ToString("N")+".txt";
 ReportAction(()=>{
 string path=Path.Combine(Path.GetDirectoryName(prefsPath),name);
 using var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
 file.Write(Encoding.UTF8.GetBytes(reportPreview));
 },"Saved in Motif's plugin configuration folder as "+name);
 }
 if(!confirmClear){
 JoinRow(140);if(Btn("Clear history")){confirmClear=true;reportStatus="";}
 }else{
 ImGui.TextWrapped("Clear all session events and both host summaries, including activity since this preview? Saved reports will stay on disk.");
 if(Btn("Keep history"))confirmClear=false;
 JoinRow(170);if(Btn("Confirm clear")){
 lock(history){history.Clear();currentHosts=previousHosts=null;lastEvent="";eventsDropped=0;reportRevision++;}
 RefreshReport();reportStatus="History cleared. Previously saved files are unchanged.";
 }
 }
 ImGui.TextWrapped(reportStatus);
 Box("diagnosticPreview",0,225*s,()=>{ImGui.PushTextWrapPos();ImGui.TextUnformatted(reportPreview);ImGui.PopTextWrapPos();},0x1e1c2b,true);
 ImGui.Separator();
 }
 readonly IPluginLog setLog;
 public Plugin(IDalamudPluginInterface p,ICommandManager c,IObjectTable o,IFramework f,ITextureProvider images,IDataManager data,IPluginLog log){setLog=log;sheets=data; textures=images;
 pi=p;commands=c;objects=o;framework=f;
 var config=p.GetPluginConfigDirectory();
 Vault.Recover(config);
 var protectedStartup=TryUpgradeBackup(config);
 try{if(protectedStartup&&Legacy.Import(config))message="Imported your Encore library and settings.";}catch(Exception e){message="Import incomplete. Original files preserved. "+e.Message;}home=Path.Combine(config,"Music");Directory.CreateDirectory(home);
 settings=Path.Combine(Path.GetDirectoryName(home),"assignments.json");
 LoadProfile();if(!protectedStartup)profileNotice+=" "+backupNote;InitLab();c.AddHandler("/motif",new CommandInfo((_,args)=>{
 if(args.Trim().Equals("live",StringComparison.OrdinalIgnoreCase)&&CanMinimizeSet)MinimizeSet();
 else if(string.IsNullOrWhiteSpace(args)&&visible&&!miniSet&&!miniStudio){visible=false;FinishStudioFrame();}
 else Show();
 }){HelpMessage="Open or close Motif. Use /motif live during a set for the mini player."});
 p.UiBuilder.Draw+=Draw;p.UiBuilder.OpenMainUi+=Show;p.UiBuilder.OpenConfigUi+=ShowSettings;f.Update+=Tick;
 }
 // Reserve a new staging file exclusively. A previous draft may be the only
 // surviving copy. Keep the staged bytes if replacing the live file fails.
 static void SaveProfileFile(string path,string json){
 var temp=path+".tmp";
 if(File.Exists(temp))throw new IOException(RecoveryNotice(path));
 Vault.WriteNew(temp,json);
 File.Move(temp,path,true);
 }
 static string RecoveryNotice(string path)=>$"Unfinished save in {Path.GetFileName(path)}.tmp. Back up the profile, preserve the draft separately and reload Motif before saving. ";
 bool assignmentsLocked,prefsLocked;
 string profileNotice="";
 void LoadProfile(){
 prefsPath=Path.Combine(Path.GetDirectoryName(home),"browser.json");
 // Unknown performance links must protect music even when the list cannot be read.
 try{
 var saved=JsonSerializer.Deserialize<List<Mix>>(File.ReadAllText(settings));
 if(saved==null||saved.Any(m=>m==null||m.Audio==null||m.Name==null))throw new JsonException();
 mixes=saved;
 }catch(FileNotFoundException){}
 catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){
 assignmentsLocked=true;
 profileNotice="Restore assignments.json and reload Motif to unlock performance saves and permanent music deletion. ";
 }
 try{
 prefs=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(prefsPath))??throw new JsonException();
 announceUpdate=prefs.SeenRelease!=PluginVersion;
 }catch(FileNotFoundException){}
 catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){
 prefsLocked=true;
 if(e is JsonException){
 // Preserve one exact copy across repeated launches before permitting writes.
 try{
 var backup=prefsPath+".invalid-backup";
 if(!File.Exists(backup))File.Copy(prefsPath,backup);
 prefsLocked=!File.ReadAllBytes(backup).SequenceEqual(File.ReadAllBytes(prefsPath));
 }catch(Exception err) when(err is IOException or UnauthorizedAccessException){}
 }
 profileNotice+=prefsLocked?"Cannot read browser.json. Settings are temporary until repaired and reloaded.":"Using defaults. Original preferences preserved in browser.json.invalid-backup.";
 }
 if(File.Exists(settings+".tmp")){assignmentsLocked=true;profileNotice+=RecoveryNotice(settings);}
 if(File.Exists(prefsPath+".tmp")){prefsLocked=true;profileNotice+=RecoveryNotice(prefsPath);}
 if(!File.Exists(prefsPath)){prefs.SeenRelease=PluginVersion;prefs.TourId=-2;}
 prefs.SongEdits??=new();prefs.Root??="";prefs.Hidden??=[];prefs.Favorites??=[];prefs.Exclusions??=[];prefs.Removed??=[];
 prefs.DanceVariations??=[];
 prefs.PoseSharingSets??=[];prefs.ChatCueSets??=[];
 prefs.Hidden.RemoveAll(x=>x==null);prefs.Removed.RemoveAll(x=>x==null);prefs.Exclusions.RemoveWhere(x=>x?.Pack==null);prefs.Favorites.Remove(null);
 prefs.Volume=float.IsFinite(prefs.Volume)?Math.Clamp(prefs.Volume,0,1):.65f;
 prefs.MiniOpacity=Math.Clamp(prefs.MiniOpacity,30,100);
 ReadBook();ReadSets();LoadLinks();master=prefs.Volume;root=prefs.Root;all=prefs.All;
 }
 // Share the title-bar close behavior so a running set keeps playing.
 void FinishStudioFrame(){
 if(!visible&&page==10&&work!=null&&hearing){visible=true;MinimizeSet();}if(!visible){runSetup=false;EndCast();if(!Listening)LeaveLive();RestoreLab("Window closed.");ReleaseItem();CancelTest();EndSetAudio();}if(!visible&&preview&&queue==null&&!(free&&playing?.Id==0))Stop();
 }
 void ShowSettings(){
 visible=true;
 // Navigating away from Run Set restores its temporary settings and stops playback.
 if(backupJob!=null||reloadNeeded||runSetup||PerformanceBusy)return;
 RestoreSetWindow();miniStudio=false;Go(5);
 }
 void Show(){if(backupJob!=null||reloadNeeded){visible=true;return;}if(!visible&&page==6)NextGreeting();RestoreSetWindow();miniStudio=false;visible=true;Tracks();if(packs.Count==0&&scan==null)Scan();}
 
 void Save(){if(assignmentsLocked)throw new IOException(profileNotice);RefreshChoices();SaveProfileFile(settings,JsonSerializer.Serialize(mixes));}

 void LoadTrack(string file){length=0;source=file.Trim().Trim('"');if(!Path.IsPathFullyQualified(source)||source.StartsWith(@"\\"))throw new Exception("Use a local drive path.");length=Sound.Length(source);start=0;end=length/1000f;message="";}
 readonly ConcurrentDictionary<string,Tag> tags=new(StringComparer.OrdinalIgnoreCase);
 Task indexing;string sort="Newest";bool favOnly;string perfSearch="",custom="";
 void Tracks(){
 tracks=Directory.GetFiles(home,"*",SearchOption.AllDirectories).Where(x=>!prefs.Removed.Contains(x,StringComparer.OrdinalIgnoreCase)&&Management.AudioFile(x)).OrderByDescending(File.GetCreationTimeUtc).ToArray();
 var files=tracks.Concat(book.Lists.SelectMany(p=>p.Items).Select(Resolve).Where(f=>f!=null&&File.Exists(f))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();string cache=Path.Combine(Path.GetDirectoryName(home),"Covers");
 if(files.Any(f=>!tags.ContainsKey(f)))indexing=(indexing??Task.CompletedTask).ContinueWith(_=>{foreach(var file in files)tags.GetOrAdd(file,f=>Tag.Read(f,cache));},TaskScheduler.Default);
 }
 SongEdit SongDetails(string file)=>file==null?null:prefs?.SongEdits?.GetValueOrDefault(file);
 string Song(string file)=>SongDetails(file)?.Title is {Length:>0} title?title:tags.TryGetValue(file,out var tag)?tag.Title:Path.GetFileNameWithoutExtension(file);
 string SongArtist(string file)=>SongDetails(file)?.Artist is {Length:>0} artist?artist:tags.GetValueOrDefault(file)?.Artist??"";
 string SongAlbum(string file)=>SongDetails(file)?.Album is {Length:>0} album?album:tags.GetValueOrDefault(file)?.Album??"";
 string editingSong,editSongTitle="",editArtist="",editAlbum="",editSongNotes="",songError="";
 void EditSong(string file){
 var saved=SongDetails(file)??new();
 editingSong=file;editSongTitle=saved.Title??"";editArtist=saved.Artist??"";editAlbum=saved.Album??"";editSongNotes=saved.Notes??"";songError="";
 }
 void SaveSong(){
 if(prefsLocked){songError="Preferences are read-only. Check recovery in Settings.";return;}
 var file=editingSong;var old=SongDetails(file);
 var value=new SongEdit(editSongTitle.Trim(),editArtist.Trim(),editAlbum.Trim(),editSongNotes.Trim());
 if(value==new SongEdit())prefs.SongEdits.Remove(file);else prefs.SongEdits[file]=value;
 try{SavePrefs();editingSong=null;message="Song details saved.";}
 catch(Exception e){if(old==null)prefs.SongEdits.Remove(file);else prefs.SongEdits[file]=old;songError=e.Message;}
 }
 void SongEditor(){
 var file=editingSong;var tag=tags.GetValueOrDefault(file);
 if(Btn("< Back to Music Library")){editingSong=null;return;}
 Gap();Title(Fit(Song(file),W/1.2f),1.2f);Tint(Fit(Path.GetFileName(file),W));
 ImGui.TextWrapped("Changes stay in Motif. Leave a field blank to use the original metadata.");
 void Field(string name,string hint,ref string value){
 Gap();Tint(name,Violet);ImGui.SetNextItemWidth(-1);ImGui.InputTextWithHint("##song"+name,hint??"",ref value,240);
 }
 Field("Title",tag?.Title??Path.GetFileNameWithoutExtension(file),ref editSongTitle);
 Field("Artist",tag?.Artist,ref editArtist);Field("Album",tag?.Album,ref editAlbum);
 Gap();Tint("Song notes",Violet);
 ImGui.InputTextMultiline("##songNotes",ref editSongNotes,2048,new V(-1,115*s));
 if(songError!="")Tint(Fit(songError,W),Amber);
 if(MainButton("Save changes")){SaveSong();return;}
 JoinRow(95);if(Btn("Cancel"))editingSong=null;
 JoinRow(175);if(Btn("Reset metadata"))editSongTitle=editArtist=editAlbum="";
 }

 static string Clock(float sec)=>$"{(int)sec/60}:{(int)sec%60:00}";
 string SortField(string f,bool artist){var value=artist?SongArtist(f):SongAlbum(f);return string.IsNullOrWhiteSpace(value)?"\uffff":value;}
 IEnumerable<string> Visible(){
 var files=tracks.Where(f=>(!favOnly||prefs.Favorites.Contains(f))&&(librarySearch==""||Has(Song(f),librarySearch)||Has(Path.GetFileName(f),librarySearch)||Has(SongArtist(f)+" "+SongAlbum(f)+" "+SongDetails(f)?.Notes,librarySearch)));
 return sort switch{"Title"=>files.OrderBy(Song),"Artist"=>files.OrderBy(f=>SortField(f,true),StringComparer.CurrentCultureIgnoreCase).ThenBy(Song),"Album"=>files.OrderBy(f=>SortField(f,false),StringComparer.CurrentCultureIgnoreCase).ThenBy(f=>tags.GetValueOrDefault(f)?.Number is >0?tags.GetValueOrDefault(f).Number:int.MaxValue).ThenBy(Song),"Duration"=>files.OrderBy(f=>tags.GetValueOrDefault(f)?.Ms??0),_=>files};
 }
 void Art(float w,float h,string file){
 if(textures!=null&&file!=null&&tags.TryGetValue(file,out var info)&&info.Art!=""){
 var image=textures.GetFromFile(info.Art).GetWrapOrDefault();
 if(image!=null){float crop=Math.Min(1,h/w*(float)image.Width/image.Height);ImGui.Image(image.Handle,new V(w,h),new V(0,(1-crop)/2),new V(1,(1+crop)/2));return;}
 }
 Cover(w,h,file==null?0:Seed(file));
 }
 static string Hash(string path){using var f=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(f));}
 // Compare length before hashing to avoid reading every track during import. A unique directory
 // lets two different recordings keep the same filename.
 static string Store(string dir,string file,out bool duplicate){
 duplicate=false;
 if(Path.GetFullPath(file).StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)){duplicate=true;return Path.GetFullPath(file);}
 long bytes=new FileInfo(file).Length;string hash=null;
 foreach(var old in Directory.EnumerateFiles(dir,"*",SearchOption.AllDirectories)){
 // Readers are chosen by extension. A matching cache or backup file cannot stand in for audio.
 if(!string.Equals(Path.GetExtension(old),Path.GetExtension(file),StringComparison.OrdinalIgnoreCase)||new FileInfo(old).Length!=bytes)continue;
 hash??=Hash(file);
 if(hash==Hash(old)){duplicate=true;return old;}
 }
 var folder=Directory.CreateDirectory(Path.Combine(dir,Guid.NewGuid().ToString("N")));
 var target=Path.Combine(folder.FullName,Path.GetFileName(file));File.Copy(file,target);return target;
 }
 string CopyTrack(){
 var result=Store(home,source,out var existing);
 if(prefs.Removed.RemoveAll(x=>Management.SameFile(x,result))>0)SavePrefs();
 return result;
 }
 Task<(List<string> files,int dup,int failed)> import;
 static readonly (string Title,double Root,int Seconds)[] Originals=[
 ("Velvet Afterglow",110,48),("Tidal Light",98,36),("Cherry Static",130.81,32),
 ("Midnight Circuit",123.47,40),("Lavender Sky",146.83,52),("Golden Hour",87.31,28)];
 // Private set wire v2: index, timeline ms, flags (pause/silence/discontinuity), then 250 ms mono PCM.
 // The publisher renders a separate mono mix so local mute and volume never change a broadcast.
 // The framework publishes one immutable clock snapshot. A new epoch invalidates the old cursor.
 sealed class SetFeed(Mix[] tracks,int end,int from):IDisposable{
 public sealed record State(int At,bool Paused,int Epoch,long Seen,int Emote=0,int Rate=0,int Loop=0,int Length=0);
 public volatile float Gain=1;
 public volatile State Clock=new(from,false,0,Environment.TickCount64);
 public void Update(int at,bool pause,bool seek=false,int emote=0,int rate=0,int loop=0,int length=0){
 var before=Clock;
 Clock=new(at,pause,before.Epoch+(seek||before.Paused!=pause?1:0),Environment.TickCount64,emote,rate,loop,length);
 }
 readonly float[] scratch=new float[11025];
 int index=-1,cursor=-1,epoch=-1;
 Score reader;ISampleProvider mono;
 public void Dispose(){reader?.Dispose();reader=null;mono=null;index=-1;}
 void Open(int i,int offset){
 Dispose();reader=new Score(tracks[i],false,offset/1000d);
 mono=reader;
 if(mono.WaveFormat.Channels==2)mono=new StereoToMonoSampleProvider(mono);
 if(mono.WaveFormat.SampleRate!=44100)mono=new WdlResamplingSampleProvider(mono,44100);
 index=i;
 }
 public void Render(byte[] packet,int number){
 var c=Clock;
 if(Environment.TickCount64-c.Seen>3500)throw new IOException("Set clock stopped.");
 bool reset=c.Epoch!=epoch||Math.Abs((long)cursor-c.At)>160;
 if(reset){Dispose();cursor=c.At;epoch=c.Epoch;}
 int at=cursor;
 Array.Clear(packet);BinaryPrimitives.WriteInt32LittleEndian(packet,number);
 BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(4),at);
 int written=0;
 if(!c.Paused){
 int start=0;
 for(int i=0;i<tracks.Length&&written<scratch.Length;i++){
 int stop=start+tracks[i].Length;
 if(stop>at&&start-at<250){
 int n=(int)Math.Round(Math.Min(250,stop-at)*44.1)-written;
 if(index!=i)Open(i,Math.Max(0,at-start));
 int got=0;
 while(got<n){int read=mono.Read(scratch,got,n-got);if(read<=0)break;got+=read;}
 float tx=Math.Clamp(Gain,0,1);
 for(int j=0;j<got;j++)BinaryPrimitives.WriteInt16LittleEndian(packet.AsSpan(12+2*(written+j)),(short)(Math.Clamp(scratch[j]*tx,-1f,1f)*32767));
 written+=n;
 }
 start=stop;
 }
 cursor=(int)Math.Min(end,at+250L);
 }
 int flags=(c.Paused?1:written==0?2:0)|(reset?4:0);
 BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(8),flags);
 if(packet.Length>=22074){
 BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(22062),c.Emote);
 BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(22066),c.Rate);
 BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(22070),c.At);
 if(packet.Length==22082){
 BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(22074),c.Loop);
 BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(22078),c.Length);
 }
 }
 }
 }
 // One connection owns a room or listens to it. Frame lengths depend on the negotiated format.
 // Read the entire packet before decoding. TCP reads may split the header or the PCM payload.
 sealed class AirRoom{
 public readonly TaskCompletionSource<SetFeed> SetStart=new(TaskCreationOptions.RunContinuationsAsynchronously);
 public volatile bool SetFormat;
 public volatile int Position,Flags;
 async Task PublishSet(CancellationToken ct){
 using var feed=await SetStart.Task.WaitAsync(ct);
 var packet=new byte[WithPosition?22082:WithSync?22074:Size+8];long due=Environment.TickCount64;
 for(int n=0;;n++){
 long wait=due-Environment.TickCount64;
 if(wait>0)await Task.Delay((int)wait,ct);
 if(wait< -1500)throw new IOException("Broadcast fell behind. Local playback continues.");
 ct.ThrowIfCancellationRequested();feed.Render(packet,n);
 Count=Math.Max(0,int.Parse(await Post("audio",owner,packet,ct))-1);
 due+=250;
 }
 }
 public const int Size=22054;
 public readonly BufferedWaveProvider Buffer=new(new WaveFormat(44100,16,1)){BufferDuration=TimeSpan.FromSeconds(2)};
 public volatile string Status="Connecting...",Code="";
 public volatile int Count,Index=-1;
 public volatile bool Ready,Done,Failed;
 public readonly bool Host;
 public readonly TaskCompletionSource<int> Start=new(TaskCreationOptions.RunContinuationsAsynchronously);
 readonly CancellationTokenSource cancel=new();
 readonly HttpClient http;
 string owner;
 static bool Key(string k)=>k.Length==32&&k.All(c=>char.IsAsciiHexDigit(c)&&!char.IsUpper(c));
 public static bool Endpoint(string x)=>Uri.TryCreate(x,UriKind.Absolute,out var u)&&u.UserInfo==""&&u.AbsolutePath=="/"&&u.Query==""&&u.Fragment==""&&(u.Scheme=="https"||u.Scheme=="http"&&u.Host=="127.0.0.1");
 public sealed record Sample(int Emote,int Rate,int Head,int Audio,int Flags,long Received,int Loop=0,int Length=0);
 public volatile Sample Latest;
 public volatile bool WithSync,WithPosition;
 readonly bool positionCapable;
 readonly bool capable;
 public AirRoom(string url,string key,bool host,bool set=false,bool sync=false,bool diagnostics=true,bool position=false,bool supportPosition=true){
 positionCapable=supportPosition;WithPosition=host&&sync&&set&&position;
 capable=diagnostics;WithSync=set&&host&&sync;SetFormat=set;
 if(!Endpoint(url))throw new ArgumentException("Use an HTTPS relay origin or http://127.0.0.1:17871.");
 if(!Key(key))throw new ArgumentException("Enter a 32-character host key or room code.");
 Host=host;
 http=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){BaseAddress=new Uri(url),Timeout=TimeSpan.FromSeconds(6)};
 _=Task.Run(()=>Run(key));
 }
 volatile bool leaving;
 public void Leave(){leaving=true;cancel.Cancel();}
 async Task<HttpResponseMessage> Send(string path,string key,byte[] body,CancellationToken ct){
 using var req=new HttpRequestMessage(body==null?HttpMethod.Get:HttpMethod.Post,path);
 if(capable&&body==null)req.Headers.Add("X-Motif-Sync","3");
 if(capable&&positionCapable&&body==null)req.Headers.Add("X-Motif-Position","1");
 req.Headers.Authorization=new("Bearer",key);
 if(body!=null)req.Content=new ByteArrayContent(body);
 var reply=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,ct).ConfigureAwait(false);
 if(!reply.IsSuccessStatusCode){var code=(int)reply.StatusCode;reply.Dispose();throw new IOException(code==403||code==404?"Check the host key or room code.":"Relay refused request ("+code+").");}
 return reply;
 }
 async Task<string> Post(string path,string key,byte[] body,CancellationToken ct){
 using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(6000);
 using var r=await Send(path,key,body,deadline.Token);
 await r.Content.LoadIntoBufferAsync(128,deadline.Token);
 return await r.Content.ReadAsStringAsync(deadline.Token);
 }
 // The demo clock uses 250 ms frames. Reject stale audio before sending it.
 internal static int UploadDelay(long elapsed,int frame){
 long left=frame*250L-elapsed;
 if(left< -1200)throw new IOException("Upload fell behind. Try a closer relay.");
 return (int)Math.Max(0L,left);
 }
 async Task Publish(CancellationToken ct){
 int song=await Start.Task.WaitAsync(ct);
 var pcm=OriginalPCM(song);var frame=new byte[Size];
 long zero=Environment.TickCount64;
 for(int i=0;i<Originals[song].Seconds*4;i++){
 int delay=UploadDelay(Environment.TickCount64-zero,i);
 if(delay>0)await Task.Delay(delay,ct);
 BinaryPrimitives.WriteInt32LittleEndian(frame,i);
 Array.Copy(pcm,(i%32)*22050,frame,4,22050);
 Count=int.Parse(await Post("audio",owner,frame,ct))-1;
 }
 await Post("end",owner,[],ct);owner=null;
 }
 async Task Read(System.IO.Stream input,CancellationToken ct){
 var frame=new byte[WithPosition?22082:WithSync?22074:SetFormat?Size+8:Size];
 while(true){
 using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(Index<0?315000:8000);
 int n=await input.ReadAsync(frame.AsMemory(),deadline.Token);
 if(n==0)return;
 await input.ReadExactlyAsync(frame.AsMemory(n),deadline.Token);
 int at=BinaryPrimitives.ReadInt32LittleEndian(frame);
 if(at<0||at>=(SetFormat?115200:240)||Index>=0&&at!=Index+1)throw new IOException("Invalid audio sequence.");
 if(SetFormat){
 int position=BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(4)),flags=BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(8));
 if(position<0||flags<0||flags>7)throw new IOException("Invalid set timing.");
 if(WithSync){
 int id=BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(22062)),rate=BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(22066)),head=BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(22070));
 if((uint)id>65535||(uint)rate>10000||head<0)throw new IOException("Invalid sync sample.");
 int loop=WithPosition?BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(22074)):0;
 int length=WithPosition?BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(22078)):0;
 if(!ValidLoop(loop,length))throw new IOException("Invalid loop timing.");
 Latest=new(id,rate,head,position,flags,Environment.TickCount64,loop,length);
 }
 // Reject incomplete timing data before a reset can discard valid audio.
 if((flags&4)!=0||Buffer.BufferedBytes>66150)Buffer.ClearBuffer();
 if(!Host&&(flags&1)==0)Buffer.AddSamples(frame,12,22050);
 Flags=flags;Position=position;Index=at;
 Status=(flags&1)!=0?"Paused":(flags&2)!=0?"No music":Host?"Broadcasting":"Listening";
 continue;
 }
 if(Buffer.BufferedBytes>110250)Buffer.ClearBuffer();
 Buffer.AddSamples(frame,4,22050);Index=at;Status=Host?"Broadcasting":"Listening";
 }
 }
 async Task Run(string key){
 var ct=cancel.Token;
 try{
 if(Host){
 var result=await Post(WithPosition?"create-position":WithSync?"create-sync":SetFormat?"create-set":"create",key,[],ct);
 if(result.Length!=64||!Key(result[..32])||!Key(result[32..]))throw new IOException("Invalid room response.");
 key=result[..32];owner=result[32..];
 }
 using var r=await Send("listen",key,null,ct);
 var format=r.Headers.TryGetValues("X-Motif-Format",out var formats)?formats.Single():"1";
 if(format is not ("1" or "2" or "3" or "4")||Host&&(WithPosition!=(format=="4")||WithSync!=(format is "3" or "4")))throw new IOException("Unsupported relay format.");
 WithPosition=format=="4";WithSync=WithPosition||format=="3";
 bool v2=WithSync||format=="2";
 if(Host&&SetFormat!=v2)throw new IOException("Update the Motif relay before broadcasting a set.");
 SetFormat=v2;
 using var input=await r.Content.ReadAsStreamAsync(ct);
 Code=key;Status=Host?"Share the invite, then start the demo.":"Connected. Waiting for music.";Ready=true;
 var read=Read(input,ct);
 if(Host){
 var pub=SetFormat?PublishSet(ct):Publish(ct);
 var first=await Task.WhenAny(read,pub);
 try{await first;if(first==pub)await read;}
 finally{cancel.Cancel();try{await Task.WhenAll(pub,read);}catch when(first.IsFaulted||first==read){}}
 }else await read;
 Status=Index<0?"Room closed.":"Stream ended.";
 }catch(Exception)when(leaving){Status="Disconnected.";}
 catch(Exception ex){Failed=true;Status=ex is IOException?ex.Message:"Connection lost. Check the relay address and try again.";}
 finally{Ready=false;Done=true;cancel.Cancel();
 if(owner!=null)try{await Post("end",owner,[],CancellationToken.None);}catch{}
 http.Dispose();}
 }
 }
 AirRoom air;
 NAudio.CoreAudioApi.MMDevice audienceEndpoint;
 WasapiOut speaker;
 VolumeWaveProvider16 airGain;
 string relayUrl="http://127.0.0.1:17871",hostKey="",invite="",airNote="";
 int originalChoice;
 bool Listening=>air is {Host:false};
 void LiveVolume(string key,float size){
 if(Btn(muted?"Unmute##"+key:"Mute##"+key)){muted=!muted;Volume();}
 Same();ImGui.SetNextItemWidth(size);VolumeControl("##"+key);
 }
 void AudienceBar(bool mini){
 if(!Listening)return;
 var room=air;
 Tint("MOTIF LIVE    /    "+room.Status,Mint);
 if(room.Index>=0){Same();Text(Stamp(room.SetFormat?room.Position:(room.Index+1)*250));}
 if(followDance&&Btn("Stop following speed##mini"))StopComparison();
 LiveVolume("audience",mini?-1:Math.Min(W*.43f,310*s));
 if(!mini)Same();
 if(mini){if(Btn("Open Motif"))Show();}
 else if(Btn("Mini player"))visible=false;
 Same();if(Btn("Leave room##audience"))LeaveLive();
 }
 void AudienceWindow(){
 s=Math.Max(.7f,ImGui.GetFontSize()/17f);
 ImGui.SetNextWindowBgAlpha(Math.Clamp(prefs.MiniOpacity,30,100)/100f);
 ImGui.SetNextWindowSizeConstraints(Pt(390,0),Pt(390,420));
 bool open=true;
 bool draw=ImGui.Begin("Motif   /   Audience###MotifAudience",ref open,(prefs.LockMini?ImGuiWindowFlags.NoMove:ImGuiWindowFlags.None)|ImGuiWindowFlags.AlwaysAutoResize|ImGuiWindowFlags.NoCollapse);
 try{if(draw&&open)AudienceBar(true);}finally{ImGui.End();}
 if(!open)LeaveLive();
 }
 float broadcastLevel=1;
 void OutputLevel(){
 float pct=100*broadcastLevel;
 ImGui.SetNextItemWidth(240*s);
 if(ImGui.SliderFloat("##broadcastLevel",ref pct,0,100,"Broadcast level %.0f%%",ImGuiSliderFlags.AlwaysClamp)){
 broadcastLevel=pct/100;
 if(feed!=null)feed.Gain=broadcastLevel;
 }
 Explain("Changes audio sent to everyone. Your own Volume and Mute stay local.");
 }
 
 void LeaveLive(){
 StopComparison();
 var room=air;air=null;room?.Leave();var old=speaker;var endpoint=audienceEndpoint;audienceEndpoint=null;speaker=null;airGain=null;
 try{old?.Dispose();}finally{endpoint?.Dispose();}
 }
 void LiveTick(){
 var a=air;if(a==null)return;
 if(compareActor!=0)try{WatchTick(a);}catch{StopComparison();}
 if(a.Failed){airNote=a.Status;LeaveLive();return;}
 try{
 if(speaker==null&&(a.Buffer.BufferedBytes>=(a.SetFormat?22050:44100)||a.Done&&a.Buffer.BufferedBytes>0)){
 speaker=OpenAudio(StandardAudio,true);airGain=new VolumeWaveProvider16(a.Buffer){Volume=Level(master,muted)};speaker.Init(airGain);speaker.Play();
 }
 if(speaker!=null&&speaker.PlaybackState==PlaybackState.Stopped){airNote="Playback device stopped.";LeaveLive();return;}
 if(a.Done&&a.Buffer.BufferedBytes==0&&Environment.TickCount64>drainAt){airNote=a.Status;LeaveLive();}
 else if(!a.Done||a.Buffer.BufferedBytes!=0)drainAt=Environment.TickCount64+300;
 }catch{airNote="Audio output failed. Check your Windows playback device.";LeaveLive();}
 }
 long drainAt;
 AirRoom cast;
 SetFeed feed;
 bool broadcast,permission,shareTiming,sharePosition;
 string castNote="";
 void EndCast(){
 var old=cast;cast=null;feed=null;sharePosition=shareTiming=broadcast=permission=false;castNote="";old?.Leave();
 }
 void CastTick(bool seek=false){
 if(cast==null)return;
 if(cast.Done||cast.Failed){
 bool active=feed!=null;EndCast();
 castNote=active?"Broadcast disconnected. Local playback continues.":"Room unavailable. Check the relay and host key.";
 if(!active)broadcast=true;
 return;
 }
 if(feed==null)return;
 if(!hearing||sequence==null||sequence.Rehearsal){EndCast();return;}
 bool confirmed=cast.WithSync&&!sequence.Suspended&&!sequence.Stopped&&sequence.Expected>0&&sequence.Expected==live;
 int loop=0,length=0;
 if(confirmed&&cast.WithPosition&&!paused&&objects?.LocalPlayer is {} performer)
 LoopClock(performer.Address,live,out loop,out length);
 feed.Update(head,paused,seek,confirmed?live:0,confirmed&&!sequence.SpeedBlocked?(int)Math.Round(sequence.Speed.Value(head)*10):0,loop,length);
 }
 bool compatChoice,compatConsent;
 string compatNote="";
 // One bridge belongs to one opted-in run. Last is a whole percent. Due is a monotonic deadline.
 // The tag contains the full pose and can reach existing pairs outside the audio room.
 sealed class Bridge{
 public ulong Actor;
 public int Last=100;
 public long Due;
 public int Updates;
 }
 Bridge bridge;
 static int PoseSpeed(string raw){
 using var doc=JsonDocument.Parse(raw);
 if(doc.RootElement.ValueKind!=JsonValueKind.Object)throw new InvalidDataException();
 if(!doc.RootElement.TryGetProperty("AnimationSpeedMultiplier",out var speed)||speed.ValueKind==JsonValueKind.Null)return 100;
 return checked((int)Math.Round(speed.GetDouble()*100));
 }
 static bool ExternalSpeed(string tag){
 if(string.IsNullOrWhiteSpace(tag))return false;
 try{
 if(tag.Length>1048576)return true;
 using var input=new MemoryStream(Convert.FromBase64String(tag));
 using var zip=new System.IO.Compression.GZipStream(input,System.IO.Compression.CompressionMode.Decompress);
 using var output=new MemoryStream();
 byte[] chunk=new byte[4096];
 for(int n;(n=zip.Read(chunk,0,chunk.Length))>0;){
 if(output.Length+n>1048576)return true;
 output.Write(chunk,0,n);
 }
 return PoseSpeed(Encoding.UTF8.GetString(output.ToArray()))!=100;
 }catch{return true;}
 }
 long nextTagCheck;
 bool remoteOverride;
 bool HasRemoteOverride(int index){
 if(Environment.TickCount64<nextTagCheck)return remoteOverride;
 nextTagCheck=Environment.TickCount64+200;
 try{
 var get=pi.GetIpcSubscriber<int,string,string>("SimpleHeels.GetTag");
 return remoteOverride=get.HasFunction&&ExternalSpeed(get.InvokeFunc(index,"LivePose_v2"));
 }catch{return remoteOverride=true;}
 }
 static int StepPercent(float percent)=>Math.Clamp((int)Math.Round(percent),0,200);
 static bool DueForPose(Bridge b,int value,long now)=>value!=b.Last&&(now>=b.Due||value==0||b.Last==0);
 string ReadPose()=>pi.GetIpcSubscriber<ushort,string>("LivePose.GetPose").InvokeFunc(0);
 bool CanBridge(){
 try{
 return objects.LocalPlayer?.ObjectIndex==0&&pi.InstalledPlugins.Any(x=>x.IsLoaded&&x.InternalName=="SimpleHeels")&&
 pi.GetIpcSubscriber<int,string,string,object>("SimpleHeels.SetTag").HasAction&&
 pi.GetIpcSubscriber<int,string,string>("SimpleHeels.GetTag").HasFunction&&PoseSpeed(ReadPose())==100;
 }catch{return false;}
 }
 void WritePose(Bridge b,int goal){
#if MOTIF_FIXTURES
 if(testPose!=null){testPose(goal);b.Last=goal;return;}
#endif
 if(objects.LocalPlayer?.GameObjectId!=b.Actor||objects.LocalPlayer.ObjectIndex!=0)throw new InvalidOperationException();
 string raw=ReadPose();
 int actual=PoseSpeed(raw);
 if(actual!=100&&actual!=b.Last)throw new InvalidOperationException();
 if(actual!=goal){
 if(!commands.ProcessCommand("/heels livepose speed "+goal+" silent"))throw new InvalidOperationException();
 b.Last=goal;
 raw=ReadPose();
 if(PoseSpeed(raw)!=goal)throw new InvalidOperationException();
 }
 var payload=PosePayload(raw)??throw new InvalidDataException();
 var get=pi.GetIpcSubscriber<int,string,string>("SimpleHeels.GetTag");
 if(get.InvokeFunc(0,"LivePose_v2")!=payload){
 pi.GetIpcSubscriber<int,string,string,object>("SimpleHeels.SetTag").InvokeAction(0,"LivePose_v2",payload);
 if(get.InvokeFunc(0,"LivePose_v2")!=payload)throw new InvalidOperationException();
 b.Updates++;
 }
 b.Last=goal;
 }
 // Detach before restoring so teardown cannot send twice. An unavailable actor or a competing
 // override can prevent restoration. Keep the manual recovery message visible in that case.
 void EndBridge(bool problem=false){
 var b=bridge;bridge=null;
 if(b==null)return;
 try{if(b.Last!=100)WritePose(b,100);}
 catch{problem=true;}
 compatNote=problem?"LivePose stopped. Check speed and reset to 100 in Heels.":"";
 if(problem){feedback=compatNote;message=compatNote;}
 }
 // Coalesce ramp changes between publications. On pause or lost cue ownership restore normal speed
 // without waiting for the next publication deadline.
 void BridgeTick(){
 var b=bridge;if(b==null)return;
 var run=sequence;
 if(!hearing||run==null||run.Rehearsal||!run.Compatible||run.Stopped||!visible||page!=10){EndBridge();return;}
 long now=Environment.TickCount64;
 bool idle=paused||run.Suspended||run.SpeedBlocked||run.Expected<=0||run.Expected!=live;
 int goal=idle?100:StepPercent(run.Speed.Value(head));
 if(!idle&&b.Last==goal&&goal!=100&&now>=b.Due){
 try{
 int actual=PoseSpeed(ReadPose());
 if(actual==goal){b.Due=now+500;return;}
 if(actual!=100)throw new InvalidOperationException();
 }catch{run.SpeedBlocked=true;EndBridge(true);return;}
 }else if(!(idle&&b.Last!=100)&&!DueForPose(b,goal,now))return;
 try{
 WritePose(b,goal);b.Due=now+500;
 }catch{run.SpeedBlocked=true;EndBridge(true);}
 }
 static readonly string[] ModeTips=[
 "Local\nHear your library music on this PC. Motif sends no audio or speed changes.\nNearby players may still see your game emotes.",
 "Compatible Sync\nUse Simple Heels and LivePose to share speed and your full pose with connected pairs.\nViewers need no Motif room. Set up shared audio separately.",
 "Motif Live\nInvite listeners with Motif to a private room for streamed audio.\nThey can follow your timing if you enable it. No automatic pose sharing.",
 "Hybrid\nStream audio to Motif Live listeners and share your pose and speed with compatible pairs.\nPairs outside the room may also receive your full pose."];
 static readonly string[] ModeLabels=["Local","Compatible Sync","Motif Live","Hybrid"];
 static readonly string[] ModeHelp=[
 "Play music on this PC. Motif shares no timing or audio.",
 "Share speed with compatible paired viewers. No room or audience copy of Motif required. Music stays local.",
 "Invite listeners to a private room for music and optional dance timing.",
 "Share speed with compatible pairs and host a Motif Live room for music and optional timing."];
 int ModeCount=>prefs.ShowMotifLive?ModeLabels.Length:2;
 int RunMode=>(compatChoice?1:0)+(broadcast?2:0);
 void ChooseRunMode(int mode){
 if(mode<0||mode>=ModeCount||mode==RunMode||cast!=null)return;
 if((mode&2)==0)EndCast();
 broadcast=(mode&2)!=0;compatChoice=(mode&1)!=0;compatConsent=permission=false;
 }
 void CompatibilitySetup(){
 Tint("SHARING    /    Performance mode",Mint);FocusItem("runShare");
 if(cast==null){
 ImGui.SetNextItemWidth(Math.Min(W,440*s));
 bool modeOpen=ImGui.BeginCombo("##performanceMode",ModeLabels[RunMode]);
 if(!modeOpen)Explain(ModeTips[RunMode]);
 if(modeOpen){
 try{for(int i=0;i<ModeCount;i++){
 if(ImGui.Selectable(ModeLabels[i],i==RunMode))ChooseRunMode(i);
 Explain(ModeTips[i]);
 if(i==RunMode)ImGui.SetItemDefaultFocus();
 }}finally{ImGui.EndCombo();}
 }
 }else{
 Tint(ModeLabels[RunMode],Mint);Explain(ModeTips[RunMode]);Same();
 if(Btn("Close room and change mode")){EndCast();compatChoice=compatConsent=false;return;}
 }
 ImGui.TextWrapped(ModeHelp[RunMode]);
 Explain(ModeTips[RunMode]);
 if(Btn("Check PlayerSync target"))playerSyncResult=CheckPlayerSync();
 if(playerSyncResult!=null)ImGui.TextWrapped(playerSyncResult);
 if(compatChoice){
 ImGui.TextWrapped("Start at normal speed with Simple Heels and LivePose. ALL connected pairs may receive your full pose and speed, even outside this room. Ramps update up to twice per second.");
 ImGui.Checkbox("Allow automatic pose sharing for this set run",ref compatConsent);
 }
 
 }
 void BroadcastSetup(){
 
 if(!broadcast)return;
 if(Listening){Tint("Leave the audience room before hosting.",Amber);if(Btn("Leave room##host"))LeaveLive();return;}
 Tint("PRIVATE BROADCAST",Mint);OutputLevel();
 ImGui.TextWrapped("Anyone with the room code can hear the set. Your volume and mute affect only you. Rehearsal stays local.");
 if(cast==null){
 ImGui.Checkbox("Share dance timing (0.7.3 relay)",ref shareTiming);
 if(shareTiming){
 ImGui.TextWrapped("Listeners receive emote ID, planned speed and set time.");
 ImGui.Checkbox("Share loop position and duration (0.7.3.3 relay)",ref sharePosition);
 }else sharePosition=false;
 ImGui.InputText("Relay address##set",ref relayUrl,220);
 ImGui.InputText("Host key##set",ref hostKey,40,ImGuiInputTextFlags.Password);
 if(work.NoSong)Tint("Dance only / Listeners receive no music.",Mint);else ImGui.Checkbox("I have permission to broadcast these tracks",ref permission);
 if((permission||work.NoSong)&&Btn("Create broadcast room")){
 try{castNote="";cast=new AirRoom(relayUrl.Trim(),hostKey.Trim(),true,true,shareTiming,position:sharePosition);}
 catch(Exception ex){castNote=ex.Message;}
 }
 if(castNote!="")ImGui.TextWrapped(castNote.Replace("%","%%"));
 }else if(cast.Ready){
 if(Btn("Copy room code"))CopyText(cast.Code);
 Same();Tint("Ready. Share the code, then perform.",Mint);
 }else Tint("Connecting to relay...");
 }
 void CastBar(){
 if(bridge is {} b){
 Tint($"LivePose   {b.Last}%   /   {b.Updates} updates",Mint);
 Same();if(Btn("Stop sharing pose")){EndBridge();if(sequence!=null)sequence.Compatible=false;}
 }else if(compatNote!="")Tint(compatNote,Amber);
 if(feed!=null&&cast!=null){
 Tint("ON AIR   /   "+cast.Count+" listening",Mint);Same();
 if(Btn("Copy code"))CopyText(cast.Code);
 Same();if(Btn("End broadcast")){EndCast();return;}
 if(W>700*s)Same();OutputLevel();
 }else if(castNote!=""&&hearing)ImGui.TextWrapped(castNote);
 }
 void LivePage(){
 Title("Motif Live");Tint("PRIVATE AUDIO   /   Experimental",Mint);
 ImGui.TextWrapped("Tune in with a room code or host a demo. To share your own show, open Motif Sets and choose Run set. Music keeps playing as you browse.");
 Gap();
 if(air==null){
 Text("Relay address");ImGui.SetNextItemWidth(-1);ImGui.InputText("##relay",ref relayUrl,220);FocusItem("relay");
 Tint("127.0.0.1 is for a relay running on this PC only.");
 Gap();ImGui.Separator();Text("Performer's host key   /   Keep private");
 ImGui.InputText("##hostKey",ref hostKey,40,ImGuiInputTextFlags.Password);
 if(MainButton("Create demo room"))ConnectLive(true);FocusItem("host");
 Gap();ImGui.Separator();Text("Audience room code");
 ImGui.InputText("##invite",ref invite,40,ImGuiInputTextFlags.Password);
 if(MainButton("Watch & Listen"))ConnectLive(false);FocusItem("join");
 if(airNote!="")Text(airNote);
 return;
 }
 var a=air;Text(a.Status);
 if(a.Host&&a.Ready){
 if(Btn("Copy room code"))CopyText(a.Code);
 Same();Tint("Share only with invited listeners.");
 if(!a.Start.Task.IsCompleted){
 if(ImGui.BeginCombo("Demo",Originals[originalChoice].Title)){
 for(int i=0;i<Originals.Length;i++)if(ImGui.Selectable(Originals[i].Title,i==originalChoice))originalChoice=i;
 ImGui.EndCombo();}
 if(MainButton("Broadcast demo"))a.Start.TrySetResult(originalChoice);
 }else Text("Listeners   "+Math.Max(0,a.Count));
 }
 if(a.Index>=0)Text(a.SetFormat?"Set position   "+Stamp(a.Position):"Received through "+Stamp((a.Index+1)*250));
 if(a.WithSync&&!a.Host)CompareDance(a);
 else if(!a.Host&&a.Ready&&a.SetFormat)ImGui.TextWrapped("Audio only. For sync, the host must enable Share dance timing before creating the room and use a compatible relay.");
 LiveVolume("roomVol",Math.Min(310*s,W-110*s));
 if(Btn(a.Host?"End broadcast":"Leave room"))LeaveLive();
 }
 nint compareActor;
 ulong comparedId;
 bool followDance,alignDance;
 AirRoom.Sample lastLoop;
 int priorGap,corrections;
 long cooldown;
 string phaseNote="";
 void ClearPhase(){
 alignDance=false;lastLoop=null;priorGap=corrections=0;cooldown=0;phaseNote="";
 }
 // Compare each received sample once. Reusing it every game frame would turn one late packet
 // into multiple votes for a correction. LoopGap takes the shortest distance across wraparound.
 void MatchLoop(AirRoom.Sample sample,nint address){
 if(ReferenceEquals(lastLoop,sample))return;
 long now=FollowerTime();
 if(lastLoop==null||lastLoop.Emote!=sample.Emote||lastLoop.Length!=sample.Length||sample.Received-lastLoop.Received>600||(sample.Flags&4)!=0)priorGap=0;
 lastLoop=sample;
 if(sample.Length==0||now-sample.Received>400){phaseNote="Waiting for performer loop";priorGap=0;return;}
 string issue=FollowerClock(address,sample.Emote,out int local,out int length);
 if(issue!=""||length!=sample.Length){phaseNote=issue!=""?issue:"Loop lengths differ. Check dance mods.";priorGap=0;return;}
 int goal=(sample.Loop+(int)((now-sample.Received)*sample.Rate/1000))%length;
 int gap=LoopGap(goal,local,length);
 phaseNote=$"Loop gap {gap:+0;-0;0} ms / Corrections {corrections}";
 if(alignDance&&now>=cooldown&&NeedsCorrection(gap,priorGap)){
 if(FollowerClock(address,sample.Emote,out _,out int actual,goal,length)==""&&actual==length){
 corrections++;cooldown=now+1500;
 }
 priorGap=0;
 }else priorGap=gap;
 }

 int followRetries;
 static int WatchAction(float current,Applied old)=>old==null?(Owned(current,1f)?0:-1):RateAction(current,old.Last,old.Previous);
 string followNote="";
 sealed record Applied(uint Slot,ushort Line,int Emote,float Previous,float Last);
 Applied applied;
 static bool CanFollow(AirRoom.Sample m,long now,int id)=>m!=null&&now-m.Received is >=0 and <=1200&&(m.Flags&1)==0&&id>0&&id==m.Emote&&m.Rate is >=250 and <=2000;
 static bool CanRestore(Applied a,int id,ushort line,float current)=>a!=null&&a.Emote==id&&a.Line==line&&Owned(current,a.Last);
 unsafe void ReleaseWatch(){
 var old=applied;applied=null;
 if(old==null||objects.SearchById(comparedId) is not Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter t||t.Address!=compareActor||t.Address==objects.LocalPlayer?.Address)return;
 var actor=(Character*)t.Address;
 ref var seq=ref TimelineFor(actor);
 if(old.Slot>=Math.Min(seq.TimelineIds.Length,seq.TimelineSpeeds.Length))return;
 if(CanRestore(old,actor->EmoteController.EmoteId,seq.GetSlotTimeline(old.Slot),seq.GetSlotSpeed(old.Slot)))seq.SetSlotSpeed(old.Slot,old.Previous);
 }
 void StopComparison(){
 ClearPhase();nextTagCheck=0;remoteOverride=false;followDance=false;followNote="";
 try{ReleaseWatch();}finally{compareActor=0;comparedId=0;}
 }
 // Viewer-side writes require the same selected actor, emote and matching timeline slot.
 // Yield when LivePose owns the speed so the two multipliers do not compound.
 bool SamePerformer(ulong id,nint address,nint self)=>
 id==comparedId&&address==compareActor&&address!=self&&address!=0;
 unsafe void WatchTick(AirRoom room){
 if(room.Done||room.Failed||objects.LocalPlayer is not {} self||self.TargetObject is not Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter t||!SamePerformer(t.GameObjectId,t.Address,self.Address)){StopComparison();return;}
 if(!followDance)return;
 var actor=(Character*)t.Address;
 int id=actor->EmoteController.EmoteId;
 var m=room.Latest;
 followNote="Waiting for matching dance and fresh timing.";
 bool fresh=CanFollow(m,Environment.TickCount64,id);
 if(!fresh){priorGap=0;phaseNote="";}
 if(!fresh||!TryTimelineRow((uint)id,out var row)){ReleaseWatch();return;}
 ref var seq=ref TimelineFor(actor);
 int count=Math.Min(14,Math.Min(seq.TimelineIds.Length,seq.TimelineSpeeds.Length));
 for(uint i=0;i<count;i++){
 var line=seq.GetSlotTimeline(i);
 if(line==0)continue;
 foreach(var action in row.ActionTimeline){
 if(action.RowId!=line)continue;
 if(applied!=null&&(applied.Slot!=i||applied.Line!=line||applied.Emote!=id))ReleaseWatch();
 if(HasRemoteOverride(t.ObjectIndex)){
 ReleaseWatch();followNote="Slot control paused / LivePose speed or unreadable tag";
 if(room.WithPosition)MatchLoop(m,t.Address);
 return;}
 float current=seq.GetSlotSpeed(i),goal=m.Rate/1000f;
 int decision=WatchAction(current,applied);
 if(decision<0){
 ClearPhase();applied=null;followDance=false;followNote="Speed changed externally. Following stopped.";return;}
 if(room.WithPosition)MatchLoop(m,t.Address);
 if(decision==1)followRetries++;
 followNote=followRetries==0?"Following speed on this client.":$"Following / Normal speed resets: {followRetries}";
 if(Owned(current,goal))return;
 var before=applied?.Previous??current;
 applied=new(i,line,id,before,goal);
 seq.SetSlotSpeed(i,goal);
 if(Owned(goal,before))applied=null;
 return;
 }}
 ReleaseWatch();
 }

 unsafe void CompareDance(AirRoom room){
 Tint(followDance?"SYNC   /   Following":"SYNC CHECK   /   Read only",Mint);
 var m=room.Latest;
 if(objects.LocalPlayer?.TargetObject is not Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter t||t.Address==0||t.Address==objects.LocalPlayer.Address){
 StopComparison();Text("Target the performer to compare speed.");return;}
 if(compareActor!=t.Address||comparedId!=t.GameObjectId){
 StopComparison();
 if(Btn("Compare current target")){compareActor=t.Address;comparedId=t.GameObjectId;}
 ImGui.TextWrapped("Choose the consenting performer. Motif cannot verify their identity.");
 return;}
 if(Btn("Stop comparing")){StopComparison();return;}
 if(Btn(followDance?"Stop following speed###watchSpeed":"Follow performer animation speed###watchSpeed")){
 ClearPhase();followDance=!followDance;followRetries=0;
 followNote=followDance?"Checking animation slot...":"Following off.";
 if(!followDance)ReleaseWatch();
 }
 ImGui.TextWrapped("Keep the performer targeted. Only your view changes. Changing targets stops following.");
 if(followNote!="")Text(followNote);
 if(!room.WithPosition)Text("Speed only / No loop timing shared");
 else if(followDance){
 if(ImGui.Checkbox("Correct loop drift (experimental)",ref alignDance))priorGap=0;
 if(phaseNote!="")Text(phaseNote);
 }
 if(m==null||Environment.TickCount64-m.Received>1200){Text("Waiting for fresh timing...");return;}
 if((m.Flags&1)!=0){Text("Paused");return;}
 Text($"Set {Stamp(m.Head)}   /   Audio packet {Stamp(m.Audio)}");
 if(m.Emote==0){Text("Waiting for a confirmed dance.");return;}
 var actor=(Character*)t.Address;
 var id=actor->EmoteController.EmoteId;
 Text($"Emote   sent {m.Emote}   /   seen {id}");
 if(id!=m.Emote){Tint("Different emote or transition",Amber);return;}
 if(m.Rate==0){Text("Speed unavailable.");return;}
 Text($"Planned speed   {m.Rate/10f:0.#}%");
 if(!TryTimelineRow((uint)id,out var row)){Text("Unknown emote.");return;}
 ref var seq=ref TimelineFor(actor);
 int count=Math.Min(14,Math.Min(seq.TimelineIds.Length,seq.TimelineSpeeds.Length));
 for(uint i=0;i<count;i++){
 var line=seq.GetSlotTimeline(i);
 if(line==0)continue;
 foreach(var action in row.ActionTimeline){
 if(action.RowId!=line)continue;
 float seen=seq.GetSlotSpeed(i)*100;
 if(!float.IsFinite(seen))continue;
 Text($"Slot snapshot   {seen:0.#}%   /   Gap {seen-m.Rate/10f:+0.0;-0.0;0} points");
 return;
 }}
 Text("No matching timeline slot.");
 }
 void ConnectLive(bool host){
 try{airNote="";air=new AirRoom(relayUrl.Trim(),(host?hostKey:invite).Trim(),host);}
 catch(Exception e){airNote=e.Message;}
 }
 static byte[] OriginalPCM(int i){
 const int rate=44100;
 var (_,root,seconds)=Originals[i];
 int[] notes=[0,7,12,15,10,7,5,3,0,3,7,10,12,7,5,3],bassNotes=[0,-2,-5,-3];
 // Port of the prototype's eight-second Web Audio loop.
 var pcm=new byte[8*rate*2];
 for(int j=0;j<8*rate;j++){
 double t=j/(double)rate,a=t%.5,u=t%2;
 int k=(int)(t*2);
 double freq=root*Math.Pow(2,notes[(k+i*2)%16]/12.0);
 double melody=(Math.Sin(Math.Tau*freq*2*a)+.35*Math.Sin(Math.Tau*freq*4*a))*Math.Exp(-5*a)*Math.Min(1,100*a)*.13;
 double bass=Math.Sin(Math.Tau*root*Math.Pow(2,bassNotes[(int)(t/2)]/12.0)*u)*Math.Exp(-u*1.25)*.1;
 double kick=Math.Sin(Math.Tau*(49*a+1.9*(1-Math.Exp(-30*a))))*Math.Exp(-a*17)*.17;
 double value=(melody+bass+kick)*Math.Min(1,Math.Min(t,8-t)*80);
 System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*j,2),(short)Math.Round(value*32767));
 }
 return pcm;}
 static void RenderOriginal(int i,string file){const int rate=44100;var pcm=OriginalPCM(i);int seconds=Originals[i].Seconds;
 using var writer=new WaveFileWriter(file,new WaveFormat(rate,16,1));
 for(int remaining=seconds;remaining>0;remaining-=8){
 int samples=Math.Min(8,remaining)*rate;
 if(remaining<8)for(int n=0;n<rate/80;n++){
 var tail=pcm.AsSpan(2*(samples-1-n),2);
 var v=System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(tail);
 System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(tail,(short)(v*n/(rate/80)));
 }
 writer.Write(pcm,0,samples*2);
 }
 }
 bool demoImport;
 static string StoreOriginal(string dir,string file,int expectedMs,out bool reused){
 if(Sound.Length(file)!=expectedMs)throw new IOException("Invalid demo duration.");
 return Store(dir,file,out reused);
 }
 void AddOriginals(){
 if(import!=null)return;
 string dir=home;
 demoImport=true;message="Preparing six Motif Originals...";
 import=Task.Run(()=>{
 List<string> paths=new();int dup=0,failed=0;
 string temp=Path.Combine(Path.GetTempPath(),"Motif-"+Guid.NewGuid().ToString("N"));
 for(int i=0;i<Originals.Length;i++){
 string file=Path.Combine(temp,"Motif Originals - "+Originals[i].Title+".wav");
 try{
 Directory.CreateDirectory(temp);RenderOriginal(i,file);
 var path=StoreOriginal(dir,file,Originals[i].Seconds*1000,out bool reused);if(reused)dup++;paths.Add(path);
 }catch{failed++;}finally{try{File.Delete(file);}catch{}}
 }
 try{Directory.Delete(temp);}catch{}
 return (paths,dup,failed);
 });
 }

 // The import job owns file I/O only. Return paths and counts to the UI instead of mutating its lists.
 void Import(List<string> files){
 if(import!=null)return;
 string dir=home;
 import=Task.Run(()=>{
 int dup=0,failed=0;List<string> paths=new();
 foreach(string file in files)try{Sound.Length(file);var p=Store(dir,file,out var exists);if(exists)dup++;paths.Add(p);}catch{failed++;}
 return (paths,dup,failed);
 });
 }
 // Consume the completed job once. Rebuilding the library while files are still being copied
 // can present incomplete tracks or duplicate notifications.
 void FinishImport(){
 if(import==null||!import.IsCompleted)return;
 var task=import;import=null;var result=task.GetAwaiter().GetResult();
 var restored=result.files.ToHashSet(StringComparer.OrdinalIgnoreCase);
 if(prefs.Removed.RemoveAll(restored.Contains)>0)SavePrefs();Tracks();
 message=$"Imported {result.files.Count-result.dup}   /   Reused {result.dup}   /   Failed {result.failed}";if(demoImport){demoImport=false;message="Motif Originals   /   "+message;if(result.files.Count>0){favOnly=false;librarySearch="Motif Originals";}}
 }

 void SetMix(Mix m,bool active){
 Stop();blocked=live;
 if(active)mixes=mixes.Select(x=>x.Id==m.Id?x with{Disabled=true}:x).ToList();
 mixes.RemoveAll(x=>x.Id==m.Id&&x.Audio==m.Audio&&x.Name==m.Name&&x.Label==m.Label);
 mixes.Add(m with{Disabled=!active});Save();
 }
 string removing,purging;
 void DismissTrack(string file){
 if(queue==null&&Management.SameFile(playing?.Audio,file)&&preview){blocked=live;Stop();}
 if(Management.SameFile(recent?.Audio,file))recent=null;
 }
 bool MusicDeletionLocked=>assignmentsLocked||bookError!=""||setError!=""||File.Exists(settings+".tmp");
 void ManageRemoved(){
 if(!ImGui.CollapsingHeader($"Removed music ({prefs.Removed.Count})###removed"))return;
 Tint("Restore a track or delete an unused Motif copy.");
 int i=0;
 foreach(var file in prefs.Removed.ToArray()){
 ImGui.PushID(i++);try{
 int uses=Management.Uses(mixes,file)+ListUses(file)+SetUses(file);
 Text(Fit(Song(file),W));
 if(Btn("Restore")){prefs.Removed.Remove(file);SavePrefs();Tracks();purging=null;break;}
 Same();if(MusicDeletionLocked||queue!=null&&queue.Order.Any(x=>Management.SameFile(Resolve(x),file))){Tint("Protected by playback or library data");}else if(uses>0){Tint($"Used by {uses} performance, playlist or set link(s)",Mint);}
 else if(!File.Exists(file)){Tint("File missing");}
 else if(purging!=file){if(Btn("Delete copy"))purging=file;}
 else{
 if(Btn("Permanently delete copy")){
 if(!routineFile.Unchanged(setsPath)||!playlistFile.Unchanged(listPath)){message="Check for changed or unfinished saves and reload Motif before deleting music.";purging=null;break;}
 DismissTrack(file);Management.DeleteCopy(home,file,mixes);prefs.SongEdits.Remove(file);
 prefs.Removed.Remove(file);SavePrefs();Tracks();purging=null;break;}
 Same();if(Btn("Cancel"))purging=null;
 }
 ImGui.Separator();
 }finally{ImGui.PopID();}
 }
 }
 void ManageHidden(){
 if(!ImGui.CollapsingHeader($"Hidden categories and options ({prefs.Exclusions.Count})###exclusions"))return;
 int i=0;
 foreach(var h in prefs.Exclusions.OrderBy(x=>x.Pack).ThenBy(x=>x.Group).ToArray()){
 if(ImGui.SmallButton("Restore##category"+i++)){prefs.Exclusions.Remove(h);SavePrefs();cached=null;InvalidateLibrary();Reset();break;}
 Same();var path=h.Pack+" / "+h.Group+(h.Option==null?"":" / "+h.Option);
 Text(Fit(path,W));if(ImGui.IsItemHovered())ImGui.SetTooltip(path.Replace("%","%%"));
 }
 }
 void ChooseModsFolder(bool accepted,string folder){
 if(!accepted||string.IsNullOrWhiteSpace(folder))return;
 if(!Path.IsPathFullyQualified(folder)||!Directory.Exists(folder)){message="That folder is unavailable. Choose an existing mods folder.";return;}
 root=Path.GetFullPath(folder);
 message="Folder selected. Choose Save and scan to index it.";
 }
 bool askNewSet,quickChoice;
 bool DirtySet=>work!=null&&(work!=baseline||workName!=baseline.Name||workNotes!=baseline.Notes);
 bool CreateSetDraft(bool discard=false){
 if(setError!=""){message=setError;return false;}
 if(!discard&&DirtySet){askNewSet=true;return false;}
 if(floatingBlock!=null)CloseFloat();
 Go(10);
 if(quickChoice){OpenSet(null);BeginQuick();}
 else OpenSet(Routine.New("Untitled set"));
 quickChoice=askNewSet=false;return true;
 }
 bool CreateChoice(string label,string help,int icon){
 var p=ImGui.GetCursorScreenPos();
 float w=Math.Max(354*s,ImGui.CalcTextSize("Arrange music, dances and speed changes.").X+66*s);
 bool hit=ImGui.Button("##create"+icon,new V(w,62*s));
 var d=ImGui.GetWindowDrawList();
 d.AddText(p+Pt(50,9),U(White),label);
 d.AddText(p+Pt(50,33),U(Muted),help);
 if(icon==0){
 d.AddRectFilled(p+Pt(12,20),p+Pt(37,25),U(Mint),2*s);
 d.AddRectFilled(p+Pt(12,30),p+Pt(22,40),U(Violet),2*s);
 d.AddRectFilled(p+Pt(24,30),p+Pt(37,40),U(Violet),2*s);
 }else if(icon==1)d.AddTriangleFilled(p+Pt(17,19),p+Pt(36,31),p+Pt(17,43),U(Violet));
 else if(icon==3){
 d.AddTriangleFilled(p+Pt(26,14),p+Pt(13,33),p+Pt(29,33),U(Mint));
 d.AddTriangleFilled(p+Pt(22,28),p+Pt(38,28),p+Pt(19,49),U(Mint));
 }else for(int j=0;j<3;j++)d.AddRectFilled(p+Pt(13,21+8*j),p+Pt(36,25+8*j),U(j==0?Mint:Violet),2*s);
 return hit;
 }
 void CreateMenu(){
 if(askNewSet){
 Tint("You have unsaved set changes.",Amber);
 bool allow=ConfirmSilent("create");if(allow||!PendingWarning("create")&&Btn("Save and create")){StoreSet(confirmed:allow,action:"create");if(!DirtySet&&CreateSetDraft())ImGui.CloseCurrentPopup();else message=feedback;}
 if(Btn("Discard and create")&&CreateSetDraft(true))ImGui.CloseCurrentPopup();
 if(Btn("Keep editing")){quickChoice=askNewSet=false;Go(10);ImGui.CloseCurrentPopup();}
 return;
 }
 if(CreateChoice("New Motif Set","Arrange music, dances and speed changes.",0)){if(CreateSetDraft())ImGui.CloseCurrentPopup();return;}
 if(CreateChoice("Quick Motif Set","Generate dances for music or a live DJ.",3)){
 quickChoice=true;if(CreateSetDraft())ImGui.CloseCurrentPopup();return;}
 if(CreateChoice("New Performance","Pair one movement with a song.",1)){Reset();edit=null;Go(0);if(packs.Count==0)Scan();ImGui.CloseCurrentPopup();return;}
 if(CreateChoice("New Playlist","Queue music and dance freely.",2)){listName="";OpenList(null);ImGui.CloseCurrentPopup();}
 }
 static string WizardGuide(int step)=>step switch{
 0=>"Choose Standard emotes for a game action or Mod packs to select your active Penumbra option and animation.",
 1=>"Choose file opens a song on your computer. For music already in Motif, click Play to listen or Use to select it for this performance.",
 2=>"Drag the violet handles to choose the music section. Loop (s) is the length of one dance cycle. Preview dance lets you hear where the music restarts.",
 _=>"Check the emote ID and listen with Preview loop. Save performance links the music to this emote. If another link is active for it, Motif switches that link off."
 };
 void VolumeControl(string key){
 float percent=master*100;
 if(ImGui.SliderFloat(key,ref percent,0,100,"Volume %.0f%%",ImGuiSliderFlags.AlwaysClamp)){master=percent/100;Volume();}
 Explain("Volume for all Motif audio on this computer.");
 if(ImGui.IsItemDeactivatedAfterEdit())SavePrefs();
 }

 void LabPreference(){
 ImGui.Separator();Accent("Advanced");
 bool show=prefs.ShowMovementLab;
 if(ImGui.Checkbox("Show Movement Lab",ref show)){
 prefs.ShowMovementLab=show;
 try{SavePrefs();}catch(Exception ex){prefs.ShowMovementLab=!show;message="Could not save Movement Lab preference. "+ex.Message;}
 }
 FocusItem("labPref");
 ImGui.TextWrapped("Adds experimental tests and sync diagnostics to the sidebar. Emote Replacements and dance trimming work without it.");
 bool showLive=prefs.ShowMotifLive;
 if(ImGui.Checkbox("Show Motif Live",ref showLive)){
 prefs.ShowMotifLive=showLive;
 try{SavePrefs();}catch(Exception ex){prefs.ShowMotifLive=!showLive;message="Could not save Motif Live preference. "+ex.Message;}
 if(!prefs.ShowMotifLive){EndCast();LeaveLive();}
 }
 ImGui.TextWrapped("Experimental relay rooms for streaming audio. Turning this off leaves the room and hides Live and Hybrid in Run Set. PlayerSync works independently.");
 }
 // Saved library only. Never include relay secrets, caches, or live redirect tickets.
 internal static class Vault {
 internal static readonly string[] Files=["sets.json","playlists.json","movements.json","assignments.json","browser.json"];
 internal record Item(string Name,long Bytes,string Digest);
 internal record Manifest(int Format,string Version,DateTime Created,string MusicRoot,Item[] Items);
 internal record Change(string Name,string Digest,[property:System.Text.Json.Serialization.JsonRequired]bool Existed,string OriginalDigest=null);
 const long MetaLimit=64L<<20,SongLimit=4L<<30,TotalLimit=128L<<30;
 static bool Audio(string name)=>Management.AudioFile(name);
 internal static string Folder(string root)=>Path.Combine(root,"Backups");
 static void Plain(string path){
 if((Plugin.ReadAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked files and folders are unsupported.");
 }
 static string Target(string root,string name){
 if(Files.Contains(name))return Path.Combine(root,name);
 if(!name.StartsWith("Music/",StringComparison.Ordinal)||!Audio(name)||name.Length>1024)throw new InvalidDataException("Unexpected backup item.");
 var path=root;
 foreach(var segment in name.Split('/')){
 if(segment.Length==0||segment.EndsWith('.')||segment.EndsWith(' ')||segment.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
 System.Text.RegularExpressions.Regex.IsMatch(segment,@"^(con|prn|aux|nul|com[0-9]|lpt[0-9])\s*(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
 throw new InvalidDataException("Invalid backup path.");
 path=Path.Combine(path,segment);
 if(File.Exists(path)||Directory.Exists(path))Plain(path);
 }
 return path;
 }
 static string Digest(Stream source,Stream dest,long expected){
 using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
 var buffer=new byte[81920];int n;
 while((n=source.Read(buffer,0,buffer.Length))!=0){
 if((expected-=n)<0)throw new InvalidDataException("Oversized file.");
 hash.AppendData(buffer,0,n);dest.Write(buffer,0,n);
 }
 if(expected!=0)throw new InvalidDataException("Incomplete file.");
 return Convert.ToHexString(hash.GetHashAndReset());
 }
 static string Fingerprint(string file){
 Plain(file);using var input=File.OpenRead(file);return Convert.ToHexString(SHA256.HashData(input));
 }
 static IEnumerable<string> Sources(string root,bool songs){
 foreach(var name in Files){
 var file=Path.Combine(root,name);
 try{Plain(file);}catch(FileNotFoundException){continue;}
 yield return name;
 }
 var music=Path.Combine(root,"Music");
 if(!songs||!Directory.Exists(music))yield break;
 Plain(music);
 foreach(var path in Directory.EnumerateFiles(music,"*",new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=false}))
 if(Audio(path))yield return Path.GetRelativePath(root,path).Replace('\\','/');
 }
 internal static void WriteNew(string file,string text){
 using var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None);
 output.Write(Encoding.UTF8.GetBytes(text));output.Flush(true);
 }
 internal static byte[] EncodeManifest(Manifest manifest){
 var bytes=JsonSerializer.SerializeToUtf8Bytes(manifest);
 if(bytes.Length>16<<20)throw new IOException("Backup index too large.");
 return bytes;
 }
 internal static string Create(string root,string folder,string kind,string version,bool songs=false){
 Directory.CreateDirectory(folder);Plain(folder);
 var now=DateTime.UtcNow;
 string path=Path.Combine(folder,$"Motif-{kind}-{now:yyyyMMdd-HHmmss-fffffff}-v{version}-{Guid.NewGuid():N}.zip");
 var tmp=path+".partial";var items=new List<Item>();long remaining=TotalLimit;
 try{
 using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
 using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true)){
 foreach(var name in Sources(root,songs)){
 using var input=File.OpenRead(Target(root,name));var size=input.Length;
 if(items.Count>=50000||size>(Audio(name)?SongLimit:MetaLimit)||(remaining-=size)<0)throw new IOException("Backup exceeds size limits.");
 using var output=zip.CreateEntry(name,Audio(name)?CompressionLevel.NoCompression:CompressionLevel.Fastest).Open();
 items.Add(new(name,size,Digest(input,output,size)));
 }
 if(items.Count==0)throw new IOException("No saved files to back up yet.");
 var manifest=new Manifest(1,version,now,Path.Combine(root,"Music"),items.ToArray());
 var bytes=EncodeManifest(manifest);
 using var index=zip.CreateEntry("manifest.json").Open();index.Write(bytes);
 }
 stream.Flush(true);
 }
 // Verify before publishing or retiring an older recovery point.
 Inspect(tmp,root,true);
 File.Move(tmp,path);return path;
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 internal static void Upgrade(string root,string version){
 var dir=Folder(root);Directory.CreateDirectory(dir);Plain(dir);
 var marker=Path.Combine(dir,"last-version.txt");
 if(File.Exists(marker)&&File.ReadAllText(marker)==version)return;
 if(Sources(root,false).Any())Create(root,dir,"Auto",version);
 var tmp=marker+"."+Guid.NewGuid().ToString("N");WriteNew(tmp,version);File.Move(tmp,marker,true);
 foreach(var old in Directory.GetFiles(dir,"Motif-Auto-*.zip").Where(x=>System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(x),@"^Motif-Auto-\d{8}-\d{6}-\d{7}-v[\d.]+-[0-9a-f]{32}\.zip$")).OrderByDescending(x=>x,StringComparer.Ordinal).Skip(5)){
 try{Plain(old);File.Delete(old);}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 }
 static Manifest Index(ZipArchive zip,string root){
 var entry=zip.GetEntry("manifest.json")??throw new InvalidDataException("Missing Motif manifest.");
 if(entry.Length>16<<20)throw new InvalidDataException("Index too large.");
 using var stream=entry.Open();using var bytes=new MemoryStream();Digest(stream,bytes,entry.Length);
 var m=JsonSerializer.Deserialize<Manifest>(bytes.ToArray());
 if(m?.Format!=1||!Version.TryParse(m.Version,out _)||m.Items==null||m.Items.Length is <1 or >50000||zip.Entries.Count!=m.Items.Length+1||!Path.IsPathFullyQualified(m.MusicRoot))throw new InvalidDataException("Unsupported backup format.");
 var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);long remaining=TotalLimit;
 foreach(var item in m.Items){
 if(string.IsNullOrEmpty(item?.Name))throw new InvalidDataException("Missing backup item name.");
 Target(root,item.Name);
 if(!names.Add(item.Name)||item.Bytes<0||item.Bytes>(Audio(item.Name)?SongLimit:MetaLimit)||(remaining-=item.Bytes)<0||zip.GetEntry(item.Name)?.Length!=item.Bytes)
 throw new InvalidDataException("Invalid or duplicate backup entry.");
 }
 return m;
 }
 internal static Manifest Inspect(string path,string root,bool verify=false){
 using var zip=ZipFile.OpenRead(path);var m=Index(zip,root);
 if(verify)foreach(var item in m.Items){
 using var input=zip.GetEntry(item.Name).Open();
 if(Digest(input,Stream.Null,item.Bytes)!=item.Digest)throw new InvalidDataException("Backup checksum mismatch.");
 }
 return m;
 }

 internal static void Prepare(string stage,string name,string oldHome,string root){
 string text=File.ReadAllText(stage);
 string Local(string file){
 if(string.IsNullOrEmpty(file))throw new InvalidDataException("Missing song path.");
 var prefix=Path.TrimEndingDirectorySeparator(oldHome.Replace('/','\\'))+"\\";
 if(!file.Replace('/','\\').StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return file;
 return Target(root,"Music/"+file[prefix.Length..].Replace('\\','/'));
 }
 bool moved=!string.Equals(oldHome,Path.Combine(root,"Music"),StringComparison.OrdinalIgnoreCase);
 switch(name){
 case "sets.json":SetCatalog.Parse(text);break;
 case "playlists.json":Book.Parse(text);break;
 case "movements.json":ParseLinks(text);break;
 case "assignments.json":
 var mixes=JsonSerializer.Deserialize<List<Mix>>(text);
 if(mixes==null||mixes.Any(m=>m?.Name==null||string.IsNullOrWhiteSpace(m.Audio)))throw new InvalidDataException("Invalid performance assignments.");
 if(moved)File.WriteAllText(stage,JsonSerializer.Serialize(mixes.Select(m=>m with{Audio=Local(m.Audio)})));
 break;
 case "browser.json":
 var prefs=JsonSerializer.Deserialize<Preferences>(text)??throw new InvalidDataException("Invalid preferences.");
 if(moved){
 prefs.SongEdits=(prefs.SongEdits??new()).ToDictionary(x=>Local(x.Key),x=>x.Value);
 prefs.Favorites=(prefs.Favorites??[]).Where(x=>x!=null).Select(Local).ToHashSet();
 prefs.Removed=(prefs.Removed??[]).Where(x=>x!=null).Select(Local).ToList();
 File.WriteAllText(stage,JsonSerializer.Serialize(prefs));
 }
 break;
 default:throw new InvalidDataException("Unsupported backup metadata.");
 }
 }
 internal static bool Pending(string root)=>Directory.Exists(Path.Combine(Folder(root),"RestorePending"));
 // A directory rename publishes the rollback journal before the first replacement.
 // After a crash we reverse only writes that still match the staged bytes.
 internal static void Recover(string root){
 var pending=Path.Combine(Folder(root),"RestorePending");
 if(!Directory.Exists(pending))return;
 Plain(Folder(root));Plain(pending);
 var changes=JsonSerializer.Deserialize<Change[]>(File.ReadAllText(Path.Combine(pending,"changes.json")))??throw new IOException("Invalid recovery journal.");
 // Validate every affected file before undoing any of them. Recheck each
 // destination immediately before its write so a retry respects newer edits.
 var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 for(int i=0;i<changes.Length;i++){
 var item=changes[i];
 if(string.IsNullOrEmpty(item?.Name)||!names.Add(item.Name)||item.Digest?.Length!=64||!item.Digest.All(Uri.IsHexDigit))
 throw new InvalidDataException("Invalid recovery entry. Preserve the pending backup.");
 Target(root,item.Name);
 }
 void Undo(bool commit){
 for(int i=changes.Length-1;i>=0;i--){
 if(File.Exists(Path.Combine(pending,"new-"+i)))continue;
 var item=changes[i];var dest=Target(root,item.Name);
 var old=Path.Combine(pending,"old-"+i);
 if(!item.Existed&&File.Exists(old))throw new IOException("Unexpected recovery copy. Preserve the pending backup for "+item.Name);
 var saved=item.Existed?Fingerprint(old):null;
 // Older journals do not contain original digests.
 if(item.OriginalDigest!=null&&item.OriginalDigest!=saved)throw new IOException("Recovery copy changed. Preserve the pending backup for "+item.Name);
 if(File.Exists(dest)){
 var digest=Fingerprint(dest);
 if(digest==saved)continue;
 if(digest!=item.Digest)throw new IOException("Restore paused. Preserve the changed file "+item.Name+" before recovery.");
 }
 if(!commit)continue;
 if(item.Existed){
 var copy=Path.Combine(pending,"undo-"+i);File.Copy(old,copy,true);File.Move(copy,dest,true);
 }else File.Delete(dest);
 }
 }
 Undo(false);
 Undo(true);
 Retire(pending);
 }
 static void Retire(string path){
 var done=path+"-"+Guid.NewGuid().ToString("N");Directory.Move(path,done);
 try{Directory.Delete(done,true);}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 internal static void Restore(string root,string path,Manifest selected){
 var dir=Folder(root);Directory.CreateDirectory(dir);Plain(dir);
 if(Pending(root))throw new IOException("Finish pending recovery first.");
 var stage=Path.Combine(dir,"Stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
 var pending=Path.Combine(dir,"RestorePending");
 var changes=new List<Change>();
 try{
 using(var zip=ZipFile.OpenRead(path)){
 var m=Index(zip,root);
 if(JsonSerializer.Serialize(m)!=JsonSerializer.Serialize(selected))throw new InvalidDataException("Backup changed. Select it again.");
 foreach(var item in m.Items){
 var dest=Target(root,item.Name);var exists=File.Exists(dest);
 var i=changes.Count;var file=Path.Combine(stage,"new-"+i);
 if(Audio(item.Name)&&exists){
 if(Fingerprint(dest)!=item.Digest)throw new IOException("Different music already exists at "+item.Name+". Nothing was replaced.");
 using var same=zip.GetEntry(item.Name).Open();
 if(Digest(same,Stream.Null,item.Bytes)!=item.Digest)throw new InvalidDataException("Music checksum mismatch.");
 continue;
 }
 if(!Audio(item.Name)&&File.Exists(dest+".tmp"))throw new IOException("Preserve and move the unfinished save for "+item.Name+" before restoring.");
 using(var input=zip.GetEntry(item.Name).Open())
 using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
 if(Digest(input,output,item.Bytes)!=item.Digest)throw new InvalidDataException("Checksum mismatch for "+item.Name);
 output.Flush(true);
 }
 if(!Audio(item.Name))Prepare(file,item.Name,m.MusicRoot,root);
 string saved=null;
 if(exists){
 Plain(dest);var old=Path.Combine(stage,"old-"+i);
 File.Copy(dest,old);saved=Fingerprint(old);
 }
 changes.Add(new(item.Name,Audio(item.Name)?item.Digest:Fingerprint(file),exists,saved));
 }
 }
 if(Sources(root,false).Any())Create(root,dir,"BeforeRestore",typeof(Plugin).Assembly.GetName().Version.ToString());
 WriteNew(Path.Combine(stage,"changes.json"),JsonSerializer.Serialize(changes));
 Directory.Move(stage,pending);
 try{
 for(int i=0;i<changes.Count;i++){
 var item=changes[i];var dest=Target(root,item.Name);
 Directory.CreateDirectory(Path.GetDirectoryName(dest));
#if MOTIF_INTEGRATION
 Plugin.SimulateRestoreEdit(dest);
#endif
 if(item.Existed&&Fingerprint(dest)!=item.OriginalDigest)throw new IOException("Library changed during restore.");
 File.Move(Path.Combine(pending,"new-"+i),dest,item.Existed);
 }
 Retire(pending);
 }catch{Recover(root);throw;}
 }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
 }
 }

 bool TryUpgradeBackup(string root){
 try{Vault.Upgrade(root,PluginVersion);return true;}
 catch(Exception e){
 backupNote="Automatic backup failed. Keep a separate copy and reload to retry. "+e.Message;
 return false;
 }
 }
 string BackupRoot=>Path.GetDirectoryName(home);
 string PluginVersion=>typeof(Plugin).Assembly.GetName().Version.ToString();
 bool includeMusic,reloadNeeded;
 string backupNote="",selectedArchive="";
 string[] recoveryPoints;
 Vault.Manifest restorePreview;
 Task<string> backupJob;
 bool restoring;
 bool PerformanceBusy=>hearing||air!=null||cast!=null||labPhase!=0||lab?.Applied==true||PairMode||rateActive||poseBlock!=null||testCollection!=Guid.Empty||bridge!=null;
 bool BackupBusy=>playing!=null||PerformanceBusy||scan!=null||import!=null||indexing is {IsCompleted:false}||DirtySet;
 void SelectArchive(string path){
 restorePreview=null;
 try{selectedArchive=path;restorePreview=Vault.Inspect(path,BackupRoot);backupNote="";}
 catch(Exception e){backupNote="Cannot open backup. "+e.Message;}
 }
 void ExportTo(string folder,bool music,string kind){
 if(BackupBusy||backupJob!=null){backupNote="Finish playback, edits and imports first.";return;}
 var root=BackupRoot;var version=PluginVersion;
 backupJob=Task.Run(()=>"Saved "+Vault.Create(root,folder,kind,version,music));
 }
 void ConfirmRestore(){
 if(BackupBusy||backupJob!=null||restorePreview==null)return;
 var root=BackupRoot;var archive=selectedArchive;var selected=restorePreview;
 restoring=true;restorePreview=null;
 backupJob=Task.Run(()=>{Vault.Restore(root,archive,selected);return "Library restored. Disable and re-enable Motif in Dalamud to load it.";});
 }
 void PollBackup(){
 if(backupJob==null||!backupJob.IsCompleted)return;
 try{backupNote=backupJob.GetAwaiter().GetResult();reloadNeeded=restoring;}
 catch(Exception e){backupNote=(restoring?"Restore failed. ":"Backup failed. ")+e.Message;
 if(restoring&&Vault.Pending(BackupRoot)){reloadNeeded=true;backupNote+=" Reload Motif to retry recovery.";}}
 backupJob=null;restoring=false;recoveryPoints=null;
 }
 void BackupSettings(){
 if(!ImGui.CollapsingHeader("Backup & Restore"))return;
 BackupControls();
 }
 void BackupControls(){
 var dir=Vault.Folder(BackupRoot);
 ImGui.TextWrapped("Motif keeps five automatic backups before version changes. Manual backups stay until you remove them. Both cover saved settings, performances, sets, playlists and movement mappings.");
 if(backupNote!="")ImGui.TextWrapped(backupNote.Replace("%","%%"));
 if(BackupBusy){ImGui.TextWrapped("Stop playback and finish edits, scans and imports first.");return;}
 if(Btn("Back up now")){ExportTo(dir,false,"Manual");return;}
 Same();ImGui.Checkbox("Include music in export",ref includeMusic);
 if(Btn("Export ZIP...")){
 bool music=includeMusic;
 picker.OpenFolderDialog("Choose export folder",(bool ok,string folder)=>{if(ok)ExportTo(folder,music,"Export");},null,false);
 }
 Same();if(Btn("Choose backup..."))picker.OpenFileDialog("Choose a Motif backup","Backup{.zip}",(bool ok,string path)=>{if(ok)SelectArchive(path);});
 Same();if(Btn("Refresh"))recoveryPoints=null;
 ImGui.TextWrapped("Keep exports private. They can include local paths, venue details and music.");
 recoveryPoints??=Directory.Exists(dir)?Directory.GetFiles(dir,"Motif-*.zip").OrderByDescending(File.GetLastWriteTimeUtc).ToArray():[];
 if(restorePreview!=null){
 var m=restorePreview;
 Accent("Review restore");
 ImGui.TextWrapped((Path.GetFileName(selectedArchive)+"  /  v"+m.Version+"  /  "+m.Created.ToLocalTime().ToString("g")).Replace("%","%%"));
 ImGui.TextWrapped("Replaces only listed files. "+string.Join(", ",m.Items.Where(x=>Vault.Files.Contains(x.Name)).Select(x=>x.Name)));
 ImGui.TextWrapped($"{m.Items.Count(x=>x.Name.StartsWith("Music/"))} music files. Different songs with matching paths block restore. Motif saves your current data first. Reload the plugin after restoring.");
 if(edit!=null)ImGui.TextWrapped("Unsaved performance edits will be lost on reload.");
 if(Btn("Confirm restore")){ConfirmRestore();return;}
 Same();if(Btn("Cancel restore"))restorePreview=null;
 }
 foreach(var file in recoveryPoints){
 ImGui.PushID(file);
 if(Btn("Review"))SelectArchive(file);
 Same();Text(File.GetLastWriteTime(file).ToString("g")+"  /  "+Path.GetFileName(file).Split('-')[1]+"  /  "+Path.GetFileNameWithoutExtension(file).Split('-').FirstOrDefault(x=>x.StartsWith("v")));
 ImGui.PopID();
 }
 }

 // Advance only for a release that warrants an invitation, independent of patch versions.
 static readonly string[] SettingsTabs=["Appearance","Playback","Mods","Help & Updates","Support"];
 string settingsTab="Appearance";
 bool announceUpdate,showChangelog;
 static readonly (string Title,string Detail)[] Releases=[
 ("0.12.14  /   Emote replacements","Run Set checks character paths separately for each emote. Conflicts identify the movement and time. Paired Songbird loops keep their companion animation on spare Cheers."),
 ("0.12.13  /   Dance duration","Improved detection for dances bundled with a short secondary animation. Existing timing overrides are preserved."),
 ("0.12.12  /   Dance variations","Save named sections and reuse them across sets. Trim before preview, nudge either edge by 1/30 s and switch between the original loop and your selection."),
 ("0.12.11  /   Trim dance","Right-click a supported movement to trim it. Hover over the amber edge or Trimmed label to check the source times. Guided Movements now gives both panels equal room."),
 ("0.12.10  /   Guided tours","Tour controls stay visible while Motif is busy. Help & Updates explains when you can use them again."),
 ("0.12.9   /   Diagnostic previews","Diagnostics shows when new activity arrives and counts older events that have rolled off. Confirm before clearing history. Updated About credits."),
 ("0.12.8   /   Backup recovery","Portable restores keep unfamiliar preference fields. Recovery checks for conflicting edits and damaged copies before rolling back."),
 ("0.12.7   /   Long sets","Reduced repeated work for Wardrobe and stage cues. Motif releases unused waveform data when switching sets."),
 ("0.12.6   /   Wardrobe Equip","Add an item to an empty slot. Leave occupied slot alone is on by default. Restore individual slot returns an originally empty slot to empty."),
 ("0.12.5   /   Soundtrack checks","Improved checks for group countdowns, unavailable upload logs and audio device errors."),
 ("0.12.4   /   Service adapters","Improved automated checks for playback timing, game services and diagnostics. No settings changes are needed."),
 ("0.12.3   /   Host diagnostics","Review each host in Settings > Support > Diagnostics. Early problems stay visible after the recent event log fills up."),
 ("0.12.2   /   Performance recovery","Expired preparations stop accepting Soundcheck requests. Motif retries pending cleanup without restarting playback."),
 ("0.12.1   /   Maintenance","Added automated checks for Soundcheck against the compiled plugin. Your settings and saved routines are unchanged."),
 ("0.12.0.10   /   Emote Bypass compatibility","Soundcheck, individual dance tests and performances now use the same request path. Enable Emote Bypass compatibility in Playback settings to use game commands for locked movements. Emote Replacements prefers unlocked spare hosts. Prepared sets now stay ready for five minutes."),
 ("0.12.0.9   /   Dance sharing","Dance Only stages temporary animation copies inside Penumbra's mod folder. Enable Watch PlayerSync animation uploads before preparing replacements to compare local Soundcheck results with upload activity. Ask a listener to confirm each dance."),
 ("0.12.0.8   /   PlayerSync soundtrack cleanup","If Windows keeps an empty PlayerSync soundtrack folder open, Motif can now prepare the next set in a fresh folder. Locked files and unresolved replacements still block cleanup."),
 ("0.12.0.7   /   More reliable dance transitions","Standing pose changes during the countdown no longer cancel the opening dance. After Pose or Flower Shower returns to idle, the timeline continues to the next movement. Motif also allows a brief idle gap during retries and reports more detail when playback stops."),
 ("0.12.0.6   /   PlayerSync audio and dance endings","Choose SFX / Enhanced or BGM / Jingle in Run Set. Motif waits for XIV to allow idle after the music stops. Pose sharing and chat cues are remembered per Set. Enable Motif Live under Settings > Mods > Advanced. Group choreography is paused."),
 ("0.12.0.5   /   Movement editing and BGM Labs","Right-click a movement and choose Remove block. Trim preview checks the linked animation from idle. Movement controls are grouped by task. This version introduced the PlayerSync BGM test."),
 ("0.12.0.4   /   Run Set and timeline tools","Run Set opens PlayerSync for sets with songs and Dance Only otherwise. Motif plans emote replacements and highlights missing links with a rescan option. Timing tools are under the tracks. Right-click a movement for its menu. Undo restores removed blocks."),
 ("0.12.0.3   /   Safer stops and soundtrack recovery","Stop and natural endings no longer trigger autorun. If others still see you dancing, take a step in XIV when safe. PlayerSync now shows preparation and cleanup errors together and offers Retry cleanup now."),
 ("0.12.0.2   /   Dance endings and soundtrack setup","Motif now ends its final dance with a brief automove on/off command at completion or Stop. If you keep moving, use /automove off. Run Set names soundtrack blockers and lets you stop paused music in place."),
 ("0.12.0.1   /   Spotlight tours and Home wave","Choose Tour this page in Music, Movements, Review or Studio. Quick Set and shared imports have their own walkthroughs. The Home banner wave follows your colour theme."),
 ("0.12.0   /   Group choreography preview","This preview introduced shared roles and a group countdown, now paused for further testing. Stop Set also gained dance cleanup in the editor."),
 ("0.11.0.3   /   Shared dance links","New exports distinguish mod variants on the same emote. Review standard emote warnings and local Wardrobe matches. Emote Replacements explains failed preparation."),
 ("0.11.0.2   /   PlayerSync diagnostics and Yuuki","Enable Watch PlayerSync uploads before preparation to include local upload attempts and timing in diagnostics. Choose Yuuki for black and crimson or Cherry Blossom for pink. Find filtered idle and pose replacements under More filters > All animations."),
 ("0.11.0.1   /   Quick Set, countdown and Wardrobe","Quick Set checks animation lengths before generating. Choose Full Dances, Match Songs or Variety. Choose a 3, 6, 10 or 15 second PlayerSync countdown in Run Set. Choose separately whether to restore your outfit on early stop and at the scheduled end. Restoration now requests a reset of extra advanced footwear dyes."),
 ("0.11.0   /   Portable routines and notes","Share .motif routines, review local matches and open a new copy. Keep set notes handy in the Mini Player and private studio notes in Motif Sets. Tour sharing from Motif Sets. Diagnostics flag possible soundtrack interruptions after a local redraw."),
 ("0.10.0.6   /   Shared playlists and timeline cues","Share playlists through PlayerSync with a Mini Player. Pick nearby cues by time, shuffle matching tracks in Free Play and see what plays next. Cue text is clearer in Sebastriel and Yuuki."),
 ("0.10.0.5   /   Timeline editing","Drag expressions between dances across songs. Expression labels stay readable at boundaries. Drag a Wardrobe marker to move its changes together. The Cherry Blossom theme is now Yuuki, with the same colours."),
 ("0.10.0.4   /   Settings and release notes","Settings now has five tabs. Find tours and the changelog under Help & Updates, and backups and diagnostics under Support. Home shows these notes once per new version. Golden Hour is now called Sebastriel, with the same colours."),
 ("0.10.0.3   /   A new Home","Choose top or side navigation in Appearance. Preview set waveforms on Home. Use the sliders icon in the music player for loop and shuffle."),
 ("0.10.0   /   Make it yours","Mix Harmony, Studio or Gallery with ten colour themes in Settings. Try a light or dark workspace, including Inara Edition. Editing mode stays independent."),
 ("0.9.0.7   /   Wardrobe and soundtrack stops","Equipment restores include appearance context for Glamourer validation. Motif retries a declined soundtrack stop up to twice before cleanup."),
 ("0.9.0.6   /   Wardrobe and shared audio","Starting outfits settle before the countdown. Shared designs skip linked designs and mods. Individual restores include captured advanced colors."),
 ("0.9.0.5   /   Spotlight and Diagnostics","Open Settings to preview, copy or save a diagnostic report. Choose Tour this page in the navigation to explore a workspace. Open Settings to replay the introduction, check recent changes or turn off major update announcements."),
 ("0.8.9.4   /   Wardrobe","Add a Wardrobe cue to remove, replace or dye gear, or apply a saved Glamourer design. Enable Wardrobe in Run Set and choose whether to restore your outfit when you stop. The Mini Player counts down to your next change."),
 ("0.8.8.4   /   Run Set and song notes","Soundcheck your dances in either performance mode. Edit songs, add notes and send tracks to playlists from the Music Library."),
 ("0.8.7   /   Timed cues","Schedule chat and emotes on the Cues lane. Rehearse locally before enabling sends for a performance."),
 ("0.8.6   /   Shared soundtracks","Prepare a soundtrack with PlayerSync in Run Set. Check your Sound Effects volume and follow the six-second countdown.")];
 void ReleaseEntry((string Title,string Detail) entry){
 Gap();Tint(entry.Title,Mint);ImGui.TextWrapped(entry.Detail);
 }
 // Spotlight observes the last rendered ImGui item. It never invokes its action.
 readonly record struct TourStep(string Target,string Title,string Hint);
 static readonly Dictionary<int,TourStep[]> Tours=new(){
 [0]=[
 new("nav6","Welcome to Motif","Start on Home. You can continue a saved set here or come back for a quick refresher."),
 new("nav4","Find your soundtrack","Import a song or choose Add demo songs to practice with Motif Originals."),
 new("nav11","Pick a movement","Explore standard emotes or scan your Penumbra packs. Add notes to remember when the first beat lands."),
 new("nav10","Build your first set","Quick Motif Set creates an editable draft. For a simple first try, choose one song and two movements."),
 new("nav10","Rehearse before you perform","In Review, choose Run set, then Rehearse to check timing without sending emotes. When you perform, the Mini Player keeps your next cue in view."),
 new("nav5","Ready for the stage","Replay this tour in Settings. For help with a specific page, choose Tour this page in the sidebar.")],
 [6]=[new("nav6","Your Home dashboard","Start here to reopen a draft, check your calendar or find a recent performance."),
 new("nav10","Motif Sets","Build a show with multiple tracks, dance transitions, expressions, chat and Wardrobe cues."),
 new("nav12","Motif Live","Join a room with a code or host a broadcast. Shared PlayerSync soundtracks have their own setup in Run Set."),
 new("nav4","Music Library","Import tracks or try demo songs. Edit titles and add searchable notes about beats and transitions."),
 new("nav8","Playlists","Queue songs for free dancing. Switch emotes while the music continues."),
 new("nav11","Movement Library","Scan your packs, check emote assignments and mark favorite dances for quick sets."),
 new("nav3","Performances","Link one movement to one song. Trigger its emote in game to start the music."),
 new("nav9","Movement Lab","Test speed changes, Freeze and replacement emotes. Use Sync check to see what a partner receives."),
 new("create","Create something new","Choose the lightning bolt for Quick Motif Set. Pick a duration and music or a live DJ, then generate an editable draft. You can also start a blank set, performance or playlist."),
 new("nav5","Settings","Choose your workspace, colour theme and editing mode independently. Adjust opacity, replay tours and check the changelog."),
 new("nav13","About Motif","Check your version, meet the contributors and find third-party licenses."),
 new("schedule","Plan your shows","Pick a date to see its shows in local time. A mint dot marks a booked day. Today is underlined."),
 new("booking","Add a booking","Choose + Booking to schedule a saved set. Add the local time and venue, then save the booking. Click a scheduled show to open its set.")],
 [4]=[new("import","Bring in your music","Choose audio files from your PC. Motif keeps the original files intact."),new("demo","Try a demo","Add six Motif Originals for practice. Adding them again reuses existing copies."),new("search","Find a track","Search titles, artists, albums or notes. Use Edit on a song to add your own reminders."),new("free","Keep the music going","Free play keeps the music going when you change dances. Turning on Shuffle here enables Free play for matching tracks."),
 new("nav8","Build a queue","Use Add to playlist on a track, then open Playlists to arrange the order.")],
 [11]=[new("scan","Refresh your packs","Rescan after changing your Penumbra mods. Open a movement to check its emote link or add notes."),new("packs","Find a hidden movement","Try All animations under More filters for idle or pose replacements. Check Settings to restore packs hidden from browsing."),new("standard","Dance without a pack","Browse standard emotes here. Right-clicking a mod movement offers an in-game test that others may see."),new("packs","Explore a pack","Expand a pack to compare its dance options. Select one to edit its name, favorites or notes."),
 new("nav5","Missing a movement?","Check your Penumbra mods folder in Settings, save it and scan again.")],
 [10]=[
 new("newSet","Your set library","New set opens a blank timeline. Quick Motif Set builds an editable draft. Open either page and choose Tour this page for its own walkthrough."),
 new("studioPad","Keep a studio notebook","Studio notes stay available across routines. Use Set notes inside an editor for reminders you want to see in the Mini Player."),
 new("quick","Start with a draft","Quick Motif Set can build a routine for your music or a live DJ. Save the draft before performing."),new("importSet","Bring in a shared set","Choose Import .motif and review Songs, Movements, Wardrobe and Cues. Match missing items locally. Open as new set creates a separate draft."),new("exportSet","Share your choreography","Choose Export beside Run set on a saved routine. Notes are optional. Check chat and Wardrobe cues before saving the file. Music and mods stay local."),new("setSearch","Find a routine","Search by set name. Open a saved routine to take a separate tour of the timeline."),
 new("nav6","Book a show","After saving a set, pick a date on Home and choose + Booking to schedule it.")],
 [14]=[
 new("setName","Music • Name your set","Give the draft a name you can find before a show. Save stores the arrangement. A star means you have unsaved edits."),
 new("songSearch","Build the soundtrack","Add songs in playback order below the timeline. For a live DJ, choose Start without music before adding a song. The last movement then sets the duration."),
 new("guide0","Trim and line up songs","Select a song and choose Trim song, or right-click it. Check the join with Play preview. Trimming leaves your library copy intact."),
 new("guide1","Move on to dances","Choose Movements when the timing is ready. Tour this page there covers blocks, expressions and Wardrobe."),
 new("moreSet","Export your latest edits","Open More and choose Export .motif. Notes are optional. The recipient matches music and mods on their own PC.")],
 [23]=[
 new("guide1","Movements • Add a dance","Choose a pack or standard emote below the timeline. Select a block to insert after it, or use the playhead to place a movement."),
 new("zoomGuide","Fine-tune the timing","Scroll over the timeline to zoom. Drag blocks to move them or adjust their edges. Use Pan to reach another part of a zoomed timeline."),
 new("snapGuide","Place edits precisely","Snap aligns edits to beats and markers. Turn it off to separate closely spaced cues."),
 new("guide1","Layer in expressions","Place the playhead inside a movement and choose + Expression under the tracks. Drag the diamond to retime it across songs. Click a crowded spot to choose the cue by time."),
 new("chatGuide","Time a message","Place the playhead and choose + Cue. Check the channel and text. Drag a cue to change its time."),
 new("outfitGuide","Change your look","Choose + Wardrobe for an outfit or individual slot. Drag a marker to move its changes together. Open More to reveal hidden lanes."),
 new("setNotes","Remember stage directions","Keep entrance reminders and costume notes with this set. Open them from the Mini Player during the show."),
 new("guide2","Check the running order","Review becomes available once the set has a duration. Choose Tour this page there for playback and start options.")],
 [24]=[
 new("manual","Review • Plan for interruptions","Choose what happens if you change or cancel a dance. If music should keep playing, check how Resume cues brings you back in."),
 new("previewSet","Listen before you perform","Preview checks audio or timing from the playhead. Use Return to start for a full run. Preview does not perform your dances."),
 new("setNotes","Check your reminders","Open Set notes to review stage directions. Save the draft before the show."),
 new("run","Check costume restoration","Before performing with Wardrobe, check both restore options. You can keep the final outfit at the scheduled end and still restore it after an early stop."),
 new("run","Open Run Set","Choose Run set to rehearse or perform. Each setup screen has its own tour for soundcheck, sharing and the countdown.")],
 [25]=[
 new("setName","Studio • One shared draft","Name and save the set here. Music and Movements share a draft. Timing tools sit under the tracks. You can switch back to Guided in Settings."),
 new("studioTools","Arrange the soundtrack","Add music or start without it. Right-click a song to trim it. Scroll over the timeline to zoom and click the ruler to seek."),
 new("studioMoves","Place your choreography","Choose Movements to add dances. Use the controls under the tracks to add speed keys, expressions, beats and markers. Select a block to insert after it. Drag cues to retime them."),
 new("setNotes","Keep notes on hand","Write reminders here for the Mini Player. Studio notes on the Sets page are shared across your own routines."),
 new("moreSet","Prepare for the stage","Use More to export, duplicate or schedule a saved set. Once the timeline has a duration, Review set opens playback options and Run set opens rehearsal.")],
 [26]=[
 new("slot","Quick Set • Pick a duration","Choose a preset or enter minutes and seconds. Allow time for your entrance and exit."),
 new("source","Who provides the music?","Choose My music for a library or playlist. Trimming the last song fills the slot more closely. Live DJ creates the timing without a soundtrack."),
 new("pool","Choose eligible dances","Use Favorites for a curated selection. A high minimum length can leave too few dances. Standard dances use your active mods."),
 new("style","Choose how dances change","Full Dances keeps complete animations where possible. Match Songs follows track boundaries. Variety uses shorter blocks. Available choices depend on your sources."),
 new("style","Generate and review","Generate set checks animation lengths for modded dances. Review the draft and check the final cut before saving.")],
 [27]=[
 new("match0","Import • Check the songs","Match missing tracks to local files and compare durations. A different recording can shift every dance after it."),
 new("match1","Keep dances distinct","Match each dance to its specific pack and variant. Choosing the same standard emote repeatedly uses the same active mod."),
 new("match2","Choose local outfits","Include Wardrobe only if you want the costume cues. Match each required design to a local Glamourer design."),
 new("match3","Read the chat cues","Review the text and channels before including performance cues. Check permissions again before performing."),
 new("importTitle","Save a separate copy","Resolve remaining matches to reveal Open as new set. Check timing and save the new draft. Your existing sets stay intact.")],
 [15]=[new("runRehearse","Try the timing","Rehearse follows your cues locally without performing dances. Check the start time before you begin."),new("runShare","Choose who sees the show","Select a sharing mode and review permissions. Check the dance readiness list before performing."),new("closeRun","Adjust your start","Close Run Set to move the playhead or edit cues. Reopen Run Set to review the new timing.")],
 [17]=[new("runStart","Check the start time","Start at the playhead or choose Return to start for the whole set."),new("check","Resolve shared emotes","If two different dances use the same emote, check that each is linked to its own mod. Prepare Emote Replacements before soundcheck."),new("check","Warm up the dances","Soundcheck plays dances in game so pairs can load them. Allow more time per dance for slower connections. Shared emotes may need replacement slots first."),new("sharing","Review before performing","Check pose sharing, bundled sounds and cue permissions.")],
 [18]=[new("runStart","Choose the starting point","Choose Return to start for the whole set. Prepare again if the start changes. Switch to Dance only for a DJ, or Practice for local music. Choose a countdown before preparing. To change it later, restore the soundtrack and prepare again."),new("effects","Choose soundtrack audio","SFX uses enhanced priority. BGM uses the Jingle channel. Motif remembers the last channel you prepared. Check that both you and your listeners can hear that channel."),new("prepareMusic","Prepare before the show","Use a dedicated collection. Only share audio you have permission to distribute. Preparation may play sound and redraw you. Check listener transfers before starting.")],
 [19]=[new("transfers","Check your listeners","Ready locally means the files are on your PC. Ask a listener to check PlayerSync transfers before you start."),new("runStart","Check dances and perform","Motif plans replacements for conflicts. Confirm temporary slots if prompted. Soundcheck is optional. Review sharing and cues, then choose Perform when ready."),new("effects","Check your volume","Check the selected channel in XIV Sound Settings. Your listeners control their own volume.")],
 [22]=[new("transfers","Soundtrack only","Confirm listener downloads first. Use /beam to play and /smirk to stop before restoring. To include dances, restore and enable the countdown before preparing again."),new("effects","Hear the soundtrack","Check the selected BGM or SFX channel on both clients."),
 new("closeRun","Finish cleanly","Use /smirk before closing Run Set. Restoring temporary files alone cannot stop music already playing.")],
 [8]=[new("playlist","Make a playlist","Name the playlist and create it, then add songs from your Music Library."),new("listSearch","Find your queue","Search playlists here. Open a playlist for local Play or prepare a PlayerSync soundtrack for paired listeners. Switch dances freely."),new("listFav","Find favorites","Show only starred playlists when choosing your next queue."),
 new("nav4","Add songs","Choose Add to playlist on a track in the Music Library. You can reuse one song across several playlists.")],
 [3]=[new("create","Pair a dance and song","Choose Create, then a performance. Select a movement, pick its song and adjust timing."),new("performance","Find a saved pairing","Search your saved performances, then play the linked emote in game to trigger its soundtrack."),new("nav11","Check the trigger","Confirm the movement and its emote in the Movement Library before pairing it with music."),
 new("nav10","Plan a longer routine","Use Motif Sets for timed changes between dances, chat, costume changes or multiple tracks.")],
 [12]=[new("relay","Connect to a relay","Motif Live uses a relay and room codes. Keep the host key private."),new("join","Join the audience","Enter the room code from your performer, then choose Watch & Listen. PlayerSync soundtracks work separately."),new("host","Try hosting","Create a demo room to check the relay before a show. Share the room code and keep your host key private."),
 new("nav10","Broadcast a set","Run Set offers audio and sharing choices. Use a rehearsal to check the order before going live.")],
 [9]=[new("speed","Try another tempo","Test the movement at different speeds, including Freeze. Others may see your in-game tests."),new("sync","Check with a partner","Use Sync check with a paired viewer before relying on shared movement changes."),new("slots","Avoid shared emote conflicts","Use Emote Replacements to put dances that share an animation on separate temporary emotes."),
 new("nav10","Bring it to the stage","Use Run Set to prepare your dances and soundcheck them before the performance.")],
 [5]=[new("diagnostics","Get help","Open Diagnostics to preview a private report. Copy or save it if you choose to share it."),new("diagnostics","Troubleshoot a silent listener","Enable detailed logging before a short test. Ask a paired listener when audio dropped, then review the report together. Local preparation cannot confirm what they heard."),new("news","Catch up","Open Changelog to review updates or silence announcements."),new("layout","Choose a workspace","Guided walks through music, movements and review. Studio keeps more editing tools together."),new("firstPref","Simplify Home","Hide the first-set guide once you know the basics. Clear this checkbox to show it again."),
 new("labPref","Practice in the Lab","Enable Movement Lab to experiment with animation speed before adding changes to a set.")],
 [13]=[new("credits","Meet the team","Find version information and credits here."),new("licenses","Explore the project","Expand Third-party licenses to see what powers Motif."),new("nav5","See recent changes","Open Settings > Help & Updates and choose Changelog to catch up on recent releases."),
 new("nav6","Return to the Studio","Head Home to check your next booking or continue your latest set.")]};
 const string TourId="Motif Spotlight";
 int tour=-1,step;
 bool openTour;
 V focusMin,focusMax;
 string focusKey="";
 int RunTour{
 get{
#if SOUNDTRACK_LAB
 return RunChoices.Tour(experience,soundPrep?.Ready==true,delayedSound);
#else
 return 15;
#endif
 }}
 int PageTour{
 get{
 if(page!=10)return page==12&&!prefs.ShowMotifLive?-1:page;
 if(runSetup)return RunTour;
 if(work==null){
 if(review!=null)return 27;
 return quickOpen?26:10;
 }
 if(!Guided)return studioReview?24:25;
 return guideStep==2?24:guideStep==1?23:14;
 }}
 bool TourSafe=>(!runSetup||page==10)&&!PerformanceBusy&&playing==null
#if SOUNDTRACK_LAB
 &&!danceCheck.Active&&!soundClock.Active&&soundPrep is not {Busy:true,Ready:false}
#endif
 ;
 void SaveTour(int id,int index){
 prefs.TourId=id;prefs.TourStep=index;
 try{SavePrefs();}catch(Exception e){message="Tour progress is temporary. "+e.Message;}
 }
 void StartTour(int id,int index=0){
 tour=id;step=index;openTour=true;SaveTour(id,index);
 }
 void TourLinks()=>TourLinks(false);
 void TourLinks(bool icons){
 bool Link(string label)=>icons?RailButton(label,-3,Mint):Btn(label);
 if(!TourSafe)return;
 if((prefs.TourId==0&&!runSetup||prefs.TourId==PageTour)&&Tours.TryGetValue(prefs.TourId,out var saved)){
 if(Link("Resume tour"))StartTour(prefs.TourId,Math.Clamp(prefs.TourStep,0,saved.Length-1));
 }else if(Tours.ContainsKey(PageTour)){
 if(Link("Tour this page"))StartTour(PageTour);
 FocusItem("tourLink");
 }
 }
 void TourSettings(){
 bool disabled=!TourSafe;
 if(disabled)ImGui.TextWrapped("Guided tours are unavailable during setup, playback, Soundcheck or a performance. You can use them again when Motif is idle.");
 ImGui.BeginDisabled(disabled);
 bool hide=prefs.HideFirstSet;
 if(ImGui.Checkbox("Hide Your first set on Home",ref hide)){prefs.HideFirstSet=hide;SavePrefs();}FocusItem("firstPref");
 if(Btn("Replay introduction"))StartTour(0);
 if(Btn("Replay welcome")){Go(6);SaveTour(-2,0);}
 Same();if(Btn("Reset tour progress"))SaveTour(-1,0);
 ImGui.EndDisabled();
 }
 void FocusItem(string key){
 if(focusKey!=key)return;
 focusMin=ImGui.GetItemRectMin();focusMax=ImGui.GetItemRectMax();
 if(!ImGui.IsItemVisible())ImGui.SetScrollHereY(.5f);
 }
 void ShadeTour(){
 if(focusKey=="")return;
 var d=ImGui.GetWindowDrawList();var a=ImGui.GetWindowPos();var b=a+ImGui.GetWindowSize();
 const uint shade=0x850d090b;
 if(focusMax==V.Zero){d.AddRectFilled(a,b,shade);return;}
 var lo=V.Clamp(focusMin-Pt(3,3),a,b);var hi=V.Clamp(focusMax+Pt(3,3),a,b);
 d.AddRectFilled(a,new V(b.X,lo.Y),shade);
 d.AddRectFilled(new V(a.X,hi.Y),b,shade);
 d.AddRectFilled(new V(a.X,lo.Y),new V(lo.X,hi.Y),shade);
 d.AddRectFilled(new V(hi.X,lo.Y),new V(b.X,hi.Y),shade);
 d.AddRect(lo,hi,U(Mint),5*s,ImDrawFlags.None,2*s);
 }
 TourStep CurrentStep{
 get{
 var current=Tours[tour][step];
 if(tour==10&&catalog.Sets.Length==0&&current.Target is "exportSet" or "setSearch")return current with{Target="newSet",Hint="Save your first set to unlock this option. "+current.Hint};
 if(current.Target=="nav12"&&!prefs.ShowMotifLive)return new("nav5","Choose your navigation","Open Settings and select Appearance to switch between top navigation and the sidebar.");
 if(current.Target=="nav9"&&!prefs.ShowMovementLab)return new("nav5","Enable Movement Lab","Open Settings and turn on Show Movement Lab to test speed, Freeze and sync with a partner.");
 if(current.Target=="booking"&&catalog.Sets.Length==0)return new("booking","Schedule your first show","Save a Motif Set first. Then select a day on Home and choose + Booking to add your set, time and venue.");
 return current;
 }}
 void TourFrame(){
 focusMax=V.Zero;focusKey="";
 if(!TourSafe||tour>0&&tour!=PageTour){tour=-1;openTour=false;return;}
 if(tour==-1&&page==6&&prefs.TourId==-2&&!prefsLocked){tour=-2;openTour=true;}
 if(tour==-2)focusKey="tourLink";
 if(tour>=0)focusKey=CurrentStep.Target;
 }
 void TourCard(){
 if(tour==-1)return;
 if(openTour){ImGui.OpenPopup(TourId);openTour=false;}
 var center=ImGui.GetWindowPos()+ImGui.GetWindowSize()*.5f;
 float y=focusMax.Y>center.Y?-118:118;
 ImGui.SetNextWindowPos(center+Pt(90,y),ImGuiCond.Always,new V(.5f,.5f));
 ImGui.SetNextWindowSize(Pt(420,0));
 if(!ImGui.BeginPopup(TourId)){tour=-1;return;}
 try{
 if(tour==-2){
 Tint("M O T I F    /    S P O T L I G H T",Mint);Title("Welcome to Motif");
 ImGui.TextWrapped("Choose Tour this page in the navigation for a walkthrough of the screen you're on. Each tour highlights one control at a time. You can skip it or come back whenever you like.");Gap();
 if(MainButton("Take the Home tour")){tour=6;step=0;SaveTour(tour,step);}
 Same();if(Btn("Got it"))EndTour();
 return;}
 var steps=Tours[tour];var current=CurrentStep;bool last=step==steps.Length-1;
 Tint($"SPOTLIGHT    /    {step+1} of {steps.Length}",Mint);
 ImGui.ProgressBar((step+1f)/steps.Length,Pt(-1,4),"");
 Title(current.Title,1.16f);ImGui.TextWrapped(current.Hint);
 if(focusMax==V.Zero)Tint("Look for this control in the main page view.",Muted);
 Gap();
 if(step>0){if(Btn("Back")){SaveTour(tour,--step);return;}Same();}
 if(MainButton(last?"Finish tour":"Next##spotlight")){if(last)EndTour();else SaveTour(tour,++step);return;}
 Same();if(Btn("Skip tour"))EndTour();
 }finally{ImGui.EndPopup();}
 }
 void EndTour(){tour=-1;SaveTour(-1,0);ImGui.CloseCurrentPopup();}
 void Changelog(){
 if(Btn(showChangelog?"Hide changelog":"Changelog"))showChangelog=!showChangelog;FocusItem("news");
 if(!showChangelog)return;
 bool hideNewsChoice=prefs.HideAnnouncements;if(ImGui.Checkbox("Hide update announcements",ref hideNewsChoice)){
 prefs.HideAnnouncements=hideNewsChoice;SavePrefs();}
 foreach(var entry in Releases)ReleaseEntry(entry);
 Gap();ImGui.Separator();
 }
 void UpdatePopup(){
 if(tour!=-1||PerformanceBusy||runSetup||prefsLocked||prefs.HideAnnouncements)return;
 const string key="Motif updates";
 if(announceUpdate){
 ImGui.SetNextWindowPos(ImGui.GetWindowPos()+Pt(18,52));
 ImGui.OpenPopup(key);announceUpdate=false;}
 ImGui.SetNextWindowSize(Pt(430,0));
 if(!ImGui.BeginPopup(key))return;
 try{
 if(prefs.SeenRelease!=PluginVersion){
 prefs.SeenRelease=PluginVersion;
 try{SavePrefs();}catch(Exception e){message=e.Message;}}
 Tint("WHAT'S NEW IN MOTIF",Violet);ReleaseEntry(Releases[0]);Gap();
 bool more=MainButton("View changelog");Same();bool done=Btn("Got it");
 if(more||done){
 ImGui.CloseCurrentPopup();
 if(more){Go(5);settingsTab="Help & Updates";showChangelog=true;}
 }
 }finally{ImGui.EndPopup();}
 }
 void Appearance(){
 bool prefsLight=prefs.LightTheme,compact=prefs.CompactSpacing;
 Accent("Appearance");
 Text("Workspace");
 for(int i=0;i<Layouts.Length;i++){
 if(i>0)Same();
 if(Choice(Layouts[i],i==Workspace,112*s)){prefs.Workspace=Layouts[i];prefs.CollapseNav=false;SavePrefs();}
 }
 Text("Navigation");
 foreach(var option in NavigationOptions){
 Same();
 if(Choice(option,option==prefs.Navigation,88*s)){prefs.Navigation=option;SavePrefs();}
 }
 ImGui.TextWrapped("Auto uses the top bar in Gallery and the sidebar in Harmony and Studio.");
 Gap();Text("Colour theme");Same();
 if(ImGui.Checkbox("Light mode",ref prefsLight)){prefs.LightTheme=prefsLight;SavePrefs();}
 var selected=ResolvePalette(prefs.ThemeKey);
 int columns=W>=900*s?5:W>=645*s?3:2;
 float cell=(W-(columns-1)*ImGui.GetStyle().ItemSpacing.X)/columns;
 for(int i=0;i<Palettes.Length;i++){
 var option=Palettes[i];
 if(i%columns!=0)Same();
 var origin=ImGui.GetCursorScreenPos();
 if(Choice(option.Label,selected==option,cell)){prefs.ThemeKey=option.Key;SavePrefs();}
 var draw=ImGui.GetWindowDrawList();
 float middle=cell*.5f;
 draw.AddLine(origin+Pt(8,30),origin+new V(middle,30*s),RawU(prefs.LightTheme?option.Day:option.Night),3*s);
 draw.AddLine(origin+new V(middle,30*s),origin+new V(cell-8*s,30*s),RawU(prefs.LightTheme?option.Sea:option.Foam),3*s);
 }
 if(Btn("Restore appearance defaults")){prefs.Workspace="Harmony";prefs.ThemeKey="classic";prefs.LightTheme=false;prefs.CompactSpacing=false;prefs.CollapseNav=false;prefs.Navigation="Auto";SavePrefs();}
 Same();if(ImGui.Checkbox("Compact spacing",ref compact)){prefs.CompactSpacing=compact;SavePrefs();}
 Gap();ImGui.Separator();
 }
 bool Choice(string label,bool active,float width){
 ImGui.PushStyleColor(ImGuiCol.Button,Color(active?0x302843u:0x232231u));
 ImGui.PushStyleColor(ImGuiCol.Text,Color(active?Violet:White));
 try{return ImGui.Button((active?"* ":"")+label,new V(width,32*s));}
 finally{ImGui.PopStyleColor(2);}
 }
 void Settings(){
 Title("Settings");Gap(4);
 settingsTab=focusKey switch{
 "diagnostics"=>"Support","news" or "firstPref"=>"Help & Updates",
 "layout"=>"Playback","labPref"=>"Mods",_=>settingsTab};
 float left=W;
 foreach(var label in SettingsTabs){
 float width=ImGui.CalcTextSize("* "+label).X+24*s;
 if(left<W&&width<=left) Same();else left=W;
 if(Choice(label,settingsTab==label,width))settingsTab=label;
 left-=width+ImGui.GetStyle().ItemSpacing.X;
 }
 ImGui.Separator();
 Box("preferences"+settingsTab,0,0,()=>{
 switch(settingsTab){
 case "Appearance":Appearance();StudioOpacity();break;
 case "Playback":LayoutSettings();MovementFallback();AutoMiniOption();MiniSettings();break;
 case "Mods":ModSettings();LabPreference();break;
 case "Help & Updates":Accent("Guided tours");TourSettings();Gap();ImGui.Separator();Changelog();break;
 default:BackupSettings();Gap();Diagnostics();break;
 }
 },PanelBg,true);
 }
 void StudioOpacity(){
 Accent("Studio opacity");
 int opacity=Math.Clamp(prefs.StudioOpacity,30,100);
 ImGui.SetNextItemWidth(Math.Min(340*s,W));
 if(ImGui.SliderInt("##studioOpacity",ref opacity,30,100,"%d%%",ImGuiSliderFlags.AlwaysClamp))prefs.StudioOpacity=opacity;
 if(ImGui.IsItemDeactivatedAfterEdit())SavePrefs();
 Explain("Lower this to see your character during Soundcheck. Mini Player has a separate setting.");
 }
 void MovementFallback(){
 bool prefsCommand=prefs.MovementCommandFallback;
 if(ImGui.Checkbox("Emote Bypass compatibility",ref prefsCommand)){prefs.MovementCommandFallback=prefsCommand;SavePrefs();}
 Explain("Requires a compatible command handler for locked emotes. Soundcheck, individual tests and performances send the registered command once for locked movements. Unlocked hosts are preferred. Others may see the emote.");
 }
 void ModSettings(){Accent("Animation sources");
 Text("Penumbra mods folder");
 ImGui.TextWrapped("Choose the folder that contains all your installed mod folders. You can also paste the path below.");
 ImGui.BeginDisabled(scan!=null);
 ImGui.SetNextItemWidth(Math.Max(100*s,W-ImGui.CalcTextSize("Browse...").X-34*s));
 ImGui.InputTextWithHint("##modsRoot","Path to your Penumbra mods folder",ref root,2048);
 Same();if(Btn("Browse..."))picker.OpenFolderDialog("Choose Penumbra mods folder",ChooseModsFolder,Directory.Exists(root)?root:null,false);
 ImGui.EndDisabled();
 if(scan==null&&Btn("Save and scan"))Scan();
 Text(scan!=null?"Scanning...":$"{packs.Count(p=>p.Items.Count>0)} indexed packs    /    {prefs.Hidden.Count} excluded");
 Text("Hiding a pack only affects browsing. Saved performances still play.");
 if(ImGui.CollapsingHeader($"Hidden mod packs ({prefs.Hidden.Count})###hiddenPacks")){
 if(prefs.Hidden.Count==0)Tint("No hidden mod packs.");
 foreach(var h in prefs.Hidden.ToArray()){if(ImGui.SmallButton("Restore##"+h)&&scan==null){prefs.Hidden.Remove(h);SavePrefs();Scan();break;}Same();Text(h);}} ManageHidden();ManageRemoved();
 foreach(var p in packs.Where(x=>x.Error!=""))Text("Skipped "+p.Title+" / "+p.Error);
 return;}
 const uint Ink=0x16101f, Violet=0xb89aff, Muted=0xa29fb7, White=0xf6f3ff, Mint=0x6be3c1, PanelBg=0x1b1a26;
 // Preferences store stable keys. A frame resolves them once for both ImGui and custom drawing.
 sealed record Palette(string Key,string Label,uint Day,uint Night,uint Sea,uint Foam,uint Paper,uint Slate);
 static readonly Palette[] Palettes=[
 new("lavender","Lavender Dreams",0x6628ae,0xc7a3ff,0x006858,0x6be3c1,0xf6f1ff,0x171224),
 new("ocean","Ocean Glass",0x006579,0x5ce2f5,0x00614c,0x42f0c9,0xebf8fb,0x071b30),
 new("golden","Sebastriel",0xb13721,0xff9877,0x865100,0xffce83,0xfff4e9,0x241616),
 new("cherry","Cherry Blossom",0xac205e,0xff9bc6,0x744396,0xdabbff,0xfff0f6,0x271421),
 new("inara","Inara Edition",0x155335,0x9ed9ad,0x68501b,0xf2d492,0xf4f7ed,0x092d20),
 new("yuuki","Yuuki",0x151515,0xffffff,0x990022,0xff5268,0xededed,0x060606),
 new("matcha","Matcha",0x386336,0xb4df86,0x126563,0x78ddc0,0xf4f8ea,0x142019),
 new("midnight","Midnight",0x4335ae,0xa9a1ff,0x005c92,0x66d6ff,0xeff1ff,0x0d1129),
 new("obsidian","Obsidian",0x343741,0xe6e8ef,0x484f5a,0xb8c5d5,0xf1f2f4,0x111215),
 new("prism","Prism",0x8723aa,0xff86dd,0x005ea6,0x57e6ff,0xfff2ff,0x19112f),
 new("classic","Motif Classic",0x623b9a,Violet,0x006858,Mint,0xf7f4ff,0x101016)];
 static readonly string[] Layouts=["Harmony","Studio","Gallery"];
 int Workspace=>Math.Max(0,Array.IndexOf(Layouts,prefs.Workspace));
 static Palette ResolvePalette(string id)=>Palettes.FirstOrDefault(x=>x.Key==id)??Palettes[^1];
 [ThreadStatic] static Palette skin;
 [ThreadStatic] static bool daylight;
 static uint Blend(uint a,uint b,int percent){
 uint Part(int shift)=>(((a>>shift&255)*(uint)(100-percent)+(b>>shift&255)*(uint)percent)/100)<<shift;
 return Part(16)|Part(8)|Part(0);
 }
 static uint Tone(uint c){
 var t=skin;
 if(t==null||!daylight&&t.Key=="classic")return c;
 uint bg=daylight?t.Paper:t.Slate,accent=daylight?t.Day:t.Night,sea=daylight?t.Sea:t.Foam;
 uint ink=t.Key=="yuuki"?(daylight?0x101010u:0xf7f7f7u):daylight?Blend(0x161421,t.Day,18):t.Key=="inara"?0xfff8e7u:0xf9f8ffu;
 if(c==White)return ink;
 if(c==Ink||c==0x281b12||c==0x142432)return daylight?0xffffffu:t.Key=="yuuki"?0x090909u:0x10101au;
 if(c==Muted||c==0xc0bfcf)return Blend(ink,bg,26);
 if(c==Violet||c==0xc19eff||c==0xb699ed||c==0x8266b6)return accent;
 if(c==Mint||c==0x57bcb4||c==0x76cfdf)return sea;
 if(c==Amber||c==0xffe6ac)return daylight?0x884300u:0xffca79u;
 if(c==Rose||c==0xffadb7)return daylight?0x9a1546u:0xffa2b7u;
 if(c==Cyan)return daylight?0x025782u:0x75ddffu;
 if(c==0x101016)return bg;
 if(c==PanelBg||c==0x1c1b27)return daylight?0xffffffu:Blend(bg,accent,7);
 if(c==0x16151f)return Blend(bg,accent,5);
 if(c==0x302249||c==0x302843)return Blend(bg,accent,16);
 if(c==0x23535a||c==0x315569||c==0x193952)return Blend(bg,sea,c==0x23535a?25:14);
 if(c==0x692f49||c==0x693a55||c==0x312331)return Blend(bg,0xea537e,19);
 if(c==0x825abc)return Blend(bg,accent,31);
 if(c==0xd0baff||c==0xa589fa)return Blend(accent,daylight?0u:0xffffffu,c==0xd0baff?12:24);
 int brightness=(int)((c>>16&255)*3+(c>>8&255)*6+(c&255))/10;
 if(brightness>=128)return Blend(accent,ink,brightness-128>80?68:25);
 return Blend(bg,accent,Math.Clamp(brightness/3,4,29));
 }
 static C RGB(uint c)=>new((c>>16&255)/255f,(c>>8&255)/255f,(c&255)/255f,1);
 static C Color(uint c)=>RGB(Tone(c));
 [ThreadStatic] static uint studioAlpha;
 static uint U(uint c)=>RawU(Tone(c));
 static uint CueInk(uint c){
 uint tone=Tone(c);
 return skin?.Key is "golden" or "cherry"?Blend(tone,Tone(White),32):tone;
 }
 static uint RawU(uint c)=>(studioAlpha==0?0xff000000u:studioAlpha)|(c&255)<<16|(c&65280)|(c>>16);
 float s=1;
 float W=>ImGui.GetContentRegionAvail().X;
 V Pt(float x,float y)=>new(x*s,y*s);
 void Gap(float h=4)=>ImGui.Dummy(Pt(0,h));
 void Tint(string t,uint c=Muted)=>ImGui.TextColored(Color(c),t.Replace("%","%%"));
 void Title(string t,float scale=1.4f){
 ImGui.SetWindowFontScale(scale);try{Text(t);}finally{ImGui.SetWindowFontScale(1);}
 }
 static string Fit(string t,float width){
 if(ImGui.CalcTextSize(t).X<=width)return t;
 int a=0,b=t.Length;while(b-a>1){int k=(a+b)/2;if(ImGui.CalcTextSize(t[..k]+"...").X<=width)a=k;else b=k;}
 return t[..a]+"...";
 }
 void Box(string key,float width,float height,Action body,uint color=PanelBg,bool scroll=false){
 ImGui.PushStyleColor(ImGuiCol.ChildBg,Color(color));
 bool open=ImGui.BeginChild(key,new V(width,height),false,ImGuiWindowFlags.AlwaysUseWindowPadding|(scroll?((key=="view10"||key=="studioCenter")&&timelineHover?ImGuiWindowFlags.NoScrollWithMouse:ImGuiWindowFlags.None):ImGuiWindowFlags.NoScrollbar|ImGuiWindowFlags.NoScrollWithMouse));
 try{if(open)body();}finally{ImGui.EndChild();ImGui.PopStyleColor();}
 }
 bool MainButton(string label,float width=0){
 ImGui.PushStyleColor(ImGuiCol.Button,Color(Violet));ImGui.PushStyleColor(ImGuiCol.ButtonHovered,Color(0xd0baff));ImGui.PushStyleColor(ImGuiCol.ButtonActive,Color(0xa589fa));ImGui.PushStyleColor(ImGuiCol.Text,Color(Ink));
 try{return ImGui.Button(label,new V(width,36*s));}finally{ImGui.PopStyleColor(4);}
 }
 void Mark(V p,float k,uint col){
 var d=ImGui.GetWindowDrawList();V P(float x,float y)=>p+Pt(x*k,y*k);
 uint body=U(col),note=U(Mint);
 d.AddQuadFilled(P(0,25),P(12,6),P(16,11),P(6,25),body);
 d.AddQuadFilled(P(12,6),P(22,17),P(16,22),P(8,13),body);
 d.AddQuadFilled(P(16,16),P(26,6),P(31,6),P(16,22),body);
 d.AddTriangleFilled(P(31,6),P(29,17),P(19,20),body);
 d.AddQuadFilled(P(15,5),P(19,1),P(23,5),P(19,9),note);
 d.AddQuadFilled(P(23,18),P(32,16),P(32,19),P(23,21),note);
 d.AddLine(P(24,19),P(24,26),note,2*s*k);d.AddLine(P(31,18),P(31,24),note,2*s*k);
 d.AddCircleFilled(P(22,26),2.7f*s*k,note);d.AddCircleFilled(P(29,24),2.7f*s*k,note);
 }
 // Keep the same dust distribution across frames and UI scale changes.
 static V DustPoint(int index){
 uint seed=(uint)(index+1);
 float Next(){
 seed=unchecked(seed*1664525u+1013904223u);
 return (seed>>8)/16777216f;
 }
 Next();
 return new V(Next()*2,(Next()+Next()+Next()-1.5f)*.12f);
 }
 static readonly V[] RibbonDust=Enumerable.Range(0,1152).Select(DustPoint).ToArray();
 static (V a,V b,V c,V e) RibbonCurve(bool first,float strand){
 float y=.76f+.023f*strand;
 V a,b,c,e;
 if(first){
 a=new(-.03f,.94f+.1f*strand);b=new(.20f,1.08f+.14f*strand);
 c=new(.32f,.89f+.27f*strand);e=new(.492f,y);
 }else{
 a=new(.492f,y);b=new(.664f,2*y-.89f-.27f*strand);
 c=new(.77f,1.09f+.24f*strand);e=new(1.035f,.21f+.25f*strand);
 }
 return (a,b,c,e);
 }
 static V RibbonPoint(float u,float strand){
 var (a,b,c,e)=RibbonCurve(u<1,strand);
 u%=1;
 float v=1-u;
 return a*(v*v*v)+b*(3*v*v*u)+c*(3*v*u*u)+e*(u*u*u);
 }
 // A separate, tintable ribbon for future themes.
 void WaveRibbon(V p,float w,float h,uint tint){
 var draw=ImGui.GetWindowDrawList();
 V size=new(w,h);
 draw.PushClipRect(p,p+size,true);
 try{
 void Strand(float t,uint color,float thickness){
 for(int segment=0;segment<2;segment++){
 var (a,b,c,e)=RibbonCurve(segment==0,t);
 draw.AddBezierCubic(p+size*a,p+size*b,p+size*c,p+size*e,color,thickness*s,48);
 }
 }
 uint rgb=RawU(tint)&0xffffff;
 for(int j=18;j>0;j--)Strand(0,rgb|((uint)(20-j)<<24),1+j*j*.24f);
 for(int j=-15;j<=15;j++)Strand(j/15f,rgb|((uint)(77-3*Math.Abs(j))<<24),.8f);
 for(int i=0;i<RibbonDust.Length;i++){
 var grain=RibbonDust[i];
 var position=RibbonPoint(grain.X,grain.Y*3);
 position.Y+=grain.Y;
 var point=p+position*size;
 float fade=Math.Clamp(1-Math.Abs(grain.Y)*6,0,1);
 float radius=(.38f+.12f*(i%5))*s;
 uint alpha=(uint)(fade*(40+i%97))<<24;
 draw.AddCircleFilled(point,radius,rgb|alpha,6);
 if(i%19==0){
 draw.AddCircleFilled(point,3*radius,rgb|0x10000000,8);
 draw.AddCircleFilled(point,radius,0x00f6ccff|alpha,8);
 }
 }
 Strand(0,rgb|0xff000000,3);
 Strand(0,0xfff1d4ff,1.15f);
 }finally{draw.PopClipRect();}
 }
 void Cover(float width,float height,int seed,bool banner=false){
 var d=ImGui.GetWindowDrawList();var p=ImGui.GetCursorScreenPos();var q=p+new V(width,height);
 int index=(seed&int.MaxValue)%5;
 uint bg=banner?0x302249u:new uint[]{0x402569,0x13464d,0x692c50,0x23376b,0x633922}[index];
 uint fg=banner?0xcda8ffu:new uint[]{0xc3a0ff,0x70ecd3,0xffa3bd,0x91cfff,0xffc590}[index];
 d.AddRectFilled(p,q,banner?U(bg):RawU(bg),10*s);
 d.PushClipRect(p+Pt(1,2),q-Pt(1,2),true);
 try{
 V F(float x,float y)=>p+new V(width*x,height*y);
 if(banner){
 uint baseTone=Tone(0x302249),primary=Tone(Violet),secondary=Tone(Mint);
 for(int i=0;i<80;i++){
 float t=i/80f;
 uint wash=Blend(baseTone,secondary,(int)(18*t*t));
 d.AddRectFilled(F(t,0),F(t+.013f,1),RawU(wash));
 }
 WaveRibbon(p,width,height,primary);
 }else{
 float cx=.56f;
 uint waveInk=RawU(fg);
 for(int j=7;j>0;j--)d.AddCircleFilled(F(cx,.48f),height*(.13f+.067f*j),waveInk&0x09ffffff,36);
 int count=height<60*s?7:22;
 for(int i=0;i<count;i++){
 float v=(float)i/count;
 uint line=waveInk&0x83ffffff;
 if(index%3==1)d.AddCircle(F(.38f+v*.23f,.5f),height*(.13f+v*.38f),line,42,1*s);
 else d.AddBezierCubic(F(-.1f,.57f+v*.4f),F(.52f,-.92f+1.8f*v),F(.7f,1.85f-2*v),F(1.1f,.02f+.83f*v),line,s);
 }
 }
 }finally{d.PopClipRect();}
 ImGui.Dummy(new V(width,height));
 }
 void Nav(int n,string label,float width=0,bool icons=false){
 bool active=page==n;ImGui.PushStyleColor(ImGuiCol.Button,Color(active?0x302843u:0x16151fu));ImGui.PushStyleColor(ImGuiCol.Text,Color(active?Violet:Muted));
 ImGui.PushStyleVar(ImGuiStyleVar.ButtonTextAlign,new V(.09f,.5f));
 try{
 if(icons){if(RailButton(label,n,active?Violet:White,width))Go(n);}
 else{
 var pos=ImGui.GetCursorScreenPos();
 ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,new V(31*s,ImGui.GetStyle().FramePadding.Y));
 try{if(ImGui.Button(label,new V(width==0?W:width,36*s)))Go(n);}finally{ImGui.PopStyleVar();}
 Symbol(n,pos+Pt(16,18),active?Violet:White);
 Explain(MenuTip(n));
 }
 FocusItem("nav"+n);
 }finally{ImGui.PopStyleVar();ImGui.PopStyleColor(2);}
 }
 Book book=new(1,Array.Empty<Playlist>());string listPath,bookError="";
 Guid lastPlaylist,deleteCard;
 Playlist IdlePlaylist=>playing==null&&page!=4?((page==8?Selected:null)??book.Lists.FirstOrDefault(x=>x.Id==lastPlaylist)):null;
 void PlayIdle(){
 if(IdlePlaylist is Playlist list){StartQueue(list);return;}
 if(page==8){message="Choose Play beside a playlist.";return;}
 if(recent!=null)Listen(recent);else if(tracks.Length>0)LibrarySkip(1);else Go(4);
 }
 void DeletePlaylist(Playlist pl){
 Commit(pl,true);
 if(queue?.ListId==pl.Id){blocked=live;Stop();}
 if(lastPlaylist==pl.Id){lastPlaylist=Guid.Empty;recent=null;}
 deleteCard=Guid.Empty;OpenList(null);message="Playlist deleted. Library tracks kept.";
 }
 void ShuffleControl(){
 bool value=shuffle;if(ImGui.Checkbox("Shuffle",ref value))ToggleShuffle(false);
 if(ImGui.IsItemHovered())ImGui.SetTooltip("Shuffle remaining entries in the playing playlist and future playlist starts.");
 }
 Guid selectedList,addTarget;PlayQueue queue;
 string listName="",listQuery="",renameText="",newTarget="";
 bool favoriteLists,adding,renameList,askDelete,shuffle;
 int repeatMode,dragRow=-1,removeRow=-1;
 readonly List<string> picks=new();
 Playlist Selected=>book.Lists.FirstOrDefault(p=>p.Id==selectedList);
 string Resolve(SongRef item){
 try{
 if(Path.IsPathRooted(item.RelativeFile)||item.RelativeFile.Contains(':'))return null;
 var path=Path.GetFullPath(item.RelativeFile,home);
 return path.StartsWith(Path.TrimEndingDirectorySeparator(home)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)?path:null;
 }catch{return null;}
 }
 int ListUses(string path)=>book.Lists.Count(p=>p.Items.Any(i=>Management.SameFile(Resolve(i),path)));
 readonly CatalogFile playlistFile=new(),routineFile=new(),movementFile=new();
 void ReadBook(){
 listPath=Path.Combine(Path.GetDirectoryName(home),"playlists.json");
 try{book=playlistFile.Load(listPath,Book.Parse,new Book(1,[]),bookError!="");bookError="";}
 catch{bookError="Could not load playlists.json. Check its .bak and .tmp files before making changes.";}
 }
 void Commit(Playlist update,bool delete=false){
 if(bookError!="")throw new IOException(bookError);
 var data=book.Lists.ToList();int at=data.FindIndex(p=>p.Id==update.Id);
 if(delete){if(at>=0)data.RemoveAt(at);}
 else if(at<0)data.Add(update);else data[at]=update;
 var next=new Book(1,data.ToArray());playlistFile.Save(listPath,next,Book.Parse);book=next;
 }
 string CleanList(string name){
 var value=name.Trim().Replace("##","# #");
 if(value.Length==0||value.Length>80)throw new ArgumentException("Enter a playlist name of 1 to 80 characters.");
 return value;
 }
 string Unique(string label){
 string candidate=label;int k=2;
 while(book.Lists.Any(p=>string.Equals(p.Name,candidate,StringComparison.OrdinalIgnoreCase)))candidate=label+" "+k++;
 return candidate;
 }
 Playlist Append(Playlist pl,IEnumerable<string> files){
 var additions=files.Select(f=>new SongRef(Guid.NewGuid(),Path.GetRelativePath(home,f))).ToArray();
 var updated=pl with{Items=pl.Items.Concat(additions).ToArray()};Commit(updated);return updated;
 }
 void OpenList(Playlist list){
 playlistProblem="";selectedList=list?.Id??Guid.Empty;askDelete=renameList=false;dragRow=removeRow=-1;Go(8);
 }
 void NewList(){
 var list=Playlist.Empty(Unique(CleanList(listName)));Commit(list);listName="";OpenList(list);
 }
 void ChooseTracks(Playlist target){
 Go(4);adding=true;addTarget=target?.Id??Guid.Empty;newTarget="";picks.Clear();librarySearch="";favOnly=false;
 }
 void SavePicks(){
 if(picks.Count==0){message="Select at least one track.";return;}
 var dest=book.Lists.FirstOrDefault(x=>x.Id==addTarget)??Playlist.Empty(Unique(CleanList(newTarget)));
 int n=picks.Count;var saved=Append(dest,picks);OpenList(saved);message=$"Added {n} track(s) to {saved.Name}.";
 }
 string ListTime(Playlist pl){
 long ms=0;int unknown=0;
 foreach(var item in pl.Items){
 var path=Resolve(item);
 if(path!=null&&tags.TryGetValue(path,out var info)&&info.Ms>0)ms+=info.Ms;else unknown++;
 }
 var t=TimeSpan.FromMilliseconds(ms);string duration=t.TotalHours>=1?$"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}":$"{(int)t.TotalMinutes}:{t.Seconds:00}";
 return $"{pl.Items.Length} tracks   /   {duration}"+(unknown==0?"":$"   + {unknown} pending or missing");
 }
 void StartQueue(Playlist pl,int at=-1){
 if(pl.Items.Length==0){message="Add tracks before playing.";return;}
 RunQueue(new PlayQueue(pl,at,shuffle),1);
 }
 void RunQueue(PlayQueue q,int dir){
 blocked=live;Stop();int skipped=0;
 for(int i=0;i<q.Order.Length;i++){
 string f=Resolve(q.Order[q.Index]);
 if(f!=null&&File.Exists(f)){
 try{
 var ms=tags.TryGetValue(f,out var info)&&info.Ms>0?info.Ms:Sound.Length(f);
 var m=new Mix(0,Song(f),f,ms/1000f,0,ms);
 Begin(m,true,0,false,true);queue=q;lastPlaylist=q.ListId;recent=m;
 if(skipped>0)message=$"Skipped {skipped} unavailable track(s).";
 return;
 }catch{Stop();}
 }
 skipped++;if(!q.Step(dir,repeatMode==1))break;
 }
 message="Playback stopped. No playable tracks left in this direction.";
 }
 void QueueNext(int dir,bool manual){
 var q=queue;if(q==null)return;
 if(q.Step(dir,manual||repeatMode==1))RunQueue(q,dir);
 else{blocked=live;Stop();message="Playlist finished.";}
 }
 void CycleMode(){
 repeatMode=(repeatMode+1)%3;
 if(queue!=null&&score!=null)score.Loop=repeatMode==2;
 }
 string Mode=>repeatMode==2?"One":repeatMode==1?"All":"Off";
 void SelectionTools(){
 if(!adding){
 JoinRow(195);if(Btn("Select multiple"))ChooseTracks(null);
 return;
 }
 Accent($"Add to playlist     /     {picks.Count} selected");
 var dest=book.Lists.FirstOrDefault(x=>x.Id==addTarget);
 ImGui.SetNextItemWidth(W*.4f);
 if(ImGui.BeginCombo("##destination",dest?.Name??"New playlist")){
 try{
 if(ImGui.Selectable("New playlist##new",dest==null))addTarget=Guid.Empty;
 foreach(var p in book.Lists.OrderByDescending(p=>p.Favorite).ThenBy(p=>p.Name))
 if(ImGui.Selectable(p.Name+"##"+p.Id,dest?.Id==p.Id))addTarget=p.Id;
 }finally{ImGui.EndCombo();}
 }
 if(addTarget==Guid.Empty){Same();ImGui.SetNextItemWidth(-1);ImGui.InputTextWithHint("##newtarget","Playlist name",ref newTarget,81);}
 if(Btn("Select visible"))foreach(var f in Visible()){if(!picks.Contains(f))picks.Add(f);}
 Same();if(Btn("Clear"))picks.Clear();Same();if(MainButton("Add selected")){SavePicks();return;}
 Same();if(Btn("Cancel")){adding=false;picks.Clear();}
 }
 void PickRow(string f){
 ImGui.PushID(f);try{
 bool chosen=picks.Contains(f);if(ImGui.Checkbox("##pick",ref chosen)){if(chosen)picks.Add(f);else picks.Remove(f);}
 Same();if(Btn("Play"))PlayFile(f);Same();var t=tags.GetValueOrDefault(f);
 Text(Fit(Song(f)+"   /   "+SongArtist(f)+"   "+(t==null?"":Clock(t.Ms/1000f)),W));
 }finally{ImGui.PopID();}
 }
 Routine playlistSound;
 long? playlistStarted;
 string playlistCueNotice="";
 void ResetPlaylistTransport(){
 playlistStarted=null;playlistCueNotice="";RestoreSetWindow();
 }
 // XIV owns the actual audio. This clock estimates progress from an accepted Play cue.
 void PlaylistTransport(long now,Func<bool,bool> send){
 var list=playlistSound;
 int total=list.MusicEnd;
 int at=(int)Math.Clamp(now-(playlistStarted??now),0L,total);
 int index=list.Locate(at,out int start);
 string TrackName(int i)=>Song(Resolve(list.Audio[i].Song));
 if(index<0)Tint("Playlist finished",Mint);
 else{
 string title=TrackName(index);
 Text(Fit($"Track {index+1} / {list.Audio.Length}    "+title,W));Explain(title.Replace("%","%%"));
 if(index+1<list.Audio.Length){
 string next=TrackName(index+1);
 Tint(Fit("Next in "+Clock((start+list.Audio[index].Ms-at)/1000f)+"   /   "+next,W),Mint);
 Explain(next.Replace("%","%%"));
 }else Tint("Last track",Mint);
 }
 ImGui.ProgressBar(at/(float)total,new V(-1,5*s),"");
 Text("Estimated   "+Clock(at/1000f)+" / "+Clock(total/1000f));
 bool running=playlistStarted.HasValue&&at<total;
 ImGui.BeginDisabled(running);
 bool play=MainButton("Play",80*s);
 ImGui.EndDisabled();
 Same();bool stop=Btn("Stop");
 Same();if(miniSet){if(Btn("Open playlist"))RestoreSetWindow();}
 else if(Btn("Mini Player")){ReleaseItem();miniSet=true;}
 if(play||stop){
 if(send(play)){playlistStarted=play?now:null;playlistCueNotice="";}
 else playlistCueNotice=play?"Could not start /beam. Check readiness and try again.":"Could not stop. Try /smirk before restoring.";
 }
 if(playlistCueNotice!="")ImGui.TextWrapped(playlistCueNotice);
 }
 string playlistProblem="";
 void ClosePlaylistSound(){
 ResetPlaylistTransport();playlistSound=null;
#if SOUNDTRACK_LAB
 CloseSoundtrack();
#endif
 }
 void SharePlaylist(Playlist list){
 playlistProblem="";
 if(playing!=null||PerformanceBusy||runSetup){playlistProblem="Stop playback and sharing before preparing a playlist.";return;}
 if(list.Items.Length==0){playlistProblem="Add tracks before sharing.";return;}
 var audio=new List<Clip>();long duration=0;
 foreach(var item in list.Items){
 var path=Resolve(item);
 if(!File.Exists(path)||!tags.TryGetValue(path,out var tag)||tag.Ms<=0){
 playlistProblem=$"Check track {audio.Count+1} in Music Library and refresh metadata before sharing.";return;}
 duration+=tag.Ms;
 if(duration>3600000){playlistProblem="A PlayerSync soundtrack can be up to one hour long.";return;}
 audio.Add(new Clip(item,tag.Ms){SourceMs=tag.Ms});
 }
#if SOUNDTRACK_LAB
 if(soundPrep==null){playlistProblem="PlayerSync soundtrack preparation is unavailable. Check Penumbra and reload Motif.";return;}
 if(soundPrep.Busy||soundClock.Active){playlistProblem="Restore the current soundtrack first.";return;}
 soundConsent=trySilentCue=delayedSound=false;soundError="";
#endif
 playlistSound=Routine.New(list.Name) with{Audio=audio.ToArray()};
 }
 void Playlists(){
 if(playlistSound!=null){
 if(Btn("<  Back to playlist")){ClosePlaylistSound();return;}
 Same();Title(Fit(playlistSound.Name,W*.55f),1.22f);
 Tint("PlayerSync   /   "+playlistSound.Audio.Length+" tracks   /   "+Stamp(playlistSound.MusicEnd),Mint);
 ImGui.TextWrapped("One continuous soundtrack in playlist order. Shuffle, repeat and skipping are local only. Confirm listener downloads, then use /beam to start and /smirk to stop before leaving this page.");
#if SOUNDTRACK_LAB
 SoundtrackPanel();
#endif
 return;
 }
 if(bookError!=""){ImGui.TextWrapped(bookError);if(Btn("Retry loading playlists"))ReadBook();return;}
 if(Selected is Playlist pl){PlaylistDetail(pl);return;}
 Title("Playlists");ImGui.TextWrapped("Create a music playlist and dance freely. Switch animations whenever you like without interrupting your music.");
 Gap();ImGui.SetNextItemWidth(W*.55f);ImGui.InputTextWithHint("##listname","Name your playlist",ref listName,81);
 Same();if(MainButton("+  Create playlist")){NewList();return;}FocusItem("playlist");
 ImGui.SetNextItemWidth(W*.55f);ImGui.InputTextWithHint("##listquery","Search playlists",ref listQuery,120);FocusItem("listSearch");
 Same();ImGui.Checkbox("Favorites only",ref favoriteLists);FocusItem("listFav");Same();ShuffleControl();
 if(queue!=null){Tint(Fit($"Playing   /   {queue.Name}    {queue.Index+1} of {queue.Order.Length}",W),Mint);}
 if(book.Lists.Length==0)Tint("Create a playlist here or select tracks in Music library.");
 int n=0;
 foreach(var item in book.Lists.Where(l=>(!favoriteLists||l.Favorite)&&Has(l.Name,listQuery)).OrderByDescending(l=>l.Favorite).ThenBy(l=>l.Name)){
 n++;Box("pl"+item.Id,0,(deleteCard==item.Id?158:84)*s,()=>{
 var p=ImGui.GetCursorScreenPos();float w=W;
 Art(52*s,52*s,item.Items.Length==0?null:Resolve(item.Items[0]));
 ImGui.SetCursorScreenPos(p+Pt(66,1));Text(Fit(item.Name,w-370*s));
 ImGui.SetCursorScreenPos(p+Pt(66,28));Tint(Fit(ListTime(item),w-370*s),queue?.ListId==item.Id?Mint:Muted);
 ImGui.SetCursorScreenPos(p+new V(w-294*s,10*s));
 if(Btn(item.Favorite?"Fav +":"Fav"))Commit(item with{Favorite=!item.Favorite});Same();
 if(Btn("Play"))StartQueue(item);Same();if(Btn("Open"))OpenList(item);Same();
 if(Btn("Delete"))deleteCard=item.Id;
 if(deleteCard==item.Id){
 ImGui.SetCursorScreenPos(p+Pt(0,62));
 Tint(queue?.ListId==item.Id?"Stop playback and delete this playlist? Songs stay in your library.":"Delete this playlist? Songs stay in your library.",0xffcf9d);
 if(Btn("Confirm delete"))DeletePlaylist(item);Same();if(Btn("Cancel"))deleteCard=Guid.Empty;
 }
 });
 if(page!=8||Selected!=null)return;
 }
 if(n==0&&book.Lists.Length>0)Tint("No matching playlists.");
 }
 void PlaylistDetail(Playlist pl){
 if(Btn("<  Playlists")){OpenList(null);return;}Same();Title(Fit(pl.Name,W*.7f),1.22f);
 Tint(ListTime(pl));Gap(1);
 if(MainButton("Play"))StartQueue(pl);JoinRow(170);
 if(Btn("PlayerSync soundtrack")){SharePlaylist(pl);return;}
 Explain("Prepare the playlist for paired listeners. Local Play stays private.");
 JoinRow(95);
 if(Btn("+ Tracks")){ChooseTracks(pl);return;}Same();
 ShuffleControl();
 Same();if(Btn("Repeat: "+Mode))CycleMode();Same();
 if(Btn(pl.Favorite?"Fav +":"Fav"))Commit(pl with{Favorite=!pl.Favorite});
 if(playlistProblem!="")ImGui.TextWrapped(playlistProblem);
 if(Btn("Rename")){renameText=pl.Name;renameList=true;askDelete=false;}Same();
 if(Btn("Duplicate")){var copy=pl.Copy(Unique(pl.Name[..Math.Min(68,pl.Name.Length)]+" copy"));Commit(copy);OpenList(copy);return;}Same();
 if(Btn("Delete")){askDelete=true;renameList=false;}
 if(renameList){
 ImGui.SetNextItemWidth(W*.55f);ImGui.InputText("##rename",ref renameText,81);Same();
 if(Btn("Save name")){string name=CleanList(renameText);
 if(book.Lists.Any(x=>x.Id!=pl.Id&&x.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))message="That name is already in use.";
 else{Commit(pl with{Name=name});renameList=false;return;}}
 Same();if(Btn("Cancel"))renameList=false;
 }
 if(askDelete){
 Tint("Delete this playlist? Tracks stay in your library.",0xffcf9d);
 if(Btn("Confirm delete")){DeletePlaylist(pl);return;}Same();if(Btn("Cancel"))askDelete=false;
 }
 if(pl.Items.Length==0){Tint("Choose + Tracks to build your playlist.");return;}
 if(queue?.ListId==pl.Id){
 var q=queue;
 string upcoming=repeatMode==2?"Repeating current track":q.Index+1<q.Order.Length?"Next   /   "+Song(Resolve(q.Order[q.Index+1])??"Missing track"):repeatMode==1?"Repeating playlist":"Last track";
 Tint(Fit(upcoming,W),Mint);
 if(!pl.Items.Select(x=>x.Id).Order().SequenceEqual(q.Order.Select(x=>x.Id).Order())||!q.Shuffled&&!pl.Items.SequenceEqual(q.Order))Tint("Restart the playlist to hear your edits.");
 }
 else Tint("Drag a number to reorder. Play starts at that entry.");
 if(removeRow>=0&&removeRow<pl.Items.Length){
 Tint(Fit("Remove from playlist only: "+Path.GetFileName(Resolve(pl.Items[removeRow])),W));
 if(Btn("Confirm removal")){Commit(pl with{Items=pl.Items.Where((x,i)=>i!=removeRow).ToArray()});removeRow=-1;return;}Same();if(Btn("Cancel"))removeRow=-1;
 }
 bool show=ImGui.BeginChild("order"+pl.Id,new V(0,Math.Max(165*s,ImGui.GetContentRegionAvail().Y-4*s)),false);
 try{if(show)OrderRows(pl);}finally{ImGui.EndChild();}
 }
 void OrderRows(Playlist pl){
 int target=-1;var mouse=ImGui.GetIO().MousePos;
 for(int i=0;i<pl.Items.Length;i++){
 var item=pl.Items[i];var f=Resolve(item);var p=ImGui.GetCursorScreenPos();float w=W;
 bool hover=ImGui.IsMouseHoveringRect(p,p+new V(w,48*s));
 if(hover&&dragRow>=0){target=i;ImGui.GetWindowDrawList().AddRectFilled(p,p+new V(w,44*s),U(0x443962),6*s);}
 ImGui.PushID(item.Id.ToString());
 try{
 ImGui.Button($"{i+1:00}##move",Pt(42,40));
 if(ImGui.IsItemActivated()){dragRow=i;removeRow=-1;}
 if(ImGui.IsItemHovered())ImGui.SetTooltip("Drag to reorder");
 var info=f==null?null:tags.GetValueOrDefault(f);
 ImGui.SetCursorScreenPos(p+Pt(52,0));
 bool active=queue!=null&&queue.Order[queue.Index].Id==item.Id;
 Tint(Fit(f==null?"Missing track":Song(f),w-303*s),active?Mint:White);
 ImGui.SetCursorScreenPos(p+Pt(52,22));
 Tint(Fit(info==null||info.Ms<=0?"Unavailable or indexing":Clock(info.Ms/1000f)+"   "+SongArtist(f),w-303*s));
 ImGui.SetCursorScreenPos(p+new V(w-240*s,4*s));
 if(Btn("Play"))StartQueue(pl,i);Same();
 if(Btn("Up")&&i>0){Commit(pl.Move(i,i-1));removeRow=-1;return;}Same();
 if(Btn("Down")&&i<pl.Items.Length-1){Commit(pl.Move(i,i+1));removeRow=-1;return;}Same();
 if(Btn("Remove"))removeRow=i;
 ImGui.SetCursorScreenPos(p+Pt(0,40));ImGui.Dummy(Pt(1,1));
 }finally{ImGui.PopID();}
 }
 if(dragRow>=0){
 if(!ImGui.IsMouseDown(ImGuiMouseButton.Left)){
 int from=dragRow;dragRow=-1;
 if(from!=target&&target>=0&&from<pl.Items.Length)Commit(pl.Move(from,target));
 }else{
 var top=ImGui.GetWindowPos().Y;
 if(mouse.Y<top+24*s)ImGui.SetScrollY(ImGui.GetScrollY()-7*s);
 else if(mouse.Y>top+ImGui.GetWindowHeight()-24*s)ImGui.SetScrollY(ImGui.GetScrollY()+7*s);
 }}
 }

 bool showNotices;
 const string ThirdParty="""
Motif | Third-party notices

Bundled with the plugin
NAudio 2.3.0 / MIT / Mark Heath
NAudio.Core, NAudio.WinMM and NAudio.Wasapi
https://github.com/naudio/NAudio
See NAudio-LICENSE.txt for the complete notice.

OggVorbisEncoder 1.2.2 / MIT / Steve Lillis
https://github.com/SteveLillis/.NET-Ogg-Vorbis-Encoder
See OggVorbisEncoder-LICENSE.txt for the complete notice.

Provided by the game plugin environment
Dalamud / AGPL-3.0 / https://github.com/goatcorp/Dalamud
Dear ImGui / MIT / https://github.com/ocornut/imgui
FFXIVClientStructs / MIT / https://github.com/aers/FFXIVClientStructs
Lumina / WTFPL / https://github.com/NotAdam/Lumina
Lumina.Excel / WTFPL / https://github.com/NotAdam/Lumina.Excel
.NET runtime / MIT and third-party notices / https://github.com/dotnet/runtime

Separate relay runtime
Node.js / MIT and third-party notices / https://github.com/nodejs/node/blob/main/LICENSE
The relay uses built-in Node.js modules. Node.js is installed separately.

These notices describe third-party projects. They do not grant rights to Motif, its artwork or music.
""";
 const string EncoderLicense="""
MIT License

Copyright (c) 2016 Steve Lillis

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
""";
 const string AudioLicense="""
NAudio 2.3.0 — NAudio.Core, NAudio.WinMM and NAudio.Wasapi
https://github.com/naudio/NAudio
Copyright 2020 Mark Heath

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
""";
 void AboutHeader(){
 var p=ImGui.GetCursorScreenPos();Mark(p,1.65f,Violet);
 ImGui.SetCursorScreenPos(p+Pt(64,5));Title("motif.",2f);
 // The mark is drawn directly, so its note heads don't contribute to ImGui layout.
 ImGui.SetCursorScreenPos(new V(p.X,Math.Max(ImGui.GetCursorScreenPos().Y,p.Y+57*s)));
 }
 static readonly string[] AboutThanks=["Yuuki S.","Sebastriel S.","Dakota F.","Genavieve D."];
 void AboutPage(){
 AboutHeader();
 ImGui.TextWrapped("Meet the people behind Motif and explore the open-source tools that make it possible.");Gap(4);Tint("By Cilian    /    Alpha    "+PluginVersion,Mint);
 Gap(12);ImGui.Separator();Gap(14);
 ImGui.TextWrapped("Motif began with a song and a simple wish to help Inara M. dance to the music she loved.");
 Gap(12);ImGui.PushStyleColor(ImGuiCol.Text,Color(Violet));
 try{Title("Inspired by Inara M.",1.25f);}finally{ImGui.PopStyleColor();}
 Gap(3);Tint("Stay Shiny.",Mint);
 Gap(18);Tint("WITH THANKS TO",Mint);FocusItem("credits");Gap(5);
 foreach(var person in AboutThanks)Text(person);
 Gap(6);
 ImGui.TextWrapped("Anyone who has ever heard a song and been unable to stop themselves from moving.");
 Gap(16);ImGui.Separator();Gap(8);
 if(Btn(showNotices?"Hide third-party licenses":"Third-party licenses"))showNotices=!showNotices;FocusItem("licenses");
 Tint("Motif plugin and relay   /   AGPL-3.0-only",Mint);
 if(showNotices)ImGui.TextWrapped("Source code and license are included with this build. Motif comes without warranty.");
 if(!showNotices)return;
 Gap(8);ImGui.TextWrapped(ThirdParty);Gap(10);Tint("NAUDIO    /    MIT LICENSE",Mint);
 ImGui.TextWrapped(AudioLicense);
 Gap(10);Tint("OGGVORBISENCODER    /    MIT LICENSE",Mint);
 ImGui.TextWrapped(EncoderLicense);
 }
 static readonly (int Page,string Full,string Short)[] AllSections=[
 (6,"Home","Home"),(10,"Motif Sets","Sets"),(12,"Motif Live","Live"),(4,"Music Library","Music"),
 (8,"Playlists","Playlists"),(11,"Movement Library","Moves"),(3,"Performances","Shows")];
 static readonly (int Page,string Full,string Short)[] DefaultSections=AllSections.Where(item=>item.Page!=12).ToArray();
 (int Page,string Full,string Short)[] Sections=>prefs.ShowMotifLive?AllSections:DefaultSections;
 // Paths use a 20-unit square so icons stay sharp with Dalamud UI scaling.
 static readonly Dictionary<int,int[][]> Symbols=new(){
 [6]=[[2,10,10,3,18,10],[4,9,4,17,8,17,8,12,12,12,12,17,16,17,16,9]],
 [10]=[[2,7,10,3,18,7,10,11,2,7],[2,11,10,15,18,11],[2,14,10,18,18,14]],
 [12]=[[6,6,4,10,6,14],[14,6,16,10,14,14],[3,3,1,10,3,17],[17,3,19,10,17,17],[10,8,10,12]],
 [4]=[[7,15,7,5,17,3,17,13,14,15,12,14,13,12,17,12],[7,14,4,14,2,16,4,18,7,16],[7,8,17,6]],
 [8]=[[2,5,17,5],[2,10,10,10],[2,15,8,15],[13,10,18,14,13,18,13,10]],
 [11]=[[9,3,11,3,11,5,9,5,9,3],[2,5,9,8,17,3],[9,8,11,12,5,18],[11,12,16,13,18,17]],
 [3]=[[2,17,2,3,18,3,18,17],[2,4,7,5,5,10,2,12,5,17],[18,4,13,5,15,10,18,12,15,17]],
 [9]=[[7,2,13,2],[8,2,8,8,3,17,17,17,12,8,12,2],[6,12,14,12]],
 [5]=[[2,5,6,5],[10,5,18,5],[2,14,11,14],[15,14,18,14],[6,3,10,3,10,7,6,7,6,3],[11,12,15,12,15,16,11,16,11,12]],
 [13]=[[10,5,10,6],[8,9,10,9,10,15],[7,15,13,15]],
 [0]=[[3,10,17,10],[10,3,10,17]],
 [-1]=[[7,4,13,10,7,16]],[-2]=[[13,4,7,10,13,16]],
 [-3]=[[8,6,13,10,8,14,8,6]]
 };
 void Symbol(int id,V center,uint tint){
 var d=ImGui.GetWindowDrawList();var color=U(tint);
 if(id is 13 or -3)d.AddCircle(center,9*s,color,28,1.45f*s);
 foreach(var path in Symbols[id]){
 V P(int i)=>center+Pt(path[i]-10,path[i+1]-10);
 for(int i=2;i<path.Length;i+=2)d.AddLine(P(i-2),P(i),color,1.65f*s);
 }
 }
 bool RailButton(string label,int icon,uint tint,float width=0){
 var origin=ImGui.GetCursorScreenPos();if(width==0)width=W;
 bool hit=ImGui.Button("##"+label,new V(width,36*s));
 Symbol(icon,origin+new V(width/2,18*s),tint);Explain(label);
 return hit;
 }
 void Sidebar(){
 bool slim=SlimNav;
 var p=ImGui.GetCursorScreenPos();
 Mark(p+new V(slim?W/2-15*s:0,0),1,Violet);
 if(slim)ImGui.Dummy(Pt(1,32));
 else{ImGui.SetCursorScreenPos(p+Pt(35,1));Title("motif.",1.42f);Same();}
 if(RailButton(slim?"Expand":"Collapse",slim?-1:-2,White)){prefs.CollapseNav=!prefs.CollapseNav;SavePrefs();}
 Gap(4);TourLinks(slim);
 foreach(var item in Sections)Nav(item.Page,item.Full,0,slim);
 if(prefs.ShowMovementLab)Nav(9,"Movement Lab",0,slim);
 Gap(4);CreateAction(W,slim);
 ImGui.SetCursorPosY(Math.Max(ImGui.GetCursorPosY(),ImGui.GetWindowHeight()-118*s));
 Nav(5,"Settings",0,slim);ImGui.Separator();Nav(13,"About Motif",0,slim);ShadeTour();
 }
 static readonly string[] NavigationOptions=["Auto","Top","Sidebar"];
 bool TopNav=>prefs.Navigation switch{"Top"=>true,"Sidebar"=>false,_=>Workspace==2};
 bool SlimNav=>(Workspace==1)!=prefs.CollapseNav;
 void GalleryNav(){
 float width=W;
 var p=ImGui.GetCursorScreenPos();Mark(p+Pt(0,3),.92f,Violet);
 ImGui.SetCursorScreenPos(p+Pt(35,5));Title("motif.",1.16f);
 float gap=4*s,icon=36*s;
 ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing,new V(gap,0));
 try{
 // Measure in the active font. Keep actions and the tour accessible at minimum width.
 float tourWidth=ImGui.CalcTextSize("Tour this page").X+ImGui.GetStyle().FramePadding.X*2+6*s;
 float createWidth=ImGui.CalcTextSize("+  Create").X+24*s;
 int tools=prefs.ShowMovementLab?3:2;
 float room=width-(ImGui.GetItemRectMax().X-p.X)-tools*icon-createWidth-tourWidth-(Sections.Length+tools+2)*gap;
 float Size(string label)=>ImGui.CalcTextSize(label).X+50*s;
 bool full=Sections.Sum(x=>Size(x.Full))<=room;
 bool icons=!full&&Sections.Sum(x=>Size(x.Short))>room;
 foreach(var item in Sections){
 Same();
 var label=full||icons?item.Full:item.Short;
 Nav(item.Page,label,icons?icon:Size(label),icons);
 }
 Same();Nav(5,"Settings",icon,true);Same();Nav(13,"About Motif",icon,true);
 if(prefs.ShowMovementLab){Same();Nav(9,"Movement Lab",icon,true);}
 Same();CreateAction(createWidth);Same();TourLinks();ShadeTour();
 }finally{ImGui.PopStyleVar();}
 }
 void CreateAction(float width,bool icons=false){
 if(icons?RailButton("Create",0,Mint):MainButton("+  Create",width)){quickChoice=askNewSet=false;ImGui.OpenPopup("newItem");}FocusItem("create");Explain(MenuTip(0));
 if(ImGui.BeginPopup("newItem")){try{CreateMenu();}finally{ImGui.EndPopup();}}
 }
 static int Seed(string path){int h=7;foreach(char c in path)h=unchecked(h*31+c);return h;}

 static string Short(Mix m)=>m.Label!=""?m.Label:m.Name.Split(" / ")[0];
 void Listen(Mix m){lastPlaylist=Guid.Empty;blocked=live;Begin(m,true);recent=m;}
 Mix recent,edit,pending;
 void PlayFile(string path){int n=Sound.Length(path);Listen(new Mix(0,Song(path),path,n/1000f,0,n));}
 public sealed record Booking(Guid Id,Guid SetId,DateOnly Day,int Minute,string Club,string Location){public Address Housing {get;init;}}
 public sealed record Address(string World,string District,int Ward,int Plot);
 static readonly string[] Districts={"Mist","Goblet","Lavender Beds","Empyreum","Shirogane"};
 string[] worldNames;
 string[] Worlds(){
 if(worldNames!=null)return worldNames;
 if(sheets==null)return [];
 try{var names=WorldList().Where(x=>x.IsPublic).Select(x=>x.Name.ExtractText()).Where(x=>x.Length>0&&x.All(char.IsAsciiLetter)).Distinct().OrderBy(x=>x).ToArray();
 if(names.Length>0)worldNames=names;return names;}catch{return [];}
 }
 string Route(Address a){
 if(a==null||a.Ward is <1 or >30||a.Plot is <1 or >60||!Districts.Contains(a.District)||!Worlds().Contains(a.World))return null;
 return $"/li {a.World} {(a.District=="Lavender Beds"?"lavender":a.District.ToLowerInvariant())} {a.Ward} {a.Plot}";
 }
 static string AddressText(Address a)=>$"{a.World} / {a.District} / Ward {a.Ward} / Plot {a.Plot}";
 string server="",district="",ward="",plot="";
 Address Destination(){
 int.TryParse(ward,out int w);int.TryParse(plot,out int p);
 return new(server,district,w,p);
 }
 bool HasAddress=>server!=""||district!=""||ward!=""||plot!="";
 void AddressFields(){
 Text("Server");ImGui.SetNextItemWidth(-1);
 if(ImGui.BeginCombo("##world",server==""?"Choose a world":server)){
 foreach(var name in Worlds()){if(ImGui.Selectable(name,server==name))server=name;if(server==name)ImGui.SetItemDefaultFocus();}
 ImGui.EndCombo();}
 Text("Housing district");ImGui.SetNextItemWidth(-1);
 if(ImGui.BeginCombo("##district",district==""?"Choose a district":district)){
 foreach(var name in Districts)if(ImGui.Selectable(name,district==name))district=name;
 ImGui.EndCombo();}
 Text("Ward");Same();ImGui.SetNextItemWidth(60*s);ImGui.InputTextWithHint("##ward","1-30",ref ward,3,ImGuiInputTextFlags.CharsDecimal);
 Same();Text("Plot");Same();ImGui.SetNextItemWidth(60*s);ImGui.InputTextWithHint("##plot","1-60",ref plot,3,ImGuiInputTextFlags.CharsDecimal);
 if(HasAddress){Same();if(Btn("Clear address"))server=district=ward=plot="";}
 if(HasAddress)Tint(Route(Destination())??"Choose a world, district, ward 1-30 and plot 1-60.");
 }
 void GoToVenue(Address address){
 var cmd=Route(address);
 if(cmd==null){scheduleNote="Check the housing address.";return;}
 try{
 if(commands==null||!commands.Commands.ContainsKey("/li")){scheduleNote="Enable Lifestream to travel.";return;}
 scheduleNote=commands.ProcessCommand(cmd)?"Sent to Lifestream: "+cmd:"Lifestream did not accept the command.";
 }catch(Exception ex){scheduleNote="Travel failed. "+ex.Message;}
 }
 Guid listDelete;
 string listIssue="";
 void DeleteFromList(Guid id){
 if(setError!=""||work!=null||listDelete!=id||!catalog.Sets.Any(x=>x.Id==id))return;
 var next=catalog with{Sets=catalog.Sets.Where(x=>x.Id!=id).ToArray(),Bookings=catalog.Bookings.Where(x=>x.SetId!=id).ToArray()};
 try{routineFile.Save(setsPath,next,SetCatalog.Parse);catalog=next;listDelete=Guid.Empty;listIssue="";}
 catch(Exception ex){listIssue="Could not delete set. "+ex.Message;}
 }
 
 static readonly System.Globalization.CultureInfo CalendarCulture=System.Globalization.CultureInfo.InvariantCulture;
 DateOnly calendarDay=DateOnly.FromDateTime(DateTime.Now);
 Guid bookingSet,bookingId,pendingOpen;
 bool showBooking,confirmBooking;
 string club="",venue="",dateText="",timeText="",bookingIssue="",scheduleNote="";
 static string LocalTime(int minute)=>$"{minute/60:00}:{minute%60:00}";
 Booking[] DayList(DateOnly day)=>catalog.Bookings.Where(b=>b.Day==day).OrderBy(b=>b.Minute).ThenBy(b=>b.Club).ToArray();
 string SetLabel(Guid id)=>catalog.Sets.FirstOrDefault(x=>x.Id==id)?.Name??"Select a saved set";
 void EditBooking(Guid id,Booking existing=null){
 bookingSet=id;bookingId=existing?.Id??Guid.Empty;club=existing?.Club??"";venue=existing?.Location??"";
 var a=existing?.Housing;server=a?.World??"";district=a?.District??"";ward=a?.Ward.ToString()??"";plot=a?.Plot.ToString()??"";
 dateText=(existing?.Day??calendarDay).ToString("yyyy-MM-dd",CalendarCulture);
 timeText=LocalTime(existing?.Minute??1200);bookingIssue=scheduleNote="";confirmBooking=false;showBooking=true;
 }
 bool SaveBooking(bool remove=false){
 bookingIssue="";
 if(setError!=""||!catalog.Sets.Any(x=>x.Id==bookingSet)){bookingIssue="Choose a saved set first.";return false;}
 if(!DateOnly.TryParseExact(dateText.Trim(),"yyyy-MM-dd",CalendarCulture,System.Globalization.DateTimeStyles.None,out var day)||!TimeOnly.TryParseExact(timeText.Trim(),"HH:mm",CalendarCulture,System.Globalization.DateTimeStyles.None,out var time)){
 if(!remove){bookingIssue="Enter a valid date (YYYY-MM-DD) and local time (HH:mm).";return false;}
 day=calendarDay;time=default;
 }
 if(!remove&&HasAddress&&Route(Destination())==null){bookingIssue="Complete or clear the housing address.";return false;}
 if(!remove&&(club.Trim()==""||(!HasAddress&&venue.Trim()==""))){bookingIssue="Enter a club name and location.";return false;}
 var list=catalog.Bookings.Where(b=>b.Id!=bookingId).ToList();
 if(!remove){
 var entry=new Booking(bookingId==Guid.Empty?Guid.NewGuid():bookingId,bookingSet,day,time.Hour*60+time.Minute,club.Trim(),venue.Trim()){Housing=HasAddress?Destination():null};
 if(list.Any(b=>b.SetId==entry.SetId&&b.Day==day&&b.Minute==entry.Minute&&string.Equals(b.Club,entry.Club,StringComparison.OrdinalIgnoreCase)&&b.Housing==entry.Housing&&string.Equals(b.Location,entry.Location,StringComparison.OrdinalIgnoreCase))){bookingIssue="This booking already exists.";return false;}
 list.Add(entry);}
 var updated=catalog with{Bookings=list.ToArray()};
 try{routineFile.Save(setsPath,updated,SetCatalog.Parse);}catch(Exception ex){bookingIssue="Could not save booking. "+ex.Message;return false;}
 catalog=updated;if(!remove)calendarDay=day;
 scheduleNote=remove?"Booking removed.":$"Scheduled for {day:MMM d, yyyy} at {LocalTime(time.Hour*60+time.Minute)} local time.";
 if(page==10)feedback=scheduleNote;
 return true;
 }
 void BookingPopup(){
 if(showBooking){ImGui.OpenPopup("Schedule a set###schedule");showBooking=false;}
 if(!ImGui.IsPopupOpen("Schedule a set###schedule"))return;
 ImGui.SetNextWindowSizeConstraints(Pt(440,0),new V(690*s,ImGui.GetIO().DisplaySize.Y*.92f));
 if(!ImGui.BeginPopup("Schedule a set###schedule"))return;
 try{
 Title(bookingId==Guid.Empty?"Schedule a set":"Edit booking",1.22f);
 if(confirmBooking){
 ImGui.TextWrapped("Remove this booking from the calendar? The set stays in your library.");
 if(Btn("Keep booking"))confirmBooking=false;Same();if(Btn("Remove booking")&&SaveBooking(true))ImGui.CloseCurrentPopup();
 }else{
 Text("Motif Set");ImGui.SetNextItemWidth(-1);
 if(ImGui.BeginCombo("##bookSet",SetLabel(bookingSet))){
 foreach(var set in catalog.Sets.Reverse())if(ImGui.Selectable(set.Name+"##"+set.Id,bookingSet==set.Id))bookingSet=set.Id;
 ImGui.EndCombo();}
 Text("Club name");ImGui.SetNextItemWidth(-1);ImGui.InputText("##club",ref club,100);
 Text("Location or notes");ImGui.SetNextItemWidth(-1);ImGui.InputTextWithHint("##venue","Optional with a housing address",ref venue,160);
 ImGui.Separator();Tint("Lifestream travel   /   Optional",Mint);AddressFields();ImGui.Separator();
 Text("Date and local time");ImGui.SetNextItemWidth(155*s);ImGui.InputText("##day",ref dateText,11);Same();ImGui.SetNextItemWidth(90*s);ImGui.InputText("##hour",ref timeText,6);
 Tint("YYYY-MM-DD    /    24-hour time    /    Manual start");
 if(MainButton("Save booking")&&SaveBooking())ImGui.CloseCurrentPopup();
 Same();if(Btn("Cancel"))ImGui.CloseCurrentPopup();
 if(bookingId!=Guid.Empty){Same();if(Btn("Remove..."))confirmBooking=true;}
 }
 if(bookingIssue!="")ImGui.TextWrapped(bookingIssue.Replace("%","%%"));
 }finally{ImGui.EndPopup();}
 }
 void VisitSet(Guid id){
 var target=catalog.Sets.FirstOrDefault(x=>x.Id==id);if(target==null)return;
 if(work?.Id!=id&&DirtySet){pendingOpen=id;scheduleNote="";return;}
 pendingOpen=Guid.Empty;if(work?.Id!=id)OpenSet(target);Go(10);
 }
 void CalendarGrid(){
 var first=calendarDay.AddDays(1-calendarDay.Day);
 ImGui.BeginDisabled(first.Year==1&&first.Month==1);
 if(Btn("<##month"))calendarDay=first.AddMonths(-1);ImGui.EndDisabled();
 Same();Text(first.ToString("MMMM yyyy",CalendarCulture));Same();
 ImGui.BeginDisabled(first.Year==9999&&first.Month==12);
 if(Btn(">##month"))calendarDay=first.AddMonths(1);ImGui.EndDisabled();
 Same();if(Btn("Today"))calendarDay=DateOnly.FromDateTime(DateTime.Now);
 first=calendarDay.AddDays(1-calendarDay.Day);
 var today=DateOnly.FromDateTime(DateTime.Now);
 var booked=catalog.Bookings.Select(x=>x.Day).ToHashSet();
 ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing,Pt(3,3));
 try{
 float w=MathF.Floor((W-18*s)/7);
 for(int i=0;i<7;i++){if(i!=0)Same();var pos=ImGui.GetCursorScreenPos();ImGui.Dummy(new V(w,21*s));string label=CalendarCulture.DateTimeFormat.AbbreviatedDayNames[i];ImGui.GetWindowDrawList().AddText(pos+new V((w-ImGui.CalcTextSize(label).X)/2,0),U(Muted),label);}
 int offset=(int)first.DayOfWeek;
 for(int i=0;i<offset+DateTime.DaysInMonth(first.Year,first.Month);i++){
 if(i%7!=0)Same();
 if(i<offset){ImGui.Dummy(new V(w,30*s));continue;}
 var day=first.AddDays(i-offset);var pos=ImGui.GetCursorScreenPos();bool has=booked.Contains(day);
 ImGui.PushStyleColor(ImGuiCol.Button,Color(day==calendarDay?0x62468fu:has?0x215950u:0x302e40u));
 if(ImGui.Button(day.Day+"##day"+i,new V(w,30*s))){calendarDay=day;scheduleNote="";}
 ImGui.PopStyleColor();var draw=ImGui.GetWindowDrawList();
 if(has)draw.AddCircleFilled(pos+new V(w-6*s,6*s),2.8f*s,U(Mint));
 if(day==today)draw.AddLine(pos+new V(6*s,28*s),pos+new V(w-6*s,28*s),U(Violet),2*s);
 }
 }finally{ImGui.PopStyleVar();}
 Tint("Mint dot = booked    /    Underline = today");
 }
 void Agenda(){
 Tint(calendarDay.ToString("ddd, MMM d, yyyy",CalendarCulture)+"   /   Local time",Mint);
 if(catalog.Sets.Length>0){
 if(MainButton("+ Booking"))EditBooking(catalog.Sets.Any(x=>x.Id==work?.Id)?work.Id:catalog.Sets[^1].Id);FocusItem("booking");
 }else{ImGui.TextWrapped("Save a Motif Set to schedule your first booking.");FocusItem("booking");return;}
 if(scheduleNote!="")ImGui.TextWrapped(scheduleNote.Replace("%","%%"));
 var entries=DayList(calendarDay);
 if(entries.Length==0)Tint("No bookings on this day.");
 foreach(var b in entries){
 ImGui.PushID(b.Id.ToString());
 try{
 ImGui.Separator();
 string label=LocalTime(b.Minute)+"   "+SetLabel(b.SetId);
 if(ImGui.Button(Fit(label,W-87*s)+"###openBooking",new V(W-67*s,32*s)))VisitSet(b.SetId);
 Explain(label.Replace("%","%%"));Same();if(Btn("Edit"))EditBooking(b.SetId,b);
 ImGui.TextWrapped((b.Club+(string.IsNullOrEmpty(b.Location)?"":"   /   "+b.Location)).Replace("%","%%"));
 if(b.Housing!=null){
 ImGui.TextWrapped(AddressText(b.Housing).Replace("%","%%"));
 var cmd=Route(b.Housing);
 if(cmd==null)Tint("Edit booking to check this address.");
 else if(commands==null||!commands.Commands.ContainsKey("/li"))Tint("Enable Lifestream to travel.");
 else{if(Btn("Take me there"))GoToVenue(b.Housing);Explain(cmd);}
 }
 }finally{ImGui.PopID();}
 }
 }
 void ScheduleHome(){
 Title("Schedule",1.18f);FocusItem("schedule");
 if(setError!=""){Tint("Schedule unavailable. Check Motif Sets.",Amber);return;}
 if(pendingOpen!=Guid.Empty){
 ImGui.TextWrapped(("Save your current edits before opening "+SetLabel(pendingOpen)+"?").Replace("%","%%"));
 bool allow=ConfirmSilent("open");if(allow||!PendingWarning("open")&&Btn("Save and open")){StoreSet(confirmed:allow,action:"open");if(!DirtySet)VisitSet(pendingOpen);else scheduleNote=feedback;}
 Same();if(Btn("Keep editing")){pendingOpen=Guid.Empty;Go(10);}
 Same();if(Btn("Cancel"))pendingOpen=Guid.Empty;
 }
 if(W>=630*s){
 Box("monthGrid",Math.Min(390*s,W*.51f),304*s,CalendarGrid,0x1e1c2b,true);Same();
 Box("dayBookings",0,304*s,Agenda,0x222131,true);
 }else{CalendarGrid();Gap();Agenda();}
 Gap(6);
 }


 static readonly string[] HomeLines=["Every movement deserves a soundtrack.","Stay Shiny.","Built from a spark, a song, and a little Ash.","Dance like no one is watching.","Be the music.","Art is movement.","Give the chorus a little attitude.","The dance floor is yours.","Find the beat between the steps.","A little improvisation never hurt.","One more song?","Make the last eight counts yours.","Some songs are impossible to sit through."];
 int greetingIndex=Random.Shared.Next(HomeLines.Length);
 void NextGreeting()=>greetingIndex=(greetingIndex+1+Random.Shared.Next(HomeLines.Length-1))%HomeLines.Length;
 void HomeActions(float w){
 if(MainButton("Motif Sets"))Go(10);FocusItem("homeSets");
 if(w>410*s){
 Same();if(MainButton("Quick Motif Set")){
 quickChoice=true;
 if(!CreateSetDraft()&&askNewSet)ImGui.OpenPopup("homeQuick");
 }
 if(ImGui.BeginPopup("homeQuick")){try{CreateMenu();}finally{ImGui.EndPopup();}}
 }

 }
 // Original procedural covers. All geometry stays inside the card's clip rectangle.
 static readonly uint[][] Scenery=[
 [0xff9871,0xffdc94,0xffb042,0xe76458,0xb93b55,0x73244b],
 [0x086079,0x68c8bd,0xffefc3,0x177680,0x0a4f64,0x083649],
 [0x706daf,0xffc59c,0xffe0b2,0x8276ad,0x534f88,0x302c5d]];
 void Landscape(int index){
 var colors=Scenery[index];var d=ImGui.GetWindowDrawList();
 var p=ImGui.GetCursorScreenPos();float width=W,height=118*s;
 V P(float x,float y)=>p+new V(x*width,y*height);
 d.PushClipRect(p,P(1,1),true);
 try{
 for(int i=0;i<40;i++)d.AddRectFilled(P(0,i/40f),P(1,(i+1)/40f)+Pt(0,1),RawU(Blend(colors[0],colors[1],i*3/2)));
 d.AddCircleFilled(P(.43f+.21f*index,.38f),height*(.32f-.1f*index),RawU(colors[2]),48);
 for(int layer=0;layer<3;layer++){
 float Ridge(float x)=>.51f+.16f*layer+.09f*MathF.Sin(8*x+layer*2+index)+.024f*index*MathF.Cos(33*x+layer);
 for(int j=0;j<64;j++){
 float x=j/64f,y=(j+1)/64f;
 d.AddQuadFilled(P(x,Ridge(x)),P(y,Ridge(y)),P(y,1.1f),P(x,1.1f),RawU(colors[layer+3]));
 }
 }
 if(index==1){
 // Moonlight broken into short reflections along the water.
 d.AddRectFilled(P(0,.60f),P(1,1),RawU(colors[3]));
 for(int j=0;j<62;j++){
 float y=.61f+j*.0063f,x=.64f+.065f*MathF.Sin(13*j),r=.018f+.041f*MathF.Sin(j*3.7f);
 d.AddLine(P(x-r,y),P(x+r,y),0x9adcffff,s);
 }
 for(int j=0;j<8;j++)d.AddBezierCubic(P(0,.64f+.05f*j),P(.28f,.52f+.05f*j),P(.35f,.84f+.05f*j),P(1,.64f+.05f*j),0x85fffdf1,s);
 }else if(index==2){
 for(int j=0;j<82;j++){
 float x=j/81f,y=.84f+.095f*MathF.Sin(7*x);
 d.AddTriangleFilled(P(x-.017f,y+.06f),P(x,y-.048f+.035f*MathF.Sin(j*7)),P(x+.017f,y+.06f),RawU(colors[5]));
 d.AddRectFilled(P(x-.015f,y+.05f),P(x+.015f,1),RawU(colors[5]));
 }
 }else for(int j=0;j<9;j++)d.AddBezierCubic(P(0,.6f+j*.02f),P(.52f,.1f+j*.06f),P(.4f,1.3f-j*.04f),P(1,.28f+j*.032f),0x65ffffff,s);
 }finally{d.PopClipRect();}
 ImGui.Dummy(new V(width,height));
 }
 void ColourDots(){
 foreach(var theme in Palettes.Take(5)){
 if(theme!=Palettes[0])Same();var p=ImGui.GetCursorScreenPos()+Pt(10,12);
 ImGui.PushStyleColor(ImGuiCol.Button,0u);
 try{if(ImGui.Button("##colour"+theme.Key,Pt(20,24))){prefs.ThemeKey=theme.Key;SavePrefs();}}finally{ImGui.PopStyleColor();}
 Explain(theme.Label);var d=ImGui.GetWindowDrawList();
 d.AddCircleFilled(p,6*s,RawU(prefs.LightTheme?theme.Day:theme.Night),24);
 if(prefs.ThemeKey==theme.Key)d.AddCircle(p,9*s,U(White),24,s);
 }
 }
 void DashboardTimeline(Routine item){
 float width=W;var p=ImGui.GetCursorScreenPos();var d=ImGui.GetWindowDrawList();
 int length=Math.Max(item.Length,1);
 V P(int ms,float y)=>p+new V(77*s+(width-77*s)*Math.Clamp((float)ms/length,0,1),y*s);
 for(int i=0;i<4;i++){
 int t=length/5*i;
 d.AddText(P(t,0),U(Muted),Clock(t/1000f));
 d.AddLine(P(t,20),P(t,102),U(Muted)&0x42ffffff,s);
 }
 d.AddText(p+Pt(0,32),U(Mint),"Music");d.AddText(p+Pt(0,75),U(Violet),"Dance");
 void Block(int start,int end,float y,uint bg,string label){
 var a=P(start,y);var b=P(end,y+34)-Pt(2,0);
 if(b.X<=a.X)return;
 d.AddRectFilled(a,b,U(bg),5*s);
 if(b.X-a.X>44*s)d.AddText(a+Pt(6,7),U(bg==Violet?Ink:White),Fit(label,b.X-a.X-12*s));
 }
 int at=0;
 foreach(var clip in item.Audio){
 var file=Resolve(clip.Song);
 var peaks=file==null?null:Shape(file,item);
 Block(at,at+clip.Ms,24,Violet,peaks==null?Path.GetFileNameWithoutExtension(clip.Song.RelativeFile):"");
 var start=P(at,41);var end=P(at+clip.Ms,41);
 if(peaks!=null){
 float step=Math.Max(1,2*s);
 float Time(float x)=>(clip.InMs+clip.Ms*Math.Clamp((x-start.X)/(end.X-start.X),0,1))/1000f;
 for(float x=start.X+4*s;x<end.X-6*s;x+=step){
 float h=(1+12*peaks.Height(Time(x),Time(x+step)))*s;
 d.AddLine(new V(x,start.Y-h),new V(x,start.Y+h),U(Ink),s);
 }
 }
 at+=clip.Ms;
 }
 int j=0;foreach(var m in item.Moves)Block(m.At,m.At+m.Length,66,j++%2==0?0x302843u:0x825abcu,m.Name);
 ImGui.Dummy(new V(width,104*s));
 }
 void UpNext(){
 Title("Upcoming",1.18f);
 var now=DateTime.Now;
 var upcoming=catalog.Bookings.Where(b=>b.Day.ToDateTime(TimeOnly.MinValue).AddMinutes(b.Minute)>=now).OrderBy(b=>b.Day).ThenBy(b=>b.Minute).Take(2).ToArray();
 if(upcoming.Length==0)Tint("No upcoming shows.");
 foreach(var b in upcoming){
 Tint(b.Day.ToString("MMM d",CalendarCulture)+"   /   "+LocalTime(b.Minute),Mint);
 if(Btn(Fit(b.Club,W-20*s)+"###next"+b.Id))EditBooking(b.SetId,b);
 }
 if(Btn("+ Add booking"))EditBooking(catalog.Sets.Last().Id);
 }
 void SetGallery(){
 Title("Recent sets",1.18f);
 int count=Math.Min(catalog.Sets.Length,W<570*s?2:3);
 float card=(W-(count-1)*ImGui.GetStyle().ItemSpacing.X)/count;
 int i=0;
 foreach(var item in catalog.Sets.Reverse().Take(count)){
 if(i!=0)Same();
 Box("gallery"+i++,card,214*s,()=>{
 Landscape(i-1);
 Text(Fit(item.Name,W));
 if(Btn("Open set##"+item.Id))VisitSet(item.Id);
 Same();Tint(Clock(item.Length/1000f));
 });
 }
 Gap();
 }
 void Home(){
 UpdatePopup();
 Title("Home",1.62f);if(W>420*s){ImGui.SameLine(ImGui.GetCursorPosX()+W-180*s);ColourDots();}Gap();
 var p=ImGui.GetCursorScreenPos();float w=W;
 var greet=Management.Greeting(objects?.LocalPlayer?.Name.TextValue);
 if(Workspace==0){
 Cover(w,178*s,0,true);var after=ImGui.GetCursorScreenPos();
 ImGui.SetCursorScreenPos(p+Pt(22,22));Title(greet,Math.Min(1.94f,w*.64f/Math.Max(1,ImGui.CalcTextSize(greet).X)));
 ImGui.SetCursorScreenPos(p+Pt(22,72));Text(Fit(HomeLines[greetingIndex],w*.61f));
 ImGui.SetCursorScreenPos(p+Pt(22,121));HomeActions(w);
 ImGui.SetCursorScreenPos(after);Gap(5);
 }else{
 Title(greet,1.88f);
 HomeActions(w);Gap();
 }
 if(Workspace==2&&catalog.Sets.Length>0)SetGallery();
 if(work!=null||catalog.Sets.Length>0){
 var resume=work??catalog.Sets.Last();
 bool aside=W>=760*s&&catalog.Sets.Length>0;
 bool open=false,run=false;
 Box("resumeSet",aside?W*.66f:0,228*s,()=>{
 open=MainButton("Continue editing");
 if(Workspace==1){Same();run=MainButton("Run set");}
 Same();Text(Fit(work==null?resume.Name:workName,W-5*s));
 Gap();DashboardTimeline(resume);
 Tint(Clock(resume.Length/1000f)+"   /   "+resume.Moves.Length+" movements   /   "+resume.Stage.Length+" cues",Mint);
 });
 if(aside){Same();Box("nextShows",0,228*s,UpNext,PanelBg,true);}
 if(open||run){Go(10);if(work==null)OpenSet(resume);if(run)OpenRunSetup();return;}
 if(Workspace==1){
 Gap();Title("Recent sets",1.14f);
 foreach(var set in catalog.Sets.Reverse().Take(3)){
 Cover(40*s,36*s,Seed(set.Id.ToString()));Same();
 if(ImGui.Button(Fit(set.Name,W-140*s)+"###recent"+set.Id,new V(W-114*s,36*s)))VisitSet(set.Id);
 Same();Tint(Clock(set.Length/1000f));
 }
 }
 Gap();
 }
 if(!prefs.HideFirstSet){
 ImGui.SetWindowFontScale(1.2f);try{

 if(ImGui.CollapsingHeader("Your first set")){
 ImGui.TextWrapped("1. Scan your mods in Movement Library and check the emote assignments.");
 ImGui.TextWrapped("2. Choose + Create > Quick Motif Set, pick your music or a live DJ, then generate and save.");
 ImGui.TextWrapped("3. Choose Run set. Rehearse privately or use Soundcheck to show each dance to your listeners.");
 if(Btn("Hide this guide")){prefs.HideFirstSet=true;SavePrefs();}
 Explain("Show it again in Settings.");
 }
 }finally{ImGui.SetWindowFontScale(1);}
 }
 Gap();
 ScheduleHome();if(page!=6)return;
 if(mixes.Count==0){
 Box("intro",0,112*s,()=>{Title("Pair a movement with music",1.16f);Tint("Choose a mod, perform the emote, then select a track.");Tint("Preview one loop before you save.");});
 }else{
 Title("Recent performances",1.16f);Same();if(Btn("View all"))Go(3);
 int cols=w<550*s?2:3;float cw=(W-(cols-1)*ImGui.GetStyle().ItemSpacing.X)/cols;
 int j=0;
 foreach(var m in mixes.AsEnumerable().Reverse().Take(cols).ToArray()){
 if(j>0)Same();
 Box("tile"+j++,cw,199*s,()=>{
 var orig=ImGui.GetCursorScreenPos();Art(W,77*s,m.Audio);var nextPos=ImGui.GetCursorScreenPos();
 ImGui.SetCursorScreenPos(orig+Pt(6,5));Tint(m.Disabled?"OFF":"ACTIVE",m.Disabled?White:Mint);
 ImGui.SetCursorScreenPos(nextPos);Text(Fit(Short(m),W));Tint(Fit(Song(m.Audio),W));
 if(Btn("Play"))Listen(m);Same();if(Btn("Edit"))Edit(m);
 });
 }}
 Gap();Title("Recently added",1.16f);Same();if(Btn("Library"))Go(4);
 if(tracks.Length==0)Tint("Import an MP3 or WAV in Music library.");
 foreach(var file in tracks.Take(4))TrackRow(file,false);
 }
 void Edit(Mix m){
 LoadTrack(m.Audio);start=m.Start;end=Math.Min(length,m.End>0?m.End:length)/1000f;
 edit=m;gain=m.Gain;fadeIn=m.FadeIn;fadeOut=m.FadeOut;custom=m.Label;id=m.Id;seconds=m.Duration;Go(7);
 }
 void Performances(){
 Title("Performances");ImGui.TextWrapped("Pair one dance with its soundtrack. Start the emote in game and let Motif cue the music.");Tint($"{mixes.Count(x=>!x.Disabled)} active   /   {mixes.Count} saved");Gap();
 if(mixes.Count==0)Text("Choose + Create in the navigation to get started.");
 ImGui.InputTextWithHint("##perf","Search saved performances",ref perfSearch,120);FocusItem("performance");
 int i=0;
 foreach(var m in mixes.AsEnumerable().Reverse().Where(x=>Has(x.Name+" "+x.Label+" "+Song(x.Audio),perfSearch)).ToArray()){
 Box("mix"+i++,0,(pending==m?155:113)*s,()=>{
 var p=ImGui.GetCursorScreenPos();Art(49*s,49*s,m.Audio);
 ImGui.SetCursorScreenPos(p+Pt(62,0));Text(Fit(m.Label==""?m.Name:m.Label+" / "+m.Name,W));
 ImGui.SetCursorScreenPos(p+Pt(62,25));Tint(Fit($"{Song(m.Audio)}    /    ID {m.Id}    /    {m.Duration:0.###}s",W));
 ImGui.SetCursorScreenPos(p+Pt(0,56));
 if(Btn("Play"))Listen(m);Same();if(Btn("Edit"))Edit(m);Same();
 if(Btn(m.Disabled?"Enable":"Disable"))SetMix(m,m.Disabled);Same();
 if(Btn("Copy")){var copy=m with{Label=Short(m)+" copy "+(mixes.Count+1),Disabled=true};mixes.Add(copy);Save();}Same();if(Btn("Remove"))pending=m;Same();Tint(m.Disabled?"Off":"Active",m.Disabled?Muted:Mint);
 if(pending==m){if(Btn("Confirm removal")){Stop();mixes.Remove(m);Save();pending=null;}Same();if(Btn("Cancel"))pending=null;}
 });
 }
 }
 void TrackRow(string file,bool select){
 bool manage=page==4;bool confirm=manage&&removing==file;
 Box("song"+file,0,(confirm?151:72)*s,()=>{
 float w=W;var p=ImGui.GetCursorScreenPos();Art(42*s,42*s,file);
 ImGui.SetCursorScreenPos(p+Pt(54,0));var note=SongDetails(file)?.Notes;
 Text(Fit((string.IsNullOrWhiteSpace(note)?"":"[Notes] ")+Song(file),w-(manage?442:select?210:140)*s));
 if(ImGui.IsItemHovered()&&!string.IsNullOrWhiteSpace(note))NoteTip(note,Song(file),"Song notes");
 ImGui.SetCursorScreenPos(p+Pt(54,23));var info=tags.GetValueOrDefault(file);
 var artist=string.IsNullOrWhiteSpace(SongArtist(file))?"Unknown artist":SongArtist(file);
 var album=string.IsNullOrWhiteSpace(SongAlbum(file))?"Unknown album":SongAlbum(file);
 string detail=info==null?"Reading tags...":artist+"  /  "+album+(info.Number>0?"  #"+info.Number:"")+"    "+Clock(info.Ms/1000f)+"   "+Path.GetExtension(file).TrimStart('.').ToUpperInvariant();
 Tint(Fit(detail,w-(manage?442:select?210:140)*s));
 if(ImGui.IsItemHovered())ImGui.SetTooltip((detail+"\n"+Path.GetFileName(file)).Replace("%","%%"));
 ImGui.SetCursorScreenPos(p+new V(w-(manage?372:select?145:69)*s,6*s));if(Btn("Play"))PlayFile(file);
 if(manage){Same();if(Btn("Edit"))EditSong(file);
 Same();if(Btn("+ Playlist")){ChooseTracks(null);picks.Add(file);return;}
 Explain("Add this song to a playlist. Select more songs on the next screen.");
 Same();if(Btn(prefs.Favorites.Contains(file)?"Fav +":"Fav")){if(!prefs.Favorites.Add(file))prefs.Favorites.Remove(file);SavePrefs();}Same();if(Btn("Remove"))removing=file;
 if(confirm){
 ImGui.SetCursorScreenPos(p+Pt(0,52));
 int uses=Management.Uses(mixes,file)+ListUses(file)+SetUses(file);
 Tint(uses>0?$"Keep audio for {uses} performance, playlist or set link(s). Remove from library?":"Remove from library? Restore or delete the copy in Settings.");
 if(Btn("Confirm removal")){
 DismissTrack(file);prefs.Removed.Add(file);SavePrefs();Tracks();removing=null;message="Removed from library. Restore in Settings.";}
 Same();if(Btn("Cancel"))removing=null;
 }}
 if(select){Same();if(Btn("Use")){LoadTrack(file);Go(7);}}
 });
 }
 void Library(bool select){
 if(!select&&editingSong!=null){SongEditor();return;}
 Title(select?"Find your soundtrack":"Music Library");ImGui.TextWrapped(select?"Pick a track to go with this movement. You can trim it in the next step.":"Bring in your favorite tracks, try a demo song or press play and dance freely.");
 if(select)Tint(Fit($"{edit?.Name??dance.Name}   /   {seconds:0.###}s",W));else Tint($"{tracks.Length} local tracks    /    MP3, WAV + Windows codecs");
 Gap();if(MainButton(select?"Choose file":import==null?"+  Import music":"Importing...")&&import==null){
 if(select)picker.OpenFileDialog("Choose a track","All audio{.mp3,.wav,.flac,.m4a,.ogg}",(bool ok,string path)=>{if(!ok)return;try{LoadTrack(path);Go(7);}catch(Exception e){message=e.Message;}});
 else picker.OpenFileDialog("Import music","All audio{.mp3,.wav,.flac,.m4a,.ogg}",(bool ok,List<string> paths)=>{if(ok)Import(paths);},100,null,false);
 }
 FocusItem("import");Same();ImGui.BeginDisabled(import!=null);
 if(Btn(demoImport?"Preparing demos...":"Add demo songs"))AddOriginals();FocusItem("demo");
 ImGui.EndDisabled();
 Explain("Create six Motif Originals offline (about 20 MB). Reuses matching copies and restores hidden demos.");
 if(W>550*s)Same();ImGui.SetNextItemWidth(-1);ImGui.InputTextWithHint("##find","Search tracks",ref librarySearch,160);FocusItem("search");
 if(librarySearch=="Motif Originals"&&Btn("Show all music"))librarySearch="";
 if(tracks.Length==0&&import==null)ImGui.TextWrapped("No music yet? Add demo songs to try six Motif Originals, or choose your own audio.");
 if(ImGui.CollapsingHeader("Open by file path")){
 if(ImGui.InputText("Local file",ref manual,1024)){}
 if(Btn(select?"Use file":"Import copy")){LoadTrack(manual);if(select)Go(7);else Import(new List<string>{source});}
 }
 if(select&&Btn(edit==null?"<  Movement":"<  Performances"))Go(edit==null?0:3);
 ImGui.SetNextItemWidth(125*s);if(ImGui.BeginCombo("Sort",sort)){foreach(var value in new[]{"Newest","Title","Artist","Album","Duration"})if(ImGui.Selectable(value,sort==value))sort=value;ImGui.EndCombo();}
 Same();ImGui.Checkbox("Favorites",ref favOnly);
 if(!select){Same();if(ImGui.Checkbox("Free play",ref free))freeShuffle=false;FocusItem("free");
 if(free)FreePlayHint();}
 if(!select){if(!adding&&!free)JoinRow(180);if(indexing!=null&&!indexing.IsCompleted)Tint("Reading track details...");else if(Btn("Refresh metadata")){tags.Clear();Tracks();}}
 if(!select){SelectionTools();if(page!=4)return;}
 int count=0;
 if(adding){
 bool show=ImGui.BeginChild("multiPick",new V(0,Math.Max(145*s,ImGui.GetContentRegionAvail().Y-8*s)),false);
 try{if(show){foreach(var f in Visible().ToArray()){PickRow(f);count++;}if(count==0)Tint("No matching tracks.");}}finally{ImGui.EndChild();}return;}
 foreach(var f in Visible().ToArray()){TrackRow(f,select);count++;if(adding||editingSong!=null)return;}
 if(count==0)Tint(tracks.Length==0?"Start by choosing a local MP3 or WAV.":"No matching tracks.");
 }
 string manual="";
 void Steps(){
 int k=page==0?0:page==1?1:page==7?2:3;
 int i=0;float w=W/4;var origin=ImGui.GetCursorScreenPos();
 foreach(var name in new[]{"Movement","Soundtrack","Fine-tune","Review"}){
 ImGui.SetCursorScreenPos(origin+new V(w*i,0));
 var p=ImGui.GetCursorScreenPos();uint col=i<k?Mint:i==k?Violet:Muted;
 ImGui.GetWindowDrawList().AddLine(p,p+new V(w-7*s,0),U(col),2*s);
 ImGui.SetCursorScreenPos(p+Pt(0,7));Tint($"{i+1}  {name}",col);i++;
 }Gap(); ImGui.TextWrapped(WizardGuide(k));Gap(3);
 }
 string Name=>edit?.Name??dance.Name+" / "+dance.Option+" / "+dance.Motion;
 Mix Draft()=>new(id,Name,source,seconds,start,length,false,(int)Math.Round(end*1000)){Markers=marks,Label=custom.Trim(),Gain=gain,FadeIn=fadeIn,FadeOut=fadeOut};
 System.Threading.CancellationTokenSource cancelWave;
 Task<Peaks> analysis;Peaks peaks;
 string wavePath="",snap="Off";float viewFrom,span,cue;bool follow;int handle;
 bool studioListen,selectionListen;
 float[] marks=Array.Empty<float>();
 readonly List<StudioState> undo=new(),redo=new();
 StudioState gesture;
 float Total=>length/1000f;
 StudioState State()=>new(start,end,seconds,gain,fadeIn,fadeOut,marks);
 void Apply(StudioState a){
 start=a.Start;end=a.End;seconds=a.Duration;gain=a.Gain;fadeIn=a.FadeIn;fadeOut=a.FadeOut;marks=a.Marks;
 }
 void EndListen(){if(studioListen)Stop();}
 void History(bool back){
 var take=back?undo:redo;var give=back?redo:undo;if(take.Count==0)return;
 EndListen();give.Add(State());Apply(take[^1]);take.RemoveAt(take.Count-1);gesture=null;cue=start;
 }
 void Record(StudioState old){
 if(old==State())return;
 undo.Add(old);if(undo.Count>100)undo.RemoveAt(0);redo.Clear();
 if(old with{Marks=marks}!=State())EndListen();
 }
 void Changed(StudioState old){
 if(ImGui.IsItemActivated())gesture=old;
 if(old!=State())EndListen();
 if(ImGui.IsItemDeactivated()){Record(gesture??old);gesture=null;}
 }
 void StartStudio(){
 EndListen();undo.Clear();redo.Clear();gesture=null;viewFrom=0;span=Total;cue=start;
 marks=edit!=null&&Management.SameFile(edit.Audio,source)?(edit.Markers??Array.Empty<float>()).Where(x=>x>=0&&x<=Total).Distinct().Order().ToArray():Array.Empty<float>();
 if(wavePath==source&&(peaks!=null||analysis!=null))return;
 cancelWave?.Cancel();cancelWave?.Dispose();cancelWave=new();var token=cancelWave.Token;
 wavePath=source;string file=wavePath;peaks=null;
 analysis=Task.Run(()=>Peaks.Decode(file,token),token);
 }
 void Window(float center,float width){
 span=Math.Clamp(width,Math.Min(.5f,Total),Total);viewFrom=Math.Clamp(center-span/2,0,Math.Max(0,Total-span));
 }
 void MarkBeat(float x){
 if(marks.Length>=256){message="Up to 256 markers per performance.";return;}
 float t=Math.Clamp(MathF.Round(x,3),0,Total);
 if(marks.Any(a=>Math.Abs(a-t)<.005f))return;
 var before=State();marks=marks.Append(t).Order().ToArray();Record(before);cue=t;
 }
 void Audition(bool selection,float from=0){
 var m=Draft();if(selection)m=m with{Duration=end-start};
 lastPlaylist=Guid.Empty;blocked=live;Begin(m,true,from,selection);studioListen=true;selectionListen=selection;recent=m;
 }
 static string Stamp(float t)=>$"{(int)t/60}:{t%60:00.000}";
 bool Valid()=>float.IsFinite(gain)&&float.IsFinite(fadeIn)&&float.IsFinite(fadeOut)&&start>=0&&end<=Total&&end-start>=.09999f&&seconds>=.25f&&seconds<=3600;
 void Wave(){
 if(analysis?.IsCompleted==true){var work=analysis;analysis=null;
 if(work.IsCompletedSuccessfully)peaks=work.Result;else message="Waveform unavailable. You can still edit times.";}
 float pos=studioListen&&playing!=null?Math.Clamp(StudioMath.Playhead(playing,TimeNow()),0,Total):cue;
 if(span<=0)span=Total;
 if(follow&&studioListen&&(pos<viewFrom||pos>viewFrom+span))Window(pos,span);
 if(Btn("-##zoom"))Window(pos,span*2);Same();if(Btn("+##zoom"))Window(pos,span*.5f);
 Same();if(Btn("Fit"))Window(Total*.5f,Total);Same();if(Btn("Selection"))Window((start+end)/2,(end-start)*1.12f);
 Same();if(Btn("Undo"))History(true);Same();if(Btn("Redo"))History(false);
 Same();ImGui.SetNextItemWidth(118*s);
 if(ImGui.BeginCombo("Snap",snap)){
 foreach(string mode in new[]{"Off","0.1 sec","1 sec","Markers","Movement"})if(ImGui.Selectable(mode,snap==mode))snap=mode;
 ImGui.EndCombo();}
 Same();ImGui.Checkbox("Follow",ref follow);
 float w=W;var p=ImGui.GetCursorScreenPos();var d=ImGui.GetWindowDrawList();
 float X(float t)=>p.X+(t-viewFrom)/span*w;
 V Point(float x,float y)=>new(x,p.Y+y*s);
 float Mouse(float range)=>Math.Clamp((ImGui.GetIO().MousePos.X-p.X)/w,0,1)*range;
 float SnapAt(float t,bool first)=>StudioMath.Snap(t,snap,marks,first?end:start,seconds,Total);
 ImGui.InvisibleButton("##peaks",new V(w,148*s));
 float at=Math.Min(Total,viewFrom+Mouse(span));
 var before=State();
 if(ImGui.IsItemActivated()){
 float a=Math.Abs(X(start)-X(at)),b=Math.Abs(X(end)-X(at));
 if(start<viewFrom||start>viewFrom+span)a=float.PositiveInfinity;
 if(end<viewFrom||end>viewFrom+span)b=float.PositiveInfinity;
 handle=Math.Min(a,b)<=11*s?(a<=b?1:2):0;
 if(handle==0&&ImGui.GetIO().KeyShift)handle=Math.Abs(at-start)<Math.Abs(at-end)?1:2;
 if(ImGui.GetIO().KeyCtrl)handle=3;
 }
 if(ImGui.IsItemActive()){
 if(handle==1){start=Math.Clamp(SnapAt(at,true),0,Math.Max(0,end-.10001f));cue=start;}
 else if(handle==2){end=Math.Clamp(SnapAt(at,false),Math.Min(Total,start+.10001f),Total);cue=end;}
 else cue=at;
 }
 bool released=ImGui.IsItemDeactivated();
 Changed(before);
 if(released&&handle==3)MarkBeat(cue);
 if(released&&handle==0&&studioListen&&playing!=null){
 float offset=cue-playing.Start;
 if(offset>=0&&offset<Math.Min(playing.Duration,playing.End/1000f-playing.Start))Seek(offset);
 else EndListen();
 }
 if(ImGui.IsItemHovered())ImGui.SetTooltip(Stamp(at)+"   |   Click to cue, Ctrl-click to mark, Shift-drag to trim");
 d.AddRectFilled(p,Point(p.X+w,148),U(0x161521),8*s);
 d.PushClipRect(p,Point(p.X+w,148),true);
 try{
 void Bar(float t,uint c,float thick,float y=19,float bottom=140){
 if(t<viewFrom||t>viewFrom+span)return;
 d.AddLine(Point(X(t),y),Point(X(t),bottom),U(c),thick*s);}
 if(end>viewFrom&&start<viewFrom+span)d.AddRectFilled(Point(Math.Max(p.X,X(start)),21),Point(Math.Min(p.X+w,X(end)),139),U(0x342851));
 for(int k=0;k<=4;k++){
 float t=viewFrom+k*span/4;var label=Stamp(t);float x=X(t);
 d.AddText(Point(Math.Clamp(x-ImGui.CalcTextSize(label).X/2,p.X,p.X+w-ImGui.CalcTextSize(label).X),1),U(Muted),label);Bar(t,0x48405b,.7f);}
 if(peaks!=null){
 int bars=Math.Clamp((int)(w/(2*s)),100,1250);
 for(int j=0;j<bars;j++){
 float a=viewFrom+span*j/bars,b=viewFrom+span*(j+1)/bars,mid=(a+b)*.5f;
 float amp=Math.Max(.6f,46*peaks.Height(a,b));
 uint color=mid<start||mid>end?0x555368u:mid>start+seconds&&!selectionListen?0x8773b8u:0xc3a9ffu;
 d.AddLine(Point(X(mid),81-amp),Point(X(mid),81+amp),U(color),1.36f*s);
 }}else d.AddText(p+Pt(20,70),U(White),analysis!=null?"Decoding waveform...":"Use the time fields to trim.");
 float envelopeLength=selectionListen?end-start:seconds;
 float lo=Math.Max(start,viewFrom),hi=Math.Min(viewFrom+span,Math.Min(end,start+envelopeLength));
 if(hi>lo){
 V Curve(float t)=>Point(X(t),129-100*gain*StudioMath.Envelope(t-start,envelopeLength,fadeIn,fadeOut));
 V prev=Curve(lo);
 for(int j=1;j<=150;j++){var v=Curve(lo+(hi-lo)*j/150);d.AddLine(prev,v,U(0xffc98a),1.45f*s);prev=v;}
 }
 foreach(float t in marks){Bar(t,0xf6b765,1.3f);if(t>=viewFrom&&t<=viewFrom+span)d.AddCircleFilled(Point(X(t),23),3.7f*s,U(0xffc478));}
 if(start+seconds<=end)Bar(start+seconds,Mint,2.8f);
 foreach(float a in new[]{start,end}){Bar(a,Violet,3.5f);if(a>=viewFrom&&a<=viewFrom+span)d.AddRectFilled(Point(X(a)-5*s,68),Point(X(a)+5*s,93),U(Violet),3*s);}
 Bar(pos,White,1.6f,20,145);
 }finally{d.PopClipRect();}
 var nav=ImGui.GetCursorScreenPos();ImGui.InvisibleButton("##overview",new V(w,16*s));
 if(ImGui.IsItemActive()){follow=false;Window(Mouse(Total),span);}
 d.AddRectFilled(nav,nav+new V(w,14*s),U(0x282636),4*s);
 d.AddRectFilled(nav+new V(w*viewFrom/Total,0),nav+new V(w*(viewFrom+span)/Total,14*s),U(0x7358a8),4*s);
 d.AddLine(nav+new V(w*pos/Total,0),nav+new V(w*pos/Total,15*s),U(White),1.5f*s);
 if(ImGui.IsItemHovered())ImGui.SetTooltip("Drag to pan the zoomed view");
 Tint(Stamp(pos),White);Same();if(Btn("+ Marker"))MarkBeat(pos);Same();
 if(ImGui.SmallButton("Set start")&&pos<end-.1f){var b=State();start=pos;Record(b);}
 Same();if(ImGui.SmallButton("Set end")&&pos>start+.1f){var b=State();end=pos;Record(b);}
 Same();ImGui.SetNextItemWidth(137*s);
 if(ImGui.BeginCombo("##markers",$"Marks: {marks.Length}")){
 foreach(var t in marks){if(ImGui.Selectable(Stamp(t),false)){cue=t;EndListen();Window(t,span);}}
 ImGui.EndCombo();}
 if(marks.Length>0){Same();if(Btn("Remove##mark")){float t=marks.MinBy(a=>Math.Abs(pos-a));var b=State();marks=marks.Where(x=>x!=t).ToArray();Record(b);}
 if(ImGui.IsItemHovered()&&marks.Length>0)ImGui.SetTooltip("Remove nearest marker at "+Stamp(marks.MinBy(a=>Math.Abs(pos-a))));}
 }

 // Input fields and sliders share the same recovery rule for invalid numeric input.
 static float EditorValue(float value,float min,float max)=>
 float.IsFinite(value)?Math.Clamp(value,min,Math.Max(min,max)):min;
 void Editor(){
 var width=W;ImGui.TextWrapped("Find the perfect opening beat, trim your track and listen back before saving.");Title("Audio Studio",1.26f);Same();Tint(Fit(Song(source)+"   /   "+Stamp(Total),W));
 ImGui.SetNextItemWidth(width*.53f);ImGui.InputTextWithHint("##name","Performance name (optional)",ref custom,100);
 if(edit!=null){Same();if(Btn("Change track")){Go(1);return;}}
 Same();if(Btn("Full track")){var b=State();start=0;end=Total;cue=0;Record(b);Window(0,Total);}
 Wave();
 void Field(string label,ref float value,float min,float max){
 var b=State();ImGui.SetNextItemWidth(width*.193f);
 if(ImGui.InputFloat(label,ref value,0,0,"%.3f"))value=EditorValue(value,min,max);
 Changed(b);}
 Field("Start",ref start,0,Math.Max(0,end-.1f));Same();Field("End",ref end,Math.Min(Total,start+.1f),Total);Same();Field("Loop (s)",ref seconds,.25f,3600);
 void Slider(string label,ref float value,float max){
 var b=State();ImGui.SetNextItemWidth(Math.Max(42*s,(width-ImGui.CalcTextSize("VolumeFade in (s)Fade out (s)").X-3*ImGui.GetStyle().ItemInnerSpacing.X-2*ImGui.GetStyle().ItemSpacing.X-6*s)/3));
 if(ImGui.SliderFloat(label,ref value,0,max,"%.2f"))value=EditorValue(value,0,max);
 Changed(b);}
 Slider("Volume",ref gain,1);Same();Slider("Fade in (s)",ref fadeIn,10);Same();Slider("Fade out (s)",ref fadeOut,10);
 if(Valid()){
 Tint(Fit($"Selection   {end-start:0.###}s    /    "+(end-start<seconds?"Repeats to fill the movement":$"Movement restarts at {Stamp(start+seconds)}")+"    /    Gold curve = volume",W),Mint);
 }
 if(Btn("< Back")){Go(edit!=null?3:1);return;}
 if(!Valid())return;
 Same();if(Btn("Loop selection"))Audition(true);
 if(ImGui.IsItemHovered())ImGui.SetTooltip("Repeat the full trim range, independent of dance length.");
 Same();if(Btn("From cue")){if(cue>=start&&cue<end)Audition(true,cue-start);else message="Click within the selected range to set a cue.";}
 if(ImGui.IsItemHovered())ImGui.SetTooltip("Loop the selection starting at the last cue.");
 Same();if(Btn("Preview dance"))Audition(false);
 if(ImGui.IsItemHovered())ImGui.SetTooltip("Hear the saved movement timing. The player Loop toggle repeats this preview.");
 Same();if(MainButton("Review  >"))Go(2);
 if(ImGui.CollapsingHeader("Editing tips")){
 Text("Drag violet handles. Shift-drag anywhere to trim the nearer end.");
 Text("Click to cue. Ctrl-click adds a marker. Drag the overview to pan.");
 Text("Follow keeps the playback cursor visible when zoomed in.");
 Text("Movement snap uses the opposite handle as the anchor.");
 Text("Markers are saved per performance. The mint line marks the restart.");
 Text("Undo / Redo applies to trims, levels, fades, loop length and markers.");
 }
 }

 void Fine(bool review){
 if(!review){Editor();return;}Title("Ready to take the stage?");ImGui.TextWrapped("Check the dance and soundtrack together, then save your performance.");
 Tint(Fit(Name,W));Gap();
 Box("selection",0,106*s,()=>{
 Text(Fit(Song(source),W));Tint($"Movement   {seconds:0.###}s      /      Full track   {length/1000f:0.###}s");
 Tint($"Selected   {start:0.###}s  to  {end:0.###}s",Violet);
 });
 float duration=length/1000f;
 {Tint($"{marks.Length} markers    /    Volume {gain:P0}    /    Fades {fadeIn:0.##}s in, {fadeOut:0.##}s out"); Text($"Emote ID   {id}      /      Match movement      /      Local only");
 if(mixes.Find(x=>x.Id==id&&!x.Disabled&&x!=edit) is Mix old)Tint(Fit("Will switch off "+Short(old),W),0xffc189);
 Tint("Mute the original music in Penumbra before testing.");
 }
 bool valid=Valid();
 if(valid)Tint(end-start<seconds?"The selection repeats until the movement restarts.":$"The selection restarts every {seconds:0.###} seconds.",Mint);
 else Tint("Check the start, end and loop times. Select at least 0.1 seconds.",0xffbc98);
 Gap();
 if(Btn("<  Back")){Go(7);return;}
 if(!valid)return;
 Same();if(Btn("Preview loop"))Listen(Draft());Same();
 if(assignmentsLocked)Tint("Performance saves locked.");else if(MainButton("Save performance")){
 var m=Draft() with{Audio=CopyTrack()};
 Stop();if(edit!=null)mixes.Remove(edit);SetMix(m,true);edit=null;Go(3);message="Saved. Restart the emote to hear your performance.";
 }
 }

 void FreePlayHint(){
 if(queue==null&&playing?.Id==0){
 var files=Visible().ToArray();
 if(files.Length==0){Tint("No matching tracks.");return;}
 string next=repeat?"Repeating current track":"Next   /   "+Song(LibraryChoice(files,playing.Audio,1,true));
 Tint(Fit(next,W),Mint);Explain(next.Replace("%","%%"));return;
 }
 Tint("Play a track to continue through emote changes. Stop to return to live mode.");
 }
 bool freeShuffle;
 string[] freeOrder=Array.Empty<string>(),freeSource=Array.Empty<string>();
 string[] nextCycle;
 string LibraryChoice(string[] visible,string current,int dir,bool previewNext=false){
 if(!free||!freeShuffle||visible.Length<2){
 int at=Array.IndexOf(visible,current);
 return visible[at<0?0:(at+dir+visible.Length)%visible.Length];
 }
 if(!visible.SequenceEqual(freeSource)){
 nextCycle=null;freeSource=visible.ToArray();freeOrder=visible.ToArray();
 int i=Array.IndexOf(freeOrder,current);
 if(i>=0){(freeOrder[0],freeOrder[i])=(freeOrder[i],freeOrder[0]);Random.Shared.Shuffle(freeOrder.AsSpan(1));}
 else Random.Shared.Shuffle(freeOrder.AsSpan());
 }
 int index=Array.IndexOf(freeOrder,current);
 if(index<0)return freeOrder[0];
 if(dir>0&&index==freeOrder.Length-1){
 // A preview at the end of the queue must not reshuffle on every frame.
 if(nextCycle==null){
 nextCycle=freeOrder.ToArray();Random.Shared.Shuffle(nextCycle.AsSpan());
 if(nextCycle[0]==current)(nextCycle[0],nextCycle[1])=(nextCycle[1],nextCycle[0]);
 }
 if(previewNext)return nextCycle[0];
 freeOrder=nextCycle;nextCycle=null;
 return freeOrder[0];
 }
 return freeOrder[(index+dir+freeOrder.Length)%freeOrder.Length];
 }
 void ToggleShuffle(bool library){
 if(library){freeShuffle=!freeShuffle;free|=freeShuffle;freeSource=Array.Empty<string>();}
 else{shuffle=!shuffle;queue?.SetShuffle(shuffle);}
 }
 bool PlayerSwitch(string label,string key,bool on,float width,string hint){
 ImGui.PushStyleColor(ImGuiCol.Button,Color(on?0x503878u:0x2b293bu));
 ImGui.PushStyleColor(ImGuiCol.Text,Color(on?0xf2e9ffu:0xc0bfcfu));
 try{
 bool hit=ImGui.Button(label+"###"+key,new V(width,27*s));
 if(ImGui.IsItemHovered())ImGui.SetTooltip(hint);
 return hit;
 }finally{ImGui.PopStyleColor(2);}
 }
 void PlaybackModes(float width){
 bool list=queue!=null||IdlePlaylist!=null;
 bool library=!list&&(free||page==4)&&(playing?.Id==0||playing==null&&page!=8);
 bool locked=playing?.Id==-1||selectionListen||(playing!=null&&!preview);
 string mode=list?Mode:playing?.Id==-1?"Off":selectionListen?"Trim":locked?"Live":repeat?"One":"Off";
 bool random=library?freeShuffle:shuffle;
 ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,Pt(3,2));
 try{
 var origin=ImGui.GetCursorScreenPos();if(PlayerSwitch("Loop: "+mode,"loopMode",list?repeatMode!=0:locked||repeat,width*.44f,
 list?"Playlist loop: Off, All, One":locked?"Loop follows the current movement or selection":"Repeat the current track or preview")){
 if(list)CycleMode();else if(!locked){repeat=!repeat;if(score!=null)score.Loop=repeat;}
 }
 ImGui.SetCursorScreenPos(origin+new V(width*.44f+9*s,0));if(PlayerSwitch("Shuffle: "+(random?"On":"Off"),"shuffleMode",random,width*.56f-9*s,
 library?"Shuffle filtered Free Play tracks":queue!=null?"Shuffle remaining songs in this playlist":"Shuffle the next playlist you start"))ToggleShuffle(library);
 }finally{ImGui.PopStyleVar();}
 }
 void Player(){if(playlistSound!=null){Tint("PlayerSync playlist   /   /beam to start when ready   /   /smirk to stop",Mint);return;}if(hearing){SetPlayer();return;}if(Listening&&playing==null){AudienceBar(false);return;}
 var idle=IdlePlaylist;var m=playing??recent;var p=ImGui.GetCursorScreenPos();float w=W;
 var d=ImGui.GetWindowDrawList();
 float transport=w*.245f;
 Art(52*s,52*s,m?.Audio);
 ImGui.SetCursorScreenPos(p+Pt(64,2));
 Title(Fit(idle?.Name??(m==null?"Motif":Song(m.Audio)),(transport-72*s)/1.12f),1.12f);
 ImGui.SetCursorScreenPos(p+Pt(64,28));
 var status=idle!=null?(shuffle?"Shuffle ready":"Playlist ready"):queue!=null?(paused?"Paused  ":queue.Shuffled?"Mix  ":"")+$"{queue.Index+1}/{queue.Order.Length}  "+queue.Name:playing==null?"Ready":paused?"Paused":!preview?"Live   /   "+live:free&&playing.Id==0?"Free play":"Preview";
 var artist=m==null?"":SongArtist(m.Audio);
 Tint(Fit(artist.Length==0?status:artist+"   /   "+status,transport-72*s),Muted);

 // Use native buttons and sliders for input, then draw the transport at their actual bounds.
 float x=transport;
 bool Control(string name,string hint,float size,Action<V> paint){
 ImGui.SetCursorScreenPos(p+new V(x,4*s));
 ImGui.PushStyleColor(ImGuiCol.Button,0u);
 bool hit;
 try{hit=ImGui.Button("##"+name,Pt(size,44));}finally{ImGui.PopStyleColor();}
 paint(p+new V(x+size*s/2,26*s));Explain(hint);
 x+=size*s;
 return hit;
 }
 void SkipIcon(V c,int sign){
 d.AddTriangleFilled(c+Pt(-6*sign,-8),c+Pt(-6*sign,8),c+Pt(5*sign,0),U(White));
 d.AddLine(c+Pt(8*sign,-8),c+Pt(8*sign,8),U(White),2.5f*s);
 }
 if(playing==null||preview){
 if(Control("prev","Previous",34,c=>SkipIcon(c,-1)))Skip(-1);
 string action=playing==null?"Play":paused?"Resume":"Pause";
 if(Control(action,action,48,c=>{
 d.AddCircleFilled(c,21*s,U(Violet),40);
 if(action=="Pause"){
 d.AddRectFilled(c+Pt(-6,-8),c+Pt(-2,8),U(Ink),s);
 d.AddRectFilled(c+Pt(2,-8),c+Pt(6,8),U(Ink),s);
 }else d.AddTriangleFilled(c+Pt(-5,-9),c+Pt(10,0),c+Pt(-5,9),U(Ink));
 })){
 if(playing==null){PlayIdle();}
 else{if(paused)output.Play();else output.Pause();paused=!paused;}}
 if(Control("next","Next",34,c=>SkipIcon(c,1)))Skip(1);
 }
 if(playing!=null&&Control("Stop","Stop",32,c=>d.AddRectFilled(c-Pt(6,6),c+Pt(6,6),U(White),2*s))){blocked=live;Stop();}

 float duration=playing?.Duration??0,pos=TimeNow();
 var time=Clock(dragging?scrub:pos)+" / "+Clock(duration);
 x+=9*s;
 ImGui.SetCursorScreenPos(p+new V(x,26*s-ImGui.GetTextLineHeight()*.5f));Text(time);
 x+=ImGui.CalcTextSize(time).X+13*s;
 float volumeLeft=w-Math.Min(w*.214f,238*s);
 void Track(float left,float right,float fraction,uint tint,bool knob){
 V a=p+new V(left+7*s,26*s),b=p+new V(right-7*s,26*s);
 V center=a+(b-a)*Math.Clamp(fraction,0,1);
 d.AddRectFilled(a-Pt(3,3),b+Pt(3,3),U(0x302843),3*s);
 d.AddRectFilled(a-Pt(3,3),center+Pt(3,3),U(tint),3*s);
 if(knob){
 d.AddCircleFilled(center,8*s,U(tint),24);
 d.AddCircleFilled(center,6*s,RawU(0xffffff),24);
 }
 }
 void Position(float left,float right){
 ImGui.SetCursorScreenPos(p+new V(left,26*s-ImGui.GetFrameHeight()/2));
 ImGui.SetNextItemWidth(Math.Max(1,right-left));
 }
 ImGui.PushStyleColor(ImGuiCol.FrameBg,0u);ImGui.PushStyleColor(ImGuiCol.FrameBgHovered,0u);ImGui.PushStyleColor(ImGuiCol.FrameBgActive,0u);
 ImGui.PushStyleColor(ImGuiCol.SliderGrab,0u);ImGui.PushStyleColor(ImGuiCol.SliderGrabActive,0u);
 try{
 float right=volumeLeft-8*s;
 if(preview&&playing!=null){
 Position(x,right);
 if(!dragging)scrub=pos;
 ImGui.SliderFloat("##seek",ref scrub,0,duration,"");
 dragging=ImGui.IsItemActive();
 if(ImGui.IsItemDeactivatedAfterEdit())Seek(Math.Min(scrub,Math.Max(0,duration-.05f)));
 }else dragging=false;
 Track(x,right,duration>0?(dragging?scrub:pos)/duration:0,Violet,preview);
 x=volumeLeft;
 string sound=muted?"Unmute":"Mute";
 if(Control(sound,sound,36,c=>{
 d.AddRectFilled(c+Pt(-10,-4),c+Pt(-5,4),U(White),s);
 d.AddTriangleFilled(c+Pt(-9,0),c+Pt(0,-9),c+Pt(0,9),U(White));
 if(muted){d.AddLine(c+Pt(4,-4),c+Pt(11,4),U(Rose),2*s);d.AddLine(c+Pt(4,4),c+Pt(11,-4),U(Rose),2*s);}
 else for(int i=4;i<=8;i+=4)d.AddBezierCubic(c+Pt(i,-i),c+Pt(i*1.6f,-i*.45f),c+Pt(i*1.6f,i*.45f),c+Pt(i,i),U(White),1.7f*s);
 })){muted=!muted;Volume();}
 Position(x,w-40*s);
 float level=master*100;
 if(ImGui.SliderFloat("##master",ref level,0,100,"",ImGuiSliderFlags.AlwaysClamp)){master=level/100;Volume();}
 if(ImGui.IsItemDeactivatedAfterEdit())SavePrefs();
 Explain($"Volume {level:0}%%");
 Track(x,w-40*s,master,Mint,true);
 }finally{ImGui.PopStyleColor(5);}
 x=w-36*s;
 if(Control("Playback options","Loop and shuffle",36,c=>Symbol(5,c,White)))ImGui.OpenPopup("playbackOptions");
 if(ImGui.BeginPopup("playbackOptions")){
 try{PlaybackModes(294*s);if(Btn("Done"))ImGui.CloseCurrentPopup();}finally{ImGui.EndPopup();}
 }
 }
 float master=.65f;float scrub;bool dragging;

 sealed class Transition {
 public int From,Target;
 public float Due,Previous;
 public bool Waiting;
 public long Deadline;
 public string Result="";
 public bool Active=>From!=0;
 public void Finish(string result){From=0;Waiting=false;Result=result;}
 public void Arm(int from,int target,float time,float delay){
 if(from<=0||target<=0||target>ushort.MaxValue||target==from||delay<=0)return;
 From=from;Target=target;Previous=time;Due=time+delay;Waiting=false;Result="";
 }
 public void Step(int now,float time,bool paused,long stamp,Func<ushort,bool> send){
 if(!Active)return;
 if(Waiting){
 if(now==Target)Finish($"Observed emote {Target} at {time:F2}s  /  cue {Due:F2}s");
 else if(now!=0&&now!=From)Finish("Another emote interrupted the test.");
 else if(stamp>=Deadline)Finish("Request sent. Target not observed within 3 seconds.");
 return;
 }
 if(now!=From){Finish("Cancelled. Starting movement changed.");return;}
 if(paused)return;
 if(time<Previous-.05f||time>Due+.5f){Finish("Cancelled. Track looped or cue was missed.");return;}
 Previous=time;
 if(time<Due)return;
 Waiting=true;Deadline=stamp+3000;
 try{if(!send((ushort)Target))Finish("Game declined the switch. Try another dance.");}
 catch(Exception){Finish("Switch failed. No retry sent.");}
 }
 }
 readonly Transition transition=new();
 int destinationId;
 string destinationName="";
 float switchDelay=5;
 void CancelTest(){if(transition.Active)transition.Finish("Test cancelled.");}
 enum EmoteResult { NoTarget, ManagerUnavailable, CanExecuteDenied, Eligible, ExecuteDeclined, Accepted, ProbeFailed }
 static unsafe EmoteResult TryEmote(ushort id,bool execute){
 if(id==0)return EmoteResult.NoTarget;
 var manager=EmoteService();
 if(manager==null)return EmoteResult.ManagerUnavailable;
 if(!manager->CanExecuteEmote(id))return EmoteResult.CanExecuteDenied;
 if(!execute)return EmoteResult.Eligible;
 return manager->ExecuteEmote(id)?EmoteResult.Accepted:EmoteResult.ExecuteDeclined;
 }
 static bool SendDance(ushort id)=>TryEmote(id,true)==EmoteResult.Accepted;
 // Keep both samples read-only. A failed sample must never suppress or repeat the stop cue.
 static EmoteResult ProbeIdle(ushort id){
 try{return TryEmote(id,false);}catch(Exception){return EmoteResult.ProbeFailed;}
 }
 static (EmoteResult Before,EmoteResult Cue,EmoteResult After) SendSoundStop(ushort cue,ushort idle){
 var before=ProbeIdle(idle);
 var result=TryEmote(cue,true);
 return (before,result,ProbeIdle(idle));
 }
 string MovementCommand(ushort id){
 // Never construct a chat command from a movement name, saved set or mod.
 var row=Standards().FirstOrDefault(e=>e.Id==id);
 if(row==null||Facial(row)||row.Command.Length<2||row.Command[0]!='/'||
 !row.Command.Skip(1).All(char.IsLetterOrDigit))return null;
 return row.Command;
 }
 bool RequestMovement(ushort id,bool routed){
 if(!prefs.MovementCommandFallback||Available(id)){
 bool accepted=routed?requestSlot(id):SendDance(id);
 HostRequest(id,"native",accepted);
 Diagnostic("Movement",$"Emote {id} native request accepted={accepted} routed={routed}");
 return accepted;
 }
 var command=MovementCommand(id);
 if(command==null){HostRequest(id,"missing command",false);Diagnostic("Movement",$"Emote {id} missing valid game command",true);return false;}
 SendStageChat(command);
 HostRequest(id,"command",true);
 Diagnostic("Movement",$"Emote {id} command sent routed={routed}, awaiting local confirmation");
 // The sequence still requires confirmation from the live emote ID.
 return true;
 }
 void MovementTick(){
 if(!transition.Active)return;
 if(!visible||page!=9||playing==null||!preview||playing.Id!=0||(queue==null&&!free)){CancelTest();return;}
 transition.Step(live,TimeNow(),paused,Environment.TickCount64,SendDance);
 }
 // Movement Lab only. One unique tag, one collection, no permanent Penumbra settings.
 sealed record PackState(bool Enabled,Dictionary<string,List<string>> Options,int Priority=0);
 sealed record PackChange(string Pack,IReadOnlyDictionary<string,IReadOnlyList<string>> Options,int Priority=LabPriority);
 interface IPackApi{
 PackState Saved(Guid id,string pack);
 IReadOnlyDictionary<string,(string[] Names,int Type)> Groups(string pack);
 bool Free(Guid id,string pack);
 int Enable(Guid id,PackChange change,int key);
 int Clear(Guid id,string pack,int key);
 }
 interface IRedirect{
 PackState Settings(string pack);
 (Guid Id,string Name,string Folder) Context();
 int Add(Guid id,string tag,Dictionary<string,string> paths);
 int Remove(Guid id,string tag);
 string Resolve(string path);
 }
 const int LabPriority=987654;
 // Keep Penumbra IPC calls behind IRedirect. The smoke harness substitutes an in-memory adapter
 // so restoration tests never modify a user collection.
 sealed class PenumbraRedirect(IDalamudPluginInterface api):IRedirect,IPackApi{
 public IReadOnlyDictionary<string,(string[],int)> Groups(string pack)=>
 api.GetIpcSubscriber<string,string,IReadOnlyDictionary<string,(string[],int)>>("Penumbra.GetAvailableModSettings.V5").InvokeFunc(pack,"");
 public bool Free(Guid id,string pack){
 var (code,current,_)=api.GetIpcSubscriber<Guid,string,string,int,(int,(bool,bool,int,Dictionary<string,List<string>>)?,string)>("Penumbra.QueryTemporaryModSettings.V5").InvokeFunc(id,pack,"",0);
 return code==0&&current==null;
 }
 public int Enable(Guid id,PackChange change,int key)=>
 api.GetIpcSubscriber<Guid,string,string,(bool,bool,int,IReadOnlyDictionary<string,IReadOnlyList<string>>),string,int,int>("Penumbra.SetTemporaryModSettings.V5")
 .InvokeFunc(id,change.Pack,"",(false,true,change.Priority,change.Options),"Motif Set",key);
 public int Clear(Guid id,string pack,int key)=>
 api.GetIpcSubscriber<Guid,string,string,int,int>("Penumbra.RemoveTemporaryModSettings.V5").InvokeFunc(id,pack,"",key);
 public (Guid Id,string Name,string Folder) Context(){
 var (valid,_,collection)=api.GetIpcSubscriber<int,(bool,bool,(Guid,string))>("Penumbra.GetCollectionForObject.V5").InvokeFunc(0);
 var standard=api.GetIpcSubscriber<byte,(Guid,string)?>("Penumbra.GetCollection").InvokeFunc(224);
 if(!valid||collection.Item1==Guid.Empty||standard==null||collection.Item1==standard.Value.Item1)throw new InvalidOperationException("Assign a dedicated non-default Penumbra collection to your character first.");
 string dir=api.GetIpcSubscriber<string>("Penumbra.GetModDirectory").InvokeFunc();
 if(string.IsNullOrWhiteSpace(dir)||!Directory.Exists(dir))throw new IOException("Penumbra mod directory unavailable.");
 return (collection.Item1,collection.Item2,Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir)));
 }
 public int Add(Guid id,string tag,Dictionary<string,string> paths)=>
 api.GetIpcSubscriber<string,Guid,Dictionary<string,string>,string,int,int>("Penumbra.AddTemporaryMod.V5").InvokeFunc(tag,id,paths,"",LabPriority);
 public int Remove(Guid id,string tag)=>api.GetIpcSubscriber<string,Guid,int,int>("Penumbra.RemoveTemporaryMod.V5").InvokeFunc(tag,id,LabPriority);
 public PackState Settings(string pack){
 var (valid,_,collection)=api.GetIpcSubscriber<int,(bool,bool,(Guid,string))>("Penumbra.GetCollectionForObject.V5").InvokeFunc(0);
 if(!valid)return null;
 return Saved(collection.Item1,pack);
 }
 public PackState Saved(Guid id,string pack){
 var (code,current)=api.GetIpcSubscriber<Guid,string,string,bool,(int,(bool,int,Dictionary<string,List<string>>,bool)?)>("Penumbra.GetCurrentModSettings.V5").InvokeFunc(id,pack,"",false);
 if(code!=0)return null;
 return current is {} v?new(v.Item1,v.Item3,v.Item2):new(false,new());
 }
 public string Resolve(string path)=>api.GetIpcSubscriber<string,string>("Penumbra.ResolvePlayerPath").InvokeFunc(path);
 }
 sealed record LabTicket(Guid Collection,Guid Token){
 public string[] Packs{get;init;}=[];
 public bool WithSlots{get;init;}
 public int LockKey{get;init;}
 [System.Text.Json.Serialization.JsonIgnore]public string Tag=>"Motif.Lab."+Token.ToString("N");
 }
 // Write the recovery ticket before applying temporary redirects. A crash between those operations
 // must leave enough information to retry restoration. Never clear the ticket merely on UI close.
 sealed class RedirectSession(IRedirect api,string journal){
 public LabTicket Ticket;
 public bool Applied=>Ticket!=null;
 public string Status="No temporary redirect.";
 public Dictionary<string,string> Original,Active;
 public void Load(){
 if(!File.Exists(journal))return;
 var saved=JsonSerializer.Deserialize<LabTicket>(File.ReadAllText(journal));
 if(saved==null||saved.Collection==Guid.Empty||saved.Token==Guid.Empty)throw new IOException("Invalid lab recovery file.");
 Ticket=saved;
 }
 public static bool Same(string a,string b)=>string.Equals(a?.Replace('/','\\'),b?.Replace('/','\\'),StringComparison.OrdinalIgnoreCase);
 public bool Matches(Dictionary<string,string> paths)=>paths!=null&&paths.All(x=>Same(api.Resolve(x.Key),x.Value));
 public void Apply(Guid id,Dictionary<string,string> paths,PackChange[] music=null){
 if(Applied)throw new InvalidOperationException("Restore the previous redirect first.");
 if(id==Guid.Empty||paths.Count==0||paths.Any(x=>!SlotPath(x.Key)||!File.Exists(x.Value)))throw new IOException("Missing or invalid loop file.");
 Original=paths.Keys.ToDictionary(k=>k,k=>api.Resolve(k));
 if(Original.Values.Any(string.IsNullOrWhiteSpace))throw new IOException("Cannot read the original animation paths.");
 // One durable ticket owns both the slot redirect and any companion music overrides.
 var ticket=new LabTicket(id,Guid.NewGuid()){WithSlots=true,Packs=(music??[]).Select(m=>m.Pack).ToArray(),LockKey=System.Security.Cryptography.RandomNumberGenerator.GetInt32(1,int.MaxValue)};
 File.WriteAllText(journal+".tmp",JsonSerializer.Serialize(ticket));File.Move(journal+".tmp",journal);
 Ticket=ticket;Active=paths;
 int code=api.Add(id,ticket.Tag,paths);
 if(code!=0)throw new InvalidOperationException("Penumbra refused the redirect ("+code+").");
 if(music!=null)Reserve(id,music,ticket);
 }
 // Save every intended target before the first IPC call. Recovery can retry a partial batch.
 public void Activate(Guid id,PackChange[] changes,Dictionary<string,string> paths){
 if(Applied)throw new IOException("Restore the previous preparation first.");
 var ticket=new LabTicket(id,Guid.NewGuid()){Packs=changes.Select(c=>c.Pack).ToArray(),LockKey=System.Security.Cryptography.RandomNumberGenerator.GetInt32(1,int.MaxValue)};
 File.WriteAllText(journal+".tmp",JsonSerializer.Serialize(ticket));File.Move(journal+".tmp",journal);
 Ticket=ticket;Active=paths;Original=null;
 Reserve(id,changes,ticket);
 }
 // A second enabled pack can also supply this loop. Keep the original emote
 // and record ownership before adding a higher priority, temporary redirect.
 public void PinLoops(Dictionary<string,string> loops){
 var ticket=Ticket with{WithSlots=true};
 File.WriteAllText(journal+".tmp",JsonSerializer.Serialize(ticket));
 File.Move(journal+".tmp",journal,true);
 Ticket=ticket;
 if(api.Add(ticket.Collection,ticket.Tag,loops)!=0)throw new IOException("Penumbra declined the temporary dance loop override.");
 }
 void Reserve(Guid id,PackChange[] changes,LabTicket ticket){
 var packs=(IPackApi)api;
 foreach(var change in changes){
 if(!packs.Free(id,change.Pack)||packs.Enable(id,change,ticket.LockKey)!=0)
 throw new IOException("Could not reserve "+change.Pack+". Check for temporary settings in Penumbra.");
 }
 }
 public bool Restore(){
 if(Ticket==null)return true;
 try{
 if(Ticket.Packs.Length>0){
 if(Ticket.LockKey<=0)throw new IOException("Invalid recovery key.");
 bool pending=false;
 foreach(var pack in Ticket.Packs){
 try{
 // 19 means a different lock owns the pack. Never clear another plugin's settings.
 pending|=((IPackApi)api).Clear(Ticket.Collection,pack,Ticket.LockKey) is not (0 or 1 or 2 or 3 or 19);
 }catch{pending=true;}
 }
 if(pending)throw new IOException("Temporary pack removal incomplete.");
 }
 if(Ticket.Packs.Length==0||Ticket.WithSlots){
 int code=api.Remove(Ticket.Collection,Ticket.Tag);
 if(code!=0&&code!=1&&code!=2)throw new IOException("Penumbra response "+code);
 }
 File.Delete(journal);Ticket=null;Active=null;
 Status="Motif redirect removed.";
 try{
 if(Original!=null&&Matches(Original))Status="Original paths verified.";
 else if(Original!=null)Status="Redirect removed. Original paths could not be confirmed.";
 }catch{Status="Redirect removed. Path verification unavailable.";}
 return true;
 }catch(Exception e){Status="Restore pending. Check Penumbra and retry. "+e.Message;return false;}
 }
 }
 static bool BeePath(string key)=>System.Text.RegularExpressions.Regex.IsMatch(key,@"^chara/human/c[0-9]{4}/animation/a[0-9]{4}/bt_common/emote/dance16_loop\.pap$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 static void CheckPap(string folder,string file){
 string full=Path.GetFullPath(file);
 string rootPath=Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
 if(!full.StartsWith(rootPath+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||!full.EndsWith(".pap",StringComparison.OrdinalIgnoreCase)||!File.Exists(full))throw new IOException("Choose an installed PAP inside Penumbra's mod directory.");
 for(string part=full;part!=null&&!part.Equals(rootPath,StringComparison.OrdinalIgnoreCase);part=Path.GetDirectoryName(part))
 if((Plugin.ReadAttributes(part)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked files are unsupported in this test.");
 using var stream=File.OpenRead(full);Span<byte> header=stackalloc byte[4];
 if(stream.Read(header)!=4||!header.SequenceEqual("pap "u8))throw new IOException("Invalid PAP header.");
 }
 static string[] SharedLoops(Dance a,Dance b){
 if(a==null||b==null||string.Equals(a.File,b.File,StringComparison.OrdinalIgnoreCase))return [];
 return a.Paths.Intersect(b.Paths,StringComparer.OrdinalIgnoreCase).Where(BeePath).Select(x=>x.ToLowerInvariant()).ToArray();
 }
 IRedirect penApi;
 RedirectSession lab;
 bool beeView,labConsent,triggerBee;
 string beeFilter="",labInfo="",labResult="";
 LibraryItem beeA,beeB;
 LibraryItem[] beeOptions;
 Guid testCollection;
 string collectionName="",testRoot="";
 string[] labPaths=[];
 // A redirect ticket can outlive the active performance. Retrying it must never
 // re-enter playback shutdown or grant another start window.
 sealed class PerformanceLifecycle {
 public const int SlotsApplying=10,SlotsRedraw=11,SlotsReady=12,SlotsTesting=13,SlotsRunning=14;
 public const int PacksApplying=20,PacksRedraw=21,PacksReady=22,PacksRunning=23;
 public int Phase;
 public long Due,SlotLimit,RetryAt;
 public void BeginSlots(long now){
 Phase=SlotsApplying;Due=now+4000;SlotLimit=now+120000;
 }
 public void BeginPacks(long now){Phase=PacksApplying;Due=now+5000;}
 public void Redraw(long now,int phase){Phase=phase;Due=now+3500;}
 public void VerifySlots(long now,bool paired){
 Phase=SlotsReady;
 if(paired)SlotLimit=Math.Max(SlotLimit,now+PreparedWindowMs);
 }
 public void VerifyPacks(long now){Phase=PacksReady;Due=now+PreparedWindowMs;}
 public void RunSlots(){Phase=SlotsRunning;SlotLimit=long.MaxValue;}
 public void RunPacks(){Phase=PacksRunning;}
 public bool Expired(long now,bool slots)=>now>=(slots?SlotLimit:Due);
 public void BudgetCheck(bool slots,long now,long extra){
 long budget=now+PreparedWindowMs+extra;
 if(slots)SlotLimit=Math.Max(SlotLimit,budget);
 else Due=Math.Max(Due,budget);
 }
 public void CompleteCheck(bool slots,long now){
 if(slots)SlotLimit=now+PreparedWindowMs;
 else Due=now+PreparedWindowMs;
 }
 public void End(){Phase=0;Due=SlotLimit=0;}
 }
 readonly PerformanceLifecycle performance=new();
 ref int labPhase=>ref performance.Phase;
 ref long labDue=>ref performance.Due;
 ref long slotLimit=>ref performance.SlotLimit;
 long nextRetry=>performance.RetryAt;
 long lastContextCheck;
 const string RestorePending="Restore pending. Enable Show Movement Lab in Settings to check recovery.";
 void AttemptRestore(long now,Guid collection){
 bool restored=lab.Restore();
 performance.RetryAt=restored?0:now+5000;
 if(slotFile!=null||redrawSent)ReleaseSlots(collection);
 if(restored&&feedback.EndsWith(RestorePending,StringComparison.Ordinal))
 feedback=feedback[..^RestorePending.Length]+"Temporary settings restored. "+slotCleanup;
 }

 void InitLab(){
 hostExists=path=>sheets.FileExists(path);redrawPlayer=()=>pi.GetIpcSubscriber<int,int,object>("Penumbra.RedrawObject.V5").InvokeAction(0,0);penApi=new PenumbraRedirect(pi);
 lab=new(penApi,Path.Combine(Path.GetDirectoryName(home),"motif-lab-recovery.json"));
#if SOUNDTRACK_LAB
 InitSoundtrack();
#endif

 try{lab.Load();if(lab.Applied){beeView=true;labInfo="Recovery pending.";}}catch(Exception e){labInfo=e.Message;}
 }
 void RestoreLab(string reason){
 if(poseRedirect){poseRedirect=false;ReleasePose(reason);}
#if SOUNDTRACK_LAB
 StopAnimationWatch();
 ResetCheck();
#endif
 bool wasPack=labPhase>=PerformanceLifecycle.PacksApplying;
 bool preparingPacks=labPhase is PerformanceLifecycle.PacksApplying or PerformanceLifecycle.PacksRedraw or PerformanceLifecycle.PacksReady;
 if(wasPack){preparedRun=null;EndSetAudio();EndCast();feedback=reason;}
 bool wasPair=PairMode;if(wasPair){compatChoice=compatConsent=false;EndCast();}if(wasPair){pendingPair=null;pairLive=false;blocked=live;EndSetAudio();}if(syncView){ClearSync();syncView=false;}EndRate(reason);
 if(lab==null)return;
 Guid originalCollection=lab.Ticket?.Collection??testCollection;bool active=labPhase!=0||lab.Applied;
 performance.End();slotReady=slotsVerifiedA=slotsVerifiedB=false;labConsent=false;triggerBee=false;testCollection=Guid.Empty;
 if(active)labInfo=reason;
 AttemptRestore(Environment.TickCount64,originalCollection);
 if(wasPair||wasPack)feedback=reason+" "+(lab.Applied?RestorePending:slotCleanup);
 if(preparingPacks){
 // Keep preflight failures separate from the editor's transient feedback.
 packReturn=reason;
 feedback="Set did not start. "+feedback;
 }
 }
 void ClearLab(){
 RestoreLab("Movement list changed.");beeOptions=null;beeA=beeB=null;labPaths=[];
 }
 void CheckContext(){
 var ctx=penApi.Context();
 if(ctx.Id!=testCollection||!string.Equals(ctx.Folder,testRoot,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Collection or mod folder changed.");
 }
 string pairMusic="",pairHosts="",pairTiming="",pairReview="";
 void CheckPairAudio(){
#if SOUNDTRACK_LAB
 if(DanceRun)return;
#endif
 for(int i=0;i<work.Audio.Length;i++){
 var song=work.Audio[i].Song;
 if(!File.Exists(Resolve(song)))throw new IOException($"Track {i+1} missing. Restore {Path.GetFileName(song.RelativeFile)} in Music library.");
 }
 }
 void CheckPairTiming(){
 if(!work.Valid()||pairFrom<0||pairFrom>=work.Length)throw new IOException("Check movement lengths, overlaps and speed key timing in the editor.");
 var review=new Sequence(pendingPair.Routed,pairFrom,true,intervention,live,allowRanges);pairReview=review.Review();if(review.Cues.Length==0)throw new IOException("Return to start to include a movement.");
 }
 // Emote category 4 in the installed sheet plus base chair, ground and bed poses.
 // Do not include stand-up transitions, /doze or active dances. Preparation never sends an emote.
 static readonly HashSet<int> PreparationPoses=[0,50,52,88,91,92,93,95,96,97,98,99,100,107,108,117,218,219,243,244,253,254,255,325];
 static bool PrepIdle(int id)=>PreparationPoses.Contains(id);
 static bool LaunchIdle(int id)=>id is 0 or 91 or 92 or 107 or 108 or 218 or 219;
 // Pose and Flower Shower can end on their own. Avoid inferring this from
 // a mod's length or loop metadata, and still honor an early cancellation.
 static bool CanFinishStanding(int id,long elapsedMs)=>(id is 45 or 211)&&elapsedMs>=1500;
 const string StandFirst="Return to a normal standing pose before performing. Your preparation is still active.";
 LibraryItem[] nativeItems=[];
 readonly Dictionary<string,string> nativePaths=new(StringComparer.OrdinalIgnoreCase);
 void CheckPairHosts(){
 nativeItems=[];
 nativePaths.Clear();
 if(!ReadyHosts())throw new IOException("Unlock the required hosts or check Emote Bypass compatibility in Playback settings.");
 foreach(var item in pendingPair.Items)CheckPap(testRoot,item.Source.File);
 // A single linked variant stays on its own emote even when other dances need spare hosts.
 var routed=pendingPair.Items.Select(i=>i.Key).ToHashSet();
 nativeItems=LinkedPacks(work.Moves.Where(m=>!routed.Contains(m.SourceKey)),testRoot,nativePaths);
 ActivePaths();

 }
 static string PairIssue(Action check){
 try{check();return "";}catch(Exception e){return e.Message;}
 }
 bool PairChecked=>testCollection!=Guid.Empty&&pairMusic==""&&pairTiming==""&&pairHosts=="";
 void PairRow(string label,string issue,string detail){
 Tint(issue==""?"OK":"CHECK",issue==""?Mint:Amber);Same();
 ImGui.TextWrapped((label+"   /   "+(issue==""?detail:issue)).Replace("%","%%"));
 }
 void VerifyPair(){
 nativeItems=[];
 if(PairMode){
 pairMusic=PairIssue(CheckPairAudio);pairTiming=PairIssue(CheckPairTiming);
 pairHosts="Check the movement files and collection first.";
 }
 labConsent=false;triggerBee=false;testCollection=Guid.Empty;labResult="";
 try{
 var ctx=penApi.Context();
 labPaths=pendingPair?.Paths??SharedLoops(beeA?.Source,beeB?.Source);
 if(labPaths.Length==0)throw new InvalidOperationException("Choose distinct files with shared Bee's Knees loop paths.");
 CheckPap(ctx.Folder,beeA.Source.File);if(!PairMode||pendingPair.Items.Length>1)CheckPap(ctx.Folder,beeB.Source.File);
 if(objects!=null&&objects.LocalPlayer==null)throw new InvalidOperationException("Log in to a character first.");
 testRoot=ctx.Folder;collectionName=ctx.Name;testCollection=ctx.Id;
 if(PairMode)pairHosts=PairIssue(CheckPairHosts);labInfo=PairMode?"":"Ready. No changes yet.";
 }catch(Exception e){labInfo="Check failed. "+e.Message;}
 }
 void ApplyBee(bool second,long now){
 CheckContext();
 var file=(second?beeB:beeA).Source.File;CheckPap(testRoot,file);
 lab.Apply(testCollection,labPaths.ToDictionary(x=>x,x=>file));
 labPhase=second?3:1;labDue=now+2500;lastContextCheck=now;
 labInfo="Verifying "+(second?"B":"A")+" with Penumbra...";
 }
 void BeginLab(long now){
 if(!labConsent||testCollection==Guid.Empty||lab.Applied||labPhase!=0)return;
 try{CancelTest();ApplyBee(false,now);}
 catch(Exception e){RestoreLab("Test failed. "+e.Message);labInfo="Test failed. "+e.Message;}
 }
 void LabTick(long now,bool loggedIn){if(PairMode){if(!visible||page!=10||(!loggedIn&&labPhase!=PerformanceLifecycle.SlotsRedraw)){RestoreLab("Set unavailable.");return;}if(pairLive&&(!hearing||sequence==null)){RestoreLab("Slot playback ended. "+feedback);return;}}
 if(lab==null)return;
 if(labPhase==0){
 if(lab.Applied&&!poseRedirect&&now>=nextRetry)AttemptRestore(now,lab.Ticket.Collection);
 return;}
 if(labPhase>=PerformanceLifecycle.PacksApplying){PackTick(now,loggedIn);return;}
 if(labPhase>=PerformanceLifecycle.SlotsApplying){SlotTick(now,loggedIn);return;}if(!loggedIn||!visible||page!=9||!beeView){RestoreLab("Test ended.");return;}
 try{
 if(now-lastContextCheck>=400){CheckContext();lastContextCheck=now;}
 if(labPhase==1||labPhase==3){
 if(!lab.Matches(lab.Active)){
 if(now>=labDue)RestoreLab("Penumbra did not resolve the selected loop. Test cancelled.");
 return;}
 CheckContext();bool second=labPhase==3;
 labResult+=(second?"   B":"A")+" path verified";
 if(triggerBee){
 if(live!=0&&live!=216){RestoreLab("Another emote is active. Test stopped.");return;}
 bool accepted=PreviewDance(216);
 labResult+=accepted?" / request accepted":" / request declined";
 }
 labPhase++;labDue=now+12000;labInfo=second?"B active. Check whether the dance changed.":"A active. Watch for the switch to B.";
 return;
 }
 if(now<labDue)return;
 if(labPhase==2){
 CheckContext();
 if(!lab.Restore()){RestoreLab("Unable to release A.");return;}
 ApplyBee(true,now);
 }else RestoreLab("Test complete. Cancel any remaining dance in XIV.");
 }catch(Exception e){RestoreLab("Stopped. "+e.Message);}
 }
 string BeeLabel(LibraryItem x)=>x==null?"Choose a dance":DisplayMovement(x)+" / "+x.Source.Group;
 void BeePicker(bool second){
 var chosenItem=second?beeB:beeA;
 ImGui.SetNextItemWidth(W-52*s);
 if(!ImGui.BeginCombo(second?"B":"A",Fit(BeeLabel(chosenItem),W-100*s)))return;
 try{
 int count=0;
 foreach(var item in beeOptions){
 if(!MatchMovement(item,beeFilter)||second&&SharedLoops(beeA?.Source,item.Source).Length==0)continue;
 var label=BeeLabel(item);
 if(ImGui.Selectable(Fit(label,520*s)+"###choice"+count,chosenItem==item)){
 if(second)beeB=item;else{beeA=item;beeB=null;}
 labConsent=triggerBee=false;testCollection=Guid.Empty;labInfo=labResult="";break;}
 Explain((label+" / "+item.Source.Races).Replace("%","%%"));count++;
 }
 if(count==0)Tint("No compatible matches. Clear the filter or choose A first.");
 }finally{ImGui.EndCombo();}
 }
 void BeeLab(){
 Tint("SAME EMOTE   /   Bee's Knees   /   216",Violet);
 if(lab==null){Tint("Lab services unavailable.");return;}
 if(labPhase!=0||lab.Applied){
 if(MainButton("Restore original settings")){RestoreLab("Restore requested.");return;}
 Same();Tint(collectionName+"   /   "+Math.Max(0,(labDue-Environment.TickCount64)/1000f).ToString("F1")+"s",Amber);
 Tint(Fit("A   "+BeeLabel(beeA),W-6*s),labPhase==2?Mint:Muted);
 Tint(Fit("B   "+BeeLabel(beeB),W-6*s),labPhase==4?Mint:Muted);
 if(labPhase is 2 or 4)ImGui.TextWrapped("If the dance stays the same, cancel it and manually restart Bee's Knees. Note which step changed it.");
 }else{
 if(scan!=null){Tint("Scanning...");return;}
 beeOptions??=LibraryItems().Where(x=>x.Source.Paths.Any(BeePath)&&EffectiveId(x)==216).OrderBy(DisplayMovement).ToArray();
 ImGui.TextWrapped("Test two loop files on the same emote for 12 seconds each. Only the overlapping Bee's Knees loop paths change. No redraw.");
 ImGui.SetNextItemWidth(W-4*s);ImGui.InputTextWithHint("##beeFilter","Filter either list by pack or option",ref beeFilter,150);
 BeePicker(false);BeePicker(true);
 ImGui.BeginDisabled(beeA==null||beeB==null);if(Btn("Check pair and collection"))VerifyPair();ImGui.EndDisabled();
 Same();Tint(beeOptions.Length+" indexed choices");
 if(testCollection!=Guid.Empty){
 Tint(Fit("Collection   /   "+collectionName+"   /   "+labPaths.Length+" shared paths",W-8*s),Amber);
 ImGui.TextWrapped("Everyone using this collection may be affected. Use a dedicated collection. Restoring removes only Motif's temporary redirect.");
 ImGui.Checkbox("I confirm this collection is dedicated to my character",ref labConsent);
 ImGui.Checkbox("Request Bee's Knees at A and B (visible to others)",ref triggerBee);
 ImGui.BeginDisabled(!labConsent);if(MainButton("Start 24-second test"))BeginLab(Environment.TickCount64);ImGui.EndDisabled();
 }
 }
 if(labInfo!="")ImGui.TextWrapped(labInfo.Replace("%","%%"));
 if(labResult!="")ImGui.TextWrapped(labResult);
 if(labPhase==0)ImGui.TextWrapped(lab.Status.Replace("%","%%"));
 }

 // Two-slot lab. The source mods are read-only. No live slot changes during a run.
 static bool SlotPath(string key){
 const string prefix="chara/human/";
 if(!key.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return false;
 // The required prefix already contains a slash.
 int slash=key.LastIndexOf('/');
 if(key[..slash].EndsWith("/emote_sp",StringComparison.OrdinalIgnoreCase))
 return BeePath(key[..(slash-9)]+CanonicalLoop)&&(key.EndsWith(LoopSuffix(Songbird),StringComparison.OrdinalIgnoreCase)||
 key.EndsWith("/emote_sp/sp05_start.pap",StringComparison.OrdinalIgnoreCase)||
 CheerHosts.Any(h=>key.EndsWith(LoopSuffix(h),StringComparison.OrdinalIgnoreCase)));
 if(!BeePath(key[..(slash+1)]+"dance16_loop.pap"))return false;
 string leaf=key[(slash+1)..];
 return StandardSources.Any(h=>leaf.Equals(h.Motion+"_loop.pap",StringComparison.OrdinalIgnoreCase))||
 DanceHosts.Any(h=>leaf.Equals(h.Motion+"_loop.pap",StringComparison.OrdinalIgnoreCase));
 }
 public static byte[] BindSideStep(byte[] source)=>BindHost(source,"dance10");
 static byte[] BindHost(byte[] source,string motion,string from="dance16"){

 ReadOnlySpan<byte> original=System.Text.Encoding.ASCII.GetBytes("cbem_"+from+"_2lp");
 ReadOnlySpan<byte> target=System.Text.Encoding.ASCII.GetBytes("cbem_"+motion+"_2lp");
 if(source.Length<96||!source.AsSpan(0,8).SequenceEqual("pap \u0001\0\u0002\0"u8)||
 BinaryPrimitives.ReadInt32LittleEndian(source.AsSpan(14))!=26||
 !source.AsSpan(26,original.Length).SequenceEqual(original))throw new IOException("Unsupported dance PAP layout. Choose another dance.");
 int timeline=BinaryPrimitives.ReadInt32LittleEndian(source.AsSpan(22));
 int clips=BinaryPrimitives.ReadUInt16LittleEndian(source.AsSpan(8));
 int animation=BinaryPrimitives.ReadInt32LittleEndian(source.AsSpan(18));
 if(animation!=26+40*clips||timeline<animation||timeline>=source.Length)throw new IOException("Invalid PAP timeline offset.");
 // A paired Songbird PAP can carry a second prop loop. Only rebind the
 // character name to an equal-width Cheer. Keep the companion and offsets intact.
 if(clips!=1&&!(clips==2&&from==Songbird.Motion&&CheerHosts.Any(h=>h.Motion==motion)&&
 source.AsSpan(66).StartsWith("cbep_e_sp05_2lp\0"u8)))throw new IOException("Unsupported dance PAP layout. Choose another dance.");
 var copy=source.ToArray();int count=0;
 for(int start=26;start<copy.Length;){
 int j=copy.AsSpan(start).IndexOf(original);if(j<0)break;
 int at=start+j;
 if(clips==2&&at!=26&&at<timeline)throw new IOException("Unexpected body binding before the timeline.");
 if(at+original.Length>=copy.Length||copy[at+original.Length]!=0)throw new IOException("Unsupported animation name.");
 // Keep all PAP offsets intact when Hum is rebound to a shorter dance name.
 if(target.Length>original.Length)throw new IOException("Replacement binding is too long.");
 copy.AsSpan(at,original.Length).Clear();
 target.CopyTo(copy.AsSpan(at));count++;start=at+original.Length;
 }
 if(count!=2)throw new IOException("Expected two animation bindings. Choose another loop file.");
 return copy;
 }
 bool slotView,slotsVerifiedA,slotsVerifiedB,redrawSent,slotReady;
 long requestUntil,slotStart;
 int slotStep;
 string slotFile,slotHistory="",slotCleanup="";
 Dictionary<string,string> slotA,slotB;
 static unsafe bool BothUnlocked(){
 var state=UnlockService();
 return state!=null&&state->IsEmoteUnlocked(216)&&state->IsEmoteUnlocked(174);
 }
 Func<bool> unlockCheck=BothUnlocked;
 Func<ushort,bool> requestSlot=SendDance;
 Func<string,bool> hostExists;
 Action redrawPlayer;
 static string[] SlotHosts(string[] candidates,Func<string,bool> exists)=>candidates.Where(a=>BeePath(a)&&exists(a)&&exists(a.Replace("dance16_loop","dance10_loop"))).ToArray();
 readonly List<string> extraCopies=new();
 Host[] ActiveHosts=>pendingPair?.Used??[Hosts[0]];
 string[][] ActivePaths(){
 if(pendingPair==null){
 var shared=SlotHosts(labPaths,hostExists);
 if(shared.Length==0)throw new IOException("No compatible paths for all hosts.");
 return [shared,shared];
 }
 var plan=pendingPair;
 var result=new string[plan.Items.Length][];
 foreach(var family in plan.FamilyPaths){
 var slots=Enumerable.Range(0,result.Length).Where(i=>plan.Sources[i]==family.Key).ToArray();
 var paths=family.Value.Where(k=>slots.All(i=>hostExists(Dest(k,i==0?plan.First:plan.Used[i-1])))).ToArray();
 if(paths.Length==0)throw new IOException($"No compatible game paths for {family.Key.Name} and its assigned hosts. Recheck the linked dance variants.");
 foreach(int i in slots)result[i]=paths;
 }
 return result;
 }
 // Slots supply their own animation files. Preserve each enabled pack's selected variants and priority.
 PackChange[] SlotChanges(){
 var changes=nativeItems.GroupBy(i=>i.PackKey)
 .Select(g=>PlanPack((IPackApi)penApi,testCollection,g.Key,g.Select(i=>i.Source),musicMode)).ToList();
 if(musicMode==1)changes.AddRange(SlotMusic());
 return changes.ToArray();
 }
 PackChange[] SlotMusic(){
 var api=(IPackApi)penApi;
 var items=work.Moves.Select(m=>ItemByKey(m.SourceKey??"")).Where(i=>i?.Source.Music.Length==1).DistinctBy(i=>i.PackKey).ToArray();
 mutedPaths=MusicPaths(items);
 var changes=new List<PackChange>();
 foreach(var i in items.ExceptBy(nativeItems.Select(x=>x.PackKey),i=>i.PackKey)){
 var saved=api.Saved(testCollection,i.PackKey)??throw new IOException("Rescan "+i.PackKey);
 if(!saved.Enabled)continue;
 var opts=saved.Options.ToDictionary(k=>k.Key,k=>(IReadOnlyList<string>)k.Value.ToArray());
 SelectMusic(api,i.PackKey,i.Source.Music[0],1,opts);
 changes.Add(new(i.PackKey,opts,saved.Priority));
 }
 return changes.ToArray();
 }
 const int PreparedWindowMs=5*60*1000;
 void PrepareSlots(long now){
 Diagnostic("Preparation","Slots requested");
 if(!labConsent||lab.Applied||testCollection==Guid.Empty||labPhase!=0)return;
 try{
  if(PairMode){
 pairMusic=PairIssue(CheckPairAudio);pairTiming=PairIssue(CheckPairTiming);pairHosts=PairIssue(CheckPairHosts);
 if(!PairChecked||!PrepIdle(live)){labConsent=false;return;}
 }
 CheckContext();if(!PrepIdle(live))throw new IOException("Cancel your current emote before preparing.");
 if(!ReadyHosts())throw new IOException("Unlock the required hosts or check Emote Bypass compatibility in Playback settings.");
 CheckPap(testRoot,beeA.Source.File);
 var slotPaths=ActivePaths();var paths=slotPaths[0];
 // Keep rebound PAPs inside the verified mod root, outside every installed source pack.
 slotA=paths.ToDictionary(k=>Dest(k,pendingPair?.First??DanceHosts[0]),k=>beeA.Source.File);slotB=new();
 SongbirdStarts(slotA,paths,pendingPair?.First,beeA,beeA.Source.File);
 labPhase=PerformanceLifecycle.SlotsApplying;
 int n=0;
 foreach(var host in ActiveHosts){
 var file=(pendingPair==null?beeB:pendingPair.Items[n+1]).Source.File;
 CheckPap(testRoot,file);
 if(new FileInfo(file).Length>67108864)throw new IOException("Slot file exceeds 64 MB.");
 var from=pendingPair?.Sources[n+1].Motion??"dance16";var bytes=File.ReadAllBytes(file);
 // Native copies may include additional animation bindings. Leave their bytes intact.
 if(from!=host.Motion)bytes=BindHost(bytes,host.Motion,from);
 var temp=Path.Combine(testRoot,"Motif-Dance-"+Guid.NewGuid().ToString("N")+".pap");
#if SOUNDTRACK_LAB
 if(UsingSoundSlots)temp=soundPrep.ReplacementPath(testCollection,Guid.NewGuid());
#endif
 using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
 if(n++==0)slotFile=temp;else extraCopies.Add(temp);
 f.Write(bytes);}
 paths=slotPaths[n];
 foreach(var k in paths)slotB.Add(Dest(k,host),temp);
 if(pendingPair!=null)SongbirdStarts(slotB,paths,host,pendingPair.Items[n],temp);
 }











 slotsVerifiedA=slotsVerifiedB=slotReady=redrawSent=false;
 slotHistory=slotCleanup="";CancelTest();labPhase=PerformanceLifecycle.SlotsApplying;
 mutedPaths=[];
 var redirects=slotA.Concat(slotB).ToDictionary(x=>x.Key,x=>x.Value,StringComparer.OrdinalIgnoreCase);
 var changes=PairMode?SlotChanges():null;
 if(PairMode){
 // Verify original paths alongside hosts, without installing them as spare-slot redirects.
 foreach(var path in nativePaths){
 if(redirects.ContainsKey(path.Key))throw new IOException("Original animation conflicts with a host: "+path.Key);
 slotB.Add(path.Key,path.Value);
 }}
#if SOUNDTRACK_LAB
 StartAnimationWatch(slotPaths);
#endif
 lab.Apply(testCollection,redirects,changes);
 performance.BeginSlots(now);lastContextCheck=now;
 labInfo="Checking all redirects before redraw...";
 }catch(Exception e){RestoreLab("Preparation stopped. "+e.Message);labInfo="Preparation stopped. "+e.Message;}
 }
 void ReleaseSlots(Guid collection){
 if(lab.Applied)return;
 if(redrawSent){
 redrawSent=false;
 try{
 if(penApi.Context().Id!=collection)throw new IOException();
 redrawPlayer();Diagnostic("Restoration","Redraw requested");slotCleanup="Restoration redraw requested. Cancel any remaining emote.";
 }catch{Diagnostic("Restoration","Redraw unavailable",true);slotCleanup="Redraw yourself manually after restoring the original collection.";}
 }
 if(slotFile!=null){try{File.Delete(slotFile);slotFile=null;}catch{slotCleanup+=" Temporary dance copy still in the mod folder.";}} foreach(var tmp in extraCopies.ToArray())try{File.Delete(tmp);extraCopies.Remove(tmp);}catch{slotCleanup+=" Temporary dance copy still in the mod folder."; }
 slotReady=slotsVerifiedA=slotsVerifiedB=false;
 }
 void StartSlots(long now){
 if(!slotReady||labPhase!=PerformanceLifecycle.SlotsReady||!triggerBee)return;
 slotStep=0;requestUntil=0;labDue=now;labPhase=PerformanceLifecycle.SlotsTesting;slotHistory="";labInfo="Starting A - B - A";
 }
 void SlotTick(long now,bool logged){
 if(!visible||(PairMode?page!=10:page!=9||!slotView)){RestoreLab("Left the slot lab.");return;}
 if(performance.Expired(now,true)){RestoreLab("Preparation timed out.");return;}
 if(labPhase==PerformanceLifecycle.SlotsRedraw&&now<labDue)return;
 if(!logged){RestoreLab("Character unavailable.");return;}
 try{
 if(labPhase==PerformanceLifecycle.SlotsApplying||labPhase==PerformanceLifecycle.SlotsRedraw||now-lastContextCheck>=500){
 CheckContext();lastContextCheck=now;
 if(PairMode&&(!ReadyHosts()||pendingPair.Items.Any(i=>!File.Exists(i.Source.File))||slotB.Values.Any(f=>!File.Exists(f)))){RestoreLab("A host or movement file became unavailable.");return;}slotsVerifiedA=lab.Matches(slotA);slotsVerifiedB=lab.Matches(slotB);
 if(!slotsVerifiedA||!slotsVerifiedB){
 if(labPhase==PerformanceLifecycle.SlotsApplying&&now<labDue)return;
 RestoreLab("Slot path check failed. No more requests.");return;
 }
 if(!MusicReady(now,PerformanceLifecycle.SlotsApplying))return;}
 if(labPhase==PerformanceLifecycle.SlotsApplying){
 redrawPlayer();Diagnostic("Preparation","Redraw requested");redrawSent=true;performance.Redraw(now,PerformanceLifecycle.SlotsRedraw);
 labInfo="Preparation redraw requested. Wait for your character to return.";return;
 }
 if(labPhase==PerformanceLifecycle.SlotsRedraw){performance.VerifySlots(now,PairMode);slotReady=true;
 labInfo="Check your character is fully visible, then start from idle.";return;}
 if(labPhase!=PerformanceLifecycle.SlotsTesting)return;
 int expected=slotStep==2?174:216;
 if(requestUntil!=0){
 if(live==expected){slotHistory+=(slotStep==2?"B":"A")+" observed   ";requestUntil=0;}
 else if(now>=requestUntil)RestoreLab("Emote "+expected+" was not observed. Test ended.");
 return;
 }
 if(slotStep>0&&live!=expected){RestoreLab("Dance interrupted.");return;}
 if(now<labDue)return;
 if(slotStep>=3){RestoreLab("A - B - A complete. Check visual results.");return;}
 if(slotStep==0&&live!=0){RestoreLab("Start from idle.");return;}
 CheckContext();
 ushort next=(ushort)(slotStep==1?174:216);
 if(!unlockCheck()||!requestSlot(next)){RestoreLab("Emote "+next+" was unavailable or declined.");return;}
 if(slotStep==0)slotStart=now;
 slotStep++;labDue=slotStart+slotStep*8000;requestUntil=now+3000;
 labInfo=slotStep==2?"B   /   Side Step requested":"A   /   Bee's Knees requested";
 }catch(Exception e){RestoreLab("Slots stopped. "+e.Message);}
 }
 void SlotStatus(string title,LibraryItem item,bool verified){
 if(PairMode&&labPhase==0)Tint("HOST",Violet);else Tint(verified?"VERIFIED":"PENDING",verified?Mint:Amber);Same();Text(Fit(title+"   /   "+BeeLabel(item),W-8*s));
 }
 void SlotsPage(){
 Tint("EMOTE REPLACEMENTS   /   Experimental",Violet);
 if(lab==null)return;
 if(lab.Applied||labPhase>=PerformanceLifecycle.SlotsApplying){
 if(MainButton("Restore original settings")){RestoreLab("Manual restore.");return;}
 Same();Tint(Fit(collectionName,W-10*s));
 SlotStatus("A   Bee's Knees 216",beeA,slotsVerifiedA);
 SlotStatus("B   Side Step 174",beeB,slotsVerifiedB);
 Tint("Verified means Penumbra resolved the paths. Check the dance visually.");
 if(labPhase==PerformanceLifecycle.SlotsReady){
 ImGui.Checkbox("Request real emotes visible to others",ref triggerBee);
 ImGui.BeginDisabled(!triggerBee||live!=0);
 if(MainButton("Start A - B - A"))StartSlots(Environment.TickCount64);
 ImGui.EndDisabled();Same();Tint("8 seconds each. Start idle.");
 }
 if(labPhase>=PerformanceLifecycle.SlotsApplying)Tint($"Auto-restore in {Math.Max(0,(slotLimit-Environment.TickCount64)/1000)}s maximum",Amber);
 }else{
 if(scan!=null){Tint("Scanning...");return;}
 beeOptions??=LibraryItems().Where(x=>x.Source.Paths.Any(BeePath)&&EffectiveId(x)==216).OrderBy(DisplayMovement).ToArray();
 ImGui.TextWrapped("Choose two Bee's Knees mods. A uses Bee's Knees. A temporary copy of B uses Side Step. Both emotes must be unlocked.");
 ImGui.SetNextItemWidth(W-4*s);ImGui.InputTextWithHint("##slotFilter","Search the A and B lists",ref beeFilter,150);
 BeePicker(false);BeePicker(true);
 ImGui.BeginDisabled(beeA==null||beeB==null);if(Btn("Check pair and collection")){slotHistory=slotCleanup="";VerifyPair();}ImGui.EndDisabled();
 if(testCollection!=Guid.Empty){
 Tint(Fit("Collection   /   "+collectionName,W-5*s),Amber);
 ImGui.TextWrapped("Collection-wide change. Preparation and restoration each request a redraw. No redraw between cues.");
 ImGui.Checkbox("This collection is dedicated to my character",ref labConsent);
 ImGui.BeginDisabled(!labConsent||live!=0);if(MainButton("Prepare slots and redraw"))PrepareSlots(Environment.TickCount64);ImGui.EndDisabled();if(live!=0){Same();Tint("Cancel your current emote first.",Amber);}
 }}
 if(labInfo!="")ImGui.TextWrapped(labInfo.Replace("%","%%"));
 if(slotHistory!="")Tint(slotHistory,Mint);
 if(labPhase==0){ImGui.TextWrapped(lab.Status.Replace("%","%%"));if(slotCleanup!="")ImGui.TextWrapped(slotCleanup);}
 }

 // Keep LivePose and local slot writes mutually exclusive for the whole Lab test.
 Bridge labPose;
 void StartLabSync(){
 var me=objects.LocalPlayer;
 if(rateActive||bridge!=null||!CanWriteRate(live,false)||!CanBridge()){
 rateNote="Start a dance at normal speed with Simple Heels and LivePose available. Restore any active test first.";return;}
 rateActor=me.Address;ratePos=me.Position;rateEmote=live;
 labPose=new Bridge{Actor=me.GameObjectId};
 rateTimeline=0;rateActive=true;rateEnd=Environment.TickCount64+30000;lastRate=1;
 rateNote="Ready to share. Choose a speed and ask your partner what they see.";
 }
 void LabPoseTick(Bridge b,long now){
 if(now<b.Due)return;
 b.Due=now+500;
 try{
 if(PoseSpeed(ReadPose())!=b.Last)throw new InvalidOperationException();
 }catch{EndRate("LivePose changed or disconnected.");}
 }
 bool rateView,rateActive;
 int ratePercent=75,rateEmote;
 ushort rateTimeline;
 nint rateActor;
 float priorRate,lastRate;
 long rateEnd;
 System.Numerics.Vector3 ratePos;
 string rateNote="Start a looping dance, wait for the intro to finish, then apply a speed.";
 static bool Owned(float current,float last)=>float.IsFinite(current)&&Math.Abs(current-last)<.0001f;
 static bool RateExpired(long now,long end,int current,int expected,float distance)=>now>=end||current!=expected||distance>.05f;
 uint speedSlot;
 int reapplications;
 float observedSpeed;
 bool matchedSlot;
 static int RateAction(float read,float target,float baseline)=>Owned(read,target)?0:Owned(read,baseline)?1:-1;
 static int FindSlot(ReadOnlySpan<ushort> lines,HashSet<uint> ids){
 for(int i=0;i<lines.Length;i++)if(lines[i]!=0&&ids.Contains(lines[i]))return i;
 return -1;
 }
 unsafe void EndRate(string reason){
 if(!rateActive)return;
 rateActive=false;setSpeed=false;
 if(labPose is {} shared){
 labPose=null;
 try{
 if(shared.Last!=100)WritePose(shared,100);
 rateNote=reason+" Sharing ended.";
 }catch{rateNote=reason+" Check LivePose and reset speed to 100 in Heels.";}
 return;
 }
 rateNote=reason+" Character unavailable. Check speed.";
 var p=objects.LocalPlayer;
 if(p==null||p.Address!=rateActor)return;
 ref var seq=ref TimelineFor((Character*)p.Address);
 observedSpeed=seq.GetSlotSpeed(speedSlot);
 if(Owned(observedSpeed,priorRate)){rateNote=reason+" Already at original speed.";return;}
 if(!Owned(observedSpeed,lastRate)){rateNote=reason+$" Read {observedSpeed:P1}. Left that value unchanged.";return;}
 seq.SetSlotSpeed(speedSlot,priorRate);
 observedSpeed=seq.GetSlotSpeed(speedSlot);
 rateNote=reason+(Owned(observedSpeed,priorRate)?" Original speed restored.":" Check speed in game.");
 }
 unsafe void RateTick(){
 if(!rateActive)return;
 var p=objects.LocalPlayer;
 if(p==null||p.Address!=rateActor||!visible||page!=9||!rateView){EndRate("Lab closed.");return;}
 var actor=(Character*)p.Address;
 ref var seq=ref TimelineFor(actor);
 long now=Environment.TickCount64;
 var id=actor->EmoteController.EmoteId;
 if(RateExpired(now,rateEnd,id,rateEmote,System.Numerics.Vector3.Distance(p.Position,ratePos))){
 EndRate(now>=rateEnd?"Timer finished.":id!=rateEmote?"Emote changed.":"Player moved.");return;}
 if(labPose is {} shared){LabPoseTick(shared,now);return;}
 ushort line=seq.GetSlotTimeline(speedSlot);
 if(line!=rateTimeline){EndRate($"Timeline changed to {line}. Apply again during the loop.");return;}
 observedSpeed=seq.GetSlotSpeed(speedSlot);
 switch(RateAction(observedSpeed,lastRate,priorRate)){
 case -1:EndRate("Unexpected speed.");return;
 case 1:
 seq.SetSlotSpeed(speedSlot,lastRate);
 reapplications++;
 observedSpeed=seq.GetSlotSpeed(speedSlot);
 if(!Owned(observedSpeed,lastRate)){EndRate("Requested speed did not stick.");return;}
 rateNote="Normal speed returned during the loop. Reapplying while the timer runs.";
 break;
 }
 }
 bool CanWriteRate(int idNow,bool automatic){
 if(idNow==0||transition.Active)return false;
 if(!PairMode)return labPhase==0&&lab?.Applied!=true;
 return automatic&&pairLive&&labPhase==PerformanceLifecycle.SlotsRunning&&lab?.Applied==true&&triggerBee&&slotReady
 &&slotsVerifiedA&&slotsVerifiedB&&visible&&page==10&&hearing&&!paused
 &&sequence is {Rehearsal:false,Suspended:false,Stopped:false,SpeedBlocked:false}
 &&sequence.Expected==idNow;
 }
 unsafe void SetRate(float percent,bool automatic=false){
 if(labPose is {} shared){
 if(automatic)return;
 RateTick();
 if(!rateActive)return;
 int goal=Math.Clamp((int)percent,0,200);
 try{
 WritePose(shared,goal);
 lastRate=goal/100f;rateEnd=Environment.TickCount64+30000;
 rateNote="Local pose tag verified. Ask your partner to confirm.";
 }catch{EndRate($"Could not verify {goal}% in LivePose.");}
 return;
 }
 if(!automatic)RateTick();
 var p=objects.LocalPlayer;
 if(p==null)return;
 var actor=(Character*)p.Address;
 ref var seq=ref TimelineFor(actor);
 int idNow=actor->EmoteController.EmoteId;
 if(!CanWriteRate(idNow,automatic)){rateNote="Wait for a dance loop with no other lab test running.";return;}
 if(!rateActive){
 var ids=new HashSet<uint>();
 if(TryTimelineRow((uint)idNow,out var emote))
 foreach(var r in emote.ActionTimeline)if(r.RowId!=0)ids.Add(r.RowId);
 int count=Math.Min(14,Math.Min(seq.TimelineIds.Length,seq.TimelineSpeeds.Length));
 if(count==0){rateNote="No timeline slots available.";return;}
 Span<ushort> lines=stackalloc ushort[count];
 for(int i=0;i<count;i++)lines[i]=seq.GetSlotTimeline((uint)i);
 int index=FindSlot(lines,ids);
 matchedSlot=index>=0;
 speedSlot=(uint)Math.Max(0,index);
 rateTimeline=lines[(int)speedSlot];reapplications=0;
 if(rateTimeline==0){rateNote="No active timeline. Wait for the dance loop.";return;}
 observedSpeed=seq.GetSlotSpeed(speedSlot);
 if(!Owned(observedSpeed,1)){rateNote=$"Starting speed is {observedSpeed:P1}. No change made.";return;}
 rateActor=p.Address;ratePos=p.Position;rateEmote=idNow;priorRate=observedSpeed;
 }
 rateEnd=Environment.TickCount64+30000;rateActive=true;setSpeed=automatic;lastRate=Math.Clamp(percent,0,200)/100f;
 seq.SetSlotSpeed(speedSlot,lastRate);
 observedSpeed=seq.GetSlotSpeed(speedSlot);
 if(!Owned(observedSpeed,lastRate)){EndRate("Initial speed request did not stick.");return;}
 rateNote="Watch the dance and check that the music stays steady.";
 }

 void RatePage(){
 Tint("ANIMATION SPEED   /   EXPERIMENTAL",Mint);
 ImGui.TextWrapped("Compatible Sync shares your full LivePose with all connected pairs. Stop dancing or leave this page to end the test.");
 if(labPose!=null)Tint("Compatible Sync / Sharing enabled",Mint);
 else if(!rateActive&&Btn("Enable Compatible Sync for this test"))StartLabSync();
 else Tint("Local only",Mint);
 Gap();
 Text(rateActive?$"Emote {rateEmote}   /   {lastRate*100:0}%   /   {Math.Max(0,rateEnd-Environment.TickCount64)/1000+1}s left":$"Emote {live}   /   Ready");
 ImGui.SetNextItemWidth(270*s);ImGui.SliderInt("Speed (%)",ref ratePercent,0,200,"%d%%",ImGuiSliderFlags.AlwaysClamp);
 Same();if(Btn("Freeze")){ratePercent=0;SetRate(0);}
 foreach(int v in new[]{25,50,75,100,125,150,200}){if(v!=25)Same();if(Btn(v+"%")){ratePercent=v;SetRate(v);}}
 Gap();if(MainButton("Apply for 30 seconds"))SetRate(ratePercent);Same();if(Btn("Restore speed"))EndRate("Stopped.");
 if(rateTimeline!=0)Tint($"Slot {speedSlot} {(matchedSlot?"matched":"base")} / Timeline {rateTimeline} / Read {observedSpeed*100:0.#}% / Reapplied {reapplications}",Mint);ImGui.TextWrapped(rateNote.Replace("%","%%"));
 ImGui.TextWrapped("Freeze requests zero speed immediately. Choose a speed to resume. Each change restarts the 30-second timer.");
 }

 ConcurrentDictionary<string,float> measured=new(StringComparer.OrdinalIgnoreCase);
 Task readLoop;
 float Measure(string file,float saved){
 if(saved>=.25f&&saved<=3600)return saved;
 if(string.IsNullOrEmpty(file))return 0;
 var cache=measured??=new(StringComparer.OrdinalIgnoreCase);
 if(cache.TryGetValue(file,out float value))return value;
 if(readLoop==null||readLoop.IsCompleted)readLoop=Task.Run(()=>{try{cache[file]=Engine.Duration(file);}catch{cache[file]=0;}});
 return -1;
 }
 static int LoopMillis(float sec)=>sec>=.25f&&sec<=3600?(int)Math.Round(sec*1000):0;
 static string LoopText(float sec)=>sec<0?"Reading loop...":LoopMillis(sec)>0?Stamp(LoopMillis(sec))+" loop":"Unknown duration";
 int NextLength(float sec)=>LoopMillis(sec)>0?LoopMillis(sec):(int)Math.Round(blockSec*1000);

 bool syncView;
 string syncTools="",syncTags="",syncLocal="",syncOther="",syncTime="";
 sealed class TagReading{
 nint owner;int? value;
 public string Read(nint who,string data){
 if(who==0){owner=0;value=null;return "Select a player";}
 int? next=string.IsNullOrEmpty(data)?null:StringComparer.Ordinal.GetHashCode(data);
 string result=owner!=who?(next.HasValue?"Present":"Absent"):value==next?(next.HasValue?"Unchanged":"Absent"):next==null?"Cleared":value==null?"Appeared":"Changed";
 owner=who;value=next;return result;
 }
 }
 TagReading ownTag=new(),otherTag=new();
 void ClearSync(){
 publishOnce=false;publishMessage="";
 ownTag=new();otherTag=new();playerSyncResult=null;syncTools=syncTags=syncLocal=syncOther=syncTime="";
 }
 string playerSyncResult;
 // GetHandledAddresses is a local snapshot. A handled character does not imply audio consent.
 string CheckPlayerSync(){
 try{
 var get=pi.GetIpcSubscriber<List<nint>>("PlayerSync.GetHandledAddresses");
 if(!get.HasFunction)return "PlayerSync check unavailable.";
 var me=objects.LocalPlayer;
 if(me?.TargetObject is not Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter target||target.Address==me.Address)return "Target another player first.";
 return get.InvokeFunc().Contains(target.Address)?"PlayerSync handles this target. Both players must check sound sync separately.":"PlayerSync does not currently report this target.";
 }catch{return "PlayerSync check unavailable.";}
 }
 void SampleSync(){
 playerSyncResult=CheckPlayerSync();
 syncOther=syncLocal="Unavailable";syncTags="Tag reader unavailable";syncTime=DateTime.Now.ToString("HH:mm:ss");
 try{
 string Status(string id){var plug=pi.InstalledPlugins.FirstOrDefault(x=>x.InternalName==id&&x.IsLoaded);return plug==null?"off":plug.Version.ToString();}
 syncTools="PlayerSync "+Status("MareSempiterne")+"    /    Simple Heels "+Status("SimpleHeels")+"    /    Lightless "+Status("LightlessSync");
 var get=pi.GetIpcSubscriber<int,string,string>("SimpleHeels.GetTag");
 if(!get.HasFunction)return;
 syncTags="Simple Heels tag reader available";
 var me=objects.LocalPlayer;
 if(me==null){syncTags="Log in before sampling.";return;}
 string Check(int idx,nint owner,TagReading tag){
 string data=get.InvokeFunc(idx,"LivePose_v2");
 
 return tag.Read(owner,data);
 }
 syncLocal=Check(me.ObjectIndex,me.Address,ownTag);
 if(me.TargetObject is Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter target&&target.Address!=me.Address)
 syncOther=Check(target.ObjectIndex,target.Address,otherTag);
 else syncOther=otherTag.Read(0,null);
 }catch{syncTags="Sample incomplete. Check Simple Heels and retry.";}
 }
 bool publishOnce;
 string publishMessage="";
 static string PosePayload(string raw){
 if(string.IsNullOrWhiteSpace(raw)||raw.Length>1048576)return null;
 using var data=new System.IO.MemoryStream();
 using(var zipper=new System.IO.Compression.GZipStream(data,System.IO.Compression.CompressionMode.Compress,true))
 zipper.Write(System.Text.Encoding.UTF8.GetBytes(raw));
 return Convert.ToBase64String(data.ToArray());
 }
 // Manual lab publication requires separate consent. Local tag readback verifies storage only.
 // It cannot establish delivery or identify the sync provider.
 void PublishLocalPose(){
 publishOnce=false;
 try{
 var me=objects.LocalPlayer;
 if(me==null||me.ObjectIndex!=0){publishMessage="Local player unavailable.";return;}
 var raw=pi.GetIpcSubscriber<ushort,string>("LivePose.GetPose").InvokeFunc(0);
 var tag=PosePayload(raw);
 if(tag==null){publishMessage="No usable LivePose snapshot. Existing tag left alone.";return;}
 var read=pi.GetIpcSubscriber<int,string,string>("SimpleHeels.GetTag");
 if(read.InvokeFunc(0,"LivePose_v2")==tag){publishMessage="Local tag already matches. No update sent.";return;}
 pi.GetIpcSubscriber<int,string,string,object>("SimpleHeels.SetTag").InvokeAction(0,"LivePose_v2",tag);
 publishMessage="Update requested. Could not verify the local tag.";
 try{if(read.InvokeFunc(0,"LivePose_v2")==tag)publishMessage="Local tag verified. Check with your partner.";}catch{}
 }catch{publishMessage="Could not confirm publication. Check Simple Heels and LivePose.";}
 }
 void SyncCheck(){
 Tint("PLAYERSYNC   /   READ-ONLY CHECK",Cyan);
 ImGui.TextWrapped("Motif speed is local. This checks whether LivePose data changes on this client. It cannot identify which sync service delivered a change.");
 Gap();if(MainButton("Sample now"))SampleSync();Same();if(Btn("Clear"))ClearSync();
 if(!string.IsNullOrEmpty(syncTime)){
 Same();Tint("Snapshot "+syncTime);ImGui.TextWrapped(syncTools);Tint(syncTags);if(playerSyncResult!=null)ImGui.TextWrapped(playerSyncResult);
 Tint("You   /   "+syncLocal,Mint);Tint("Target at sample   /   "+syncOther,Mint);
 }
 ImGui.Separator();
 ImGui.TextWrapped("With a willing partner, target the performer. Sample once, have them change only speed in Heels LivePose, then sample again after a few seconds.");
 ImGui.TextWrapped("Sampling is read-only. An absent tag is inconclusive.");
 ImGui.Separator();
 Tint("LIVEPOSE   /   Manual publish test",Amber);
 ImGui.TextWrapped("Change speed with /heels livepose speed 50, then publish once. Restore with /heels livepose speed 100 and publish again.");
 ImGui.TextWrapped("Replaces your local LivePose tag. Enabled sync services may share your FULL current pose with all connected pairs. No Motif room required.");
 ImGui.Checkbox("Share my current pose and speed once",ref publishOnce);
 if(publishOnce&&Btn("Publish current LivePose"))PublishLocalPose();
 if(publishMessage!="")ImGui.TextWrapped(publishMessage);
 }


 void MovementLab(){
 Title("Movement Lab");ImGui.TextWrapped("Test movement changes and check what a paired viewer sees before your next show.");if(syncView){Same();if(Btn("Back to Lab")){ClearSync();syncView=false;}else SyncCheck();return;}Same();if(Btn(rateView?"Back to Lab":"Speed")){RestoreLab("Mode changed.");CancelTest();rateView=!rateView;slotView=beeView=false;}FocusItem("speed");if(rateView){RatePage();return;}Same();if(Btn(slotView?"Back to Lab":"Emote Replacements")){RestoreLab("Mode changed.");CancelTest();slotView=!slotView;beeView=false;labInfo="";}FocusItem("slots");if(slotView){SlotsPage();return;}Same();if(Btn(beeView?"Timed switch":"Same emote")){RestoreLab("Mode changed.");CancelTest();beeView=!beeView;}if(beeView){BeeLab();return;}Same();if(Btn("Sync check")){RestoreLab("Mode changed.");CancelTest();ClearSync();syncView=true;return;}FocusItem("sync");
 Tint("ONE SWITCH   /   EXPERIMENTAL",Mint);
 ImGui.TextWrapped("Start a playlist or Free Play track. Choose a destination, then dance a different emote and arm the cue. The game may show your emote to others.");
 Gap();
 Tint(live>0?$"Current movement   /   Emote {live}":"Current movement   /   Idle");
 if(transition.Active){
 Tint(transition.Waiting?"Checking the new movement...":$"Emote {transition.From}  >  {transition.Target}    /    {Math.Max(0,transition.Due-TimeNow()):F1}s left",Mint);
 if(Btn("Cancel test"))CancelTest();
 return;
 }
 ImGui.SetNextItemWidth(W-4*s);
 if(ImGui.BeginCombo("##toDance",destinationId==0?"Choose a saved performance":destinationName)){
 foreach(var m in mixes.Where(m=>m.Id>0&&!m.Disabled).GroupBy(m=>m.Id).Select(g=>g.First())){
 string label=$"{m.Name}  /  {m.Id}";
 if(ImGui.Selectable(label+"###dest"+m.Id)){destinationId=m.Id;destinationName=label;transition.Result="";}
 }
 if(!mixes.Any(m=>m.Id>0&&!m.Disabled))Tint("Use Capture while dancing.");
 ImGui.EndCombo();
 }
 if(Btn("Capture current as destination")&&live>0){destinationId=live;destinationName=$"Captured emote {live}";transition.Result="";}
 Gap();
 ImGui.SetNextItemWidth(190*s);ImGui.SliderFloat("Switch after",ref switchDelay,1,30,"%.1f s");
 switchDelay=float.IsFinite(switchDelay)?Math.Clamp(switchDelay,1,30):5;
 float t=TimeNow();
 string reason=destinationId==0?"Choose or capture the second dance.":
 live==0?"Start your opening dance.":destinationId==live?"Use two different emote IDs. Mod options stay unchanged.":
 !preview||playing?.Id!=0||(queue==null&&!free)?"Start playlist or Free Play audio first.":
 paused?"Resume playback to arm.":playing.Duration-t<=switchDelay?"Choose a shorter delay or another track.":"";
 ImGui.BeginDisabled(reason!="");
 if(MainButton("Arm switch###armCue"))transition.Arm(live,destinationId,t,switchDelay);ImGui.EndDisabled();Same();Tint(reason!=""?reason:$"Cue at {t+switchDelay:F1}s");
 if(transition.Result!=""){Gap();ImGui.TextWrapped(transition.Result);}
 Gap();ImGui.TextWrapped("Leaving this page, seeking or changing dances cancels a pending switch. Audio continues independently.");
 }

 bool setSpeed;
 unsafe void FollowSpeed(Sequence run){
 if(run.Rehearsal||run.Suspended||run.Stopped||run.Expected==0||run.Expected!=live||run.SpeedBlocked){
 if(setSpeed)EndRate("Cues inactive.");return;}
 if(!CanWriteRate(live,true)){
 if(setSpeed)EndRate("Speed cues unavailable.");
 rateNote="Waiting for an active dance with verified playback.";return;}
 float target=run.Speed.Value(head);
#if MOTIF_FIXTURES
 if(testRateOutput!=null){testRateOutput(target);return;}
#endif
 if(Owned(target,100)){if(setSpeed)EndRate("Normal speed.");return;}
 var p=objects.LocalPlayer;
 if(p==null)return;
 var actor=(Character*)p.Address;
 if(actor->EmoteController.EmoteId!=run.Expected)return;
 ref var seq=ref TimelineFor(actor);
 if(setSpeed){
 if(rateActor!=p.Address||System.Numerics.Vector3.Distance(ratePos,p.Position)>.05f){EndRate("Player moved.");run.SpeedBlocked=true;return;}
 if(rateEmote!=live||seq.GetSlotTimeline(speedSlot)!=rateTimeline)EndRate("New timeline.");
 else{
 var current=observedSpeed=seq.GetSlotSpeed(speedSlot);
 if(RateAction(current,lastRate,priorRate)<0){EndRate("Unexpected speed.");run.SpeedBlocked=true;return;}
 if(Owned(current,target/100f))return;
 }
 }
 if(!rateActive||setSpeed)SetRate(target,true);
 if(!setSpeed&&rateNote!="No active timeline. Wait for the dance loop.")run.SpeedBlocked=true;
 }
 int speedIndex=-1,keyTime,keyPercent=75,keyRamp=2000,keyOffset;
 bool speedEdit,keyLocal,keySmooth,keyDragging;
 const uint Cyan=0x59dcfa;
 void EditSpeed(int i,int time){
 EndSetAudio();rack=false;speedEdit=true;speedIndex=i;chosen=markIndex=-1;
 var k=i>=0?work.Speeds[i]:new SpeedKey(time,75);
 head=keyTime=k.At;keyPercent=k.Percent;keyLocal=k.ResetNext;keySmooth=k.RampMs>0;keyRamp=keySmooth?k.RampMs:2000;rampSeconds=keyRamp/1000f;
 }
 void SaveSpeed(SpeedKey k){
 if(k.At<0||k.At>=work.Length||k.Percent<0||k.Percent>200||k.RampMs<0||k.RampMs>work.Length-k.At){feedback="Keep the key and ramp inside the song timeline. Use 0 to 200 percent.";return;}
 var rest=work.Speeds.Where((_,i)=>i!=speedIndex).ToArray();
 if(rest.Any(v=>v.At==k.At)){feedback="Another speed key is already here.";return;}
 ApplySet(work with{Speeds=rest.Append(k).OrderBy(v=>v.At).ToArray()});
 head=k.At;
 }
 Routine curveFor;Curve editorCurve;Curve PreviewCurve(){if(curveFor!=work){curveFor=work;editorCurve=new Curve(work.Speeds,work.Moves.Select(m=>m.At),work.Moves);}return editorCurve;}
 static int RampMilliseconds(float seconds)=>float.IsFinite(seconds)&&seconds>0&&seconds<=2147483?(int)Math.Round((double)seconds*1000):0;
 float rampSeconds;
 static string KeyLabel(SpeedKey k)=>Stamp(k.At)+"   /   "+k.Percent+"%   /   "+(k.RampMs==0?"Immediate":$"{k.RampMs/1000.0:0.###}s ramp")+"   /   "+(k.ResetNext?"Reset next":"Carry");
 void SpeedInspector(){
 Tint(speedIndex<0?"NEW SPEED KEY":"SPEED KEY",Cyan);Same();Text(Stamp(Math.Clamp(keyTime,0,work.Length)));
 if(work.Speeds.Length>0){
 Same();ImGui.SetNextItemWidth(225*s);
 if(ImGui.BeginCombo("##jumpSpeed","Jump to key ("+work.Speeds.Length+")")){
 for(int i=0;i<work.Speeds.Length;i++){
 var k=work.Speeds[i];
 if(ImGui.Selectable(KeyLabel(k),i==speedIndex)){EditSpeed(i,k.At);windowStart=Math.Clamp(k.At-(int)(work.Length/zoomSet/2),0,work.Length);}
 }
 ImGui.EndCombo();}
 Explain("Select a saved key, even when several overlap. Apply your edits before jumping.");
 }
 ImGui.SetNextItemWidth(105*s);ImGui.InputInt("Time (ms)",ref keyTime,0);
 Same();ImGui.SetNextItemWidth(135*s);ImGui.SliderInt("Speed",ref keyPercent,0,200,"%d%%",ImGuiSliderFlags.AlwaysClamp);
 Explain("Drag or Ctrl-click to enter an exact percentage.");
 Same();ImGui.Checkbox("Gradual",ref keySmooth);
 if(keySmooth){ImGui.SetNextItemWidth(90*s);ImGui.InputFloat("Ramp (sec)",ref rampSeconds,0,0,"%.3f");Same();}
 ImGui.Checkbox("Reset at next movement",ref keyLocal);
 Explain("Off carries the speed across dances. On returns to normal at the next movement.");
 if(Btn("Freeze"))keyPercent=0;
 Explain("Hold the pose while the music continues. Gradual slows to a stop over the ramp.");
 foreach(int v in new[]{25,50,75,100,125,150,200}){
 Same();if(Btn(v+"%##preset"+v))keyPercent=v;
 }
 if(keyPercent==0)ImGui.TextWrapped("Add a later speed key to resume. For Full animation, add the resume key first. Fit to block ignores speed keys.");
 if(MainButton(speedIndex<0?"Add key":"Apply")){keyRamp=RampMilliseconds(rampSeconds);if(keySmooth&&keyRamp<=0)feedback="Choose a positive ramp duration.";else SaveSpeed(new(keyTime,keyPercent,keySmooth?keyRamp:0,keyLocal));}
 Same();if(Btn("Cancel"))speedEdit=false;
 if(speedEdit&&speedIndex>=0){Same();if(Btn("Remove key"))ApplySet(work with{Speeds=work.Speeds.Where((_,i)=>i!=speedIndex).ToArray()});}
 Same();Tint(keyLocal?"Reset next":"Carry across dances",Cyan);RippleSwitch();
 }

 // InMs is relative to the source recording. Ms is its contribution to the set clock.
 public sealed record Clip(SongRef Song,int Ms){public float FadeIn{get;init;} public float FadeOut{get;init;} public int InMs{get;init;} public int SourceMs{get;init;} [System.Text.Json.Serialization.JsonIgnore] public int Full=>SourceMs==0?Ms:SourceMs;}
 int danceStart,danceEnd;
 bool fitDance;
 const bool allowRanges=true;
 // Body bindings verified from game action timelines and single-animation PAP headers.
 // A trim target does not imply a safe replacement host.
 static readonly Dictionary<int,string> RangeBindings=new(){
 [100]="cbem_l_pose01_2lp",
 [101]="cbem_dance_male_2lp",
 [102]="cbem_dance_female_2lp",
 [103]="cbem_dance_elezen_2lp",
 [104]="cbem_dance_lalafell_2lp",
 [107]="cbem_pose03_2lp",
 [108]="cbem_pose04_2lp",
 [109]="cbem_dance01_2lp",
 [114]="cbem_sp01_2lp",
 [117]="cbem_j_pose03_2lp",
 [118]="cbem_dance03_2lp",
 [119]="cbem_dance04_2lp",
 [120]="cbem_dance02_2lp",
 [126]="cbem_dance05_2lp",
 [129]="cbem_dance06_2lp",
 [130]="cbem_loop_emot01_2lp",
 [131]="cbem_loop_emot03_2lp",
 [132]="cbem_loop_emot02_2lp",
 [134]="cbem_loop_emot04_2lp",
 [135]="cbem_loop_emot06_2lp",
 [136]="cbem_loop_emot05_2lp",
 [143]="cbem_loop_emot07_2lp",
 [145]="cbem_dance07_2lp",
 [149]="cbem_sp05_2lp",
 [150]="cbem_swo_emot01_2lp",
 [155]="cbem_loop_emot10_2lp",
 [156]="cbem_loop_emot08_2lp",
 [157]="cbem_loop_emot09_2lp",
 [158]="cbem_loop_emot11_2lp",
 [164]="cbem_loop_emot12_2lp",
 [165]="cbem_loop_emot13_2lp",
 [166]="cbem_loop_emot14_2lp",
 [167]="cbem_sp07_2lp",
 [169]="cbem_loop_emot15_2lp",
 [170]="cbem_loop_emot16_2lp",
 [173]="cbem_dance09_2lp",
 [174]="cbem_dance10_2lp",
 [176]="cbem_dance08_2lp",
 [180]="cbem_loop_emot17_2lp",
 [181]="cbem_loop_emot18_2lp",
 [185]="cbem_dance11_2lp",
 [186]="cbem_dance12_2lp",
 [187]="cbem_loop_emot19_2lp",
 [188]="cbem_loop_emot20_2lp",
 [189]="cbem_loop_emot21_2lp",
 [192]="cbem_dance13_2lp",
 [193]="cbem_dance14_2lp",
 [196]="cbem_loop_emot22_2lp",
 [198]="cbem_dance15_2lp",
 [200]="cbem_sp17_2lp",
 [201]="cbem_sp18_2lp",
 [203]="cbem_loop_emot23_2lp",
 [210]="cbem_sp24_2lp",
 [212]="cbem_dance17_2lp",
 [214]="cbem_loop_emot25_2lp",
 [215]="cbem_loop_emot26_2lp",
 [216]="cbem_dance16_2lp",
 [217]="cbem_dance18_2lp",
 [218]="cbem_pose05_2lp",
 [219]="cbem_pose06_2lp",
 [222]="cbem_loop_emot24_2lp",
 [223]="cbem_sp32_2lp",
 [241]="cbem_sp40_2lp",
 [242]="cbem_sp41_2lp",
 [248]="cbem_loop_emot27_2lp",
 [254]="cbem_s_pose03_2lp",
 [255]="cbem_s_pose04_2lp",
 [264]="cbem_sp47_2lp",
 [265]="cbem_sp48_2lp",
 [266]="cbem_sp49_2lp",
 [269]="cbem_dance19_2lp",
 [272]="cbem_sp46_2lp",
 [273]="cbem_loop_emot28_2lp",
 [274]="cbem_sp55_2lp",
 [279]="cbem_loop_emot29_2lp",
 [280]="cbem_sp60_2lp",
 [281]="cbem_sp61_2lp",
 [283]="cbem_sp62_2lp",
 [287]="cbem_sp62_low_2lp",
 [293]="cbem_sp64_2lp",
 [294]="cbem_loop_emot30_2lp",
 [295]="cbem_sp70_2lp",
 [296]="cbem_sp71_2lp",
 [301]="cbem_sp72_2lp",
 [302]="cbem_sp72_uldaha_2lp",
 [303]="cbem_sp72_limsa_2lp",
 [306]="cbem_sp77_2lp",
 [307]="cbem_sp65_2lp",
 [310]="cbem_sp73_2lp",
 [311]="cbem_sp74_2lp",
 [314]="cbem_sp78_2lp",
 [315]="cbem_sp79_2lp",
 [316]="cbem_sp80_2lp",
 [317]="cbem_sp67_2lp",
 [321]="cbem_sp86_2lp",
 [322]="cbem_sp87_2lp",
 [323]="cbem_sp88_2lp",
 [324]="cbem_sp89_2lp",
 [328]="cbem_loop_emot31_2lp",
 [329]="cbem_sp68_2lp",
 [331]="cbem_sp91_2lp",
 [332]="cbem_loop_emot32_2lp",
 [64]="cbem_sp09_2lp",
 [65]="cbem_sp10_2lp",
 [66]="cbem_sp11_2lp",
 [67]="cbem_sp12_2lp",
 [88]="cbem_liedown_2lp",
 [91]="cbem_pose01_2lp",
 [92]="cbem_pose02_2lp",
 [95]="cbem_s_pose01_2lp",
 [96]="cbem_s_pose02_2lp",
 [97]="cbem_j_pose01_2lp",
 [98]="cbem_j_pose02_2lp",
 [99]="cbem_l_pose02_2lp",
 };
 sealed class PoseCursor{
 public int Position,Duration;
 public long Started;
 public bool Playing;
 public bool Original;
 public int Origin,Rate=100;
 public void Seek(int time){Playing=false;Position=Math.Clamp(time,0,Math.Max(0,Duration-1));}
 public static int NextFrame(int time,int direction){
 int frame=(int)Math.Round(time*30d/1000)+direction;
 return (int)Math.Round(frame*1000d/30);
 }
 public void Step(int direction)=>Seek(NextFrame(Position,direction));
 public void Play(int a,long now,bool original=false){Original=original;Position=Origin=a;Started=now;Playing=true;}
 public void Tick(int a,int b,long now){
 if(!Playing)return;
 if(Original){a=0;b=Duration;}
 if(!new DanceRange(a,b).Fits(Duration)||Origin<a||Origin>=b){Playing=false;return;}
 Position=a+(int)((Origin-a+Math.Max(0L,now-Started)*Rate/100)%(b-a));
 }
 }
 readonly PoseCursor pose=new();
 Move poseBlock;
 bool poseDrawn,poseRequest,poseMatched;
 long poseStarted,poseSeen;
 nint poseActor;
 string poseNote="";
 bool poseRedirect;
 long poseReady;
 Dictionary<string,string> posePaths;
 Guid poseCollection;
 void ReleasePose(string note=""){
 posePaths=null;poseReady=0;
 if(poseRedirect){
 poseRedirect=false;
 RestoreLab("Trim preview ended.");
 if(lab.Applied)note=lab.Status;
 }
 if(poseBlock!=null)blocked=live;
 railPending=false;poseBlock=null;poseRequest=poseMatched=pose.Playing=false;poseActor=0;poseNote=note;
 }
 void BeginPose(Move m){
 if(hearing||playing!=null||PairMode||rateActive||labPhase!=0||lab?.Applied==true){poseNote="Stop playback and restore lab settings first.";return;}
 bool linked=!string.IsNullOrWhiteSpace(m.SourceKey);
 if(live!=0&&(live!=m.Id||linked)){poseNote="Cancel your current emote and return to idle first.";return;}
 poseActor=objects?.LocalPlayer?.Address??0;if(poseActor==0){poseNote="No local player.";return;}
 poseStarted=poseSeen=Environment.TickCount64;poseRequest=live==0;poseMatched=false;
 if(linked){
 try{
 var matches=LibraryItems().Where(i=>i.Key==m.SourceKey).Take(2).ToArray();
 if(matches.Length!=1)throw new IOException("Rescan the Movement Library and relink this block.");
 var item=matches[0];
 var host=Native(m.Id)??throw new IOException("This emote has no supported preview loop.");
 var paths=Bases(item,host);
 if(paths.Length==0||EffectiveId(item)!=m.Id)throw new IOException("No compatible loop. Rescan and relink this block.");
 var ctx=penApi.Context();
 CheckPap(ctx.Folder,item.Source.File);
 poseCollection=ctx.Id;
 posePaths=paths.ToDictionary(k=>Dest(k,host),_=>item.Source.File);
 SongbirdStarts(posePaths,paths,host,item,item.Source.File);
 if(!lab.Matches(posePaths)){
 poseRedirect=true;
 lab.Apply(ctx.Id,posePaths);
 }
 }catch(Exception e){ReleasePose(e.Message);return;}
 }
 pose.Duration=0;pose.Playing=false;pose.Position=Math.Max(0,danceStart);poseBlock=m;poseNote="Waiting for the dance loop...";
 }
 void PoseTick(int observed,nint actor,long now){
 var m=poseBlock;if(m==null)return;
 live=observed;
 if(!visible||page!=10||actor!=poseActor||now-poseSeen>500||playing!=null||PairMode||rateActive||labPhase!=0||work==null||chosen<0||chosen>=work.Moves.Length||!ReferenceEquals(work.Moves[chosen],m)){ReleasePose("Preview closed.");return;}
 if(now-poseStarted>120000){ReleasePose("Two-minute preview ended.");return;}
 if(posePaths!=null&&!poseMatched){
 try{
 if(penApi.Context().Id!=poseCollection)throw new IOException("Collection changed. Restart preview.");
 if(poseRequest&&observed!=0)throw new IOException("Return to idle and restart preview.");
 if(poseReady>now)return;
 if(!lab.Matches(posePaths)){
 if(now-poseStarted<3000&&poseRedirect)return;
 throw new IOException("Could not verify the selected dance. Rescan and relink this block.");
 }
 if(poseRedirect&&poseReady==0){
 redrawPlayer();redrawSent=true;poseReady=now+3500;
 poseNote="Preparing the selected dance. Stay idle during redraw.";return;
 }
 if(poseRequest)poseStarted=now;
 }catch(Exception e){ReleasePose(e.Message);return;}
 }
 if(observed!=m.Id&&(observed!=0||poseMatched)){ReleasePose("Dance changed.");return;}
 if(poseRequest){
 poseRequest=false;
 if(observed==0&&!PreviewDance((ushort)m.Id)){ReleasePose("Game declined this emote.");return;}
 }
 if(observed!=m.Id){if(now-poseStarted>5000)ReleasePose("Emote was not confirmed.");return;}
 blocked=live;poseMatched=true;
 poseNote=PlayRange(null,m,0);
 if(poseBlock!=null&&pose.Duration==0&&now-poseStarted>15000)ReleasePose("No matching loop. Check the active mod.");
 }
 string SetPose(float duration,ref float clock){
 if(!float.IsFinite(duration)||duration<.25f||duration>3600||!float.IsFinite(clock))return "Invalid animation clock";
 int length=(int)Math.Round(duration*1000);
 if(pose.Duration!=0&&pose.Duration!=length){ReleasePose();return "Loop changed. Restart preview.";}
 if(pose.Duration==0){
 measuredLoop=pose.Duration=length;pose.Seek(pose.Position);
 if(poseBlock.Range==null&&danceStart==0&&danceEnd==poseDefaultEnd)danceEnd=length;
 }
 pose.Tick(danceStart,danceEnd,Environment.TickCount64);
 clock=pose.Position/1000f;
 return pose.Playing?(pose.Original?"Looping original":"Looping selection"):"Holding pose";
 }
 int poseDefaultEnd,measuredLoop;
 Move floatingBlock;
 int floatingEstimate;
 bool miniStudio,poseFine;
 int railHandle;
 float railMouse;
  int railStart,railLast,railGoal;
 bool railPending;
 static int EaseDrag(int current,int previous,int target,float dt){
 if(target==previous||Math.Sign(target-previous)!=Math.Sign(target-current))return target;
 double alpha=1-Math.Exp(-Math.Clamp(dt,.001f,.1f)/.016);
 return (int)Math.Round(current+(target-current)*alpha);
 }
 static int RailTime(float x,float width,int duration,int anchor=0,bool fine=false){
 if(width<=0||duration<=1)return 0;
 return (int)Math.Clamp(Math.Round(anchor+x/(double)width*(duration-1)*(fine?.05:1)),0,duration-1);
 }
 void PoseRail(){
 int duration=pose.Duration;
 if(duration<2)return;
 var p=ImGui.GetCursorScreenPos();float width=Math.Max(20,W);
 var draw=ImGui.GetWindowDrawList();
 float X(int t)=>p.X+width*Math.Clamp(t/(float)(duration-1),0,1);
 ImGui.InvisibleButton("##poseRail",new V(width,43*s));
 float mouse=ImGui.GetMousePos().X;
 if(ImGui.IsItemActivated()){
 railPending=false;poseFine=ImGui.GetIO().KeyShift;railMouse=mouse;railStart=pose.Position;
 bool top=ImGui.GetMousePos().Y<p.Y+17*s;
 railHandle=top&&!poseFine&&Math.Min(Math.Abs(mouse-X(danceStart)),Math.Abs(mouse-X(danceEnd)))<10*s?
 (Math.Abs(mouse-X(danceStart))<=Math.Abs(mouse-X(danceEnd))?1:2):0;
 }
 if(ImGui.IsItemActive()){
 int t=poseFine?RailTime(mouse-railMouse,width,duration,railStart,true):RailTime(mouse-p.X,width,duration);
 if(railHandle==1&&danceEnd>=250&&danceEnd<=duration){danceStart=Math.Min(t,danceEnd-250);t=danceStart;}
 if(railHandle==2&&danceStart>=0&&danceStart<=duration-250){danceEnd=Math.Max(t==duration-1?duration:t,danceStart+250);t=danceEnd-1;}
 railGoal=t;
 if(railHandle==0&&!poseFine&&!ImGui.IsItemActivated()&&railPending)t=EaseDrag(pose.Position,railLast,t,ImGui.GetIO().DeltaTime);
 railLast=railGoal;railPending=true;pose.Seek(t);
 }
 if(railPending&&!ImGui.IsItemActive()){pose.Seek(railGoal);railPending=false;} float a=X(danceStart),b=X(danceEnd),c=X(pose.Position);
 draw.AddRectFilled(p+Pt(0,14),p+new V(width,38*s),U(0x292638),4*s);
 if(b>a)draw.AddRectFilled(new V(a,p.Y+14*s),new V(b,p.Y+38*s),U(0x41546a),3*s);
 // Show tenths of the full loop, including the portions outside the cut.
 for(int i=1;i<10;i++){
 float tick=p.X+width*i/10;
 draw.AddLine(new V(tick,p.Y+33*s),new V(tick,p.Y+38*s),U(Muted),s);
 }
 foreach(float edge in new[]{a,b}){
 draw.AddLine(new V(edge,p.Y+8*s),new V(edge,p.Y+38*s),U(Mint),2*s);
 draw.AddRectFilled(new V(edge-6*s,p.Y+2*s),new V(edge+6*s,p.Y+15*s),U(Mint),3*s);
 draw.AddLine(new V(edge,p.Y+5*s),new V(edge,p.Y+12*s),U(Ink),2*s);}
 draw.AddLine(new V(c,p.Y+14*s),new V(c,p.Y+41*s),U(White),2*s);
 draw.AddCircleFilled(new V(c,p.Y+29*s),4*s,U(White));
 Explain("Drag below to seek. Drag a mint handle to trim. Hold Shift before dragging for 20x finer control.");
 }
 void CloseFloat(){
 ReleasePose();floatingBlock=null;miniStudio=false;
 }
 void FloatingEditor(){
 var m=floatingBlock;if(m==null)return;
 if(!visible||page!=10||work==null||chosen<0||chosen>=work.Moves.Length||!ReferenceEquals(work.Moves[chosen],m)||rack||hearing||PairMode||cutIndex>=0){CloseFloat();return;}
 bool open=true;
 ImGui.SetNextWindowSizeConstraints(Pt(miniStudio?385:520,0),new V(10000,ImGui.GetIO().DisplaySize.Y*.92f));
 bool show=ImGui.Begin(miniStudio?"Motif   /   Mini###MotifPoseMini":"Motif   /   Dance editor###MotifPoseFloat",ref open,ImGuiWindowFlags.AlwaysAutoResize|ImGuiWindowFlags.NoCollapse);
 try{
 if(show&&open){
 if(Btn(miniStudio?"Restore studio":"Mini + hide studio"))miniStudio=!miniStudio;
 Same();Tint(Fit(m.Name,235*s),Mint);
 if(miniStudio){
 PosePanel(m);
 Text($"In   {Stamp(danceStart)}     Out   {Stamp(danceEnd)}");
 if(Btn("Edit range"))miniStudio=false;
 Same();if(Btn("Discard"))open=false;
 }else RangeEditor(m,floatingEstimate,true);
 }
 }finally{ImGui.End();}
 if(!open)CloseFloat();
 }
 void FinishRange(bool floating){
 if(floating)CloseFloat();else{ReleasePose();ImGui.CloseCurrentPopup();}
 }

 void RangeControls(){
 Tint("Drag handles to trim. Drag below to seek.",Muted);
 PoseRail();
 if(Btn("- 1/30 s"))pose.Step(-1);Same();if(Btn("+ 1/30 s"))pose.Step(1);
 Same();if(Btn("Set In")){danceStart=pose.Position;pose.Playing=false;}
 Same();if(Btn("Set Out")){danceEnd=pose.Position;pose.Playing=false;}
 JoinRow(96);if(Btn("Full loop")){danceStart=0;danceEnd=pose.Duration;pose.Seek(0);}
 ImGui.BeginDisabled(!new DanceRange(danceStart,danceEnd).Fits(pose.Duration));
 void Nudge(bool start,int direction){
 int t=PoseCursor.NextFrame(start?danceStart:danceEnd,direction);
 if(start){danceStart=Math.Clamp(t,0,danceEnd-250);pose.Seek(danceStart);}
 else{danceEnd=Math.Clamp(t,danceStart+250,pose.Duration);pose.Seek(danceEnd-1);}
 }
 if(Btn("In -1f"))Nudge(true,-1);Same();if(Btn("In +1f"))Nudge(true,1);
 Same();if(Btn("Out -1f"))Nudge(false,-1);Same();if(Btn("Out +1f"))Nudge(false,1);
 ImGui.EndDisabled();
 }
 void PosePanel(Move m){
 poseDrawn=true;poseSeen=Environment.TickCount64;
 ImGui.Separator();Tint("VISUAL PREVIEW",Mint);
 bool linked=!string.IsNullOrWhiteSpace(m.SourceKey);
 ImGui.TextWrapped(linked?"Start from idle. Motif may temporarily replace the loop and redraw you. Others may see the dance.":"No linked dance. Preview uses the active emote, visible to others.");
 if(poseBlock==null){
 if(Btn(!linked&&live==m.Id?"Preview current dance":"Start in-game preview"))BeginPose(m);
 }else{
 if(Btn("Release pose"))ReleasePose("Released. Cancel the dance in XIV.");
 if(poseBlock!=null&&pose.Duration>0){
 Same();Tint(Stamp(pose.Position)+" / "+Stamp(pose.Duration),Cyan);
 RangeControls();
 ImGui.SetNextItemWidth(102*s);
 if(ImGui.BeginCombo("##poseRate",pose.Rate+"%")){
 foreach(int rate in new[]{25,50,75,100})if(ImGui.Selectable(rate+"%",rate==pose.Rate)){
 pose.Rate=rate;if(pose.Playing){pose.Origin=pose.Position;pose.Started=Environment.TickCount64;}}
 ImGui.EndCombo();}
 bool fits=new DanceRange(danceStart,danceEnd).Fits(pose.Duration);
 Same();if(Btn("Loop original"))pose.Play(0,Environment.TickCount64,true);
 JoinRow(135);ImGui.BeginDisabled(!fits);
 if(Btn("Loop selection"))pose.Play(danceStart,Environment.TickCount64);
 ImGui.EndDisabled();
 if(pose.Playing){JoinRow(98);if(Btn("Hold pose"))pose.Playing=false;}
 if(!fits){Tint("Select at least 250 ms inside the loop.",Amber);}
 }}
 if(poseNote!="")Tint(poseNote,poseBlock==null?Amber:Cyan);
 ImGui.Separator();
 }

 void TrimDance(Move m,int estimate){
 if(!RangeBindings.ContainsKey(m.Id))return;
 DanceTrimPopup(m,estimate,"trimDance",StudioAction("Trim dance",W/s));
 }
 void DanceTrimPopup(Move m,int estimate,string popup,bool open){
 if(open){
 danceStart=m.Range?.InMs??0;danceEnd=m.Range?.OutMs??(estimate>0?estimate:Math.Clamp(m.Length,250,3600000));fitDance=true;
 CloseFloat();pose.Rate=100;poseDefaultEnd=danceEnd;measuredLoop=0;
 variationName=variationNote="";deleteVariation=null;pose.Seek(0);ImGui.OpenPopup(popup);}
 if(ImGui.IsPopupOpen(popup))ImGui.SetNextWindowSizeConstraints(Pt(520,0),new V(Math.Max(520*s,ImGui.GetIO().DisplaySize.X*.95f),ImGui.GetIO().DisplaySize.Y*.9f));if(!ImGui.BeginPopup(popup))return;
 try{
 if(Btn("Detach editor")){poseDrawn=true;floatingBlock=m;floatingEstimate=estimate;miniStudio=false;ImGui.CloseCurrentPopup();return;}
 Same();if(Btn("Mini + hide studio")){poseDrawn=true;floatingBlock=m;floatingEstimate=estimate;miniStudio=true;ImGui.CloseCurrentPopup();return;}
 RangeEditor(m,estimate,false);
 }finally{ImGui.EndPopup();}
 }
 string variationName="",variationNote="";
 DanceVariation deleteVariation;
 static bool SameSource(DanceVariation v,Move m)=>v?.EmoteId==m.Id&&v.SourceKey==(m.SourceKey??"");
 bool StoreVariations(List<DanceVariation> next){
 if(prefsLocked){variationNote="Preferences locked. Restore your profile before saving.";return false;}
 var old=prefs.DanceVariations;
 try{prefs.DanceVariations=next;SavePrefs();return true;}
 catch(Exception e){prefs.DanceVariations=old;variationNote="Could not save variations. "+e.Message;return false;}
 }
 void VariationMenu(Move m,DanceRange draft){
 if(Btn("Variations   /   Save or load")){variationNote="";deleteVariation=null;ImGui.OpenPopup("danceVariations");}
 if(!ImGui.BeginPopup("danceVariations"))return;
 try{
 Tint("DANCE VARIATIONS",Mint);
 Text(string.IsNullOrEmpty(m.SourceKey)?"Shared by this emote. Check the active mod before use.":"Available across sets for this linked dance and emote.");
 var saved=prefs.DanceVariations.Where(v=>SameSource(v,m)).ToArray();
 ImGui.SetNextItemWidth(260*s);
 ImGui.InputTextWithHint("##variationName","Name this section",ref variationName,64);
 Same();if(Btn("Save as variation")){
 string name=variationName.Trim();
 if(name.Length==0)variationNote="Enter a variation name.";
 else if(!draft.Fits(pose.Duration))variationNote="Choose at least 250 ms inside the loop before saving.";
 else if(saved.Any(v=>string.Equals(v.Name,name,StringComparison.OrdinalIgnoreCase)))variationNote="That name is already in use for this dance.";
 else if(StoreVariations([..prefs.DanceVariations,new(name,m.Id,m.SourceKey??"",draft.InMs,draft.OutMs)])){
 variationName="";variationNote="Saved. Your block is unchanged until you apply the range.";
 }
 }
 if(variationNote!="")ImGui.TextWrapped(variationNote.Replace("%","%%"));
 ImGui.Separator();
 if(saved.Length==0)Text("No saved variations for this dance yet.");
 else Box("savedVariations",465*s,Math.Min(4,saved.Length)*68*s+24*s,()=>{
 for(int i=0;i<saved.Length;i++){
 var v=saved[i];ImGui.PushID(i);
 try{
 Tint(Fit(v.Name??"Unnamed variation",W),Mint);
 if(deleteVariation==v){
 if(Btn("Keep"))deleteVariation=null;
 Same();if(Btn("Confirm delete")&&StoreVariations(prefs.DanceVariations.Where(item=>item!=v).ToList())){
 deleteVariation=null;variationNote="Deleted. Existing sets keep their ranges.";}
 }else{
 if(Btn("Load")){
 if(new DanceRange(v.InMs,v.OutMs).Fits(pose.Duration)){
 danceStart=v.InMs;danceEnd=v.OutMs;poseDefaultEnd=-1;pose.Seek(danceStart);ImGui.CloseCurrentPopup();
 }else variationNote="This range does not fit the current loop. Check the live length.";
 }
 Same();if(Btn("Delete"))deleteVariation=v;
 Same();Tint(Stamp(v.InMs)+" to "+Stamp(v.OutMs));
 }
 }finally{ImGui.PopID();}
 }
 },PanelBg,true);
 if(Btn("Back to editor"))ImGui.CloseCurrentPopup();
 }finally{ImGui.EndPopup();}
 }
 void RangeEditor(Move m,int estimate,bool floating){ Tint("DANCE RANGE",Mint);
 Text("Local playback only. The selected section repeats.");
 Text("Wait for the intro to finish. Cancel the emote in XIV when done.");PosePanel(m);
 if(measuredLoop>0)estimate=measuredLoop;
 if(poseBlock==null){
 pose.Duration=estimate>0?estimate:Math.Clamp(Math.Max(m.Length,danceEnd),250,3600000);
 pose.Seek(pose.Position);
 Tint("Cursor   "+Stamp(pose.Position)+"   /   "+Stamp(pose.Duration)+"     1f = 1/30 s",Cyan);
 RangeControls();
 }
 ImGui.PushItemWidth(200*s);
 ImGui.InputInt("Start (ms)",ref danceStart,100,1000);
 ImGui.InputInt("End (ms)",ref danceEnd,100,1000);
 ImGui.PopItemWidth();
 var range=new DanceRange(danceStart,danceEnd);
 if(measuredLoop>0)Tint("Measured loop length   "+Stamp(measuredLoop));else if(estimate>0)Tint("Estimated source length   "+Stamp(estimate));else Tint("Unknown loop. Enter times manually. End defaults to block length.",Amber);
 if(range.Fits(poseBlock!=null&&pose.Duration>0?pose.Duration:3600000)){
 Text($"{Stamp(danceStart)} to {Stamp(danceEnd)}   /   {Stamp(range.SpanMs)}");
 if(poseBlock==null&&estimate>0&&!range.Fits(estimate))Tint("Past the estimate. Check the live loop length.",Amber);
 ImGui.Checkbox("Match one pass at timeline speed",ref fitDance);
 if(Btn("Apply range")){
 var next=m with{Range=range,LoopMs=estimate,Timing=fitDance?TimingMode.Full:Fitted(m)?TimingMode.Fit:TimingMode.Fixed};
 if(fitDance)ResizeSource(next,range.SpanMs);else ReplaceMove(next);if(work.Moves[chosen].Range==range)FinishRange(floating);else Tint(feedback,Amber);}
 }else Tint("Choose at least 250 ms inside the loop (maximum one hour).",Amber);
 if(m.Range!=null&&Btn("Clear range")){if(fitDance)ResizeSource(m with{Range=null},estimate);else ReplaceMove(m with{Range=null,Timing=Fitted(m)?TimingMode.Fit:TimingMode.Fixed});FinishRange(floating);}
 if(Btn("Cancel"))FinishRange(floating);
 Same();VariationMenu(m,range);
 }
 static double RangePosition(Sequence run,int time){
 var m=run.Cues[run.Current];
 return m.Range.Position(run.Speed.Elapsed(run.Starts[run.Current],time));
 }
 unsafe string PlayRange(Sequence run,Move m,double ms){
 RangeBindings.TryGetValue(m.Id,out var binding);
 if(binding==null||live!=m.Id||(run==null?!ReferenceEquals(poseBlock,m):run.Waiting||run.SpeedBlocked))return "Waiting for dance";
 var player=objects?.LocalPlayer;
 if(player==null||player.Address==0)return "No player";
 return AccessLoop(player.Address,m.Id,binding,run,m,ms,false,out _,out _);
 }
 static bool ValidLoop(int p,int d)=>d is >=0 and <=3600000&&(d==0?p==0:p>=0&&p<d);
 static int LoopGap(int goal,int local,int length){
 int delta=goal-local;
 return delta>length/2?delta-length:delta< -length/2?delta+length:delta;
 }
 static bool NeedsCorrection(int gap,int prior)=>Math.Abs(gap)>=140&&Math.Abs(prior)>=140&&Math.Sign(gap)==Math.Sign(prior);
 string LoopClock(nint address,int id,out int at,out int length,int goal=-1,int expected=0){
 at=length=0;
 if(address==0||!RangeBindings.TryGetValue(id,out var binding))return "Unknown loop";
 return AccessLoop(address,id,binding,null,null,goal,true,out at,out length,expected);
 }
 unsafe string AccessLoop(nint address,int id,string binding,Sequence run,Move m,double ms,bool sync,out int at,out int length,int expected=0){
 at=length=0;
 var actor=(Character*)address;
 var draw=AnimationDrawObject(actor);
 if(actor->EmoteController.EmoteId!=id||draw==null||!draw->IsVisible||draw->GetObjectType()!=FFXIVClientStructs.FFXIV.Client.Graphics.Scene.ObjectType.CharacterBase)return "Waiting for model";
 var model=(LoopModel*)draw;
 if(model->GetModelType()!=FFXIVClientStructs.FFXIV.Client.Graphics.Scene.CharacterBase.ModelType.Human)return "Human model required";
 var sk=model->Skeleton;
 if(sk==null||sk->PartialSkeletonCount<1||sk->PartialSkeletons==null)return "Waiting for skeleton";
 var body=sk->PartialSkeletons;
 if(body->AnimationControllers.Count>64)return "Unexpected controller count";
 LoopControl* target=null;
 foreach(var entry in body->AnimationControllers){
 var c=entry.Value;
 if(c==null||c->IsInIntro||!(c->CurrentWeight>0.01f))continue;
 var pap=c->PapResourceHandle;
 if(pap==null||pap->AnimationCount!=1||pap->AnimationsPtr==null||pap->Animations[0].NameString!=binding)continue;
 var ctrl=c->HavokAnimationControl;
 if(ctrl==null||ctrl->Binding.ptr==null||ctrl->Binding.ptr->Animation.ptr==null)continue;
 if(target!=null)return "Waiting for transition";
 target=ctrl;
 }
 if(target==null)return "Waiting for matching loop";
 if(sync){
 float duration=target->Binding.ptr->Animation.ptr->Duration,clock=target->LocalTime;
 if(!float.IsFinite(duration)||duration<.5f||duration>3600||!float.IsFinite(clock)||clock<0||clock>=duration)return "Waiting for stable loop";
 length=(int)Math.Round(duration*1000);at=Math.Min(length-1,(int)Math.Round(clock*1000));
 if(ms>=0&&expected==length&&ms<length&&ms/1000<duration)target->LocalTime=(float)(ms/1000);
 return "";
 }
 if(run==null)return SetPose(target->Binding.ptr->Animation.ptr->Duration,ref target->LocalTime);return AdjustRange(m.Range,ms,target->Binding.ptr->Animation.ptr->Duration,ref target->LocalTime); } static string AdjustRange(DanceRange range,double ms,float duration,ref float clock){
 if(!float.IsFinite(duration)||duration<=0||duration>3600||!float.IsFinite(clock))return "Invalid animation clock";
 if(!range.Fits((int)Math.Round(duration*1000)))return $"Range exceeds {duration:0.000}s loop";
 float goal=(float)(ms/1000);
 if(goal<0||goal>=duration||!float.IsFinite(goal))return "Outside loop";
 float current=clock;
 if(goal<range.InMs/1000f||goal>=range.OutMs/1000f)return "Outside range";if(current<range.InMs/1000f||current>=range.OutMs/1000f||Math.Abs(current-goal)>.075f)clock=goal;
 return "Range "+Stamp((int)ms);
 }
 // Rehearsal computes the same position for display but must never write the actor clock.
 void FollowRange(Sequence run){
 if(run.Suspended||run.Stopped||run.Current<0)return;
 var m=run.Cues[run.Current];if(m.Range==null)return;
 double ms=RangePosition(run,head);
 run.Status=run.Rehearsal?"Preview "+Stamp((int)ms):(!allowRanges||!run.UseRanges)?"Range disabled":PlayRange(run,m,ms);
 }

 static bool HasRates(Routine r)=>r.Speeds.Length>0||r.Moves.Any(Fitted);
 bool speedRipple;
 // Recompute dependent block lengths as a candidate edit. With ripple off, anchored neighbors
 // constrain growth. Reject invalid edits before adding anything to undo history.
 static Routine Retimed(Routine r,bool ripple){
 if(!r.Moves.Any(x=>ModeOf(x)!=TimingMode.Fixed))return r;
 var a=r.Moves.ToArray();long shift=0;int end=0;
 var starts=new List<int>();int limit=int.MaxValue;
 var simple=r.Speeds.Any(k=>k.ResetNext)?null:new Curve(r.Speeds,[]);
 foreach(int i in Enumerable.Range(0,a.Length).OrderBy(i=>a[i].At)){
 var m=a[i];var mode=ModeOf(m);int length=m.Length;
 long at=m.At+shift;
 if(at<end)throw new IOException("Movement overlap. Enable Ripple Editing or make room before the next block.");
 if(at>=limit)throw new IOException("Movement start exceeds the timeline limit.");
 starts.Add((int)at);
 if(mode==TimingMode.Full){
 length=PassLength(simple??new Curve(r.Speeds,starts),(int)at,SourceMs(m));
 if(length<100)throw new IOException("One pass needs a known duration of at least 100 ms at this speed. For a freeze, add a later resume key first or use Fixed duration.");
 }
 if(mode==TimingMode.Fit&&!(FitRate(m)>=25&&FitRate(m)<=200))throw new IOException("Fit needs 25% to 200% speed. Adjust the block duration.");
 if(at+length>limit)throw new IOException("Movement exceeds the timeline limit.");
 if(ripple)shift+=length-m.Length;
 a[i]=m with{At=(int)at,Length=length,Timing=mode==TimingMode.Full?mode:m.Timing};end=(int)at+length;
 }
 return r with{Moves=a};
 }
 void RippleSwitch(){
 ImGui.Checkbox("Ripple Editing",ref speedRipple);
 Explain("If a full dance grows by 5 seconds, later dances move 5 seconds later.\nTurn off to keep their times and reject overlaps.\nMusic, speed keys and markers stay put.");
 }
 void EndAtMusic(Move m){
 int length=work.MusicEnd-m.At;
 if(length>=100&&length<m.Length)ReplaceMove(m with{Length=length,Timing=TimingMode.Fixed,Wait=false});
 }
 void TimingOptions(Move m,int estimate){
 var active=ModeOf(m);int source=m.Range?.SpanMs??estimate;
 string[] names={"Fixed duration","Full animation","Fit to block"};
 string[] tips={
 "Keep this block and the next dance in place.\nA faster dance can loop. A slower one may end mid-pass.",
 "Play one complete pass. Slowing down makes this block longer.\nTurn on Ripple Editing to move later dances with it.",
 "Fit one complete pass into this block without moving the next dance.\nMotif adjusts speed automatically and ignores speed keys inside the block."};
 float cell=(W-2*ImGui.GetStyle().ItemSpacing.X)/(3*s);
 for(int j=0;j<3;j++){
 if(j>0&&cell>=128)Same();
 bool pick=StudioAction(names[j],cell>=128?cell:W/s,j==(int)active);Explain(tips[j]);
 if(pick){
 if(j!=0&&source<=0)feedback="Enter a loop length under Edit timing first.";
 else ReplaceMove(m with{Timing=(TimingMode)j,LoopMs=estimate,Wait=j==0&&m.Wait});
 }}
 ImGui.TextWrapped(tips[(int)active].Split('\n')[0]);
 if(source>0&&(4L*source<m.Length||source>2L*m.Length))
 Tint($"Fit needs {source*100d/m.Length:0.#}% (25-200%). Trim or resize.",Amber);
 RippleSwitch();
 if(source>0){
 if(Fitted(m))Tint($"Fit   /   {FitRate(m):0.###}%   /   Overrides keys inside this block",Cyan);
 else Tint("One pass   "+Stamp(PassLength(new Curve(work.Speeds,work.Moves.Where(x=>x.At<=m.At).Select(x=>x.At)),m.At,source))+"   /   Source   "+Stamp(source),Mint);
 }else Tint("Enter a loop length to enable Full animation and Fit.",Amber);
 }
 public enum OutfitAction { Remove, Design, Restore, Replace, RestoreSlot, RemoveGlasses, RestoreGlasses, HideWeapon, ShowWeapon, RestoreWeapon, Equip }
 // Timeline grouping only. These IDs are never sent as equipment slots.
 const byte FacewearLane=240,WeaponLane=241;
 static readonly (OutfitAction Action,byte Lane,string Text)[] Extras=[
 (OutfitAction.RemoveGlasses,FacewearLane,"Remove glasses"),(OutfitAction.RestoreGlasses,FacewearLane,"Restore glasses"),
 (OutfitAction.HideWeapon,WeaponLane,"Hide weapon"),(OutfitAction.ShowWeapon,WeaponLane,"Show weapon"),
 (OutfitAction.RestoreWeapon,WeaponLane,"Restore weapon visibility")];
 static readonly (byte Slot,string Name)[] Clothes=[
 (3,"Head"),(4,"Body"),(5,"Hands"),(7,"Legs"),(8,"Feet"),
 (9,"Earrings"),(10,"Necklace"),(11,"Bracelet"),(12,"Right ring"),(14,"Left ring")];
 public sealed record OutfitCue(int At,OutfitAction Action,byte Slot=0,Guid Design=default,string Name=""){
 public uint ItemId{get;init;}
 public byte Primary{get;init;}
 public byte Secondary{get;init;}
 public bool KeepDyes{get;init;}
 public bool OverwriteOccupied{get;init;}
 [System.Text.Json.Serialization.JsonIgnore]public bool UsesItem=>Action is OutfitAction.Replace or OutfitAction.Equip;
 public (byte Slot,ulong Item,string Name) ClearRequest(){
 if(Action!=OutfitAction.Remove)throw new InvalidOperationException();
 var piece=Clothes.First(x=>x.Slot==Slot);
 // Glamourer SetItem.V3 resolves zero to the slot's NothingId. Emperor's gear can carry mods.
 return (piece.Slot,0UL,piece.Name);
 }
 public bool Valid(int end)=>At>=0&&At<end&&Name!=null&&Name.Length<=256&&!Name.Any(char.IsControl)&&(Action switch{
 OutfitAction.Equip or OutfitAction.Replace=>Clothes.Any(x=>x.Slot==Slot)&&Design==Guid.Empty&&ItemId>0&&!string.IsNullOrWhiteSpace(Name),
 OutfitAction.RestoreSlot=>Clothes.Any(x=>x.Slot==Slot)&&Design==Guid.Empty&&ItemId==0,
 OutfitAction.Remove=>Clothes.Any(x=>x.Slot==Slot)&&Design==Guid.Empty,
 OutfitAction.Design=>Slot==0&&Design!=Guid.Empty&&Name.Length>0,
 OutfitAction.Restore=>Slot==0&&Design==Guid.Empty,_=>Extras.Any(x=>x.Action==Action&&x.Lane==Slot)&&Design==Guid.Empty&&ItemId==0});
 [System.Text.Json.Serialization.JsonIgnore]public string Label=>Action switch{
 OutfitAction.Equip=>"Equip "+Name+" ("+Clothes.FirstOrDefault(x=>x.Slot==Slot).Name+(OverwriteOccupied?")":", if empty)"),
 OutfitAction.Replace=>Clothes.FirstOrDefault(x=>x.Slot==Slot).Name+" → "+Name,
 OutfitAction.RestoreSlot=>"Restore "+Clothes.FirstOrDefault(x=>x.Slot==Slot).Name,
 OutfitAction.Remove=>"Remove "+Clothes.FirstOrDefault(x=>x.Slot==Slot).Name,
 OutfitAction.Design=>"Wear "+Name,OutfitAction.Restore=>"Restore starting outfit",_=>Extras.First(x=>x.Action==Action).Text};
 }
 public readonly record struct WornItem(ulong Item,byte Primary,byte Secondary);
 static string EquipmentKey(byte slot)=>slot switch{3=>"Head",4=>"Body",5=>"Hands",7=>"Legs",8=>"Feet",9=>"Ears",10=>"Neck",11=>"Wrists",12=>"RFinger",14=>"LFinger",_=>throw new ArgumentOutOfRangeException(nameof(slot))};
 public static WornItem ReadWorn(string state,byte slot){
 string key=EquipmentKey(slot);
 using var doc=System.Text.Json.JsonDocument.Parse(state);
 var gear=doc.RootElement.GetProperty("Equipment").GetProperty(key);
 byte Dye(string field)=>gear.TryGetProperty(field,out var dye)?dye.GetByte():(byte)0;
 ulong id=gear.GetProperty("ItemId").GetUInt64();
 // Normalize Glamourer's per-slot NothingId to SetItem's empty item.
 if(id==0xFFFFFF7FUL-(slot==14?12UL:slot))id=0;
 return id==0?default:new(id,Dye("Stain"),Dye("Stain2"));
 }
 public static WornItem WardrobePiece(OutfitCue cue,string original,Func<string> current){
 if(cue.Action==OutfitAction.RestoreSlot)return ReadWorn(original,cue.Slot);
 if(cue.Action==OutfitAction.Remove)return new(cue.ClearRequest().Item,0,0);
 if(!cue.UsesItem||!cue.Valid(int.MaxValue))throw new InvalidOperationException();
 return cue.KeepDyes?ReadWorn(current(),cue.Slot) with{Item=cue.ItemId}:new(cue.ItemId,cue.Primary,cue.Secondary);
 }
 sealed record GearChoice(uint Id,string Name,ushort Icon,byte Dyes);
 static bool FitsSlot(GearRow item,byte slot){
 if(item.EquipSlotCategory.RowId==0)return false;
 var x=item.EquipSlotCategory.Value;
 return (slot switch{3=>x.Head,4=>x.Body,5=>x.Gloves,7=>x.Legs,8=>x.Feet,9=>x.Ears,10=>x.Neck,11=>x.Wrists,12=>x.FingerR,14=>x.FingerL,_=>0})>0;
 }
 readonly Dictionary<byte,GearChoice[]> wardrobeItems=new();
 readonly Dictionary<byte,string> wardrobeDyes=new(){{0,"No dye"}};
 string gearQuery="",gearHint="";
 int gearPage;
 GearChoice[] GearList(byte slot){
 if(wardrobeItems.TryGetValue(slot,out var list))return list;
 if(!GearAvailable())return [];
 var items=GearItems().Where(i=>FitsSlot(i,slot))
 .Select(i=>new GearChoice(i.RowId,i.Name.ExtractText(),i.Icon,i.DyeCount))
 .Where(i=>!string.IsNullOrWhiteSpace(i.Name)).OrderBy(i=>i.Name,StringComparer.CurrentCultureIgnoreCase).ToArray();
 if(wardrobeDyes.Count==1)foreach(var dye in DyeList()){
 if(dye.RowId is 0 or >255)continue;
 var name=dye.Name.ExtractText();
 if(!string.IsNullOrWhiteSpace(name))wardrobeDyes[(byte)dye.RowId]=name;
 }
 return wardrobeItems[slot]=items;
 }
 void GearIcon(ushort icon){
 if(icon==0||!GearIconsAvailable())return;
 try{var image=ResolveGearIcon(icon);
 if(image!=null){ImGui.Image(image.Handle,Pt(24,24));Same();}}catch{}
 }
 byte PickDye(string title,byte value){
 ImGui.SetNextItemWidth(275*s);
 if(ImGui.BeginCombo(title,wardrobeDyes.GetValueOrDefault(value,"Dye "+value))){
 foreach(var dye in wardrobeDyes)if(ImGui.Selectable(dye.Value+"###dye"+dye.Key,dye.Key==value))value=dye.Key;
 ImGui.EndCombo();}
 return value;
 }
 void GearPicker(int time){
 byte slot=outfitDraft.Slot;
 ImGui.SetNextItemWidth(275*s);
 if(ImGui.BeginCombo("Slot",Clothes.First(x=>x.Slot==slot).Name)){
 foreach(var x in Clothes)if(ImGui.Selectable(x.Name,x.Slot==slot)&&slot!=x.Slot){
 slot=x.Slot;outfitDraft=new(time,outfitDraft.Action,slot){OverwriteOccupied=outfitDraft.OverwriteOccupied};gearQuery=gearHint="";gearPage=0;}
 ImGui.EndCombo();}
 if(outfitDraft.Action==OutfitAction.RestoreSlot){Tint("Returns this slot to its starting item and dyes, or clears it if it started empty.",Mint);return;}
 if(outfitDraft.Action==OutfitAction.Equip){
 bool leave=!outfitDraft.OverwriteOccupied;
 if(ImGui.Checkbox("Leave occupied slot alone",ref leave))outfitDraft=outfitDraft with{OverwriteOccupied=!leave};
 }
 var items=GearList(slot);
 if(Btn("Capture currently worn item")){
 gearHint="";
 try{
 var worn=ReadWorn(CaptureOutfit(),slot);
 var item=items.FirstOrDefault(i=>i.Id==worn.Item);
 if(item==null)gearHint=worn.Item==0?"Slot is empty. Choose an item from the Item list.":"No matching equipment found for this slot.";
 else outfitDraft=new(time,outfitDraft.Action,slot,Name:item.Name){OverwriteOccupied=outfitDraft.OverwriteOccupied,ItemId=item.Id,Primary=worn.Primary,Secondary=worn.Secondary};
 }catch{gearHint="Could not capture this slot. Check Glamourer.";}
 }
 if(gearHint!="")Tint(gearHint,Amber);
 var chosen=items.FirstOrDefault(i=>i.Id==outfitDraft.ItemId);
 if(chosen!=null)GearIcon(chosen.Icon);
 ImGui.SetNextItemWidth(355*s);
 if(ImGui.BeginCombo("Item",chosen?.Name??"Select an item")){
 ImGui.SetNextItemWidth(340*s);
 if(ImGui.InputTextWithHint("##gearSearch","Search by item name or ID",ref gearQuery,100))gearPage=0;
 var matches=items.Where(i=>i.Name.Contains(gearQuery,StringComparison.OrdinalIgnoreCase)||i.Id.ToString()==gearQuery).Skip(gearPage*7).Take(8).ToArray();
 if(matches.Length==0)Tint("No matching items",Amber);
 foreach(var item in matches.Take(7)){
 GearIcon(item.Icon);
 if(ImGui.Selectable(item.Name+"  #"+item.Id+"###gear"+item.Id,chosen==item)){
 chosen=item;gearHint="";outfitDraft=new(time,outfitDraft.Action,slot,Name:item.Name){OverwriteOccupied=outfitDraft.OverwriteOccupied,ItemId=item.Id};}}
 if(gearPage>0&&Btn("Previous"))gearPage--;
 if(matches.Length>7&&Btn("Next"))gearPage++;
 ImGui.EndCombo();}
 if(chosen==null)return;
 bool keep=outfitDraft.KeepDyes;
 if(ImGui.Checkbox("Keep dyes worn at cue time",ref keep))outfitDraft=outfitDraft with{KeepDyes=keep};
 if(!keep){
 outfitDraft=outfitDraft with{Primary=PickDye("Primary dye",outfitDraft.Primary),Secondary=PickDye("Secondary dye",outfitDraft.Secondary)};
 if(chosen.Dyes<2)Tint("Base item dye channels: "+chosen.Dyes+". Extra dyes may have no visible effect.",Amber);
 }
 }

 public sealed class WardrobeRun(ulong actor,bool restore,int start){
 readonly bool restoreOnStop=restore;
 public bool RestoreOnFinish{get;init;}=restore;
 public bool Completed;
 int through=start-1;
 // Routine.Fits guarantees sorted cues. Resume at the first unconsumed entry.
 OutfitCue[] schedule;
 int nextCue;
 string original;
 bool changed,closed,failed;
 public int LastApplied{get;private set;}=-1;
 public bool Failed=>failed;
 public bool Shared;
 bool rebuild=start>0;
 public void Seek(int at){LastApplied=-1;through=at-1;rebuild=true;}
 public void Skip(int at){through=Math.Max(through,at);rebuild=false;}
 public void Tick(OutfitCue[] cues,int at,bool active,ulong current,Func<string> capture,Func<OutfitCue,string,bool> apply){
 if(closed||failed||at<=through)return;
 int previous=through;through=at;
 if(!active){rebuild=false;return;}
 try{
 if(actor==0||actor!=current)throw new InvalidOperationException();
 if(original==null){
 original=capture();
 if(string.IsNullOrEmpty(original))throw new InvalidOperationException();
 }
 if(rebuild&&changed){
 if(!apply(new OutfitCue(at,OutfitAction.Restore),original))throw new InvalidOperationException();
 changed=false;
 }
 if(!ReferenceEquals(schedule,cues)){schedule=cues;nextCue=0;}
 if(rebuild){
 nextCue=0;
 for(int i=cues.Length-1;i>=0;i--){
 if(cues[i].At<=at&&cues[i].Action==OutfitAction.Restore){nextCue=i+1;break;}
 }
 }
 while(nextCue<cues.Length&&cues[nextCue].At<=at){
 var cue=cues[nextCue++];
 if(!rebuild&&(cue.At<=previous||at-cue.At>1000))continue;
 // Check live equipment after any earlier cues. A skip must not arm restoration.
 if(cue.Action==OutfitAction.Equip&&!cue.OverwriteOccupied&&ReadWorn(capture(),cue.Slot).Item!=0)continue;
 if(!apply(cue,original))throw new InvalidOperationException();
 LastApplied=cue.At;changed=cue.Action!=OutfitAction.Restore;
 }
 rebuild=false;
 }catch{failed=true;throw;}
 }
 public bool Finish(ulong current,Func<string,bool> reset){
 if(closed)return true;
 closed=true;
 return !(Completed?RestoreOnFinish:restoreOnStop)||!changed||(current==actor&&reset(original));
 }
 }
 bool wardrobeConsent;
 bool restoreOutfit=>prefs.RestoreOnStop;
 string wardrobeNotice="";
 OutfitCue outfitOriginal,outfitDraft;
 Dictionary<Guid,string> outfitDesigns=new();
 Dictionary<Guid,string> ReadDesigns(){
 try{return WardrobeApi.GetIpcSubscriber<Dictionary<Guid,string>>("Glamourer.GetDesignList.V2").InvokeFunc()??new();}
 catch{return new();}
 }
 // Once + Equipment. Never request customization or take a Glamourer lock.
 const ulong OutfitFlags=3;
 public static string WardrobeResult(int code)=>code switch{
 0=>"Success",1=>"No change",2=>"Character unavailable",3=>"Character is not human",
 4=>"Design missing",5=>"Item rejected",6=>"Appearance locked",7=>"Invalid outfit",
 8=>"Could not read outfit",_=>"Glamourer error "+code};
 string outfitStep;

 int OutfitCall(string step,Func<int> invoke){
 outfitStep=step;
 int code=invoke();
 Diagnostic("Wardrobe",step+" / "+WardrobeResult(code),code>1);
 if(code!=0)outfitStep+=" / "+WardrobeResult(code);
 return code;
 }
 string CaptureOutfit(){
 Newtonsoft.Json.Linq.JObject snapshot=null;
 int code=OutfitCall("Save starting outfit",()=>{
 var result=WardrobeApi.GetIpcSubscriber<int,uint,(int,Newtonsoft.Json.Linq.JObject)>("Glamourer.GetState").InvokeFunc(0,0);
 snapshot=result.Item2;return result.Item1;
 });
 if(code!=0||snapshot==null||!snapshot.HasValues)return null;
 return snapshot.ToString(Newtonsoft.Json.Formatting.None,Array.Empty<Newtonsoft.Json.JsonConverter>());
 }
 // A new advanced dye has no counterpart in the opening snapshot. Revert only
 // extra footwear rows, in the same equipment-only apply as the original dyes.
 void RevertExtraFootDyes(Newtonsoft.Json.Linq.JObject snapshot){
 if(snapshot["Equipment"]?["Feet"]==null)return;
 try{
 var result=WardrobeApi.GetIpcSubscriber<int,uint,(int,Newtonsoft.Json.Linq.JObject)>("Glamourer.GetState").InvokeFunc(0,0);
 if(result.Item1!=0||result.Item2?["Materials"] is not Newtonsoft.Json.Linq.JObject current)return;
 var saved=snapshot["Materials"] as Newtonsoft.Json.Linq.JObject??new();
 int count=0;
 foreach(var row in current.Properties()){
 if(!uint.TryParse(row.Name,System.Globalization.NumberStyles.HexNumber,null,out uint key)||(key>>16)!=0x104||saved.GetValue(row.Name,StringComparison.OrdinalIgnoreCase)!=null)continue;
 var reset=(Newtonsoft.Json.Linq.JObject)row.Value.DeepClone();
 reset["Enabled"]=true;reset["Revert"]=true;
 saved[row.Name]=reset;count++;
 }
 if(count>0){
 snapshot["Materials"]=saved;
 Diagnostic("Wardrobe","Reverting extra Feet dye rows / "+count);
 }
 }catch{Diagnostic("Wardrobe","Footwear dye comparison unavailable. Restoring saved outfit.",true);}
 }
 bool ResetOutfit(string state){
 var snapshot=Newtonsoft.Json.Linq.JObject.Parse(state);
 RevertExtraFootDyes(snapshot);
 return OutfitCall("Restore outfit",()=>WardrobeApi.GetIpcSubscriber<object,int,uint,ulong,int>("Glamourer.ApplyState")
 .InvokeFunc(snapshot,0,0,OutfitFlags)) is 0 or 1;
 }
 // Temporary DesignBase v1 keeps equipment and material data without named design links.
 bool ApplyGear(Newtonsoft.Json.Linq.JObject data,Newtonsoft.Json.Linq.JObject snapshot,string label){
 // Glamourer validates Customize before filtering the equipment-only flags.
 // Use the performer's original values, never the target design's customization.
 if(snapshot["Customize"] is not Newtonsoft.Json.Linq.JObject original){
 outfitStep="Missing starting customization data";
 Diagnostic("Wardrobe",outfitStep,true);
 return false;
 }
 var context=(Newtonsoft.Json.Linq.JObject)original.DeepClone();
 foreach(var field in context.Properties().Select(x=>x.Value).OfType<Newtonsoft.Json.Linq.JObject>())field.Remove("Apply");
 data["Customize"]=context;
 return OutfitCall(label,()=>WardrobeApi.GetIpcSubscriber<object,int,uint,ulong,int>("Glamourer.ApplyState")
 .InvokeFunc(data,0,0,OutfitFlags)) is 0 or 1;
 }
 bool SharedOutfit(OutfitCue cue,string state){
 if(cue.Action!=OutfitAction.Design)return ApplyOutfit(cue,state);
 var design=WardrobeApi.GetIpcSubscriber<Guid,Newtonsoft.Json.Linq.JObject>("Glamourer.GetDesignJObject").InvokeFunc(cue.Design);
 if(design==null||design["Equipment"] is not Newtonsoft.Json.Linq.JObject gear)return false;
 var data=new Newtonsoft.Json.Linq.JObject{["FileVersion"]=1,["Equipment"]=gear.DeepClone()};
 if(design["Bonus"]!=null)data["Bonus"]=design["Bonus"].DeepClone();
 if(design["Materials"] is Newtonsoft.Json.Linq.JObject rows){
 var materials=new Newtonsoft.Json.Linq.JObject();
 foreach(var row in rows.Properties()){
 if(!uint.TryParse(row.Name,System.Globalization.NumberStyles.HexNumber,null,out var key))continue;
 uint group=key>>16;
 if(group is >=0x100 and <=0x109 or 0x110 or 0x111 or 0x200 or 0x300)materials[row.Name]=row.Value.DeepClone();
 }
 data["Materials"]=materials;
 }
 return ApplyGear(data,Newtonsoft.Json.Linq.JObject.Parse(state),"Apply shared equipment and dyes");
 }
 bool PrimeWardrobe(Sequence plan,int at){
 var outfit=plan.Stage.Outfit;
 if(outfit==null)return false;
 outfit.Shared=true;
 outfit.Tick(plan.Timeline.Wardrobe,at,true,WardrobeActor(),CaptureOutfit,SharedOutfit);
 return outfit.LastApplied>=0;
 }
 bool? RestoreMaterials(string state,byte slot){
 var snapshot=Newtonsoft.Json.Linq.JObject.Parse(state);
 if(slot==8)RevertExtraFootDyes(snapshot);
 if(snapshot["Materials"] is not Newtonsoft.Json.Linq.JObject rows)return null;
 // Glamourer keys are hex draw-object, equipment index, material and row.
 int index=Array.FindIndex(Clothes,x=>x.Slot==slot);
 var selected=new Newtonsoft.Json.Linq.JObject();
 foreach(var row in rows.Properties()){
 if(uint.TryParse(row.Name,System.Globalization.NumberStyles.HexNumber,null,out var key)&&(key>>16)==0x100+index)
 selected[row.Name]=row.Value.DeepClone();
 }
 if(!selected.HasValues)return null;
 string name=EquipmentKey(slot);
 var piece=(Newtonsoft.Json.Linq.JObject)snapshot["Equipment"][name].DeepClone();
 if(ReadWorn(state,slot).Item==0){piece["Stain"]=0;piece["Stain2"]=0;}
 piece["Apply"]=true;piece["ApplyStain"]=true;
 var gear=new Newtonsoft.Json.Linq.JObject{[name]=piece};
 return ApplyGear(new Newtonsoft.Json.Linq.JObject{["FileVersion"]=1,["Equipment"]=gear,["Materials"]=selected},snapshot,"Restore advanced dyes "+name);
 }
 bool ApplyOutfit(OutfitCue cue,string state){
 // Feet may need to revert extra material rows even when the opening slot was empty.
 if(cue.Action==OutfitAction.RestoreSlot&&(cue.Slot==8||ReadWorn(state,cue.Slot).Item!=0)&&RestoreMaterials(state,cue.Slot) is bool restored)return restored;
 if(cue.Action==OutfitAction.Restore)return ResetOutfit(state);
 if(cue.Action==OutfitAction.Design)return OutfitCall("Apply design",()=>WardrobeApi.GetIpcSubscriber<Guid,int,uint,ulong,int>("Glamourer.ApplyDesign").InvokeFunc(cue.Design,0,0,OutfitFlags)) is 0 or 1;
 if(cue.Action is OutfitAction.RemoveGlasses or OutfitAction.RestoreGlasses){
 ulong bonus=cue.Action==OutfitAction.RemoveGlasses?0UL:System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(state).GetProperty("Bonus").GetProperty("Glasses").GetProperty("BonusId").GetUInt64();
 return OutfitCall(cue.Label,()=>WardrobeApi.GetIpcSubscriber<int,byte,ulong,uint,ulong,int>("Glamourer.SetBonusItem").InvokeFunc(0,(byte)1,bonus,0u,1UL)) is 0 or 1;
 }
 if(cue.Action is OutfitAction.HideWeapon or OutfitAction.ShowWeapon or OutfitAction.RestoreWeapon){
 bool show=cue.Action==OutfitAction.RestoreWeapon?System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(state).GetProperty("Equipment").GetProperty("Weapon").GetProperty("Show").GetBoolean():cue.Action==OutfitAction.ShowWeapon;
 return OutfitCall(cue.Label,()=>WardrobeApi.GetIpcSubscriber<int,ulong,bool,uint,ulong,int>("Glamourer.SetMetaState").InvokeFunc(0,8UL,show,0u,1UL)) is 0 or 1;
 }
 string target=cue.Action+" "+Clothes.First(x=>x.Slot==cue.Slot).Name+" at "+cue.At+" ms";
 outfitStep=target;
 if(cue.UsesItem&&(!GearItems().TryGetRow(cue.ItemId,out var row)||!FitsSlot(row,cue.Slot))){
 outfitStep+=" / Item unavailable for this slot";return false;}
 var piece=WardrobePiece(cue,state,CaptureOutfit);
 return OutfitCall(target,()=>WardrobeApi.GetIpcSubscriber<int,byte,ulong,IReadOnlyList<byte>,uint,ulong,int>("Glamourer.SetItem.V3")
 .InvokeFunc(0,cue.Slot,piece.Item,new List<byte>{piece.Primary,piece.Secondary},0,1)) is 0 or 1;
 }
 void ArmOutfit(Sequence plan,int start){
 if(wardrobeConsent&&!plan.Rehearsal&&plan.Timeline.Wardrobe.Length>0)
 plan.Stage.Outfit=new WardrobeRun(WardrobeActor(),restoreOutfit,start){RestoreOnFinish=prefs.RestoreOnFinish};
 wardrobeConsent=false;
 }
 void FinishOutfit(Sequence run){
 if(run?.Stage.Outfit==null)return;
 try{if(run.Stage.Outfit.Finish(WardrobeActor(),ResetOutfit))return;}catch{}
 Diagnostic("Wardrobe","Restore failed",true);wardrobeNotice=feedback="Could not restore your outfit. Check Glamourer.";
 }
 void OutfitOptions(){
 if(work.Wardrobe.Length==0)return;
 ImGui.Checkbox("Enable Wardrobe for this performance",ref wardrobeConsent);
 if(wardrobeConsent){
 if(work.Wardrobe.Any(c=>c.Action is OutfitAction.Design or OutfitAction.Restore))
 ImGui.TextWrapped("With shared music, designs apply equipment and dyes without linked designs or mod changes. Other plugins may still redraw you and interrupt audio.");
 Tint("Live only. Paired players may see outfit changes. Starting mid-set applies earlier wardrobe cues.",Amber);
 bool stop=prefs.RestoreOnStop,finish=prefs.RestoreOnFinish;
 bool changed=ImGui.Checkbox("Restore starting outfit when stopped early",ref stop);
 changed|=ImGui.Checkbox("Restore starting outfit at scheduled end",ref finish);
 if(changed){
 prefs.RestoreOnStop=stop;prefs.RestoreOnFinish=finish;SavePrefs();
 }
 ImGui.TextWrapped("Unchecked keeps your last look. Restore cues on the timeline still run. These choices are saved for future sets.");
 }
 if(Btn("Review wardrobe ("+work.Wardrobe.Length+")"))ImGui.OpenPopup("wardrobeReview");
 if(ImGui.BeginPopup("wardrobeReview")){
 try{foreach(var c in work.Wardrobe)ImGui.TextUnformatted(Stamp(c.At)+"  "+c.Label);}
 finally{ImGui.EndPopup();}
 }
 }
 string designQuery="";
 void EditOutfit(OutfitCue original,int time){
 designQuery=gearQuery=gearHint="";gearPage=0;outfitOriginal=original;outfitDraft=original??new(time,OutfitAction.Remove,3);
 outfitDesigns=ReadDesigns();ImGui.OpenPopup("outfitCue");
 }
 void OutfitEditor(){
 if(!ImGui.BeginPopup("outfitCue"))return;
 try{
 Tint(outfitOriginal==null?"ADD WARDROBE CUE":"EDIT WARDROBE CUE",Mint);
 int at=outfitDraft.At;ImGui.SetNextItemWidth(180*s);ImGui.InputInt("Time (ms)",ref at,0);
 outfitDraft=outfitDraft with{At=at};
 if(ImGui.BeginCombo("Action",outfitDraft.Action==OutfitAction.Equip?"Equip...":outfitDraft.Action==OutfitAction.Replace?"Replace with...":outfitDraft.Label)){
 byte slot=Clothes.Any(x=>x.Slot==outfitDraft.Slot)?outfitDraft.Slot:(byte)4;
 if(ImGui.Selectable("Equip...")){outfitDraft=new(at,OutfitAction.Equip,slot);gearQuery=gearHint="";gearPage=0;}
 if(ImGui.Selectable("Replace with...")){outfitDraft=new(at,OutfitAction.Replace,slot);gearQuery=gearHint="";gearPage=0;}
 if(ImGui.Selectable("Restore individual slot"))outfitDraft=new(at,OutfitAction.RestoreSlot,slot);
 foreach(var x in Clothes)if(ImGui.Selectable("Remove "+x.Name))outfitDraft=new(at,OutfitAction.Remove,x.Slot);
 foreach(var extra in Extras)if(ImGui.Selectable(extra.Text))outfitDraft=new(at,extra.Action,extra.Lane);
 if(ImGui.Selectable("Restore starting outfit"))outfitDraft=new(at,OutfitAction.Restore);
 if(ImGui.Selectable("Apply saved design"))outfitDraft=new(at,OutfitAction.Design);
 ImGui.EndCombo();}
 if(outfitDraft.UsesItem||outfitDraft.Action==OutfitAction.RestoreSlot)GearPicker(at);
 if(outfitDraft.Action==OutfitAction.Design){
 if(outfitDesigns.Count==0)Tint("Open Glamourer and save a design, then reopen this cue.",Amber);
 if(ImGui.BeginCombo("Design",outfitDesigns.GetValueOrDefault(outfitDraft.Design,"Choose a design"))){
 ImGui.SetNextItemWidth(-1);ImGui.InputTextWithHint("##designSearch","Search designs",ref designQuery,100);
 foreach(var pair in outfitDesigns.Where(x=>x.Value.Contains(designQuery.Trim(),StringComparison.OrdinalIgnoreCase)).OrderBy(x=>x.Value))if(ImGui.Selectable(pair.Value+"###"+pair.Key))outfitDraft=new(at,OutfitAction.Design,0,pair.Key,pair.Value);
 ImGui.EndCombo();}}
 var others=work.Wardrobe.Where(x=>x!=outfitOriginal).ToArray();
 bool valid=outfitDraft.Valid(work.Length)&&(!outfitDraft.UsesItem||GearList(outfitDraft.Slot).Any(i=>i.Id==outfitDraft.ItemId))&&(outfitDraft.Action!=OutfitAction.Design||outfitDesigns.ContainsKey(outfitDraft.Design))
 &&!others.Any(x=>x.At==at&&(x.Slot==outfitDraft.Slot||x.Slot==0||outfitDraft.Slot==0));
 if(!valid)Tint("Choose a valid action and an available time before the end.",Amber);
 ImGui.BeginDisabled(!valid);bool save=Btn(outfitOriginal==null?"Add cue":"Save cue");ImGui.EndDisabled();
 Same();bool remove=outfitOriginal!=null&&Btn("Delete");
 if(save||remove){
 var list=remove?others:others.Append(outfitDraft).OrderBy(x=>x.At).ToArray();
 ApplySet(work with{Wardrobe=list});ImGui.CloseCurrentPopup();
 }
 Same();if(Btn("Cancel"))ImGui.CloseCurrentPopup();
 }finally{ImGui.EndPopup();}
 }
 public enum StageKind { Say,Yell,Shout,Custom,Emote }
 public sealed record StageCue(int At,StageKind Kind,string Body){
 public string Line=>Kind switch{
 StageKind.Say=>"/say "+Body,StageKind.Yell=>"/yell "+Body,StageKind.Shout=>"/shout "+Body,
 StageKind.Custom=>"/em "+Body,StageKind.Emote=>Body,_=>""};
 public bool Valid(int end)=>At>=0&&At<end&&Enum.IsDefined(Kind)&&!string.IsNullOrWhiteSpace(Body)
 &&Body.Length<=250&&!Body.Any(char.IsControl)&&Encoding.UTF8.GetByteCount(Line)<=255
 &&!Body.Contains('<')&&!Body.Contains('>')&&(Kind==StageKind.Emote
 ?Body.StartsWith("/")&&Body.Length>1&&!Body.Any(char.IsWhiteSpace)&&!FaceCommands.Contains(Body.ToLowerInvariant())
 :!Body.TrimStart().StartsWith("/"));
 }
 // The high-water mark survives seeks. Missed cues expire instead of bursting on resume.
 public sealed class StageCursor(int from){
 public WardrobeRun Outfit;
 StageCue[] schedule;
 int nextCue;
 public int Through=from-1;
 public long NextAllowed;
 public bool Armed;
 public void SkipTo(int at)=>Through=Math.Max(Through,at);
 public StageCue Advance(StageCue[] list,int at,long now,bool active){
 if(at<=Through)return null;
 if(!ReferenceEquals(schedule,list)){schedule=list;nextCue=0;}
 StageCue due=null;
 while(nextCue<list.Length&&list[nextCue].At<=at){
 var candidate=list[nextCue++];
 if(candidate.At>Through)due=candidate;
 }
 Through=at;
 if(!Armed||!active||due==null||at-due.At>1000||now<NextAllowed)return null;
 NextAllowed=now+2000;
 return due;
 }
 }
 static unsafe void SendStageChat(string line){
 var ui=ChatService();
 if(ui==null)throw new InvalidOperationException();
 var input=new ChatInput(line);
 try{ui->ProcessChatBoxEntry(&input);}finally{input.Dtor();}
 }
 GameEmote StageEmote(string command)=>Standards().FirstOrDefault(e=>e.Command==command&&!Facial(e));
 Func<string> captureWardrobe;
 Func<OutfitCue,string,bool> applyShared,applyLocal;
 void StageTick(Sequence run,long now){
 if(run.Stage.Outfit!=null){
 try{outfitStep="Check performer";run.Stage.Outfit.Tick(run.Timeline.Wardrobe,head,!run.Rehearsal&&!run.Stopped&&!run.Suspended,WardrobeActor(),captureWardrobe??=CaptureOutfit,run.Stage.Outfit.Shared?(applyShared??=SharedOutfit):(applyLocal??=ApplyOutfit));}
 catch(Exception ex){wardrobeNotice=feedback="Wardrobe stopped. "+outfitStep+" ("+ex.GetBaseException().GetType().Name+").";Diagnostic("Wardrobe","Cue failed",true);}
 }
 if(run.Timeline.Stage.Length==0)return;
 var cue=run.Stage.Advance(run.Timeline.Stage,head,now,!run.Rehearsal&&!run.Stopped&&!run.Suspended);
 if(cue==null)return;
 try{
 if(!cue.Valid(run.Timeline.Length)||!HasCueActor())throw new InvalidOperationException();
#if SOUNDTRACK_LAB
 if(run.RunActor==0||objects.LocalPlayer.GameObjectId!=run.RunActor)throw new InvalidOperationException();
#endif
 if(cue.Kind==StageKind.Emote){
 var row=StageEmote(cue.Body);
 if(row==null||!SendDance((ushort)row.Id))throw new InvalidOperationException();
 }else SendStageChat(cue.Line);
 Diagnostic("Stage cue",cue.Kind+" requested");
 }catch{Diagnostic("Stage cue","Unavailable, cues disabled",true);run.Stage.Armed=false;feedback="Cue unavailable. Performance cues disabled for this run.";}
 }
 public sealed record CuePoint(int At,string Name);
  public sealed record BeatGrid(double Bpm,int Origin,int Meter){
 [System.Text.Json.Serialization.JsonIgnore]public bool Valid=>double.IsFinite(Bpm)&&Bpm>=20&&Bpm<=400&&Origin>=0&&Meter>=1&&Meter<=16;
 [System.Text.Json.Serialization.JsonIgnore]public double Interval=>60000d/Bpm;
 public long Beat(long index)=>(long)Math.Round(Origin+index*Interval);
 public long Index(int t)=>(long)Math.Round((t-Origin)/Interval);
 
 }
 static Routine Divide(Routine r,int index,int amount){
 var m=r.Moves[index];
 if(amount<100||amount>m.Length-100)throw new IOException("Leave at least 100 ms on each side.");
 var a=r.Moves.ToList();a[index]=m with{Expressions=m.Expressions.Where(e=>e.OffsetMs<amount).ToArray(),Length=amount,Timing=TimingMode.Fixed,Wait=false};
 a.Insert(index+1,m with{Expressions=m.Expressions.Where(e=>e.OffsetMs>=amount).Select(e=>e with{OffsetMs=e.OffsetMs-amount}).ToArray(),At=m.At+amount,Length=m.Length-amount,Timing=TimingMode.Fixed});
 return r with{Moves=a.ToArray()};
 }
 static Routine RepeatPhrase(Routine r,int index,int count,int copies,bool speeds){
 if(count<1||count>128||copies<1||copies>32)throw new IOException("Use 1–128 blocks and 1–32 copies.");
 var start=r.Moves[index].At;
 var phrase=r.Moves.Where(m=>m.At>=start).OrderBy(m=>m.At).Take(count).ToArray();
 if(phrase.Length!=count)throw new IOException("Fewer blocks remain than requested.");
 int end=phrase[^1].At+phrase[^1].Length,span=end-start;
 long last=end+(long)span*copies;
 if(last>int.MaxValue)throw new IOException("The copies exceed the timeline limit.");
 if(r.Moves.Any(m=>m.At>=end&&m.At<last))throw new IOException("Another movement occupies the destination.");
 var keys=r.Speeds.Where(k=>k.At>=start&&k.At<end).ToArray();
 if(speeds&&keys.Length>0&&r.Speeds.Any(k=>k.At<last&&(k.At>=end||k.At+k.RampMs>end||k.At<start&&k.At+k.RampMs>start)))
 throw new IOException("A ramp crosses the phrase or speed keys occupy the destination.");
 var moves=r.Moves.ToList();var changes=r.Speeds.ToList();
 for(int i=1;i<=copies;i++){
 int delta=span*i;
 moves.AddRange(phrase.Select(m=>m with{At=m.At+delta}));
 if(speeds)changes.AddRange(keys.Select(k=>k with{At=k.At+delta}));
 }
 return r with{Moves=moves.ToArray(),Speeds=changes.OrderBy(k=>k.At).ToArray()};
 }
 sealed record TempoGuess(double Bpm,int Phase);
 Task<TempoGuess> tempoTask;
 int tempoIndex;
 static TempoGuess DetectTempo(Peaks peaks,int trim,int length,int meter){
 double step=peaks.Step*1000d;
 if(step<=0||step>25||length<8000)return null;
 int start=(int)Math.Ceiling(trim/step);
 int n=Math.Min(peaks.Values.Length-start,(int)(Math.Min(length,90000)/step));
 if(n*step<7900)return null;
 var onset=new double[n];double prev=0,energy=0;
 for(int i=0;i<n;i++){
 double sample=Math.Sqrt(Math.Max(0,peaks.Values[start+i]));
 double delta=Math.Max(0,sample-prev);
 prev=Math.Max(sample,prev*Math.Exp(-step/40));
 onset[i]=delta;energy+=delta*delta;
 }
 if(energy<.001)return null;
 var corr=new double[(int)(2000/step)+6];
 for(int lag=(int)(290/step);lag<corr.Length;lag++){
 double sum=0;for(int i=lag;i<n;i++)sum+=onset[i]*onset[i-lag];
 corr[lag]=sum/energy;
 }
 double Score(double period){
 int k=(int)Math.Round(period);
 return corr[k]+.65*(corr[k-1]+corr[k+1])+.25*(corr[k-2]+corr[k+2]);
 }
 double best=0,period=0;
 for(int bpm=60;bpm<=200;bpm++){
 double lag=60000/(bpm*step);
 double score=(Score(lag)+.45*Score(lag*2))*(bpm<80||bpm>170?.87:1);
 if(score>best){best=score;period=lag;}
 }
 if(best<.16)return null;
 double strongest=0,phase=0,tempo=0;
 double candidate=60000/(period*step);
 for(int j=-30;j<=30;j++){
 double bpm=candidate+j*.05,lag=60000/(bpm*step);
 int bins=(int)Math.Round(lag);var profile=new double[bins];
 for(int i=0;i<n;i++)profile[(int)Math.Round(i/lag*bins)%bins]+=onset[i];
 for(int k=0;k<bins;k++){
 double strength=profile[k]+.8*(profile[(k+1)%bins]+profile[(k+bins-1)%bins])+.4*(profile[(k+2)%bins]+profile[(k+bins-2)%bins]);
 if(strength>strongest){strongest=strength;phase=k*lag/bins;tempo=bpm;}
 }}
 return Downbeat(onset,tempo,phase,step,start,trim,meter);
 }
 // Phase and period are measured in waveform samples. Convert to milliseconds
 // only after selecting the strongest beat in the requested meter.
 static TempoGuess Downbeat(double[] onset,double tempo,double phase,double step,int start,int trim,int meter){
 if(tempo==0)return null;
 double period=60000/(tempo*step);
 if(phase>period-.6)phase=0;
 var accents=new double[Math.Clamp(meter,1,16)];
 for(int i=0;i<onset.Length;i++){
 int beat=(int)Math.Round((i-phase)/period);
 if(beat>=0&&Math.Abs(i-phase-beat*period)*step<=30)accents[beat%accents.Length]+=onset[i];
 }
 int down=Array.IndexOf(accents,accents.Max());
 return new(Math.Round(tempo,2),Math.Max(0,(int)Math.Round((start+phase+down*period)*step-trim)));
 }
 void TempoPanel(){
 if(tempoIndex<0||tempoIndex>=work.Audio.Length)return;
 var clip=work.Audio[tempoIndex];int offset=work.Audio.Take(tempoIndex).Sum(c=>c.Ms);
 Tint($"TEMPO ESTIMATE   /   Track {tempoIndex+1}",Cyan);
 if(tempoTask==null){
 var file=Resolve(clip.Song);
 if(file==null||!File.Exists(file)){Tint("Restore the missing track first.",Amber);return;}
 var peaks=Shape(file);
 if(peaks==null){Tint(shapes.ContainsKey(file)?"Could not read waveform. Enter BPM below.":"Reading waveform...");return;}
 int meter=gridMeter;tempoTask=Task.Run(()=>DetectTempo(peaks,clip.InMs,clip.Ms,meter));
 }
 if(!tempoTask.IsCompleted){Tint("Checking the beat...");return;}
 if(!tempoTask.IsCompletedSuccessfully||tempoTask.Result==null){_=tempoTask.Exception;Tint("No steady beat found. Enter BPM below.",Amber);return;}
 var guess=tempoTask.Result;
 Tint($"{guess.Bpm:0.##} BPM   /   Possible downbeat {Stamp(offset+guess.Phase)}",Mint);
 if(Btn("Use estimate")){gridTempo=(float)guess.Bpm;gridAnchor=offset+guess.Phase;}
 Same();if(Btn("Half BPM"))gridTempo/=2;
 Same();if(Btn("Double BPM"))gridTempo*=2;
 ImGui.Separator();
 }
 sealed record GapOffer(Routine Original,Move Block,int Room);
 GapOffer gapOffer;
 void AddMovementBlock(Move block){
 if(gapOffer is {} pendingGap&&block.Length==pendingGap.Room&&block.Length<pendingGap.Block.Length)block=block with{Timing=TimingMode.Fixed};
 gapOffer=null;
 ApplySet(work with{Moves=work.Moves.Append(block).ToArray()},work.Moves.Length);
 }
 void ShowGap(){
 if(gapOffer is not {} offer)return;
 if(work!=offer.Original||hearing){gapOffer=null;return;}
 Tint($"Movement {Stamp(offer.Block.Length)}   /   Available {Stamp(offer.Room)} at {Stamp(offer.Block.At)}",Amber);
 if(Btn("Fit to gap"))AddMovementBlock(offer.Block with{Length=offer.Room,Timing=TimingMode.Fixed});
 Same();if(Btn("Cancel insert"))gapOffer=null;
 }

 float gridTempo;int gridAnchor,gridMeter,phraseCount,phraseCopies,splitOffset;bool phraseSpeed;
 string toolIssue="";
 void ChoreoTools(bool timing){if(timing){
 if(StudioAction(work.Grid is {Valid:true} g?$"{g.Bpm:0.##} BPM###beats":"Beat grid###beats")){
 gridTempo=(float)(work.Grid?.Bpm??120);gridAnchor=work.Grid?.Origin??head;gridMeter=work.Grid?.Meter??4;
 tempoIndex=TrimTarget();tempoTask=null;ImGui.OpenPopup("beatSetup");}
 if(ImGui.BeginPopup("beatSetup")){
 try{
 TempoPanel();Tint("SET TEMPO",Mint);ImGui.PushItemWidth(190*s);
 ImGui.InputFloat("BPM",ref gridTempo,1,5,"%.2f");
 ImGui.InputInt("Beats per bar",ref gridMeter);
 ImGui.InputInt("Downbeat (ms)",ref gridAnchor);ImGui.PopItemWidth();
 if(Btn("Use playhead"))gridAnchor=head;Same();Text(Stamp(head));
 var grid=new BeatGrid(Math.Round((double)gridTempo,2),gridAnchor,gridMeter);
 if(grid.Valid&&gridAnchor<=work.Length){
 if(Btn("Apply grid")){ApplySet(work with{Grid=grid},chosen);ImGui.CloseCurrentPopup();}
 }else Tint("Use 20–400 BPM, 1–16 beats and a time in the set.",Amber);
 if(work.Grid!=null&&Btn("Remove grid")){ApplySet(work with{Grid=null},chosen);ImGui.CloseCurrentPopup();}
 Tint("One tempo per set. Snap also uses nearby markers.");
 }finally{ImGui.EndPopup();}}
return;} if(chosen<0){Tint("Select a movement to split or repeat it.");return;}
 var block=work.Moves[chosen];
 if(ImGui.Button("Split block",Pt(118,36))){
 splitOffset=block.Length/2;toolIssue="";ImGui.OpenPopup("divideMove");}
 Explain("Cut this dance into two editable blocks. Expressions stay with their part of the dance.");
 if(ImGui.BeginPopup("divideMove")){
 try{
 Text("Split from the start of this movement");
 ImGui.InputInt("Offset (ms)",ref splitOffset);
 if(work.Grid is {Valid:true} grid){
 if(Btn("Nearest beat"))splitOffset=(int)Math.Clamp(grid.Beat(grid.Index((int)Math.Clamp((long)block.At+splitOffset,0,work.Length)))-block.At,0L,(long)block.Length);}
 if(splitOffset>=100&&splitOffset<=block.Length-100)Tint("Split at "+Stamp(block.At+splitOffset),Mint);
 if(Btn("Split and select second half")){
 try{var next=Divide(work,chosen,splitOffset);ApplySet(next,chosen+1);head=block.At+splitOffset;ImGui.CloseCurrentPopup();}
 catch(IOException e){toolIssue=e.Message;}}
 if(toolIssue!="")Tint(toolIssue,Amber);
 }finally{ImGui.EndPopup();}}
 Same();if(ImGui.Button("Repeat phrase",Pt(146,36))){phraseCount=1;phraseCopies=1;phraseSpeed=false;toolIssue="";ImGui.OpenPopup("repeatMoves");}
 Explain("Copy this dance or a sequence of dances into the space that follows it.");
 if(ImGui.BeginPopup("repeatMoves")){
 try{
 Tint("FROM "+Stamp(block.At),Mint);
 ImGui.PushItemWidth(180*s);ImGui.InputInt("Blocks in phrase",ref phraseCount);ImGui.InputInt("Extra copies",ref phraseCopies);ImGui.PopItemWidth();
 ImGui.Checkbox("Copy speed keys",ref phraseSpeed);
 Tint("Copies follow the last block. Internal gaps are preserved.");
 var last=work.Moves.Where(m=>m.At>=block.At).OrderBy(m=>m.At).Skip(Math.Clamp(phraseCount,1,128)-1).FirstOrDefault();
 if(last!=null&&phraseCopies is >=1 and <=32){
 int end=last.At+last.Length;long finish=end+(long)(end-block.At)*phraseCopies;
 if(work.NoSong||finish<=work.MusicEnd)Tint("New blocks   "+Stamp(end)+" to "+Stamp((int)finish),Mint);else Tint("Past the end of the music",Amber);}
 if(Btn("Add copies")){
 try{int first=work.Moves.Length;var next=RepeatPhrase(work,chosen,phraseCount,phraseCopies,phraseSpeed);ApplySet(next,first);head=next.Moves[first].At;ImGui.CloseCurrentPopup();}
 catch(IOException e){toolIssue=e.Message;}}
 if(toolIssue!="")Tint(toolIssue,Amber);
 }finally{ImGui.EndPopup();}}
 }

 // Use Length for scheduling and MusicEnd for audio lookup. A silent tail or a dance-only routine
 // can still contain future cues after all audio has ended.
 public sealed record Routine(Guid Id,string Name,Clip[] Audio,Move[] Moves,CuePoint[] Marks){ public OutfitCue[] Wardrobe{get;init;}=[]; public StageCue[] Stage{get;init;}=[]; public BeatGrid Grid{get;init;} public SpeedKey[] Speeds{get;init;}=[];
 [System.Text.Json.Serialization.JsonIgnore]public int MusicEnd=>Audio.Sum(c=>c.Ms);
 public string Notes{get;init;}="";
 public bool DanceOnly{get;init;}
 [System.Text.Json.Serialization.JsonIgnore]public bool NoSong=>DanceOnly&&Audio.Length==0;
 [System.Text.Json.Serialization.JsonIgnore]public int Length{
 get{int end=MusicEnd;foreach(var m in Moves)end=Math.Max(end,(int)Math.Min(int.MaxValue,(long)m.At+m.Length));return end;}}
 [System.Text.Json.Serialization.JsonIgnore]public int SilentMs=>Length-MusicEnd;
 public static Routine New(string name)=>new(Guid.NewGuid(),name,[],[],[]);
 public bool Fits(){int end=Length;return Wardrobe!=null&&Wardrobe.All(c=>c!=null&&c.Valid(end))&&Wardrobe.Zip(Wardrobe.Skip(1)).All(z=>z.First.At<=z.Second.At)
 &&Wardrobe.GroupBy(c=>c.At).All(g=>g.Count()==1||(!g.Any(c=>c.Slot==0)&&g.Select(c=>c.Slot).Distinct().Count()==g.Count()))&&Stage!=null&&Stage.All(c=>c!=null&&c.Valid(end))&&Stage.Zip(Stage.Skip(1)).All(z=>z.Second.At-z.First.At>=2000)&&Speeds!=null&&Speeds.All(k=>k.At>=0&&k.At<end&&k.Percent>=0&&k.Percent<=200&&k.RampMs>=0&&k.RampMs<=end-k.At)&&Speeds.Zip(Speeds.Skip(1)).All(z=>z.First.At<z.Second.At)&&Moves.All(m=>m.At>=0&&m.Length>=100&&(long)m.At+m.Length<=end)&&Marks.All(m=>m.At>=0&&m.At<=end);}
 public bool Valid(){
 // A malformed save can contain nulls even in non-nullable arrays. Validate before computing Length.
 if(Audio==null||Moves==null||Marks==null||Speeds==null||Moves.Contains(null)||Marks.Contains(null)||Speeds.Contains(null))return false;
 if(Id==Guid.Empty||string.IsNullOrWhiteSpace(Name)||Audio.Any(c=>c?.Song==null||c.Ms<=0||c.InMs<0||(long)c.InMs+c.Ms>c.Full||string.IsNullOrEmpty(c.Song.RelativeFile))||!Fits())return false;
 int end=0;
 foreach(var m in Moves.OrderBy(x=>x.At)){if(m.Expressions==null||m.Id<=0||m.At<end||m.Name==null||m.Timing is {} mode&&!Enum.IsDefined(mode)||Fitted(m)&&!(FitRate(m)>=25&&FitRate(m)<=200))return false;end=m.At+m.Length;}
 return Marks.All(x=>x.Name!=null);
 }
 public int Locate(int pos,out int start){
 start=0;for(int i=0;i<Audio.Length;i++){if(pos<start+Audio[i].Ms)return i;start+=Audio[i].Ms;}return -1;
 }
  public int Snap(int t,int radius){
 var mark=Marks.Where(m=>Math.Abs(m.At-t)<=radius).OrderBy(m=>Math.Abs(m.At-t)).FirstOrDefault();
 if(Grid is {Valid:true} grid){
 long beat=grid.Beat(grid.Index(t)),distance=Math.Abs(beat-t);
 if(distance<=radius&&(mark==null||distance<Math.Abs(mark.At-t))&&beat>=0&&beat<=Length)return (int)beat;
 }
 return mark?.At??t;
 }
 }
 public sealed record SetCatalog(int Version,Routine[] Sets){ public Booking[] Bookings {get;init;}=[]; public string StudioNotes{get;init;}="";
 public static SetCatalog Read(string path)=>new CatalogFile().Load(path,Parse,new SetCatalog(1,[]));
 internal static SetCatalog Parse(string text){
 var data=JsonSerializer.Deserialize<SetCatalog>(text);
 if(data?.Version!=1||data.Sets==null||data.Sets.Any(x=>x==null||!x.Valid())||data.Sets.Select(x=>x.Id).Distinct().Count()!=data.Sets.Length)throw new IOException("Invalid set data.");
 if(data.Bookings==null||data.Bookings.Any(b=>b==null||b.Id==Guid.Empty||b.Minute<0||b.Minute>=1440||string.IsNullOrWhiteSpace(b.Club)||(b.Housing==null&&string.IsNullOrWhiteSpace(b.Location))||!data.Sets.Any(t=>t.Id==b.SetId))||data.Bookings.Select(b=>b.Id).Distinct().Count()!=data.Bookings.Length)throw new IOException("Invalid booking data.");
 return data;
 }
 public void Write(string path)=>new CatalogFile().Save(path,this,Parse);
 }
 SetCatalog catalog=new(1,[]);
 string setsPath="",setError="",workName="",markerName="",trackFilter="";
 Routine work,baseline;
 readonly List<Routine> past=new(),future=new();
 int head,chosen=-1,windowStart,markIndex=-1;
 float zoomSet=1,blockSec=8;
 bool snapSet=true,confirmExit,confirmRemove,hearing;
 int audioStart;
 Move ghost;
 Move[] reorderPreview;
 int grab,dragKind,editAt,editLength;
 string feedback="";
 void ReadSets(){
 setsPath=Path.Combine(Path.GetDirectoryName(home),"sets.json");
 try{catalog=routineFile.Load(setsPath,SetCatalog.Parse,new SetCatalog(1,[]),setError!="");scratch=catalog.StudioNotes;setError="";}catch(Exception e){setError="Sets locked to protect unreadable data. "+e.Message;}
 }
 int SetUses(string f)=>setError!=""?1:catalog.Sets.Append(work).Where(x=>x!=null).Distinct().Count(x=>x.Audio.Any(c=>Management.SameFile(Resolve(c.Song),f)));
 void EndSetAudio(){if(hearing){blocked=live;Stop();}}
 void OpenSet(Routine next){wardrobeConsent=false;packReturn="";if(runSetup)CancelRunSetup();studioReview=false;cueDrag=cueOriginal=null;cueConsent=false;faceDrag=null;outfitDrag=-1;quickOpen=false;quickDraft=null;warnDraft=null;listDelete=Guid.Empty;gapOffer=null;StopCut();cutIndex=-1;speedEdit=keyDragging=false;guideStep=next!=null&&(next.Length>0||next.NoSong)?1:0;rack=next!=null&&guideStep==0;moveShelf=mapShelf=false;ReleaseItem();
 EndSetAudio();work=next;TrimShapes(next,32);baseline=catalog.Sets.FirstOrDefault(x=>x.Id==next?.Id);
 setPad=includeNotes=false;workNotes=next?.Notes??"";workName=next?.Name??"";head=windowStart=0;zoomSet=1;past.Clear();future.Clear();chosen=markIndex=-1;ghost=null;
 confirmExit=confirmRemove=false;feedback=markerName=trackFilter="";
 }
 static string SilentWarning(Routine r)=>r.MusicEnd==0?"No music. Dance time: "+Stamp(r.Length):"Music ends at "+Stamp(r.MusicEnd)+". Dancing without music for "+Stamp(r.SilentMs)+".";
 Routine warnDraft;string warnName,warnAction;
 bool PendingWarning(string action)=>warnDraft!=null&&ReferenceEquals(warnDraft,work)&&warnName==workName&&warnAction==action;
 bool ConfirmSilent(string action){
 if(!PendingWarning(action))return false;
 ImGui.TextWrapped(SilentWarning(work)+" Save this set with a silent ending?");
 if(Btn("Save anyway##"+action)){warnDraft=null;return true;}
 Same();if(Btn("Cancel##"+action)){warnDraft=null;feedback="";}
 return false;
 }
 void StoreSet(bool copy=false,bool remove=false,bool confirmed=false,string action="editor"){
 if(setError!=""){feedback=setError;return;}
 if(!remove&&!confirmed&&!work.NoSong&&work.SilentMs>0){
 warnDraft=work;warnName=workName;warnAction=copy?"duplicate":action;
 feedback=SilentWarning(work);return;
 }
 warnDraft=null;
 string name=workName.Trim();
 if(!remove&&name==""){feedback="Name your set before saving.";return;}
 var updated=work with{Notes=workNotes,Id=copy?Guid.NewGuid():work.Id,Name=copy?name+" copy":name};
 var data=new SetCatalog(1,catalog.Sets.Where(x=>x.Id!=updated.Id).Concat(remove?Array.Empty<Routine>():new[]{updated}).ToArray()){StudioNotes=catalog.StudioNotes,Bookings=remove?catalog.Bookings.Where(b=>b.SetId!=updated.Id).ToArray():catalog.Bookings};
 try{routineFile.Save(setsPath,data,SetCatalog.Parse);}catch(Exception e){feedback="Save failed. "+e.Message;return;}
 catalog=data;
 if(remove){OpenSet(null);return;}
 if(copy){OpenSet(updated);}else{baseline=work=updated;workName=name;}
 feedback="Saved locally.";
 }
 // Single commit point for timeline edits. Validate first, then capture one undo snapshot.
 // Treat arrays in saved snapshots as immutable. Editing them in place corrupts Undo and Redo.
 void ApplySet(Routine next,int selected=-1,bool expressionsOnly=false){
 if(next.DanceOnly&&next.Audio.Length>0)next=next with{DanceOnly=false};
 if(!expressionsOnly&&next.Audio==work.Audio&&(next.Speeds!=work.Speeds||next.Moves!=work.Moves&&next.Moves.Any(x=>x.Timing==TimingMode.Full||Fitted(x)))){
 try{next=Retimed(next,speedRipple);}catch(IOException e){feedback=e.Message;return;}
 }
 if(!next.Fits()){feedback="Keep blocks at least 100 ms long. Move any cues, markers, speed keys or ramps beyond the new end first.";return;}
 if(!next.Valid()){feedback="Movements cannot overlap. Pick an empty space.";return;}
 warnDraft=null;EndSetAudio();past.Add(work);if(past.Count>100)past.RemoveAt(0);
 future.Clear();work=next;speedEdit=keyDragging=false;chosen=selected;markIndex=-1;head=Math.Min(head,work.Length);feedback="";ghost=null;
 }
 void Travel(bool redo){
 var src=redo?future:past;if(src.Count==0)return;
 warnDraft=null;EndSetAudio();(redo?past:future).Add(work);work=src[^1];src.RemoveAt(src.Count-1);
 speedEdit=keyDragging=false;chosen=markIndex=-1;head=Math.Min(head,work.Length);ghost=null;feedback="";
 }
 void ReplaceMove(Move m,bool expressionsOnly=false){
 var a=work.Moves.ToArray();a[chosen]=m;ApplySet(work with{Moves=a},chosen,expressionsOnly);
 }
  void AddFromLibrary(int id,string name,int len,int loop=0,string sourceKey=""){
 if(chosen<0||chosen>=work.Moves.Length){InsertMove(id,name,head,len,false,loop,sourceKey);return;}
 var anchor=work.Moves[chosen];int at=anchor.At+anchor.Length;
 gapOffer=null;feedback="";
 var block=NewTiming(new Move(id,name,at,len,false,loop){SourceKey=sourceKey});len=block.Length;
 var later=work.Moves.Where(m=>m.At>=at).OrderBy(m=>m.At).ToArray();
 long free=int.MaxValue-(long)at-later.Sum(m=>(long)m.Length);
 if(len>free){
 int room=(later.FirstOrDefault()?.At??work.Length)-at;
 if(room>=100)gapOffer=new(work,block,room);
 feedback="Insert exceeds the timeline limit.";return;
 }
 int cursor=at+len,shifted=0;
 var moves=work.Moves.Where(m=>m.At<at).OrderBy(m=>m.At).ToList();
 int selected=moves.Count;moves.Add(block);
 foreach(var m in later){
 int start=Math.Max(cursor,m.At);if(start>int.MaxValue-m.Length){feedback="Insert exceeds the timeline limit.";return;}if(start!=m.At)shifted++;
 moves.Add(m with{At=start});cursor=start+m.Length;
 }
 ApplySet(work with{Moves=moves.ToArray()},selected);
 if(feedback==""){head=at;if(shifted>0)feedback=$"Moved {shifted} later movement(s) to make room. Undo restores the previous timing.";}
 }
 Move NewTiming(Move m){
 if(ModeOf(m)!=TimingMode.Full)return m;
 int length=PassLength(new Curve(work.Speeds,work.Moves.Where(x=>x.At<m.At).Select(x=>x.At).Append(m.At)),m.At,SourceMs(m));
 return m with{Timing=TimingMode.Full,Length=length};
 }
 void InsertMove(int id,string name,int at,int len,bool wait=false,int loop=0,string sourceKey="",DanceRange range=null,TimingMode? mode=null){
 gapOffer=null;feedback="";if(work.Moves.Any(m=>m.At<=at&&at<m.At+m.Length)){feedback="Choose an empty start position.";return;}int limit=work.Moves.Where(m=>m.At>=at).Select(m=>m.At).DefaultIfEmpty(int.MaxValue).Min();
 if(limit-at<100){feedback="Click an empty part of the timeline first.";return;}
 var block=NewTiming(new Move(id,name,at,len,wait,loop){SourceKey=sourceKey,Range=range,Timing=mode});len=block.Length;if(len>limit-at){gapOffer=new(work,block,limit-at);return;}AddMovementBlock(block);
 }
 float cutRise,cutFall;
 int cutIndex=-1,cutIn,cutOut,cutHandle;
 bool ripple=true;
 Mix audition;
 Mix ClipMix(Clip c,string file,int id=0)=>new(id,Song(file),file,c.Ms/1000f,c.InMs/1000f,c.Ms,false,c.InMs+c.Ms){FadeIn=c.FadeIn,FadeOut=c.FadeOut};
 static Routine Trimmed(Routine r,int i,int a,int b,bool shift){
 var c=r.Audio[i];
 if(a<0||b>c.Full||b<=a||b-a<Math.Min(100,c.Full))throw new IOException("Keep at least 100 ms inside the source.");
 var audio=r.Audio.ToArray();
 audio[i]=c with{InMs=a,Ms=b-a,SourceMs=c.Full};
 int start=audio.Take(i).Sum(x=>x.Ms),end=start+c.Ms,delta=b-a-c.Ms;
 if((long)r.Length+delta>int.MaxValue)throw new IOException("Set is too long.");
 int Map(int t,int duration,string kind){
 if(!shift)return t;
 if(t>=end)return checked(t+delta);
 if(t<start){
 if((long)t+duration>start&&a!=c.InMs)throw new IOException(kind+" crosses the start. Adjust it first or choose Fixed.");
 return t;}
 int local=t-start+c.InMs;
 if(local<a||local>=b||((long)local+duration>b&&b!=c.InMs+c.Ms))
 throw new IOException(kind+" at "+Stamp(t)+" crosses the cut. Adjust it first or choose Fixed.");
 return start+(local-a);
 }
 var next=r with{Audio=audio,
 Moves=r.Moves.Select(m=>m with{At=Map(m.At,m.Length,"Movement")}).ToArray(),
 Wardrobe=r.Wardrobe.Select(c=>c with{At=Map(c.At,0,"Wardrobe")}).ToArray(),
 Stage=r.Stage.Select(c=>c with{At=Map(c.At,0,"Cue")}).ToArray(),
 Marks=r.Marks.Select(m=>m with{At=Map(m.At,0,"Marker")}).ToArray(),
 Speeds=r.Speeds.Select(k=>k with{At=Map(k.At,k.RampMs,"Speed key")}).ToArray()};
 if(!next.Valid())throw new IOException("This cut would overlap choreography or put cues outside the set. Adjust the timing first.");
 return next;
 }
 int TrimTarget()=>work.MusicEnd==0?-1:work.Locate(Math.Clamp(head,0,work.MusicEnd-1),out _);
 string TrimLabel(int index){
 if(index<0)return "No music";var song=work.Audio[index].Song;var file=Resolve(song);
 return $"{index+1:00}   /   "+(file==null?Path.GetFileNameWithoutExtension(song.RelativeFile):Song(file));
 }
 void OpenCut(int index){
 if(index<0||index>=work.Audio.Length)return;
 Stop();ReleaseItem();cutIndex=index;cutHandle=0;feedback="";
 var c=work.Audio[index];cutIn=c.InMs;cutOut=cutIn+c.Ms;cutRise=c.FadeIn;cutFall=c.FadeOut;
 }
 void StopCut(){if(audition!=null&&playing==audition)Stop();audition=null;}
 // Keep toolbar targets large at every Studio scale. Only join a row when the next control fits.
 void JoinRow(float width){
 if(ImGui.GetItemRectMax().X+ImGui.GetStyle().ItemSpacing.X+width*s<=ImGui.GetCursorScreenPos().X+W)Same();
 }
 bool StudioAction(string label,float width=132,bool accent=false){
 ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding,11*s);
 ImGui.PushStyleColor(ImGuiCol.Button,Color(accent?Violet:0x39374d));
 ImGui.PushStyleColor(ImGuiCol.ButtonHovered,Color(accent?0xd0baffu:0x53486cu));
 ImGui.PushStyleColor(ImGuiCol.ButtonActive,Color(accent?0xa589fau:0x635482u));
 ImGui.PushStyleColor(ImGuiCol.Text,Color(accent?Ink:White));
 try{return ImGui.Button(label,Pt(width,44));}finally{ImGui.PopStyleColor(4);ImGui.PopStyleVar();}
 }
 void CutPanel(){
 ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,Pt(10,10));
 ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding,10*s);
 ImGui.PushTextWrapPos(0);
 try{CutControls();}finally{ImGui.PopTextWrapPos();ImGui.PopStyleVar(2);}
 }
 void CutControls(){
 var c=work.Audio[cutIndex];var f=Resolve(c.Song);bool found=File.Exists(f);
 Title("Trim song",1.15f);Same();Tint(Fit(found?Song(f):"Missing local track",W-10*s),Violet);
 Tint("Drag the handles to select a section. Your library file stays unchanged.");
 var p=ImGui.GetCursorScreenPos();var w=W-2*s;var d=ImGui.GetWindowDrawList();
 float X(int t)=>p.X+8*s+(w-16*s)*Math.Clamp(t/(float)c.Full,0,1);
 ImGui.InvisibleButton("##sourceCut",new V(w,112*s));
 var mouse=ImGui.GetMousePos();
 if(ImGui.IsItemClicked())cutHandle=Math.Abs(mouse.X-X(cutIn))<=Math.Abs(mouse.X-X(cutOut))?1:2;
 if(ImGui.IsItemActive()&&cutHandle!=0){
 StopCut();
 int t=(int)Math.Round(Math.Clamp((mouse.X-p.X-8*s)/(w-16*s),0,1)*(double)c.Full);
 if(cutHandle==1)cutIn=Math.Clamp(t,0,Math.Max(0,cutOut-100));
 else cutOut=Math.Clamp(t,Math.Min(c.Full,cutIn+100),c.Full);
 ImGui.SetTooltip(Stamp(cutHandle==1?cutIn:cutOut));
 }
 d.AddRectFilled(p,p+new V(w,112*s),U(0x212033),5*s);
 d.AddRectFilled(new V(X(cutIn),p.Y),new V(X(cutOut),p.Y+112*s),U(0x23445a),4*s);
 var wave=found?Shape(f):null;
 if(wave!=null)for(float x=0;x<w-16*s;x+=2*s){
 float sec=c.Full/1000f/(w-16*s),h=s*(1+43*wave.Height(x*sec,Math.Min(c.Full/1000f,(x+2*s)*sec)));
 float px=p.X+8*s+x;
 d.AddLine(new V(px,p.Y+56*s-h),new V(px,p.Y+56*s+h),U(px>=X(cutIn)&&px<X(cutOut)?Cyan:Muted),s);}
 // The envelope follows the selection, even when the same file appears twice.
 float duration=Math.Max(0,cutOut-cutIn)/1000f;
 void Slope(int edge,float seconds){
 var low=new V(X(edge),p.Y+112*s);var high=new V(X(edge+(int)Math.Round(seconds*1000)),p.Y);
 if(low.X!=high.X){d.AddTriangleFilled(new V(low.X,p.Y),high,low,U(0x211d36)&0xb8ffffffu);d.AddLine(low,high,U(Mint),2*s);}
 }
 Slope(cutIn,Math.Min(cutRise,duration));Slope(cutOut,-Math.Min(cutFall,duration));
 foreach(int t in new[]{cutIn,cutOut}){
 float x=X(t);d.AddLine(new V(x,p.Y),new V(x,p.Y+112*s),U(Violet),3*s);
 d.AddRectFilled(new V(x-6*s,p.Y+38*s),new V(x+6*s,p.Y+74*s),U(Violet),4*s);}
 if(audition!=null&&playing==audition){float x=X(cutIn+(int)(TimeNow()*1000));d.AddLine(new V(x,p.Y),new V(x,p.Y+112*s),U(White),2*s);}
 Tint($"In {Stamp(cutIn)}    /    Out {Stamp(cutOut)}    /    Duration {Stamp(Math.Max(0,cutOut-cutIn))}    /    Full {Stamp(c.Full)}",Mint);
 ImGui.SetNextItemWidth(125*s);if(ImGui.InputInt("In (ms)",ref cutIn,0)){StopCut();cutIn=Math.Clamp(cutIn,0,c.Full);}
 JoinRow(215);ImGui.SetNextItemWidth(125*s);if(ImGui.InputInt("Out (ms)",ref cutOut,0)){StopCut();cutOut=Math.Clamp(cutOut,0,c.Full);}
 JoinRow(168);if(StudioAction("Reset to full song",168)){StopCut();cutIn=0;cutOut=c.Full;cutRise=cutFall=0;}
 void Fade(string label,ref float value){
 ImGui.SetNextItemWidth(125*s);
 if(ImGui.InputFloat(label,ref value,0,0,"%.3f"))StopCut();
 value=EditorValue(value,0,Math.Max(0,cutOut-cutIn)/1000f);
 }
 Fade("Fade in (s)",ref cutRise);JoinRow(245);Fade("Fade out (s)",ref cutFall);
 JoinRow(190);Tint("0 seconds turns a fade off.");
 Gap(4);
 if(StudioAction("Ripple",132,ripple))ripple=true;JoinRow(132);if(StudioAction("Fixed",132,!ripple))ripple=false;
 JoinRow(410);Tint(ripple?"Cues follow the music. Later tracks shift together.":"Cues keep their absolute timestamps.");
 Routine next=null;
 var draft=c with{InMs=cutIn,Ms=cutOut-cutIn,FadeIn=cutRise,FadeOut=cutFall};
 try{
 next=cutIn==c.InMs&&draft.Ms==c.Ms?work with{Audio=work.Audio.ToArray()}:Trimmed(work,cutIndex,cutIn,cutOut,ripple);
 next.Audio[cutIndex]=draft with{SourceMs=next.Audio[cutIndex].SourceMs};
 }
 catch(Exception ex){ImGui.TextWrapped(ex.Message.Replace("%","%%"));}
 if(next!=null){
 int Changed(IEnumerable<int> x,IEnumerable<int> y)=>x.Zip(y).Count(z=>z.First!=z.Second);
 Tint($"Set {Stamp(next.Length)}   /   Shifts {Changed(work.Moves.Select(x=>x.At),next.Moves.Select(x=>x.At))} movements, {Changed(work.Marks.Select(x=>x.At),next.Marks.Select(x=>x.At))} markers, {Changed(work.Speeds.Select(x=>x.At),next.Speeds.Select(x=>x.At))} speed keys",Amber);}
 ImGui.BeginDisabled(!found||cutOut-cutIn<Math.Min(100,c.Full));
 bool previewCut=StudioAction(audition!=null&&playing==audition?"Stop preview":"Preview cut");
 JoinRow(154);bool ending=StudioAction("Preview ending",154);
 if(previewCut||ending){
 if(!ending&&audition!=null&&playing==audition)StopCut();
 else try{audition=ClipMix(draft,f,-1);Begin(audition,true,ending?Math.Max(0,draft.Ms/1000d-Math.Max(5,cutFall+1)):0);score.Loop=false;feedback="";}
 catch(Exception e){feedback=e.Message;audition=null;}}
 ImGui.EndDisabled();JoinRow(132);ImGui.BeginDisabled(next==null||draft==c);
 if(StudioAction("Apply trim",132,true)&&next!=null){StopCut();ApplySet(next);head=work.Audio.Take(cutIndex).Sum(x=>x.Ms);windowStart=head;cutIndex=-1;}
 ImGui.EndDisabled();JoinRow(110);if(StudioAction("Cancel",110)){StopCut();cutIndex=-1;}
 if(feedback!="")ImGui.TextWrapped(feedback.Replace("%","%%"));
 }
 bool silentClock;
 long silentSince;
 // Without a decoder there is no audio position to sample. Anchor the playhead to monotonic time
 // and rebase it on resume so paused time is excluded.
 void StartSilence(int at){
#if SOUNDTRACK_LAB
 finishedDance=0;
#endif
 var old=output;var provider=score;output=null;score=null;playing=null;
 if(old!=null){try{old.Stop();}finally{DisposeAudio(old,provider);}}
 blocked=live;preview=hearing=silentClock=true;paused=false;
 audioStart=head=at;silentSince=Environment.TickCount64;feedback="";
 }
 void SilenceTick(long now){
 if(paused)return;
 head=(int)Math.Min(work.Length,audioStart+Math.Max(0L,now-silentSince));
 if(head<work.Length)return;
 var run=sequence;
 if(run?.Stage.Outfit is {} outfit)outfit.Completed=true;
#if SOUNDTRACK_LAB
 NoteFinish(run,true);
#endif
 EndSetAudio();
#if SOUNDTRACK_LAB
 feedback=run==null?"Preview complete.":run.Rehearsal?"Rehearsal complete.":"Set complete.";
#else
 feedback=run==null?"Preview complete.":run.Rehearsal?"Rehearsal complete.":"Set complete. Cancel the final dance in XIV.";
#endif
 }
 void PreviewSet(int at){
 EndSetAudio();int i=work.Locate(at,out var offset);
 if(i<0){if(at>=work.MusicEnd&&at<work.Length){Stop();StartSilence(at);}else head=work.Length;return;}
 var c=work.Audio[i];string path=Resolve(c.Song);
 if(path==null||!File.Exists(path)){feedback="Missing track. Restore the local copy.";return;}
 try{
 blocked=live;Begin(ClipMix(c,path),true,(at-offset)/1000d);
 score.Loop=false;hearing=true;head=at;audioStart=offset;feedback="";
 }catch(Exception e){feedback="Cannot preview. "+e.Message;}
 }
 // A decoder finishing may mean another song, a silent tail or the end of the entire performance.
 // Keep the running sequence across a normal song boundary.
 void AudioTick(){
 if(silentClock){SilenceTick(Environment.TickCount64);return;}
 if(output.PlaybackState==PlaybackState.Stopped){
 var error=StopReason()??(paused?"Playback device stopped while paused.":null);
 if(error!=null){EndSetAudio();feedback="Audio stopped. "+error;return;}
 int next=audioStart+playing.Length;var running=sequence;
 if(next>=work.Length&&running?.Stage.Outfit is {} outfit)outfit.Completed=true;
#if SOUNDTRACK_LAB
 if(next>=work.Length)NoteFinish(running,true);
#endif
 if(next==work.MusicEnd&&next<work.Length){StartSilence(next);return;}
 sequence=null;
 try{EndSetAudio();PreviewSet(next);}finally{if(!hearing)FinishOutfit(running);}
 if(hearing)sequence=running;else if(next>=work.Length&&running!=null)
#if SOUNDTRACK_LAB
 feedback=running.Rehearsal?"Rehearsal complete.":"Set complete.";
#else
 feedback=running.Rehearsal?"Rehearsal complete.":"Set complete. Cancel the final dance in XIV.";
#endif
 }else if(!paused)head=Math.Min(work.Length,audioStart+(int)(TimeNow()*1000));
 }
 static string Stamp(int t)=>$"{t/60000:00}:{t/1000%60:00}.{t%1000:000}";
 void AddClip(string f,int slot=-1){
 int duration=tags.TryGetValue(f,out var info)&&info.Ms>0?info.Ms:Sound.Length(f);
 var addition=new Clip(new SongRef(Guid.NewGuid(),Path.GetRelativePath(home,f)),duration);
 var a=work.Audio.ToList();a.Insert(slot<0?a.Count:slot,addition);ApplySet(work with{Audio=a.ToArray()});
 }
 readonly Dictionary<string,Peaks> shapes=new(StringComparer.OrdinalIgnoreCase);
 Task<Peaks> shapeJob;string pendingShape;
 readonly System.Threading.CancellationTokenSource shapeCancel=new();
 // Keep every waveform used by the current timeline, even for sets larger than the cache target.
 void TrimShapes(Routine source,int limit){
 if(shapes.Count<=limit)return;
 var active=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 if(source!=null)foreach(var clip in source.Audio)active.Add(Resolve(clip.Song));
 foreach(var key in shapes.Keys.Where(k=>!active.Contains(k)).Take(shapes.Count-limit).ToArray())shapes.Remove(key);
 }
 Peaks Shape(string file,Routine source=null){
 if(shapeJob?.IsCompleted==true){
 TrimShapes(source??work,31);
 shapes[pendingShape]=shapeJob.IsCompletedSuccessfully?shapeJob.Result:null;
 if(shapeJob.IsFaulted)_=shapeJob.Exception;shapeJob=null;
 }
 if(shapes.TryGetValue(file,out var found))return found;
 if(shapeJob==null){pendingShape=file;var token=shapeCancel.Token;shapeJob=Task.Run(()=>Peaks.Decode(file,token),token);}
 return null;
 }
 const uint Rose=0xff9fbf;
 Move faceDrag;
 int outfitDrag=-1,outfitGrab;
 int faceStart,faceGrab,facePreview;
 void MoveFace(Move m,int from,int to){
 int time=m.At+to;
 int index=Array.FindIndex(work.Moves,b=>time>=b.At&&time<b.At+b.Length);
 if(index<0){feedback="Drop the expression inside a movement.";return;}
 var target=work.Moves[index];int offset=time-target.At;
 if(target.Expressions.Any(c=>c.OffsetMs==offset)){feedback="An expression already starts here.";return;}
 var cue=m.Expressions.Single(c=>c.OffsetMs==from);
 var rest=m with{Expressions=m.Expressions.Where(c=>c.OffsetMs!=from).ToArray()};
 var moves=work.Moves.ToArray();
 moves[Array.IndexOf(moves,m)]=rest;
 moves[index]=moves[index].WithExpression(offset,cue.EmoteId);
 ApplySet(work with{Moves=moves},index,expressionsOnly:true);
 expressionOffset=offset;
 }
 bool cueConsent;
 // A shared file never grants permission. Import assigns a new local Set ID.
 // Read choices only when their controls are shown, never from a running plan.
 void RunConsent(string label,HashSet<Guid> saved,ref bool enabled){
 enabled=saved.Contains(work.Id);
 if(ImGui.Checkbox(label,ref enabled)){
 if(enabled)saved.Add(work.Id);else saved.Remove(work.Id);
 try{
 if(prefsLocked)throw new IOException();
 SavePrefs();
 }catch(Exception){message="Choice is temporary. Check this Set's sharing and cues after reloading Motif.";}
 }
 Explain("Motif remembers this choice for this Set on this PC. Uncheck to turn it off for future runs.");
 }
 void PoseSharingOption()=>RunConsent("Allow full pose sharing with all connected pairs",prefs.PoseSharingSets,ref compatConsent);
 StageCue cueDrag,cueOriginal;
 int cueGrab,cueAt;
 string cueText="";
 StageKind cueType;
 static readonly string[] CueNames=["Say","Yell","Shout","Custom emote (/em)","Game emote"];
 static uint CueColor(StageKind k)=>k switch{StageKind.Say=>Mint,StageKind.Yell=>Amber,StageKind.Shout=>Rose,StageKind.Custom=>Violet,_=>Cyan};
 void StageOptions(){
 OutfitOptions();
 if(work.Stage.Length==0){cueConsent=false;return;}
 RunConsent("Send chat and emote cues for this performance",prefs.ChatCueSets,ref cueConsent);
 Tint(cueConsent?"Cues enabled for this Set. Rehearsal only previews cues. Game emotes may interrupt a dance.":"Chat and emote cues are off. This run will skip "+work.Stage.Length+" scheduled cue(s).",Amber);
 if(Btn("Review cues ("+work.Stage.Length+")"))ImGui.OpenPopup("reviewCues");
 if(ImGui.BeginPopup("reviewCues")){
 try{foreach(var c in work.Stage)Tint(Stamp(c.At)+"  "+c.Line,CueColor(c.Kind));}
 finally{ImGui.EndPopup();}
 }
 }
 void EditCue(StageCue cue,int at){
 cueOriginal=cue;cueAt=at;cueText=cue?.Body??"";cueType=cue?.Kind??StageKind.Say;
 ImGui.OpenPopup("stageCue");
 }
 void SaveStage(StageCue original,StageCue next){
 var list=work.Stage.Where(c=>c!=original).ToList();
 if(next!=null)list.Add(next);
 var draft=work with{Stage=list.OrderBy(c=>c.At).ToArray()};
 if(!draft.Fits()){feedback="Place cues at least two seconds apart and before the end.";return;}
 ApplySet(draft);
 }
 void CueEditor(){
 if(!ImGui.BeginPopup("stageCue"))return;
 try{
 Tint(cueOriginal==null?"ADD CUE":"EDIT CUE",Mint);
 ImGui.SetNextItemWidth(180*s);ImGui.InputInt("Time (ms)",ref cueAt,0);
 ImGui.SetNextItemWidth(260*s);
 if(ImGui.BeginCombo("Channel",CueNames[(int)cueType])){
 foreach(var k in Enum.GetValues<StageKind>())if(ImGui.Selectable(CueNames[(int)k],cueType==k))cueType=k;
 ImGui.EndCombo();}
 bool game=cueType==StageKind.Emote;
 ImGui.SetNextItemWidth(340*s);
 ImGui.InputTextWithHint("##cueText",game?"Game emote command, e.g. /wave":"Enter text without a command",ref cueText,251);
 var next=new StageCue(cueAt,cueType,cueText.Trim());
 bool valid=next.Valid(work.Length)&&(!game||StageEmote(next.Body)!=null);
 if(game)Tint("Game emotes can interrupt dances. Use Expressions for faces.",Amber);
 if(!valid)Tint("Use one valid line before the end. No macros or placeholders.",Amber);
 else Tint(Fit(Stamp(cueAt)+"  "+next.Line,410*s),CueColor(cueType));
 bool room=!work.Stage.Any(c=>c!=cueOriginal&&Math.Abs((long)c.At-cueAt)<2000);
 if(!room)Tint("Leave two seconds between cues.",Amber);
 ImGui.BeginDisabled(!valid||!room);
 bool save=Btn(cueOriginal==null?"Add cue":"Save cue");
 ImGui.EndDisabled();
 if(save){SaveStage(cueOriginal,next);head=cueAt;ImGui.CloseCurrentPopup();}
 if(cueOriginal!=null){
 Same();if(Btn("Duplicate")){cueOriginal=null;cueAt=(int)Math.Min(int.MaxValue,(long)cueAt+2000);}
 else{Same();if(Btn("Delete")){SaveStage(cueOriginal,null);ImGui.CloseCurrentPopup();}}}
 Same();if(Btn("Cancel"))ImGui.CloseCurrentPopup();
 }finally{ImGui.EndPopup();}
 }
 // Store only timestamps. Resolve each selection against the current draft.
 int[] nearbyTimes=[];
 string nearbyLane;
 void SetTimeline(bool reviewOnly=false){
 float width=W-2*s;var p=ImGui.GetCursorScreenPos();var draw=ImGui.GetWindowDrawList();
 int span=Math.Max(1,(int)(work.Length/zoomSet));
 if(hearing&&(head<windowStart||head>=windowStart+span))windowStart=head;
 windowStart=Math.Clamp(windowStart,0,work.Length-span);
 float X(int t)=>p.X+width*((t-windowStart)/(float)span);
 // Expressions are optional. Keep the performance cue row available even on a new set.
 int faces=work.Moves.Any(m=>m.Expressions.Length>0)?38:0;
 bool showCueLane=work.Stage.Length>0||!prefs.HideEmptyCues;
 bool showOutfit=work.Wardrobe.Length>0||!prefs.HideEmptyWardrobe;
 int cueY=149+faces,extra=faces+(showOutfit?36:0)+(showCueLane?36:0);
 V P(int t,float y)=>new(X(t),p.Y+(y>=149?y+extra:y)*s);
 int At(float x)=>Math.Clamp(windowStart+(int)Math.Round((x-p.X)/width*span),0,work.Length);
  int Snap(int t)=>snapSet&&!ImGui.GetIO().KeyShift?work.Snap(t,(int)(span*9*s/width)):t; bool lane=speedEdit||work.Speeds.Length>0;int keyHit=-1;float height=lane?224:186;ImGui.InvisibleButton("##arrange",new V(width,(height+extra)*s));
 var mouse=ImGui.GetMousePos();
 float wheel=ImGui.GetIO().MouseWheel;
 timelineHover=ImGui.IsItemHovered();if(timelineHover&&wheel!=0&&!ImGui.IsMouseDown(ImGuiMouseButton.Left)){
 float fraction=Math.Clamp((mouse.X-p.X)/width,0,1);
 int anchor=At(mouse.X);
 zoomSet=Math.Clamp(zoomSet*MathF.Pow(1.25f,wheel),1f,32f);
 span=Math.Max(1,(int)(work.Length/zoomSet));
 windowStart=Math.Clamp(anchor-(int)Math.Round(fraction*span),0,work.Length-span);
 }
 int now=At(mouse.X);float y=(mouse.Y-p.Y)/s;
 bool hit=ImGui.IsItemClicked();
 if(!reviewOnly&&!hearing&&timelineHover&&y>=24&&y<95&&ImGui.IsMouseClicked(ImGuiMouseButton.Right)){
 int songIndex=work.Locate(now,out _);
 if(songIndex>=0){OpenCut(songIndex);return;}
 }
 if(!reviewOnly&&!hearing&&timelineHover&&y>=99&&y<149&&ImGui.IsMouseClicked(ImGuiMouseButton.Right)){
 int target=Array.FindIndex(work.Moves,b=>b.At<=now&&now<b.At+b.Length);
 if(target>=0){
 chosen=target;ImGui.OpenPopup("movementActions");
 }
 }
 if(!reviewOnly&&!hearing&&chosen>=0&&chosen<work.Moves.Length){
 bool trimRequested=false;
 if(ImGui.BeginPopup("movementActions")){
 try{
 var selected=work.Moves[chosen];
 Tint(Fit(DanceLabel(selected).Title,340*s),Mint);
 if(RangeBindings.ContainsKey(selected.Id))trimRequested=ImGui.Selectable("Trim dance");
 else Tint("Trim unavailable   /   No verified loop",Muted);
 if(ImGui.Selectable("Copy dance"))copiedMovement=selected;
 if(copiedMovement!=null&&ImGui.Selectable("Paste dance here (keep timing)"))ReplaceMove(SwapKeepingTime(selected,copiedMovement),true);
 if(ImGui.Selectable("Duplicate after block"))AddMovementBlock(selected with{At=selected.At+selected.Length});
 SwapPicker(selected);
 ImGui.Separator();
 if(ImGui.Selectable("Remove block"))RemoveMovement(chosen);
 }finally{ImGui.EndPopup();}
 }
 // Open at timeline scope after the context menu closes, independent of the inspector.
 if(trimRequested||ImGui.IsPopupOpen("timelineTrim")){
 var block=work.Moves[chosen];
 DanceTrimPopup(block,DanceEstimate(block),"timelineTrim",trimRequested);
 }
 }
 if(reviewOnly&&hit){EndSetAudio();head=Snap(now);hit=false;}
 bool onFaces=y>=149&&y<cueY;
 int outfitY=cueY+(showCueLane?36:0);
 bool onOutfit=showOutfit&&y>=outfitY&&y<outfitY+36;
 var changes=work.Wardrobe.GroupBy(x=>x.At).ToArray();
 // Only the marker owns a click. Labels leave nearby times available.
 bool Crowded(string lane,int at,IEnumerable<int> times){
 nearbyTimes=times.Where(t=>Math.Abs(X(t)-X(at))<=5*s).ToArray();
 if(nearbyTimes.Length<2)return false;
 nearbyLane=lane;ImGui.OpenPopup("nearbyCues");return true;
 }
 float MarkerReach(float room)=>Math.Clamp(room,3*s,6*s);
 float OutfitWidth(int i)=>Math.Max(0,Math.Min(160*s,(i+1<changes.Length?X(changes[i+1].Key):p.X+width)-X(changes[i].Key)-3*s));
 string OutfitLabel(int i)=>changes[i].Count()==1?changes[i].First().Label:changes[i].Count()+" items";

 if(reviewOnly)outfitDrag=-1;
 bool handlingOutfit=outfitDrag>=0;
 if(onOutfit&&timelineHover&&!reviewOnly&&work.Length>0){
 int i=Array.FindLastIndex(changes,g=>X(g.Key)<=mouse.X+2*s);
 var group=i>=0&&mouse.X-X(changes[i].Key)<=MarkerReach(OutfitWidth(i))?changes[i]:null;
 ImGui.SetTooltip(group==null?"Click to add a Wardrobe cue":(Stamp(group.Key)+"  "+string.Join(", ",group.Select(c=>c.Label))).Replace("%","%%"));
 if(hit){
 hit=false;EndSetAudio();head=group?.Key??Math.Clamp(Snap(now),0,work.Length-1);
 if(group==null)EditOutfit(null,head);
 else{outfitDrag=head;outfitGrab=now-head;handlingOutfit=true;}
 }}
 if(handlingOutfit){
 if(ImGui.IsMouseDragging(ImGuiMouseButton.Left)){
 head=Math.Clamp(Snap(now-outfitGrab),0,work.Length-1);
 ImGui.SetTooltip("Wardrobe at "+Stamp(head));}
 if(!ImGui.IsMouseDown(ImGuiMouseButton.Left)){
 int from=outfitDrag;outfitDrag=-1;
 if(onOutfit&&timelineHover){
 if(head==from){if(!Crowded("Wardrobe",from,changes.Select(g=>g.Key)))ImGui.OpenPopup("outfitGroup");}
 else{
 var next=work with{Wardrobe=work.Wardrobe.Select(c=>c.At==from?c with{At=head}:c).OrderBy(c=>c.At).ToArray()};
 if(next.Fits())ApplySet(next);
 else feedback="That Wardrobe change conflicts with an item here.";
 }
 }
 }
 }
 if(!reviewOnly&&ImGui.BeginPopup("outfitGroup")){
 OutfitCue edit=null;bool add=false;
 try{
 foreach(var c in work.Wardrobe.Where(c=>c.At==head))if(ImGui.Selectable(c.Label))edit=c;
 add=ImGui.Selectable("Add another item here");
 }finally{ImGui.EndPopup();}
 if(add||edit!=null)EditOutfit(edit,head);
 }
 bool onStage=showCueLane&&y>=cueY&&y<cueY+36;
 float ChipWidth(int i)=>Math.Max(0,Math.Min(155*s,(i+1<work.Stage.Length?X(work.Stage[i+1].At):p.X+width)-X(work.Stage[i].At)-3*s));
 string CueLabel(int i,float room)=>room>29*s?Fit(work.Stage[i].Line,room-7*s):"";
 bool handlingStage=cueDrag!=null;
 if(onStage&&timelineHover){
 int index=Array.FindLastIndex(work.Stage,c=>X(c.At)<=mouse.X+2*s);
 StageCue item=null;
 if(index>=0){
 float right=MarkerReach(ChipWidth(index));
 if(mouse.X-X(work.Stage[index].At)<=right)item=work.Stage[index];
 }
 if(!handlingStage&&(item!=null||!reviewOnly))ImGui.SetTooltip(item==null?"Click to add a performance cue":Stamp(item.At)+"  "+item.Line.Replace("%","%%"));
 if(hit&&!reviewOnly){
 hit=false;EndSetAudio();speedEdit=keyDragging=false;chosen=markIndex=markerGrab=audioGrab=-1;
 head=item?.At??Math.Clamp(Snap(now),0,work.Length-1);
 if(item==null)EditCue(null,head);
 else{cueDrag=item;cueGrab=now-head;handlingStage=true;}
 }}
 if(cueDrag!=null){
 if(reviewOnly||!work.Stage.Contains(cueDrag))cueDrag=null;
 else if(ImGui.IsMouseDragging(ImGuiMouseButton.Left))head=Math.Clamp(Snap(now-cueGrab),0,work.Length-1);
 if(cueDrag!=null&&ImGui.IsMouseDragging(ImGuiMouseButton.Left))ImGui.SetTooltip("Cue at "+Stamp(head));
 if(cueDrag!=null&&!ImGui.IsMouseDown(ImGuiMouseButton.Left)){
 var old=cueDrag;cueDrag=null;
 if(onStage&&timelineHover){if(head==old.At){if(!Crowded("Chat",head,work.Stage.Select(c=>c.At)))EditCue(old,head);}else SaveStage(old,old with{At=head});}
 }}

 if(y>=149)y-=extra;
 // Expressions belong to movements, but their labels and pointer targets share the lane.
 (int Index,int Time)[] Labels()=>work.Moves.SelectMany((block,index)=>block.Expressions.Where(c=>c.OffsetMs<block.Length).Select(c=>(Index:index,Time:block.At+c.OffsetMs))).OrderBy(c=>c.Time).ToArray();
 var beforeDrag=work.Moves;
 var labels=Labels();
 float LabelRoom(int i,int time)=>Math.Min(155*s,(i+1<labels.Length?X(labels[i+1].Time):p.X+width)-X(time)-3*s);
 bool openFace=false;
 if(onFaces&&!reviewOnly&&timelineHover){
 int nearest=Enumerable.Range(0,labels.Length).Where(k=>Math.Abs(X(labels[k].Time)-mouse.X)<=5*s).OrderBy(k=>Math.Abs(X(labels[k].Time)-mouse.X)).FirstOrDefault(-1);
 if(nearest<0){
 nearest=Array.FindLastIndex(labels,c=>c.Time<=now);
 if(nearest>=0&&mouse.X-X(labels[nearest].Time)>LabelRoom(nearest,labels[nearest].Time))nearest=-1;
 }
 int index=Array.FindIndex(work.Moves,b=>now>=b.At&&now<b.At+b.Length);
 bool marker=nearest>=0&&!ImGui.IsMouseClicked(ImGuiMouseButton.Right);
 if(marker)index=labels[nearest].Index;
 if(index>=0){
 var b=work.Moves[index];
 int offset=(marker?labels[nearest].Time:now)-b.At;
 ImGui.SetTooltip(marker?Stamp(b.At+offset)+"  "+GameLabel(b.Expressions.Single(c=>c.OffsetMs==offset).EmoteId).Replace("%","%%")+"   /   Drag to move":"Click to add an expression.");
 if(hit||ImGui.IsMouseClicked(ImGuiMouseButton.Right)){
 EndSetAudio();chosen=index;markIndex=audioGrab=-1;speedEdit=false;
 expressionOffset=hit?offset:now-b.At;head=b.At+expressionOffset;
 if(hit&&b.Expressions.Any(c=>c.OffsetMs==offset)){
 faceDrag=b;faceStart=facePreview=offset;faceGrab=now-head;
 }else openFace=true;
 }}
 hit=false;
 }
 bool handlingFace=faceDrag!=null;
 if(handlingFace){
 var b=faceDrag;
 if(reviewOnly||chosen<0||work.Moves[chosen]!=b)faceDrag=null;
 else{
 if(ImGui.IsMouseDragging(ImGuiMouseButton.Left)){
 facePreview=Math.Clamp(now-faceGrab,0,work.Length-1)-b.At;head=b.At+facePreview;
 ImGui.SetTooltip("Expression at "+Stamp(head));}
 if(!ImGui.IsMouseDown(ImGuiMouseButton.Left)){
 faceDrag=null;
 if(facePreview==faceStart)openFace=!Crowded("Expression",head,labels.Select(c=>c.Time));
 else MoveFace(b,faceStart,facePreview);
 }}
 }
 if(hit){speedEdit=keyDragging=false;EndSetAudio();ghost=null;chosen=markIndex=-1;markerGrab=-1;audioGrab=y>=24&&y<95?work.Locate(now,out _):-1;
 if(audioGrab>=0&&ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left)){OpenCut(audioGrab);return;} if(y>=99&&y<149){
 chosen=Array.FindIndex(work.Moves,m=>now>=m.At&&now<m.At+m.Length);
 if(chosen>=0){var m=work.Moves[chosen];grab=now-m.At;float leftGap=mouse.X-X(m.At),rightGap=X(m.At+m.Length)-mouse.X;dragKind=Math.Min(leftGap,rightGap)>=7*s?0:leftGap<rightGap?-1:1;}
 }
 if(y>=149&&y<186){
 markIndex=Array.FindIndex(work.Marks,m=>Math.Abs(X(m.At)-mouse.X)<6*s);
 if(markIndex<0)markIndex=Array.FindLastIndex(work.Marks,m=>{
 float x=X(m.At);if(x<p.X||x>p.X+width)return false;
 float w=Math.Min(width,ImGui.CalcTextSize(m.Name).X+18*s);
 float left=Math.Clamp(x,p.X,p.X+width-w);
 return mouse.X>=left&&mouse.X<=left+w;});
 if(markIndex>=0){markerName=work.Marks[markIndex].Name;markerDelta=now-work.Marks[markIndex].At;}}
 head=chosen>=0?work.Moves[chosen].At:markIndex>=0?work.Marks[markIndex].At:Snap(now); if(audioGrab>=0&&TrimTarget()!=audioGrab)head=now;
 }
 if(!handlingOutfit&&!handlingStage&&!handlingFace&&!reviewOnly&&ImGui.IsItemActive()&&ImGui.IsMouseDragging(ImGuiMouseButton.Left)){
 if(speedEdit&&speedIndex>=0){keyDragging=true;head=Math.Clamp(Snap(now-keyOffset),0,work.Length-1);}else if(audioGrab>=0)heldIndex=audioGrab;else if(markIndex>=0){markerGrab=markIndex;head=Math.Clamp(now-markerDelta,0,work.Length);}else if(chosen<0)head=Snap(now);
 else{
 int target=Snap(dragKind==0?now-grab:now);
 ghost=ResizeBlock(work,chosen,dragKind,target);
 reorderPreview=dragKind==0?ReorderDrag(work,chosen,now,target,ghost):null;
 if(reorderPreview!=null)ghost=reorderPreview[chosen];
 head=ghost.At;
 ImGui.SetTooltip(reorderPreview!=null?"Reorder dances   /   Start "+Stamp(head):"Duration  "+Stamp(ghost.Length)+"   /   Shift for free resize");
 }}
 if(ghost!=null&&!ImGui.IsMouseDown(ImGuiMouseButton.Left)){
 if(reorderPreview!=null){
 var ordered=reorderPreview.OrderBy(b=>b.At).ToArray();
 ApplySet(work with{Moves=ordered},Array.IndexOf(ordered,ghost));
 }else if(chosen>=0&&ghost!=work.Moves[chosen])ReplaceMove(ghost);
 ghost=null;reorderPreview=null;}
 draw.PushClipRect(p,p+new V(width,(height+extra)*s),true);
 try{
 draw.AddRectFilled(p,p+new V(width,(186+extra)*s),U(0x191825),7*s);
 int ticks=Math.Max(2,(int)(width/(105*s)));
 for(int k=0;k<=ticks;k++){int t=windowStart+(int)(span*(double)k/ticks);
 draw.AddLine(P(t,21),P(t,185),U(0x39364a),s);
 if(k<ticks)draw.AddText(P(t,1)+Pt(4,0),U(Muted),Stamp(t)[..^2]);}
 int start=0,trackIndex=-1,selectedTrack=TrimTarget();
 if(work.SilentMs>0&&work.MusicEnd<windowStart+span){
 int from=Math.Max(windowStart,work.MusicEnd);
 draw.AddRectFilled(P(from,25),P(windowStart+span,94),U(0x443427),4*s);
 draw.AddLine(P(from,25),P(from,150),U(Amber),2*s);
 if(X(windowStart+span)-X(from)>90*s)draw.AddText(P(from,49)+Pt(6,0),U(Amber),"No music");
 }
 foreach(var clip in work.Audio){
 bool activeTrack=++trackIndex==selectedTrack; int end=start+clip.Ms;int l=Math.Max(start,windowStart),r=Math.Min(end,windowStart+span);
 if(r>l){
 var file=Resolve(clip.Song);bool missing=file==null||!File.Exists(file);
 draw.AddRectFilled(P(l,25),P(r,94),U(missing?0x692f49u:activeTrack?0x23535au:0x193952u),5*s);
 var shape=missing||X(r)-X(l)<12*s?null:Shape(file);
 if(shape!=null)for(float x=X(l);x<X(r);x+=Math.Max(1,2*s)){
 float h=1+19*s*shape.Height((At(x)-start+clip.InMs)/1000f,(Math.Min(end,At(x+2*s))-start+clip.InMs)/1000f);
 draw.AddLine(new V(x,p.Y+71*s-h),new V(x,p.Y+71*s+h),U(0x76cfdf),s);}
 if(activeTrack){
 var edge=U(Mint);
 draw.AddLine(P(l,25),P(r,25),edge,2*s);draw.AddLine(P(l,94),P(r,94),edge,2*s);
 draw.AddLine(P(l,25),P(l,94),edge,2*s);draw.AddLine(P(r,25),P(r,94),edge,2*s);
 }
 if(X(r)-X(l)>40*s)draw.AddText(P(l,28)+Pt(6,0),U(activeTrack?Mint:White),Fit((activeTrack?"SELECTED   /   ":"")+(missing?"Missing track":Song(file)),X(r)-X(l)-12*s));
 }start=end;}
  if(work.Grid is {Valid:true} grid){
 int stride=1;
 double pixels=grid.Interval*width/span;
 if(pixels<9*s)stride=grid.Meter;
 while(pixels*stride<9*s&&stride<16777216)stride*=2;
 long first=(long)Math.Floor((windowStart-grid.Origin)/grid.Interval/stride)*stride;
 for(long b=first;b<first+10000L*stride;b+=stride){
 long tick=grid.Beat(b);if(tick>windowStart+span)break;if(tick<windowStart)continue;
 bool bar=b%grid.Meter==0;
 draw.AddLine(P((int)tick,48),P((int)tick,99),bar?0x9888ecc1u:0x40ffffffu,(bar?1.5f:1)*s);
 }}
 if(work.Moves.Length==0)draw.AddText(p+Pt(8,112),U(Muted),"Movement   /   Add a dance at the playhead");
 if(faces>0)draw.AddRectFilled(p+Pt(0,149),p+new V(width,185*s),U(0x312331),5*s);
 if(beforeDrag!=work.Moves)labels=Labels();
 var visibleMoves=ghost!=null&&reorderPreview!=null?reorderPreview:work.Moves;
 for(int i=0;i<work.Moves.Length;i++){
 var m=i==chosen&&ghost!=null?ghost:visibleMoves[i];int end=m.At+m.Length;
 if(end<=windowStart||m.At>=windowStart+span)continue;
 draw.AddRectFilled(P(m.At,100),P(end,145),U(i==chosen?0x825abcu:i%2==0?0x483670u:0x315569u),4*s);
 // The label can span movement boundaries.
 for(int f=0;f<m.Expressions.Length;f++){
 var face=m.Expressions[f];if(face.OffsetMs>=m.Length)continue;
 int t=m.At+face.OffsetMs;
 int label=Array.FindLastIndex(labels,c=>c.Time<=t);
 var a=new V(X(t),p.Y+167*s);
 float w=Math.Max(0,LabelRoom(label,t));
 draw.AddRectFilled(a-Pt(0,14),a+new V(w,14*s),U(0x693a55),5*s);
 draw.AddQuadFilled(a-Pt(0,6),a+Pt(5,0),a+Pt(0,6),a-Pt(5,0),U(Rose));
 if(w>34*s)draw.AddText(a+Pt(9,-10),RawU(CueInk(Rose)),Fit(GameLabel(face.EmoteId).Split(" #")[0],w-12*s));
 }
 if(faceDrag==m)draw.AddLine(new V(X(m.At+facePreview),p.Y+149*s),new V(X(m.At+facePreview),p.Y+185*s),U(Rose),3*s);
 if(i==chosen)draw.AddLine(P(m.At,100),P(end,100),U(Violet),3*s);
 draw.AddLine(P(end,106),P(end,139),U(Violet),3*s);
 int left=Math.Max(m.At,windowStart);float room=X(Math.Min(end,windowStart+span))-X(left)-14*s;
 float titleRoom=room;
 if(IsTrimmed(m)){
 // Keep a visible edge even when zoom or clipping leaves no room for text.
 float edge=Math.Min(4*s,room+14*s);
 draw.AddRectFilled(P(left,106),P(left,140)+new V(edge,0),RawU(Amber),edge*.5f);
 if(room>160*s){
 float badge=ImGui.CalcTextSize("Trimmed").X+12*s;
 titleRoom-=badge+6*s;
 var origin=P(left,102)+new V(7*s+room-badge,0);
 draw.AddRectFilled(origin,origin+new V(badge,20*s),RawU(Amber),4*s);
 draw.AddText(origin+Pt(6,0),RawU(Ink),"Trimmed");
 }
 if(timelineHover&&y>=99&&y<149&&now>=m.At&&now<end)ImGui.SetTooltip(TrimSummary(m.Range));
 }
 if(titleRoom>26*s)draw.AddText(P(left,room>160*s?101:112)+Pt(7,0),U(White),Fit((Fitted(m)?$"Fit {FitRate(m):0.#}%  ":m.Wait?"~ ":"")+DanceLabel(m).Title,titleRoom));
 if(room>160*s)draw.AddText(P(left,123)+Pt(7,0),U(White),Fit(Stamp(m.Length)+$"  /  {PreviewCurve().Value(m.At):0.#}%",room));
 }
 if(showCueLane)draw.AddRectFilled(p+Pt(0,cueY),p+new V(width,(cueY+34)*s),U(0x242438),4*s);
 if(showCueLane&&work.Stage.Length==0)draw.AddText(p+Pt(8,cueY+6),U(Muted),reviewOnly?"Cues":"Cues   /   Click to add chat or an emote");
 for(int i=0;i<work.Stage.Length;i++){
 var c=work.Stage[i];float w=ChipWidth(i);var a=new V(X(c.At),p.Y+(cueY+3)*s);
 if(a.X+w<p.X||a.X>p.X+width)continue;
 uint color=RawU(CueInk(CueColor(c.Kind)));
 draw.AddLine(a,a+Pt(0,27),color,3*s);
 if(w>29*s)draw.AddText(a+Pt(6,3),color,CueLabel(i,w));
 }
 if(showOutfit)draw.AddRectFilled(p+Pt(0,outfitY),p+new V(width,(outfitY+34)*s),U(0x2b2337),4*s);
 if(showOutfit&&changes.Length==0)draw.AddText(p+Pt(8,outfitY+6),U(Muted),reviewOnly?"Wardrobe":"Wardrobe   /   Click to change an outfit");
 for(int i=0;i<changes.Length;i++){
 var pos=new V(X(changes[i].Key),p.Y+(outfitY+3)*s);
 draw.AddLine(pos,pos+Pt(0,27),U(Violet),3*s);
 float room=OutfitWidth(i);
 if(room>29*s)draw.AddText(pos+Pt(6,3),RawU(CueInk(Violet)),Fit(OutfitLabel(i),room-7*s));
 }
 if(work.Marks.Length==0)draw.AddText(p+Pt(8,155+extra),U(Muted),"Markers");
 for(int i=0;i<work.Marks.Length;i++){
 var point=work.Marks[i];float mx=X(point.At);
 if(mx<p.X||mx>p.X+width)continue;
 draw.AddLine(P(point.At,23),P(point.At,183),U(0x36232a),5*s);
 draw.AddLine(P(point.At,23),P(point.At,183),U(Amber),2*s);
 float badge=Math.Min(width,ImGui.CalcTextSize(point.Name).X+18*s);
 float left=Math.Clamp(mx,p.X,p.X+width-badge);
 var corner=new V(left,p.Y+(151+extra)*s);
 draw.AddRectFilled(corner,corner+new V(badge,29*s),U(i==markIndex?0xffe6acu:Amber),4*s);
 draw.AddText(corner+Pt(9,5),U(0x281b12),Fit(point.Name,badge-15*s));
 draw.AddRectFilled(P(point.At,22)-Pt(5,0),P(point.At,29)+Pt(5,0),U(Amber),2*s);
 }
  if(lane){
 draw.AddRectFilled(p+Pt(0,186+extra),p+new V(width,(224+extra)*s),U(0x172936),4*s);
 if(work.Speeds.Length==0)draw.AddText(p+Pt(8,196),U(Cyan),"Speed   /   Click here to place a key");
 for(int j=0;j<work.Speeds.Length;j++){
 var key=work.Speeds[j];int t=keyDragging&&j==speedIndex?head:key.At;
 float x=X(t);
 if(key.RampMs>0){int e=t+Math.Min(key.RampMs,work.Length-t);if(j+1<work.Speeds.Length)e=Math.Min(e,work.Speeds[j+1].At);if(key.ResetNext)foreach(var move in work.Moves)if(move.At>t)e=Math.Min(e,move.At);if(e>t)draw.AddLine(P(t,221),P(e,221),U(Cyan),2*s);}
 if(x<p.X||x>p.X+width)continue;
 string tag=(key.Percent==0?"Freeze":key.Percent+"%")+(key.RampMs>0?" / ramp":"")+(key.ResetNext?" / reset":"");
 float wide=Math.Min(width,ImGui.CalcTextSize(tag).X+14*s);
 float left=Math.Clamp(x,p.X,p.X+width-wide);
 var point=new V(left,p.Y+(191+extra)*s);
 draw.AddRectFilled(point,point+new V(wide,27*s),U(speedEdit&&speedIndex==j?White:Cyan),4*s);
 draw.AddText(point+Pt(7,4),U(0x142432),tag);
 draw.AddLine(P(t,186),P(t,223),U(Cyan),2*s);
 // The vertical stroke can straddle the label edge after ImGui rounds pointer coordinates.
 if(timelineHover&&y>=186&&((mouse.X>=left&&mouse.X<=left+wide)||Math.Abs(mouse.X-x)<=Math.Max(1f,2*s))&&(keyHit<0||Math.Abs(mouse.X-x)<Math.Abs(mouse.X-X(work.Speeds[keyHit].At))))keyHit=j;
 }
 if(!reviewOnly&&timelineHover&&y>=186&&!keyDragging){var tip=keyHit>=0?KeyLabel(work.Speeds[keyHit]):Stamp(now)+" / "+PreviewCurve().Value(now).ToString("0.#")+"% / Click to add";ImGui.SetTooltip(tip.Replace("%"," percent"));}if(hit&&y>=186){EditSpeed(keyHit,Math.Min(work.Length-1,Snap(now)));keyOffset=now-head;}
 if(keyDragging&&ImGui.IsMouseReleased(ImGuiMouseButton.Left)){
 keyDragging=false;
 if(speedEdit&&speedIndex>=0&&Over(p,p+new V(width,(224+extra)*s)))SaveSpeed(work.Speeds[speedIndex] with{At=head});
 }
 }

 draw.AddLine(P(head,0),P(head,height-1),U(Mint),2*s); if(markerGrab>=0&&ImGui.IsMouseReleased(ImGuiMouseButton.Left))FinishMarker(now,Over(p,p+new V(width,(186+extra)*s)));if(Carrying&&Over(p,p+new V(width,(186+extra)*s))){
 if(heldDance!=null&&y>=99&&y<149){
 int at=Snap(now);
 draw.AddLine(P(at,99),P(at,145),U(Violet),4*s);
 if(ImGui.IsMouseReleased(ImGuiMouseButton.Left)){var m=heldDance;ReleaseItem();InsertMove(m.Id,m.Name,at,NextLength(m.Seconds),false,LoopMillis(m.Seconds),m.SourceKey);}
 }else if(heldDance==null&&y>=24&&y<95){
 int slot=0,boundary=0;
 foreach(var c in work.Audio){if(now<boundary+c.Ms/2)break;slot++;boundary+=c.Ms;}
 if(boundary>=windowStart&&boundary<=windowStart+span){
 float x=Math.Clamp(X(boundary),p.X+2*s,p.X+width-2*s);
 draw.AddLine(new V(x,p.Y+23*s),new V(x,p.Y+96*s),U(Violet),5*s);
 draw.AddRectFilled(new V(x-7*s,p.Y+21*s),new V(x+7*s,p.Y+28*s),U(Violet));
 if(ImGui.IsMouseReleased(ImGuiMouseButton.Left))DropTrack(slot);
 }else if(ImGui.IsMouseReleased(ImGuiMouseButton.Left))feedback="Zoom out to show a song boundary, or drop in Set order.";
 }
 }

 }finally{draw.PopClipRect();}
 if(ImGui.BeginPopup("nearbyCues")){
 OutfitCue outfit=null;StageCue chat=null;
 try{
 Tint("Choose a cue",Mint);
 foreach(int time in nearbyTimes){
 bool Pick(string name){
 string title=Stamp(time)+"   "+name;
 bool picked=ImGui.Selectable(Fit(title,390*s)+"###near"+time+"-"+name);
 Explain(title.Replace("%","%%"));return picked;
 }
 if(nearbyLane=="Wardrobe"){
 foreach(var c in work.Wardrobe.Where(c=>c.At==time))if(Pick(c.Label))outfit=c;
 }else if(nearbyLane=="Chat"){
 var c=work.Stage.First(c=>c.At==time);
 if(Pick(c.Line))chat=c;
 }else{
 int index=labels.First(c=>c.Time==time).Index;
 var block=work.Moves[index];int offset=time-block.At;
 if(Pick(GameLabel(block.Expressions.First(c=>c.OffsetMs==offset).EmoteId))){
 chosen=index;expressionOffset=offset;head=time;openFace=true;
 }
 }
 }
 }finally{ImGui.EndPopup();}
 if(outfit!=null)EditOutfit(outfit,head=outfit.At);
 if(chat!=null)EditCue(chat,head=chat.At);
 }
 if(!reviewOnly){CueEditor();OutfitEditor();}
 if(openFace)ImGui.OpenPopup("timelineFace");
 if(ImGui.BeginPopup("timelineFace")){
 try{if(chosen>=0)ExpressionControls(work.Moves[chosen]);}finally{ImGui.EndPopup();}
 }
 }
 const uint Amber=0xffc268;
 void Explain(string help){if(ImGui.IsItemHovered())ImGui.SetTooltip(help);}
 string linkFilter="";
 void RelinkBlock(Move m){
 if(StudioAction(string.IsNullOrEmpty(m.SourceKey)?"Link dance":"Relink",W/s)){linkFilter="";ImGui.OpenPopup("slotSource");}
 Explain("Choose a matching loop. Keeps the start and fits the new loop to available space.");
 if(!ImGui.BeginPopup("slotSource"))return;
 try{
 ImGui.SetNextItemWidth(360*s);
 ImGui.InputTextWithHint("##findSlot","Search "+Native(m.Id).Name,ref linkFilter,100);
 var compatible=LibraryItems().Where(x=>EffectiveId(x)==m.Id&&Bases(x,Native(m.Id)).Length>0).OrderBy(DisplayMovement);
 int i=0;
 foreach(var item in compatible){
 if(!MatchMovement(item,linkFilter))continue;
 if(i>=12){Tint("Search to narrow results.");break;}
 if(ImGui.Selectable(Fit(BeeLabel(item),380*s)+"###link"+i++,m.SourceKey==item.Key)){
 float loop=Measure(item.Source.File,links.GetValueOrDefault(item.Key)?.Seconds??0);
 if(loop<0){try{loop=Engine.Duration(item.Source.File);}catch{loop=0;}}
 ResizeSource(m with{Range=null,SourceKey=item.Key,Name=DisplayMovement(item),LoopMs=LoopMillis(loop)},LoopMillis(loop));
 ImGui.CloseCurrentPopup();break;
 }
 Explain((BeeLabel(item)+" / "+item.Source.Races).Replace("%","%%"));
 }
 if(i==0)Tint("No match. Check scan and hidden packs.");
 }finally{ImGui.EndPopup();}
 }

 // Only offer facial commands from the game's emote sheet. A saved ID is
 // checked against the same list before dispatch, never sent as chat text.
 static readonly HashSet<string> FaceCommands=["/smile","/beam","/fakesmile","/straightface","/grin","/smirk","/pout","/rightwink","/leftwink"];
 static bool Facial(GameEmote row)=>FaceCommands.Contains(row.Command);
 int expressionOffset;
 void ExpressionEditor(Move m){
 if(StudioAction($"Expressions ({m.Expressions.Length})",W/s)){
 expressionOffset=0;ImGui.OpenPopup("faces");}
 Explain("Add a facial expression at the start or partway through this dance. Expressions move with the block.");
 if(!ImGui.BeginPopup("faces"))return;
 try{ExpressionControls(m);}finally{ImGui.EndPopup();}
 }
 void ExpressionControls(Move m){
 Title("Expressions",1.2f);
 Tint("Time from dance start. Choose a face to add or replace a cue.");
 ImGui.SetNextItemWidth(160*s);ImGui.InputInt("Offset (ms)",ref expressionOffset,0);
 expressionOffset=Math.Clamp(expressionOffset,0,m.Length-1);
 if(StudioAction("At start"))expressionOffset=0;
 JoinRow(160);if(StudioAction("At playhead",160))expressionOffset=Math.Clamp(head-m.At,0,m.Length-1);
 Tint("Add at +"+Stamp(expressionOffset),Mint);
 int column=0;
 foreach(var face in Standards().Where(Facial)){
 if(column++%2==1)Same();
 if(StudioAction(face.Command,150)){ReplaceMove(m.WithExpression(expressionOffset,face.Id),expressionsOnly:true);return;}
 }
 ImGui.Separator();
 foreach(var cue in m.Expressions){
 Tint("+"+Stamp(cue.OffsetMs)+"   "+GameLabel(cue.EmoteId)+(cue.OffsetMs>=m.Length?"  (outside block)":""),Violet);
 Same();if(StudioAction("Remove##face"+cue.OffsetMs,110)){ReplaceMove(m with{Expressions=m.Expressions.Where(e=>e.OffsetMs!=cue.OffsetMs).ToArray()},expressionsOnly:true);return;}
 }
 }
 bool showRange=true,showSpeed,showTransition,showDetails;
 bool InspectorSection(string name,string value,ref bool open){
 if(StudioAction(name+"   /   "+value+(open?"   -":"   +")+"###section"+name,W/s))open=!open;
 return open;
 }
 void CommitStamp(Move m,int field,string text){
 // Minutes can exceed 59 for long sets. Bound before converting to milliseconds.
 var parts=text.Split(':');
 if(parts.Length!=2||!uint.TryParse(parts[0],out var min)||min>35790||
 !decimal.TryParse(parts[1],System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out var sec)||sec>=60){
 feedback="Use minutes:seconds.fff, for example 01:05.250.";return;}
 int value=(int)min*60000+(int)Math.Round(sec*1000);
 int length=field==1?value-m.At:value;
 if(field!=0&&length<100){feedback="Keep at least 100 ms of this dance.";return;}
 ReplaceMove(field==0?m with{At=value}:m with{Length=length,Timing=Fitted(m)?TimingMode.Fit:TimingMode.Fixed});
 }
 // Resolve the library identity at display time so saved routines retain their original labels.
 (string Title,string Variant) DanceLabel(Move m){
 if(!string.IsNullOrEmpty(m.SourceKey)&&ItemByKey(m.SourceKey) is {} item){
 string alias=links.GetValueOrDefault(item.Key)?.Alias;
 var option=item.Source.Option.Trim();
 // Numbered anthology options carry the individual dance title.
 var title=option.Length>5&&char.IsDigit(option[0])&&char.IsDigit(option[1])&&char.IsDigit(option[2])&&option[3]==' '?option[4..].Trim():item.Source.Name;
 return (string.IsNullOrWhiteSpace(alias)?title:alias,title==item.Source.Name?option:item.Source.Name);
 }
 // Older sets may only have a saved "pack / option / motion" label.
 var parts=m.Name.Split(" / ");
 return parts.Length==3?(parts[0].Trim(),parts[1].Trim()):(m.Name,"");
 }
 Move copiedMovement;
 string swapFind="";
 static Move SwapKeepingTime(Move old,Move source)=>old with{
 Id=source.Id,Name=source.Name,LoopMs=source.LoopMs,SourceKey=source.SourceKey,
 Range=null,Timing=TimingMode.Fixed
 };
 void SwapPicker(Move m,float width=0){
 if(width>0?StudioAction("Replace dance",width):Btn("Replace dance")){swapFind="";ImGui.OpenPopup("swapDance");}
 Explain("Keep start, duration and expressions. Reset animation range and use fixed timing.");
 if(!ImGui.BeginPopup("swapDance"))return;
 try{
 ImGui.SetNextItemWidth(350*s);
 ImGui.InputTextWithHint("##swap","Name, notes or emote",ref swapFind,160);
 int count=0;
 foreach(var item in BrowserItems()){
 if(!DanceMatch(item)||!MatchMovement(item,swapFind)||EffectiveId(item) is <=0 or >65535)continue;
 if(count>=12){Tint("Search to narrow results.");break;}
 var label=DisplayMovement(item);
 if(ImGui.Selectable(Fit(label,400*s)+"###swap"+count++)){
 var source=new Move(EffectiveId(item),label,0,m.Length,false,LoopMillis(QuickSeconds(item))){SourceKey=item.Key};
 ReplaceMove(SwapKeepingTime(m,source),true);
 ImGui.CloseCurrentPopup();break;
 }
 Explain(label.Replace("%","%%"));
 }
 if(count==0)Tint("No matching dances with an assigned emote.");
 }finally{ImGui.EndPopup();}
 }
 int DanceEstimate(Move m){
 int estimate=m.LoopMs;
 if(estimate==0&&!string.IsNullOrEmpty(m.SourceKey)&&scan==null){
 var item=ItemByKey(m.SourceKey);
 if(item!=null)estimate=LoopMillis(Measure(item.Source.File,links.GetValueOrDefault(item.Key)?.Seconds??0));
 }
 return estimate;
 }
 static bool IsTrimmed(Move m)=>m.Range is {} range&&(range.InMs!=0||range.OutMs!=m.LoopMs);
 static string TrimSummary(DanceRange range)=>$"Trimmed   /   {Stamp(range.InMs)} to {Stamp(range.OutMs)}";
 void InspectBlock(){
 var m=work.Moves[chosen];int estimate=DanceEstimate(m);
 Tint($"MOVEMENT   /   {chosen+1:00}",Violet);
 if(IsTrimmed(m)){
 string summary=TrimSummary(m.Range);
 JoinRow(ImGui.CalcTextSize(summary).X/s);Tint(summary,Amber);
 }
 var (title,variant)=DanceLabel(m);
 Title(Fit(title,W/1.15f),1.15f);Explain(m.Name.Replace("%","%%"));
 Tint(Fit(GameLabel(m.Id)+(variant==""?"":"   /   "+variant),W));
 float col=(W-2*ImGui.GetStyle().ItemSpacing.X)/3;
 void TimingCell(string title,int ms,int i){
 if(i>0)Same();
 ImGui.BeginGroup();Tint(title);ImGui.SetNextItemWidth(col);
 string value=Stamp(ms);
 if(ImGui.InputText("##stamp"+title,ref value,16,ImGuiInputTextFlags.EnterReturnsTrue|ImGuiInputTextFlags.AutoSelectAll)&&value!=Stamp(ms))CommitStamp(m,i,value);
 Explain("Enter minutes:seconds.fff and press Enter to apply.");
 ImGui.EndGroup();
 }
 TimingCell("Start",m.At,0);TimingCell("End",m.At+m.Length,1);TimingCell("Duration",m.Length,2);
 Gap(3);Tint("TIMING",Mint);TimingOptions(m,estimate);
 if(work.MusicEnd-m.At>=100&&m.At+m.Length>work.MusicEnd){
 if(StudioAction("End at music",W/s)){EndAtMusic(m);return;}
 Explain("Shorten this block to the soundtrack end using Fixed duration. Keeps the original loop and trim range.");
 }
 if(InspectorSection("Animation range",m.Range==null?"Full source":Stamp(m.Range.SpanMs),ref showRange)){
 if(RangeBindings.ContainsKey(m.Id))TrimDance(m,estimate);else Tint($"Emote {m.Id} has no verified character loop.",Amber);
 if(StudioAction("Edit timing",W/s)){editAt=m.At;editLength=m.Length;editLoop=estimate;ImGui.OpenPopup("timing");}
 Explain("Set the start and duration of this block in milliseconds.");
 if(ImGui.BeginPopup("timing")){
 try{
 ImGui.InputInt("Start (ms)",ref editAt);
 ImGui.InputInt("Duration (ms)",ref editLength);ImGui.InputInt("Loop (ms)",ref editLoop);Explain("Changing only the loop length fits an untrimmed block to one pass. Edit Duration to set your own length.");
 if(Btn("Apply timing")){
 var updated=m with{At=editAt,Length=editLength,Timing=editLength!=m.Length&&!Fitted(m)?TimingMode.Fixed:m.Timing,LoopMs=Math.Clamp(editLoop,0,3600000)};if(updated.LoopMs!=m.LoopMs&&m.Range==null&&editAt==m.At&&editLength==m.Length)ResizeSource(updated,updated.LoopMs);else ReplaceMove(updated);
 ImGui.CloseCurrentPopup();}
 }finally{ImGui.EndPopup();}}
 }
 Gap(4);Tint("PERFORMANCE",Mint);
 if(InspectorSection("Speed",$"{PreviewCurve().Value(m.At):0.#}%",ref showSpeed)){
 if(Fitted(m))Tint("Fit controls speed inside this dance.",Mint);
 else if(StudioAction("Edit starting speed",W/s)){EditSpeed(Array.FindIndex(work.Speeds,k=>k.At==m.At),m.At);return;}
 }
 ExpressionEditor(m);
 if(InspectorSection("Transitions",m.Wait?"Finish loop":"Immediate",ref showTransition)){
 bool wait=m.Wait;ImGui.PushStyleColor(ImGuiCol.FrameBg,Color(0x49405f));bool changed=ImGui.Checkbox("Finish loop",ref wait);ImGui.PopStyleColor();if(changed)ReplaceMove(m with{Wait=wait});
 Explain("Delay the next different dance to the estimated end of this loop. Check Loop (ms) in Edit timing.");
 }
 Gap(4);Tint("BLOCK ACTIONS",Mint);
 if(InspectorSection("Advanced","Emote "+m.Id,ref showDetails)){
 ImGui.TextWrapped(m.Name.Replace("%","%%"));
 if(Native(m.Id)!=null)RelinkBlock(m);
 }
 float half=(W-ImGui.GetStyle().ItemSpacing.X)/(2*s);
 bool paired=half>=158;
 float width=paired?half:W/s;
 SwapPicker(m,width);
 if(paired)Same();
 ImGui.BeginDisabled(copiedMovement==null);
 if(StudioAction("Paste over dance",width))ReplaceMove(SwapKeepingTime(m,copiedMovement),true);
 ImGui.EndDisabled();
  if(StudioAction("Copy block",width))InsertMove(m.Id,m.Name,m.At+m.Length,m.Length,m.Wait,estimate,m.SourceKey,m.Range,m.Timing);
 Explain("Place a copy immediately after this block, within the available space.");
 if(paired)Same();ImGui.PushStyleColor(ImGuiCol.Text,Color(0xffadb7));
 bool remove=ImGui.Button("Remove block",Pt(width,44));ImGui.PopStyleColor();
 if(remove)RemoveMovement(chosen);
 Explain("Remove this block from the timeline. Undo restores it.");
 }

 void RemoveMovement(int index){
 ApplySet(work with{Moves=work.Moves.Where((_,i)=>i!=index).ToArray()});
 }
 bool timelineHover;
 string TrackCredit(string path){
 if(path==null||!tags.TryGetValue(path,out var t))return "Reading metadata...";
 string credit=string.Join("   /   ",new[]{SongArtist(path),SongAlbum(path)}.Where(x=>!string.IsNullOrWhiteSpace(x)));
 return credit.Length>0?credit:Path.GetFileName(path);
 }
 bool TrackMatch(string path,string filter){
 string value=Song(path)+" "+TrackCredit(path)+" "+Path.GetFileName(path)+" "+SongDetails(path)?.Notes;
 return filter.Split(' ',StringSplitOptions.RemoveEmptyEntries).All(term=>value.Contains(term,StringComparison.OrdinalIgnoreCase));
 }
 int audioGrab=-1,markerGrab=-1,markerDelta;
 void FinishMarker(int now,bool over){
 if(markerGrab<0)return;
 if(over&&markerGrab<work.Marks.Length){
 var a=work.Marks.ToArray();int t=Math.Clamp(now-markerDelta,0,work.Length);
 if(a[markerGrab].At!=t&&!a.Any(v=>v.At==t)){
 a[markerGrab]=a[markerGrab] with{At=t};
 ApplySet(work with{Marks=a.OrderBy(v=>v.At).ToArray()});
 head=t;markIndex=Array.FindIndex(work.Marks,v=>v.At==t);
 }
 }
 markerGrab=-1;
 }

 bool rack,moveShelf;
 string heldFile,moveFilter="";
 MovementChoice heldDance;
 int heldIndex=-1;
 bool Carrying=>heldIndex>=0||heldFile!=null||heldDance!=null;
 void ReleaseItem(){markerGrab=audioGrab=-1;heldIndex=-1;heldFile=null;heldDance=null;}
 void DropTrack(int slot){
 try{
 slot=Math.Clamp(slot,0,work.Audio.Length);
 if(heldFile!=null)AddClip(heldFile,slot);
 else if(heldIndex>=0&&heldIndex<work.Audio.Length){
 var a=work.Audio.ToList();var clip=a[heldIndex];a.RemoveAt(heldIndex);
 if(slot>heldIndex)slot--;
 if(slot!=heldIndex){a.Insert(slot,clip);ApplySet(work with{Audio=a.ToArray()});}
 }
 }catch(Exception e){feedback=e.Message;}finally{ReleaseItem();}
 }
 bool Over(V a,V b){
 var m=ImGui.GetMousePos();return m.X>=a.X&&m.X<b.X&&m.Y>=a.Y&&m.Y<b.Y&&ImGui.IsRectVisible(a,b);
 }
 void EmptyLane(){
 var p=ImGui.GetCursorScreenPos();var size=new V(W,69*s);var d=ImGui.GetWindowDrawList();
 ImGui.InvisibleButton("##emptyAudio",size);
 bool hot=heldFile!=null&&Over(p,p+size);
 d.AddRectFilled(p,p+size,U(hot?0x523d79u:0x193952u),6*s);
 d.AddText(p+Pt(16,23),U(White),"Drop your first song here");
 if(hot&&ImGui.IsMouseReleased(ImGuiMouseButton.Left))DropTrack(0);
 }
 string MovementNote(string key)=>links.GetValueOrDefault(key??"")?.Notes??"";
 void NoteTip(string note,string caption,string heading="Movement notes"){
 ImGui.BeginTooltip();ImGui.PushTextWrapPos(420*s);
 ImGui.TextUnformatted(caption+"\n\n"+heading+"\n"+note);
 ImGui.PopTextWrapPos();ImGui.EndTooltip();
 }
 void RackRow(string f,int index,MovementChoice danceItem=null,string compact=null){
 bool order=index>=0;
 var p=ImGui.GetCursorScreenPos();float w=W,h=56*s;
 if(ImGui.IsRectVisible(new V(w,h))){
 float action=(order?112:65)*s;
 var d=ImGui.GetWindowDrawList();
 ImGui.InvisibleButton("##drag"+(order?"order"+index:f),new V(w-action,h));
 if(order&&!hearing&&ImGui.IsItemClicked(ImGuiMouseButton.Right))OpenCut(index);
 if(ImGui.IsItemActive()&&ImGui.IsMouseDragging(ImGuiMouseButton.Left)&&!Carrying){
 if(order)heldIndex=index;else if(danceItem!=null){if(danceItem.Seconds>=0)heldDance=danceItem;}else heldFile=f;
 }
 bool hover=ImGui.IsItemHovered();
 if(hover&&danceItem==null&&SongDetails(f)?.Notes is {Length:>0} songNote)NoteTip(songNote,Song(f),"Song notes");
 if(hover||order&&heldIndex==index)d.AddRectFilled(p,p+new V(w,h),U(0x393050),5*s);
 bool missing=f==null||!File.Exists(f);
 string title=danceItem!=null?(string.IsNullOrWhiteSpace(danceItem.Label)?danceItem.Name:danceItem.Label+" / "+danceItem.Name):(missing?"Missing track":Song(f));
 string detail=danceItem!=null?$"Emote {danceItem.Id}"+(danceItem.Category==""?"":"  /  "+danceItem.Category):missing?"Restore local file":TrackCredit(f);
 int ms=danceItem!=null?(int)(danceItem.Seconds*1000):order?work.Audio[index].Ms:f!=null&&tags.TryGetValue(f,out var tag)?tag.Ms:0;
 var note=MovementNote(danceItem?.SourceKey);
 if(note!="")detail="Notes  /  "+detail;
 if(hover&&!Carrying){
 if(note!="")NoteTip(note,title);else Explain((title+"  /  "+detail).Replace("%","%%"));
 }
 ImGui.SetCursorScreenPos(p+Pt(1,7));if(danceItem!=null)Cover(40*s,40*s,Seed(danceItem.Name));else Art(40*s,40*s,missing?null:f);
 float space=w-action-53*s;
 d.AddText(p+Pt(48,6),U(White),Fit((order?$"{index+1:00}  ":"")+(compact??title),space));
 d.AddText(p+Pt(48,29),U(Muted),Fit((danceItem!=null?LoopText(danceItem.Seconds)+"  /  ":ms>0?Clock(ms/1000f)+"  ":"")+detail,space));
 ImGui.SetCursorScreenPos(p+new V(w-action,12*s));
 if(order){
 if(Btn("Trim##cut"+index))OpenCut(index);Same();if(Btn("x##rm"+index))ApplySet(work with{Audio=work.Audio.Where((_,i)=>i!=index).ToArray()});
 Explain("Remove this track from the set.");
 }else if(Btn("+ Add##"+f)){
 if(danceItem?.Seconds<0)feedback="Reading the loop. Try again shortly.";else if(danceItem!=null)AddFromLibrary(danceItem.Id,danceItem.Name,NextLength(danceItem.Seconds),LoopMillis(danceItem.Seconds),danceItem.SourceKey);
 else{heldFile=f;DropTrack(work.Audio.Length);}
 }
 }
 ImGui.SetCursorScreenPos(p);ImGui.Dummy(new V(w,h));
 }
 void RackList(bool order){
 var p=ImGui.GetCursorScreenPos();float h=ImGui.GetContentRegionAvail().Y,w=W;
 var top=new V(p.X,p.Y+ImGui.GetScrollY());var bottom=top+new V(w,h-ImGui.GetScrollY());
 float pitch=56*s+ImGui.GetStyle().ItemSpacing.Y;
 var original=work;
 if(order){
 for(int i=0;i<original.Audio.Length&&original==work;i++)RackRow(Resolve(original.Audio[i].Song),i);
 if(original.Audio.Length==0)Tint("Drop a song here");
 }else if(mapShelf){
 if(Btn(standardRack?"Mod packs":"Standard emotes")){standardRack=!standardRack;resetMovementScroll=true;}if(standardRack){GameRack();return;}if(Btn("Manage movements")){picked=null;GoToMappings();return;}if(W>110*s)Same();if(Btn("Collapse")){ActiveShelf.All(false);shelfRows=null;ImGui.SetScrollY(0);}
 if(scan!=null){Tint("Scanning...");return;}
 MovementShelf(); }else if(moveShelf){

 int n=0;foreach(var m in mixes.Where(m=>m.Id>0&&!m.Disabled&&(m.Name+" "+m.Label+" Emote "+m.Id).Contains(moveFilter,StringComparison.OrdinalIgnoreCase))){
 ImGui.PushID(n++);RackRow(m.Audio,-1,new MovementChoice(m.Id,m.Name,m.Label,m.Duration));ImGui.PopID();}
 if(n==0)Tint("No saved performances found.");
 }else{
 int n=0;foreach(var f in tracks){if(trackFilter!=""&&!TrackMatch(f,trackFilter))continue;RackRow(f,-1);n++;}
 if(n==0)Tint(tracks.Length==0?"Import music in Music library.":"No matching songs.");
 }
 var mouse=ImGui.GetMousePos();
 if(!Carrying||!Over(top,bottom)||!ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))return;
 if(mouse.Y<top.Y+20*s)ImGui.SetScrollY(Math.Max(0,ImGui.GetScrollY()-7*s));
 else if(mouse.Y>bottom.Y-20*s)ImGui.SetScrollY(ImGui.GetScrollY()+7*s);
 if(!order||heldDance!=null)return;
 int slot=Math.Clamp((int)Math.Floor((mouse.Y-p.Y)/pitch+.5f),0,work.Audio.Length);
 var line=p+new V(0,slot*pitch);
 ImGui.GetWindowDrawList().AddLine(line,line+new V(w,0),U(Violet),4*s);
 if(ImGui.IsMouseReleased(ImGuiMouseButton.Left))DropTrack(slot);
 }
 void RackBody(){
 if(!Guided||guideStep!=0){if(Btn("Songs"))moveShelf=mapShelf=false;Same();if(Btn("Dance mods")){mapShelf=true;moveShelf=false;}Same();if(Btn("Performances")){moveShelf=true;mapShelf=false;}Same();}
 ImGui.SetNextItemWidth(W*.48f);
 if(mapShelf)MovementSearch("##mappedFind","Search movements",ref mappingFilter);else if(moveShelf)MovementSearch("##danceFind","Search performances",ref moveFilter);
 else ImGui.InputTextWithHint("##findSongs","Title, artist, album or file",ref trackFilter,160);FocusItem("songSearch");
 Same();if(Guided&&guideStep==0){ImGui.BeginDisabled(work.Length==0);if(Btn("Next"))SetStage(1);ImGui.EndDisabled();}else if(Btn("Done")){rack=false;ReleaseItem();}
 float col=(W-12*s)*.5f;
 if(mapShelf){ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,Pt(1,1));if(standardRack)Tint("STANDARD EMOTES",Mint);else{SetAnimationToggle();Same();FileSwitch();}ImGui.PopStyleVar();}else Tint(moveShelf?"SAVED PERFORMANCES":"MUSIC LIBRARY",Violet);ImGui.SameLine(ImGui.GetStyle().WindowPadding.X+col+10*s);Tint($"SET ORDER    {work.Audio.Length} tracks   /   {Clock(work.Length/1000f)}",Mint);
 float height=Math.Clamp(ImGui.GetContentRegionAvail().Y-32*s,155*s,400*s);
 Box(mapShelf?"mappedMoves":moveShelf?"rackMoves":"rackMusic",col,height,()=>RackList(false),0x1e1c2b,true);Same();
 Box("rackOrder",0,height,()=>RackList(true),0x1e1c2b,true);
 Tint((moveShelf||mapShelf)?"Drag to the movement lane. Only the emote is added. Set audio stays unchanged.":"Drag to the audio lane or set order. Markers and movements keep their times.");
 if(Carrying){
 if(ImGui.IsMouseReleased(ImGuiMouseButton.Left)||!ImGui.IsMouseDown(ImGuiMouseButton.Left))ReleaseItem();
 else ImGui.SetTooltip(heldDance!=null?"Drop on the movement lane":"Drop on the audio lane or in set order");
 }
 }
 sealed record MovementLink(int Id,string Alias,float Seconds,bool Star,string Source="",bool MarkedDance=false){public string Notes{get;init;}="";}
 sealed record GameEmote(int Id,string Name,string Category,string Command){
 public bool Matches(string term)=>term==""||Has(Name,term)||Has(Category,term)||Has(Command,term)||Has("Emote "+Id,term);
 }
 static GameEmote[] StandardRows(IEnumerable<EmoteRow> rows){
 var result=new List<GameEmote>();
 foreach(var e in rows){
 string name=e.Name.ToString().Trim();
 if(e.RowId==0||e.RowId>65535||name.Length==0)continue;
 string category=e.EmoteCategory.RowId!=0&&e.EmoteCategory.IsValid?e.EmoteCategory.Value.Name.ToString():"";
 string command=e.TextCommand.RowId!=0&&e.TextCommand.IsValid?e.TextCommand.Value.Command.ToString():"";
 result.Add(new((int)e.RowId,name,category==""?"Other":category,command));
 }
 return result.OrderBy(v=>v.Category).ThenBy(v=>v.Name).ThenBy(v=>v.Id).ToArray();
 }
 GameEmote[] standard;
 Dictionary<int,GameEmote> standardIndex;
 bool standardLibrary,standardRack,standardQuick,allFiles;
 string standardFind="",standardCategory="";
 GameEmote[] Standards(){
 if(standard==null){
 standard=sheets==null?[]:StandardRows(EmoteList());
 standardIndex=standard.ToDictionary(v=>v.Id);}
 return standard;
 }
 string GameLabel(int id){
 if(id<=0)return "Needs ID";
 Standards();return standardIndex.TryGetValue(id,out var e)?e.Name+" #"+id:"Emote "+id;
 }
 void StandardPage(bool wizard=false){
 var rows=Standards();
 if(!wizard)ImGui.TextWrapped("Game emotes use your active Penumbra replacements. Add one in a set under + Movement or Music. Availability depends on your character and location.");
 ImGui.SetNextItemWidth(W*.55f);ImGui.InputTextWithHint("##gameFind","Name, command, category or ID",ref standardFind,120);
 Same();ImGui.SetNextItemWidth(-1);
 if(ImGui.BeginCombo("##emoteGroup",standardCategory==""?"All categories":standardCategory)){
 if(ImGui.Selectable("All categories"))standardCategory="";
 foreach(var category in rows.Select(e=>e.Category).Distinct())if(ImGui.Selectable(category,standardCategory==category))standardCategory=category;
 ImGui.EndCombo();}
 if(wizard)ImGui.BeginChild("gameWizard",Pt(0,175),true);string groupName=null;int count=0;
 foreach(var e in rows){
 if(standardCategory!=""&&e.Category!=standardCategory||!e.Matches(standardFind))continue;
 if(groupName!=e.Category){groupName=e.Category;Gap();Tint(groupName,Mint);ImGui.Separator();}
 count++;
 if(wizard){if(ImGui.Selectable($"{e.Name}   {e.Command}   /   {e.Id}###pick{e.Id}",dance!=null&&id==e.Id))PickStandard(e);}else{Text(e.Name);Same();Tint($"{e.Command}    /    ID {e.Id}");}
 }
 if(count==0)Tint("No matching game emotes.");if(wizard)ImGui.EndChild();
 }
 void GameRack(){
 var list=Standards().Where(e=>e.Matches(mappingFilter)).ToArray();
 if(previousMoveFilter!=mappingFilter||resetMovementScroll){ImGui.SetScrollY(0);resetMovementScroll=false;previousMoveFilter=mappingFilter;shelfRows=null;}
 var top=ImGui.GetCursorScreenPos();float pitch=56*s+ImGui.GetStyle().ItemSpacing.Y;
 int first=Math.Max(0,(int)(ImGui.GetScrollY()/pitch)-2);
 for(int i=first;i<Math.Min(list.Length,first+5+(int)(ImGui.GetWindowHeight()/pitch));i++){
 var e=list[i];ImGui.SetCursorScreenPos(top+new V(0,i*pitch));ImGui.PushID(e.Id);
 try{RackRow(null,-1,new MovementChoice(e.Id,e.Name,Category:e.Category));}finally{ImGui.PopID();}
 }
 if(list.Length==0)Tint("No matching game emotes.");else{ImGui.SetCursorScreenPos(top);ImGui.Dummy(new V(W,list.Length*pitch));}
 }
 List<LibraryItem> simpleItems;
 Dictionary<string,LibraryItem> byKey;
 readonly Dictionary<string,int[]> motionCache=new(StringComparer.OrdinalIgnoreCase);
 List<LibraryItem> BrowserItems(){
 var rows=LibraryItems();if(allFiles)return rows;
 if(simpleItems!=null)return simpleItems;
 var options=new Dictionary<(string,string,string,int,string),LibraryItem>();
 var keep=new HashSet<string>();
 foreach(var item in rows){
 var d=item.Source;int id=EffectiveId(item);var saved=links.GetValueOrDefault(item.Key);
 if(id<=0||saved!=null){keep.Add(item.Key);continue;}
 var names=d.Motion.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
 string motion=names.FirstOrDefault(x=>x.EndsWith("_loop"))??names.FirstOrDefault()??"";
 string baseName=motion.EndsWith("_start")?motion[..^6]:motion.EndsWith("_loop")?motion[..^5]:motion;
 var key=(item.PackKey,d.Group,d.Option,id,baseName);
 if(!options.TryGetValue(key,out var prior)||motion.EndsWith("_loop")&&!prior.Source.Motion.Contains("_loop"))options[key]=item;
 }
 foreach(var item in options.Values)keep.Add(item.Key);
 return simpleItems=rows.Where(x=>keep.Contains(x.Key)).ToList();
 }
 void FileSwitch(){
 if(ImGui.Checkbox("Show file variants",ref allFiles)){matches=null;lines=null;available=null;shelfRows=null;scrollTop=resetMovementScroll=true;}
 Explain("Show separate race and intro files. The compact list favors loops. Saved mappings stay visible.");
 }
 LibraryItem ItemByKey(string key){
 if(byKey==null){byKey=new();foreach(var item in LibraryItems())byKey.TryAdd(item.Key,item);}
 return byKey.GetValueOrDefault(key);
 }
 // Use the original block centers throughout a drag so the preview cannot
 // oscillate as neighbors move. Mirror rightward drags to share the same math.
 static Move[] ReorderDrag(Routine r,int index,int pointer,int target,Move snapped){
 var moving=r.Moves[index];int total=r.Length;
 int desired=Math.Clamp(target,0,total-moving.Length);
 if(desired==snapped.At)return null; // The entire dance already fits.
 bool right=desired>moving.At;
 int Start(Move b)=>right?total-b.At-b.Length:b.At;
 Move Place(Move b,int start)=>b with{At=right?total-start-b.Length:start};
 int cursor=right?total-pointer:pointer;
 int lower=0,upper=Start(moving);
 var crossed=new List<int>();
 for(int i=0;i<r.Moves.Length;i++){
 var b=r.Moves[i];int pos=Start(b);
 if(pos>=Start(moving))continue;
 if(cursor>pos+b.Length/2){lower=Math.Max(lower,pos+b.Length);continue;}
 crossed.Add(i);upper-=b.Length;
 }
 if(crossed.Count==0)return null;
 // The original end of the moving dance bounds the entire affected range.
 // Consume available gaps before pushing any other block.
 var preview=r.Moves.ToArray();
 int at=Math.Clamp(right?total-desired-moving.Length:desired,lower,upper);
 preview[index]=Place(moving,at);
 int end=at+moving.Length;
 foreach(int i in crossed.OrderBy(i=>Start(r.Moves[i]))){
 var b=r.Moves[i];int start=Math.Max(end,Start(b));
 preview[i]=Place(b,start);end=start+b.Length;
 }
 return preview;
 }
 static Move ResizeBlock(Routine r,int index,int edge,int t){
 var m=r.Moves[index];int end=m.At+m.Length,lo=0,hi=r.Length;
 foreach(var other in r.Moves){
 if(other.At<m.At)lo=Math.Max(lo,other.At+other.Length);
 if(other.At>m.At)hi=Math.Min(hi,other.At);
 }
 if(edge<0){int start=Math.Clamp(t,lo,end-100);return m with{At=start,Length=end-start,Timing=Fitted(m)?TimingMode.Fit:TimingMode.Fixed};}
 if(edge>0)return m with{Length=Math.Clamp(t,m.At+100,hi)-m.At,Timing=Fitted(m)?TimingMode.Fit:TimingMode.Fixed};
 // Keep clear drops anywhere. For collisions, walk back toward the original
 // position until the entire dance fits, including across tightly packed blocks.
 int at=Math.Clamp(t,0,r.Length-m.Length);
 bool movingLeft=at<m.At;
 foreach(var block in r.Moves.OrderBy(b=>movingLeft?b.At:-b.At)){
 if(block.At==m.At||at>=block.At+block.Length||at+m.Length<=block.At)continue;
 at=movingLeft?block.At+block.Length:block.At-m.Length;
 }
 return m with{At=at};
 }
 void ResizeSource(Move next,int length){
 if(length<100){ReplaceMove(next with{Timing=TimingMode.Fixed});return;}
 if(work.Speeds.Length>0||speedRipple||!work.Moves.Any(x=>x.At>next.At)){ReplaceMove(next with{Timing=TimingMode.Full});return;}
 var resized=ResizeBlock(work,chosen,1,(int)Math.Min(int.MaxValue,(long)next.At+length));
 ReplaceMove(next with{Length=resized.Length,Timing=resized.Length==length?TimingMode.Full:TimingMode.Fixed});
 if(feedback==""&&resized.Length!=length)feedback="Block fitted to available space. The next movement and music are unchanged.";
 }

 sealed record LibraryItem(string Key,Dance Source,string Search,string PackKey);
 sealed record MovementChoice(int Id,string Name,string Label="",float Seconds=0,string Lookup="",string Category="",string Pap="",string SourceKey="");
 Dictionary<string,MovementLink> links=new();
 string linkPath="",linkError="",libQuery="",aliasText="",movementNotes="",libraryNotice="",mappingFilter="";
 bool favoritesOnly,mappedOnly,showOther,mapShelf,returnToSet;
 int mapId;
 float loopTime;
 LibraryItem picked;
 List<LibraryItem> library;
 LibraryItem[] matches;
 int libraryMin;
 bool unmappedOnly,showMoreFilters;
 (string,bool,bool,bool,int,bool) lastQuery;
 static Dictionary<string,MovementLink> ParseLinks(string text){
 var data=JsonSerializer.Deserialize<Dictionary<string,MovementLink>>(text);
 if(data==null||data.Values.Any(v=>v==null||v.Id<0||v.Id>65535||v.Alias==null||!float.IsFinite(v.Seconds)||v.Seconds<0))throw new IOException("Invalid movement data.");
 return data;
 }
 void LoadLinks(){
 linkPath=Path.Combine(Path.GetDirectoryName(home),"movements.json");
 try{
 links=movementFile.Load(linkPath,ParseLinks,new Dictionary<string,MovementLink>(),linkError!="");
 linkError="";
 }catch(Exception e){linkError="Movement data locked. "+e.Message;}
 }
 // Commit the file before swapping the in-memory table. Invalidate all picker caches together
 // so a new dance mark appears in both the set editor and performance wizard.
 bool WriteLink(string key,MovementLink value){
 if(linkError!="")return false;
 var data=new Dictionary<string,MovementLink>(links);
 if(value==null)data.Remove(key);else data[key]=value;
 try{
 movementFile.Save(linkPath,data,ParseLinks);
 links=data;cached=null;RefreshChoices();return true;
 }catch(Exception e){libraryNotice="Unable to save. "+e.Message;return false;}
 }
 string MovementKey(Pack p,Dance d)=>JsonSerializer.Serialize(new[]{p.Key,d.Group,d.Option,d.Motion,Path.GetRelativePath(Path.GetFullPath(p.Key,Path.GetFullPath(scanningRoot??(string.IsNullOrWhiteSpace(root)?".":root))),Path.GetFullPath(d.File))});
 static string MovementName(Dance d)=>d.Name+" / "+d.Option+" / "+d.Motion;
 void InvalidateLibrary(){ClearLab();RefreshChoices();library=null;matches=null;picked=null;libraryNotice="";}
 List<LibraryItem> LibraryItems(){
 if(library!=null)return library;
 library=new();
 foreach(var p in packs){
 if(p.Hidden||p.Error!=""||prefs.Hidden.Contains(p.Key,StringComparer.OrdinalIgnoreCase))continue;
 foreach(var d in p.Items){
 if(Management.Excluded(prefs.Exclusions,p.Key,d))continue;
 library.Add(new(MovementKey(p,d),d,MovementName(d)+" "+d.Group+" "+d.Races+" "+p.Key,p.Key));
 }}
 return library;
 }
 string DisplayMovement(LibraryItem item)=>links.TryGetValue(item.Key,out var link)&&link.Alias!=""?link.Alias:MovementName(item.Source);
 bool MatchMovement(LibraryItem item,string query){
 if(query=="")return true;
 var v=links.GetValueOrDefault(item.Key);
 return Has(item.Search,query)||v!=null&&(Has(v.Alias,query)||Has(v.Notes??"",query))||EffectiveId(item)>0&&(Has(GameLabel(EffectiveId(item)),query)||Has("Emote "+EffectiveId(item),query));
 }
 LibraryItem[] FilterLibrary(){
 var query=(libQuery,showOther,favoritesOnly,mappedOnly,libraryMin,unmappedOnly);
 if(matches!=null&&lastQuery==query)return matches;
 if(lastQuery!=query){searchTree.All(true);scrollTop=true;}lastQuery=query;
 matches=BrowserItems().Where(x=>(showOther||DanceMatch(x))&&(!favoritesOnly||links.GetValueOrDefault(x.Key)?.Star==true)&&(!mappedOnly||EffectiveId(x)>0)&&(!unmappedOnly||EffectiveId(x)<=0)&&(libraryMin==0||QuickSeconds(x)>=libraryMin)&&MatchMovement(x,libQuery)).ToArray();
 return matches;
 }
 Dictionary<string,int> autoIds;
 Dictionary<string,int> performanceIds;
 // Build once per library revision. Zero means two active performances disagree.
 // Preserve exact name comparisons and never use this to break an ambiguous game match.
 int PriorPerformanceId(string name){
 if(performanceIds==null){
 performanceIds=new(StringComparer.Ordinal);
 foreach(var mix in mixes){
 if(mix.Disabled||mix.Id is <1 or >65535||mix.Name==null)continue;
 if(!performanceIds.TryGetValue(mix.Name,out var previous))performanceIds[mix.Name]=mix.Id;
 else if(previous!=mix.Id)performanceIds[mix.Name]=0;
 }}
 return performanceIds.GetValueOrDefault(name);
 }
 MovementChoice[] available;
 string previousMoveFilter,quickFind="";
 void RefreshChoices(){eligibilityDue=0;performanceIds=null;simpleItems=null;byKey=null;autoIds=null;available=null;shelfRows=null;matches=null;lines=null;}
 // A saved positive ID wins. Only infer an ID from unambiguous candidates. Guessing among several
 // could trigger the wrong live emote.
 int EffectiveId(string key,Dance d){
 if(links.TryGetValue(key,out var v)&&v.Id>0)return v.Id;
 if(autoIds==null)autoIds=new();
 if(autoIds.TryGetValue(key,out var result))return result;
 var game=Candidates(d);
 if(game.Length==1)result=game[0];
 else if(game.Length==0)result=PriorPerformanceId(MovementName(d));
 autoIds[key]=result;return result;
 }
 int EffectiveId(LibraryItem item)=>EffectiveId(item.Key,item.Source);
 bool allSetAnimations,resetMovementScroll;
 void FilterSetAnimations(bool showAll){
 allSetAnimations=showAll;available=null;shelfRows=null;resetMovementScroll=true;
 }
 void SetAnimationToggle(){
 bool value=allSetAnimations;
 if(ImGui.Checkbox("All animations",ref value))FilterSetAnimations(value);
 Explain("Show every identified animation, including non-dances. Hidden packs, groups and options stay hidden.");
 }
 HashSet<int> danceIds;
 bool IsDanceId(int number){
 if(number<=0)return false;
 if(danceIds==null){
 danceIds=Hosts.Select(h=>(int)h.Id).Append(216).Append(149).Append(103).Append(187).Append(188).Concat(CheerHosts.Select(h=>(int)h.Id)).ToHashSet();
 try{foreach(var row in Standards()){
 if(row.Command.Equals("/hum",StringComparison.OrdinalIgnoreCase)||row.Name.Equals("Hum",StringComparison.OrdinalIgnoreCase)||
 row.Command.Equals("/dance",StringComparison.OrdinalIgnoreCase)||Has(row.Name,"dance")||Has(row.Category,"dance"))danceIds.Add(row.Id);
 }}catch{danceIds=null;return false;}
 }
 return danceIds.Contains(number);
 }
 static bool HumMotion(string motion)=>motion.Split(',',StringSplitOptions.TrimEntries).Any(x=>x.Equals("hum",StringComparison.OrdinalIgnoreCase)||x.StartsWith("hum_",StringComparison.OrdinalIgnoreCase)||x.Equals("humming",StringComparison.OrdinalIgnoreCase)||x.StartsWith("humming_",StringComparison.OrdinalIgnoreCase));
 // Visibility and assignment are separate. Marking a movement cannot grant an emote ID or
 // override a hidden pack. Set pickers still require a usable assignment.
 // Hum is a shared slot. Only suppress explicit idle/pose labels without dance evidence.
 static readonly System.Text.RegularExpressions.Regex IdleLabel=new(@"(?i)(?<!\p{L})(?:idles?|poses?)(?!\p{L})",System.Text.RegularExpressions.RegexOptions.CultureInvariant);
 static readonly System.Text.RegularExpressions.Regex DanceEvidence=new(@"(?i)(?<!\p{L})danc(?:e|ing)",System.Text.RegularExpressions.RegexOptions.CultureInvariant);
 bool DanceMatch(string key,Dance source){
 if(links.GetValueOrDefault(key)?.MarkedDance==true)return true;
 var labels=$"{source.Name} {source.Group} {source.Option}";
 if(IdleLabel.IsMatch(labels)&&!DanceEvidence.IsMatch(labels+" "+source.Motion))return false;
 return source.Likely||IsDanceId(EffectiveId(key,source))||HumMotion(source.Motion);
 }
 bool DanceMatch(LibraryItem item)=>DanceMatch(item.Key,item.Source);
 bool InSetBrowser(LibraryItem x)=>(allSetAnimations||DanceMatch(x))&&EffectiveId(x)>0;

 MovementChoice[] Choices(){
 if(available!=null)return available;
 var source=BrowserItems().Where(InSetBrowser)
 .OrderByDescending(x=>links.GetValueOrDefault(x.Key)?.Star==true)
 .ThenByDescending(x=>links.GetValueOrDefault(x.Key)?.Id>0)
 .ThenByDescending(x=>DanceMatch(x)).ThenBy(DisplayMovement,StringComparer.OrdinalIgnoreCase);
 return available=source.Select(x=>new MovementChoice(EffectiveId(x),DisplayMovement(x),"",links.GetValueOrDefault(x.Key)?.Seconds??0,x.Search,x.Source.Group,x.Source.File,x.Key)).ToArray();
 }
 static bool Accept(MovementChoice m,string term)=>term==""||Has(m.Name,term)||Has(m.Lookup,term)||Has("Emote "+m.Id,term);
 readonly Expansion shelfOpen=new(),shelfSearch=new(){Default=true};
 List<TreeLine> shelfRows;
 Expansion ActiveShelf=>mappingFilter==""?shelfOpen:shelfSearch;
 List<TreeLine> ShelfRows(){
 if(previousMoveFilter!=mappingFilter){previousMoveFilter=mappingFilter;shelfSearch.All(true);shelfRows=null;}
 if(shelfRows==null){
 var items=BrowserItems().Where(x=>InSetBrowser(x)&&MatchMovement(x,mappingFilter))
 .OrderByDescending(x=>links.GetValueOrDefault(x.Key)?.Star==true).ThenByDescending(x=>DanceMatch(x)).ToArray();
 shelfRows=BuildTree(items,ActiveShelf);
 }
 return shelfRows;
 }
 void MovementShelf(){
 if(previousMoveFilter!=mappingFilter||resetMovementScroll){ImGui.SetScrollY(0);resetMovementScroll=false;}
 var rows=ShelfRows();var p=ImGui.GetCursorScreenPos();float width=W;
 float step=56*s+ImGui.GetStyle().ItemSpacing.Y;
 int start=Math.Max(0,(int)(ImGui.GetScrollY()/step)-2);
 int stop=Math.Min(rows.Count,start+5+(int)(ImGui.GetWindowHeight()/step));
 for(int i=start;i<stop;i++){
 var row=rows[i];var item=row.Item;
 float inset=row.Depth*11*s;
 ImGui.SetCursorScreenPos(p+new V(inset,i*step));ImGui.PushID(i);
 try{
 if(item==null){
 string suffix="  ("+row.Total+")";
 float room=width-inset;
 ImGui.PushStyleVar(ImGuiStyleVar.ButtonTextAlign,new V(.03f,.5f));
 bool toggle=ImGui.Button((row.Open?"-  ":"+  ")+Fit(row.Name,room-44*s-ImGui.CalcTextSize(suffix).X)+suffix+"###shelf",new V(room,47*s));
 ImGui.PopStyleVar();
 if(toggle){ActiveShelf.Toggle(row.Path);shelfRows=null;}
 Explain((row.Name+" / "+row.Total+" movements").Replace("%","%%"));
 }else{
 var d=item.Source;var link=links.GetValueOrDefault(item.Key);
 string label=link?.Alias;
 if(string.IsNullOrWhiteSpace(label)&&row.Depth>0)label=d.Option+" / "+d.Motion;
 var choice=new MovementChoice(EffectiveId(item),DisplayMovement(item),"",Measure(d.File,link?.Seconds??0),item.Search,d.Group,d.File,item.Key);
 RackRow(null,-1,choice,label);
 }
 }finally{ImGui.PopID();}
 }
 if(rows.Count>0){ImGui.SetCursorScreenPos(p);ImGui.Dummy(new V(width,step*rows.Count));}
 else ImGui.TextWrapped(!allSetAnimations?"No dance matches. Try All animations.":mappingFilter!=""?"No matches. Try a name or emote ID.":"No emotes detected. Open Manage movements to capture an ID.");
 }
 void QuickMovements(){if(Btn(standardQuick?"Mod packs":"Standard emotes"))standardQuick=!standardQuick;if(!standardQuick){Same();SetAnimationToggle();Same();FileSwitch();}
 ImGui.SetNextItemWidth(365*s);ImGui.InputTextWithHint("##quickMove","Search movements or emote IDs",ref quickFind,120);
 int n=0;
 if(standardQuick){foreach(var e in Standards()){if(!e.Matches(quickFind))continue;if(++n>24){Tint("Search to narrow results.");break;}if(ImGui.Selectable($"{e.Name}   /   {e.Id}   {e.Command}###game{e.Id}")){AddFromLibrary(e.Id,e.Name,NextLength(0));break;}}return;}foreach(var m in Choices()){
 if(!Accept(m,quickFind))continue;
 if(++n>30){Tint("Search to narrow results or use the Music tab.");break;}
 var sec=Measure(m.Pap,m.Seconds);if(sec<0){Tint(Fit(m.Name,265*s)+" / Reading loop...");continue;}if(ImGui.Selectable(Fit(m.Name,265*s)+"  /  "+m.Id+"  /  "+LoopText(sec)+"###quick"+n)){AddFromLibrary(m.Id,m.Name,NextLength(sec),LoopMillis(sec),m.SourceKey);break;}
 if(ImGui.IsItemHovered()&&MovementNote(m.SourceKey) is {Length:>0} note)NoteTip(note,m.Name);
 }
 }

 float detectedLoop;
 bool markDance;
 void PickMovement(LibraryItem item){
 picked=item;var v=links.GetValueOrDefault(item.Key);movementNotes=v?.Notes??"";aliasText=v?.Alias??"";mapId=v?.Id??0;loopTime=v?.Seconds??0;libraryNotice="";
 markDance=v?.MarkedDance==true;
 detectedLoop=item.Source.Seconds;
 if(detectedLoop<=0)try{detectedLoop=Engine.Duration(item.Source.File);}catch{detectedLoop=0;}
 if(!float.IsFinite(detectedLoop)||detectedLoop<0||detectedLoop>3600)detectedLoop=0;
 if(loopTime<=0)loopTime=detectedLoop;
 if(!float.IsFinite(loopTime)||loopTime<0||loopTime>3600)loopTime=0;
 origin=v?.Source is "Manual" or "Captured" or "Suggested"?v.Source:"Saved";if(mapId==0){SuggestMapping(item.Source);origin=mapId>0?"Suggested":"Unmapped";if(mapId>0)libraryNotice="";}
 }
 readonly IDataManager sheets;
 Dictionary<string,HashSet<int>> gameMotions;
 string lookupNotice="";
 static Dictionary<string,HashSet<int>> MotionIndex(IEnumerable<EmoteRow> sheet){
 var map=new Dictionary<string,HashSet<int>>(StringComparer.OrdinalIgnoreCase);
 foreach(var emote in sheet){
 if(emote.RowId==0||emote.RowId>65535)continue;
 foreach(var reference in emote.ActionTimeline){
 if(reference.RowId==0||!reference.IsValid)continue;
 var key=reference.Value.Key.ToString().Replace('\\','/');
 if(!key.StartsWith("emote/",StringComparison.OrdinalIgnoreCase)&&!key.StartsWith("emote_sp/",StringComparison.OrdinalIgnoreCase))continue;
 var motion=Path.GetFileNameWithoutExtension(key);
 if(string.IsNullOrWhiteSpace(motion))continue;
 if(!map.TryGetValue(motion,out var ids))map[motion]=ids=new();
 ids.Add((int)emote.RowId);
 }}
 return map;
 }
 int[] Candidates(Dance d){
 if(gameMotions==null){
 try{gameMotions=sheets==null?new():MotionIndex(MotionList());}
 catch{gameMotions=new();lookupNotice="Game lookup unavailable. Capture the emote or enter its ID.";}
 }
 if(d.Motion.Split(',',StringSplitOptions.TrimEntries).Contains("sp05_loop",StringComparer.OrdinalIgnoreCase)&&d.Paths.Any(k=>k.EndsWith(LoopSuffix(Songbird),StringComparison.OrdinalIgnoreCase)&&SlotPath(k)))return [Songbird.Id];
 if(motionCache.TryGetValue(d.Motion,out var prior))return prior;return motionCache[d.Motion]=d.Motion.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
 .Where(gameMotions.ContainsKey).SelectMany(key=>gameMotions[key]).Distinct().OrderBy(i=>i).ToArray();
 }
 void SuggestMapping(Dance d){
 var game=Candidates(d);
 var prior=mixes.Where(m=>!m.Disabled&&m.Name==MovementName(d)&&m.Id>0&&m.Id<=65535).Select(m=>m.Id);
 var ids=game.Length>0?game:prior.Distinct().OrderBy(i=>i).ToArray();
 if(ids.Length==1){
 mapId=ids[0];libraryNotice=game.Length==1?"Suggested by XIV animation data. Verify the ID before saving.":"Suggested from a Performance. Verify the ID before saving.";
 }else if(ids.Length>1)libraryNotice="Multiple possible IDs ("+string.Join(", ",ids.Take(6))+"). Capture the active emote to confirm.";
 else libraryNotice=lookupNotice==""?"No matching ID. Capture the emote or enter it manually.":lookupNotice;
 }
 bool SaveMapping(){
 if(picked==null||mapId<0||(mapId==0&&origin!="Unmapped")||mapId>65535||!float.IsFinite(loopTime)||loopTime<0||loopTime>3600){libraryNotice="Enter an emote ID from 1 to 65535 and loop seconds from 0 to 3600.";return false;}
 bool ok=WriteLink(picked.Key,new(mapId,aliasText.Trim(),loopTime,links.GetValueOrDefault(picked.Key)?.Star==true,origin,markDance){Notes=movementNotes.Trim()});
 if(ok)libraryNotice=mapId==0?"Saved. Assign an emote to use this movement in a set.":"Changes saved. Existing blocks keep their IDs.";
 return ok;
 }
 void GoToMappings(){
 returnToSet=true;Go(11);
 }
 static string MenuTip(int n)=>n switch{
 13=>"Credits, version and third-party licenses.",12=>"Listen to a private set or broadcast demo audio.",6=>"Find recent performances, music and shortcuts.",
 3=>"Pair one animation with a song that follows its playback.",
 11=>"Browse detected movements and correct emote IDs if needed.",
 4=>"Import and organize local music, or listen in Free Play.",
 8=>"Queue songs and change dances freely while the music plays.",
 10=>"Arrange music and dances. Rehearse locally or perform timed emotes in game.",
 9=>"Experimental movement tests, sync diagnostics and restoration tools.",
 5=>"Choose your mods folder, rescan, or restore hidden animations and music.",
 _=>"Create a performance, playlist or Motif Set."};
 sealed record TreeLine(Exclusion Path,string Name,int Depth,int Total,int Mapped,LibraryItem Item,bool Open);
 sealed class Expansion{
 public bool Default;
 readonly HashSet<Exclusion> flips=new();
 public bool Has(Exclusion key)=>Default!=flips.Contains(key);
 public void Toggle(Exclusion key){if(!flips.Add(key))flips.Remove(key);}
 public void All(bool value){Default=value;flips.Clear();}
 }
 readonly Expansion normalTree=new(),searchTree=new(){Default=true};
 Expansion Branches=>libQuery!=""||favoritesOnly||mappedOnly||unmappedOnly||libraryMin>0?searchTree:normalTree;
 LibraryItem[] renderedList;
 List<TreeLine> lines;
 bool scrollTop;
 string origin="Unmapped";
 void HideBranch(Exclusion key){
 if(key.Group==null)prefs.Hidden.Add(key.Pack);else prefs.Exclusions.Add(key);
 try{SavePrefs();}catch{if(key.Group==null)prefs.Hidden.Remove(key.Pack);else prefs.Exclusions.Remove(key);throw;}
 cached=null;InvalidateLibrary();Reset();
 
 libraryNotice="Hidden from browsing. Restore in Settings.";
 }
 List<TreeLine> TreeRows(){
 var rows=FilterLibrary();
 if(rows==renderedList&&lines!=null)return lines;
 renderedList=rows;return lines=BuildTree(rows,Branches); } List<TreeLine> BuildTree(LibraryItem[] rows,Expansion expansion){var lines=new List<TreeLine>();
 void Branch(LibraryItem[] group,Exclusion path,string name,int depth){
 bool leaf=group.Length==1;
 bool open=!leaf&&expansion.Has(path);
 lines.Add(new(path,name,depth,group.Length,group.Count(v=>links.GetValueOrDefault(v.Key)?.Id>0),leaf?group[0]:null,open));
 if(!open)return;
 if(path.Group==null){
 foreach(var g in group.GroupBy(v=>v.Source.Group).OrderBy(g=>g.Key))
 Branch(g.ToArray(),new(path.Pack,g.Key),g.Key,depth+1);
 }else if(path.Option==null){
 foreach(var o in group.GroupBy(v=>v.Source.Option).OrderBy(g=>g.Key))
 Branch(o.ToArray(),new(path.Pack,path.Group,o.Key),o.Key,depth+1);
 }else foreach(var v in group)lines.Add(new(path,v.Source.Motion+"  "+v.Source.Races,depth+1,1,links.GetValueOrDefault(v.Key)?.Id>0?1:0,v,false));
 }
 foreach(var packGroup in rows.GroupBy(v=>v.PackKey).OrderByDescending(g=>g.Any(x=>links.GetValueOrDefault(x.Key)?.Star==true)).ThenBy(g=>g.First().Source.Name))
 Branch(packGroup.ToArray(),new(packGroup.Key),packGroup.First().Source.Name,0);
 return lines;
 }
 void DrawBranches(){
 var rows=TreeRows();
 if(scrollTop){ImGui.SetScrollY(0);scrollTop=false;}
 if(rows.Count==0){Tint("Clear filters or enable All animations to see more.");return;}
 float pitch=44*s,w=W;var top=ImGui.GetCursorScreenPos();
 int first=Math.Max(0,(int)(ImGui.GetScrollY()/pitch)-1);
 int end=Math.Min(rows.Count,first+4+(int)(ImGui.GetWindowHeight()/pitch));
 for(int i=first;i<end;i++){
 var row=rows[i];var item=row.Item;float indent=row.Depth*18*s;
 var p=top+new V(indent,i*pitch);
 ImGui.SetCursorScreenPos(p);ImGui.PushID(i);
 try{
 var v=item==null?null:links.GetValueOrDefault(item.Key);
 string name=row.Name;
 if(item!=null){
 if(row.Path.Group==null&&item.Source.Option!="Base")name+=" / "+item.Source.Option;
 if(row.Path.Group!=null&&row.Path.Option==null)name+=" / "+item.Source.Option;
 if(v?.Alias.Length>0)name=v.Alias+" / "+name;
 var duration=QuickSeconds(item);
 name=(v?.Star==true?"* ":"")+(item.Source.OtherAudio||item.Source.Music.Length>0?"[Audio] ":"")+(duration>0?Clock(duration)+"   ":"")+(EffectiveId(item)>0?GameLabel(EffectiveId(item)):"Needs emote")+"   /   "+name;if(allFiles&&row.Depth<3)name+="  "+item.Source.Races;
 }
 string progress=$"{row.Total} movements";float labelW=w-indent-(item==null?ImGui.CalcTextSize(progress).X+110*s:232*s);
 if(item==null){
 ImGui.PushStyleVar(ImGuiStyleVar.ButtonTextAlign,new V(.04f,.5f));
 if(ImGui.Button((row.Open?"-  ":"+  ")+Fit(name,labelW-48*s)+"###branch",new V(labelW,35*s))){Branches.Toggle(row.Path);lines=null;}
 ImGui.PopStyleVar();Explain((name+"  /  "+row.Path.Pack).Replace("%","%%"));
 Same();Tint(progress,Muted);
 }else{
 if(ImGui.Selectable(Fit(name,labelW-4*s)+"###leaf",false,ImGuiSelectableFlags.None,new V(labelW,32*s)))PickMovement(item);
 if(ImGui.IsItemClicked(ImGuiMouseButton.Right))ImGui.OpenPopup("previewDance");
 if(ImGui.BeginPopup("previewDance")){
 try{
 var id=EffectiveId(item);
 Tint(Fit(DisplayMovement(item),340*s),Mint);
 Text("Uses the active mod. Others can see this emote.");
 Text("Bundled sounds may play. Move to stop.");
 bool ready=id is >0 and <=65535&&HostUnlocked((ushort)id)&&!PerformanceBusy&&playing==null&&LaunchIdle(live);
 if(!ready)Tint("Requires an unlocked emote and idle character.",Amber);
 ImGui.BeginDisabled(!ready);
 bool play=Btn("Perform in game");
 ImGui.EndDisabled();
 if(play&&ready){libraryNotice=PreviewDance((ushort)id)?"Requested "+GameLabel(id):"XIV declined the emote. Stand idle and try again.";ImGui.CloseCurrentPopup();}
 }finally{ImGui.EndPopup();}
 }
 Explain((item.Search+"  /  "+(EffectiveId(item)>0?"Emote "+EffectiveId(item)+" - ready for Sets":"No unique match. Capture an emote to use in Sets.")).Replace("%","%%"));
 Same();if(Btn(v?.Star==true?"Fav *":"Fav"))WriteLink(item.Key,(v??new(0,"",0,false)) with{Star=v?.Star!=true});
 Same();if(Btn(EffectiveId(item)>0?"Edit":"Set ID"))PickMovement(item);
 }
 ImGui.SetCursorScreenPos(top+new V(w-80*s,i*pitch));
 if(Btn("Hide"))ImGui.OpenPopup("hideScope");
 Explain("Hide from browsing only. Restore anytime in Settings.");
 if(ImGui.BeginPopup("hideScope")){
 try{
 var d=item?.Source;
 void Choice(string label,Exclusion path){
 if(ImGui.Selectable(label)){HideBranch(path);ImGui.CloseCurrentPopup();}
 }
 Tint("Hide from browsing",Violet);
 if(d!=null||row.Path.Option!=null)Choice("Option - "+Fit(d?.Option??row.Path.Option,300*s),new(row.Path.Pack,d?.Group??row.Path.Group,d?.Option??row.Path.Option));
 if(d!=null||row.Path.Group!=null)Choice("Group - "+Fit(d?.Group??row.Path.Group,300*s),new(row.Path.Pack,d?.Group??row.Path.Group));
 Choice("Pack - "+Fit(row.Path.Pack,300*s),new(row.Path.Pack));
 Tint("Saved mappings and Sets stay intact.");
 }finally{ImGui.EndPopup();}}
 }finally{ImGui.PopID();}
 }
 ImGui.SetCursorScreenPos(top);ImGui.Dummy(new V(w,rows.Count*pitch));
 }
 void MappingSteps(){
 var item=picked;var d=item.Source;var current=links.GetValueOrDefault(item.Key);
 if(Btn("< Back to Movement Library")){picked=null;libraryNotice="";return;}
 Gap(4);
 Box("movementSummary",0,110*s,()=>{
 Tint(mapId is >0 and <=65535?"EMOTE ASSIGNED":"NEEDS EMOTE",mapId is >0 and <=65535?Mint:Amber);
 Title(Fit(string.IsNullOrWhiteSpace(aliasText)?d.Name:aliasText,W/1.2f),1.18f);
 Tint(Fit(d.Group+"   /   "+d.Option,W));
 Tint(Fit(GameLabel(mapId)+"   /   "+(loopTime>0?$"{loopTime:0.###} seconds":"Duration unknown"),W),Violet);
 },0x302941);
 Gap(4);Accent("Movement details");
 Text("Display name");ImGui.SetNextItemWidth(Math.Min(W,490*s));ImGui.InputTextWithHint("##alias",d.Name,ref aliasText,96);
 Text("Movement notes");
 ImGui.InputTextMultiline("##movementNotes",ref movementNotes,2048,new V(W,ImGui.GetTextLineHeightWithSpacing()*3.6f));
 Tint("Hover over this movement in Motif Sets to read your notes.");
 Text("Loop duration in seconds");ImGui.SetNextItemWidth(125*s);ImGui.InputFloat("##loopSeconds",ref loopTime,0,0,"%.3f");
 Same();if(Btn("Use detected duration"))loopTime=detectedLoop;
 Explain("Use 0 for an unknown duration.");
 ImGui.Checkbox("Mark as dance",ref markDance);
 ImGui.TextWrapped("Keep this option in dance lists even if its mod uses another kind of emote.");
 Gap();ImGui.Separator();Accent("Emote assignment");
 Tint(GameLabel(mapId),Mint);
 ImGui.TextWrapped("To change the assignment, perform the emote in XIV and capture it here.");
 ImGui.BeginDisabled(live<=0);
 if(Btn(live>0?$"Capture emote {live}###detectMap":"Capture emote###detectMap")){mapId=live;origin="Captured";libraryNotice="";}
 ImGui.EndDisabled();
 Same();if(Btn("Use automatic ID")){mapId=0;SuggestMapping(d);origin=mapId>0?"Suggested":"Unmapped";}
 if(mapId>0&&links.Any(k=>k.Key!=item.Key&&k.Value.Id==mapId))ImGui.TextWrapped("Another saved movement uses this emote. Use Emote Replacements in Run set to switch between mods.");
 if(ImGui.CollapsingHeader("Advanced details")){
 ImGui.SetNextItemWidth(130*s);if(ImGui.InputInt("Emote ID",ref mapId)){origin="Manual";libraryNotice="";}
 Text("Source   /   "+origin);
 foreach(var line in new[]{"Pack   /   "+item.PackKey,"Animation   /   "+d.Motion,"File   /   "+Path.GetFileName(d.File),"Race IDs   /   "+d.Races}.Concat(d.Paths??[]))ImGui.TextWrapped(line.Replace("%","%%"));
 }
 Gap();ImGui.Separator();
 if(libraryNotice!="")ImGui.TextWrapped(libraryNotice.Replace("%","%%"));
 if(linkError!="")ImGui.TextWrapped(linkError.Replace("%","%%"));
 ImGui.BeginDisabled(linkError!="");
 if(MainButton("Save changes"))SaveMapping();
 ImGui.EndDisabled();
 Same();if(Btn("Cancel")){picked=null;libraryNotice="";return;}
 if(W>380*s)Same();
 if(Btn("Reset to defaults")){markDance=false;aliasText="";loopTime=detectedLoop;mapId=0;SuggestMapping(d);origin=mapId>0?"Suggested":"Unmapped";libraryNotice="Defaults previewed. Save changes to apply.";}
 if(current?.Id>0&&current.Seconds>=.25f&&Btn("Create performance")){Reset();edit=null;dance=d;id=current.Id;seconds=current.Seconds;Go(0);}
 }

 void RecentSetDances(){
 if(!ImGui.CollapsingHeader("Dances from recently saved sets"))return;
 int count=0;
 foreach(var key in catalog.Sets.Reverse().SelectMany(x=>x.Moves).Select(x=>x.SourceKey).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct()){
 var item=ItemByKey(key);
 if(item==null)continue;
 if(ImGui.Selectable(Fit(DisplayMovement(item),W-12*s)+"###recentDance"+count)){PickMovement(item);return;}
 if(++count==6)break;
 }
 if(count==0)Tint("Save a set with linked movements to see them here.");
 }
 void MovementPage(){
 if(picked!=null){MappingSteps();return;}
 Title("Movement Library");ImGui.TextWrapped("Click a movement to edit it. Right-click to try its emote with your active mods.");
 if(returnToSet){Same();if(Btn("Back to Set")){returnToSet=false;Go(10);return;}}
 Same();if(Btn("Rescan"))Scan();FocusItem("scan");
 if(Btn("Mod packs"))standardLibrary=false;FocusItem("packs");Same();if(Btn("Standard emotes ("+Standards().Length+")"))standardLibrary=true;FocusItem("standard");if(standardLibrary){StandardPage();return;}Same();FileSwitch();if(linkError!="")ImGui.TextWrapped(linkError.Replace("%","%%"));
 if(scan!=null){Tint("Scanning animation packs...");return;}
 var items=LibraryItems();
 if(items.Count==0){Tint("No visible animations. Check your mods folder and exclusions in Settings.");return;}
 RecentSetDances();
 ImGui.SetNextItemWidth(-1);ImGui.InputTextWithHint("##libFind","Search movements, notes, variants or emote IDs",ref libQuery,160);
 ImGui.Checkbox("Favorites",ref favoritesOnly);
 JoinRow(175);if(ImGui.Checkbox("Ready for Sets",ref mappedOnly)&&mappedOnly)unmappedOnly=false;
 bool extra=showOther||unmappedOnly||libraryMin>0;
 JoinRow(180);if(Btn((showMoreFilters?"Fewer filters":extra?"More filters *":"More filters")+"###moveFilters"))showMoreFilters=!showMoreFilters;
 if(extra||favoritesOnly||mappedOnly||libQuery!=""){
 JoinRow(145);if(Btn("Clear filters")){libQuery="";favoritesOnly=mappedOnly=unmappedOnly=showOther=false;libraryMin=0;}
 }
 if(showMoreFilters){
 ImGui.Checkbox("All animations",ref showOther);
 Explain("Include idle and pose replacements. To keep one in the dance list, open Edit and select Mark as dance.");
 JoinRow(160);if(ImGui.Checkbox("Needs emote",ref unmappedOnly)&&unmappedOnly)mappedOnly=false;
 JoinRow(275);ImGui.SetNextItemWidth(100*s);ImGui.InputInt("Minimum seconds",ref libraryMin,0);libraryMin=Math.Clamp(libraryMin,0,3600);
 Explain("Uses known loop lengths. Enter 0 to include unknown durations.");
 }else if(extra)Tint(string.Join("   /   ",new[]{showOther?"All animations":"",unmappedOnly?"Needs emote":"",libraryMin>0?$"{libraryMin}s minimum":""}.Where(x=>x!="")),Violet);
 var list=FilterLibrary();
 if(Btn("Collapse all")){Branches.All(false);lines=null;scrollTop=true;}
 Same();if(Btn("Expand all")){Branches.All(true);lines=null;scrollTop=true;}
 Same();Tint(list.Length+" movements");
 if(libraryNotice!="")Tint(Fit(libraryNotice,W-5*s));
 Box("movementTree",0,Math.Max(170*s,ImGui.GetContentRegionAvail().Y-5*s),DrawBranches,0x171622,true);
 } 
 string setQuery="";
 bool bookedOnly;
 static Dictionary<Guid,Booking> Upcoming(SetCatalog data,DateTime now){
 var day=DateOnly.FromDateTime(now);
 return data.Bookings.Where(b=>b.Day>day||b.Day==day&&b.Minute>=now.Hour*60+now.Minute)
 .OrderBy(b=>b.Day).ThenBy(b=>b.Minute).GroupBy(b=>b.SetId).ToDictionary(g=>g.Key,g=>g.First());
 }
 static Routine[] SetResults(SetCatalog data,string query,bool booked,Dictionary<Guid,Booking> next){
 var matches=data.Sets.Reverse().Where(r=>r.Name.Contains(query.Trim(),StringComparison.OrdinalIgnoreCase));
 return (booked?matches.Where(r=>next.ContainsKey(r.Id)).OrderBy(r=>next[r.Id].Day).ThenBy(r=>next[r.Id].Minute):matches).ToArray();
 }
 void MiniTimeline(Routine item){
 var p=ImGui.GetCursorScreenPos();float width=Math.Max(1,W);var d=ImGui.GetWindowDrawList();
 int length=Math.Max(1,item.Length);
 void Strip(int start,int end,float y,float h,uint color){
 float left=width*((float)start/length),right=width*((float)end/length);
 d.AddRectFilled(p+new V(left,y*s),p+new V(Math.Min(width,Math.Max(left+1,right-s)),(y+h)*s),U(color),2*s);
 }
 Strip(0,length,0,6,0x181923);Strip(0,length,9,11,0x181923);
 int at=0;
 foreach(var clip in item.Audio){Strip(at,at+clip.Ms,0,6,0x57bcb4);at+=clip.Ms;}
 int i=0;foreach(var move in item.Moves)Strip(move.At,move.At+move.Length,9,11,i++%2==0?0xb699edU:0x8266b6U);
 ImGui.Dummy(new V(width,20*s));
 Explain("Music on top. Movement blocks below. Gaps show where the last dance holds.");
 }
 bool SetCard(Routine item,Booking next){
 bool opened=false;
 bool wide=W>=700*s;
 Box("routine"+item.Id,0,(wide?154:184)*s,()=>{
 float width=W;
 var start=ImGui.GetCursorScreenPos();
 Title(Fit(item.Name,(width-(wide?280*s:0))/1.19f),1.18f);
 if(wide){Same();ImGui.SetCursorScreenPos(start+new V(width-270*s,0));}
 Tint(next==null?"Not scheduled":Fit($"{next.Day:MMM d, yyyy}   {LocalTime(next.Minute)}   /   {next.Club}",wide?270*s:width),next==null?Muted:Mint);
 string songs=item.Audio.Length==0?"No music":item.Audio.Length==1?"1 track":item.Audio.Length+" tracks";
 Tint(Fit($"{Clock(item.Length/1000f)}    /    {songs}    /    {item.Moves.Length} movement{(item.Moves.Length==1?"":"s")}    /    {item.Speeds.Length} speed key{(item.Speeds.Length==1?"":"s")}",width));
 Gap(1);MiniTimeline(item);Gap(2);
 if(MainButton("Edit",76*s)){listDelete=Guid.Empty;OpenSet(item);opened=true;}
 Same();if(Btn("Run set")){OpenSet(item);OpenRunSetup();opened=true;}
 Same();if(Btn("Export")){includeNotes=false;ImGui.OpenPopup("exportSet");}if(focusMax==V.Zero)FocusItem("exportSet");
 if(ImGui.BeginPopup("exportSet")){
 try{ImGui.TextUnformatted(item.Name);ExportOptions(item);}finally{ImGui.EndPopup();}
 }
 Same();if(Btn("Schedule")){listDelete=Guid.Empty;EditBooking(item.Id);}
 Same();if(width>340*s)ImGui.SetCursorPosX(ImGui.GetCursorPosX()+Math.Max(0,W-82*s));
 if(Btn("Delete")){listDelete=item.Id;listIssue="";}
 },next==null?0x292936U:0x29283bU);
 return opened;
 }
 bool quickOpen,quickMusic=true,quickStars,quickStandard,quickTrim=true,quickFade=true;
 int quickMinutes=15,quickSeconds,quickMinSeconds;
 void QuickMinimum(){
 Gap(4);Tint("Minimum animation length",Violet);
 if(StudioAction("Any length",120,quickMinSeconds==0))quickMinSeconds=0;
 foreach(int minutes in new[]{1,2,3,5}){
 JoinRow(86);
 if(StudioAction(minutes+" min##minimum"+minutes,86,quickMinSeconds==minutes*60))quickMinSeconds=minutes*60;
 }
 ImGui.SetNextItemWidth(110*s);ImGui.InputInt("Custom minimum (seconds)",ref quickMinSeconds,0);
 quickMinSeconds=Math.Clamp(quickMinSeconds,0,3600);
 ImGui.TextWrapped("Use 0 for any length. A minimum checks one known animation pass. Blocks can still end earlier.");
 }
 Guid quickPlaylist;
 Routine quickDraft;
 string quickNote="";
 // Use indexed durations. Never open a decoder for every song on the UI thread.
 Clip[] QuickAudio(int target){
 if(!quickMusic)return [];
 var list=book.Lists.FirstOrDefault(x=>x.Id==quickPlaylist);
 IEnumerable<string> files=tracks;
 if(quickPlaylist!=Guid.Empty){
 if(list==null)throw new IOException("Choose an existing playlist or Music Library.");
 files=list.Items.Select(Resolve).Intersect(tracks,StringComparer.OrdinalIgnoreCase);
 }
 var pool=files.Where(f=>tags.TryGetValue(f,out var tag)&&tag.Ms>=1000&&File.Exists(f)).ToArray();
 if(pool.Length==0)throw new IOException("No songs with known lengths yet. Check the music source or choose Live DJ.");
 var clips=new List<Clip>();int left=target;
 Random.Shared.Shuffle(pool);
 var bag=new List<string>();
 while(left>0){
 if(bag.Count==0)bag.AddRange(pool);
 // Prefer an uncut song. When none fits, take the smallest overrun.
 int pick=bag.FindIndex(f=>tags[f].Ms<=left);
 if(pick<0){
 if(!quickTrim)break;
 pick=bag.IndexOf(bag.MinBy(f=>tags[f].Ms));
 }
 var file=bag[pick];bag.RemoveAt(pick);
 int full=tags[file].Ms,keep=Math.Min(full,left);
 // Avoid an inaudible fragment at the end of a nearly exact match.
 if(quickTrim&&left>keep&&left-keep<1000)keep=Math.Max(500,left-1000);
 clips.Add(new Clip(new SongRef(Guid.NewGuid(),Path.GetRelativePath(home,file)),keep){SourceMs=full});
 left-=keep;
 }
 if(clips.Count==0)throw new IOException("No whole song fits. Allow trimming or choose a longer set.");
 if(quickFade)clips[^1]=clips[^1] with{FadeOut=Math.Min(3,clips[^1].Ms/1000f)};
 return clips.ToArray();
 }
 // Only file I/O runs off-thread. Library filters and game unlock checks stay on the UI thread.
 Task quickRead;
 QuickStyle quickStyle;
 int quickUnknown;
 QuickStyle DanceStyle=>quickStyle==QuickStyle.Songs&&quickMusic?QuickStyle.Songs:
 quickStandard||quickStyle==QuickStyle.Variety?QuickStyle.Variety:QuickStyle.Full;
 IEnumerable<LibraryItem> QuickCandidates()=>BrowserItems()
 .Where(x=>!quickStars||links.GetValueOrDefault(x.Key)?.Star==true).Where(DanceMatch);
 float QuickSeconds(LibraryItem item){
 float saved=links.GetValueOrDefault(item.Key)?.Seconds??0;
 if(LoopMillis(saved)>0)return saved;
 if(measured.TryGetValue(item.Source.File,out var cached))return cached;
 return item.Source.Seconds;
 }
 void ReadQuickLengths(){
 var cache=measured;
 var files=QuickCandidates().Where(x=>LoopMillis(QuickSeconds(x))==0&&!cache.ContainsKey(x.Source.File))
 .Select(x=>x.Source.File).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
 if(files.Length==0)return;
 quickRead=Task.Run(()=>{
 foreach(var file in files){
 float seconds;
 try{seconds=Engine.Duration(file);}catch{seconds=0;}
 cache.TryAdd(file,seconds);
 }});
 }
 Move[] QuickPool(){
 quickUnknown=0;
 if(quickStandard&&quickMinSeconds>0)throw new IOException("Standard dances have no measured length. Choose Any length or switch to All dances.");
 if(quickStandard)return DanceHosts.Where(h=>Available(h.Id)).Select(h=>new Move(h.Id,h.Name,0,45000)).ToArray();
 if(scan!=null)throw new IOException("Movement scan in progress. Try again when it finishes.");
 // Pick only one variant per unlocked emote. Active mods decide what plays.
 var groups=QuickCandidates()
 // Filter before grouping so a short variant cannot hide a qualifying one.
 .Where(x=>{
 int duration=LoopMillis(QuickSeconds(x));
 if(duration==0){
 quickUnknown++;
 if(DanceStyle==QuickStyle.Full)return false;
 }
 return duration>=quickMinSeconds*1000;
 })
 .GroupBy(EffectiveId).Where(g=>g.Key is >0 and <=65535&&Available((ushort)g.Key));
 var pool=new List<Move>();
 foreach(var g in groups){
 var item=g.OrderByDescending(x=>links.GetValueOrDefault(x.Key)?.Seconds>0).ThenBy(x=>Random.Shared.Next()).First();
 int loop=LoopMillis(QuickSeconds(item));
 int span=DanceStyle==QuickStyle.Full?loop:loop==0?45000:Math.Min(120000,loop*Math.Max(1,45000/loop));
 pool.Add(new Move(g.Key,DisplayMovement(item),0,span,false,loop){SourceKey=item.Key});
 }
 return pool.ToArray();
 }
 Routine GenerateQuick(){
 int target=(quickMinutes*60+quickSeconds)*1000;
 if(target<1000||target>10800000)throw new IOException("Choose between 1 second and 180 minutes.");
 var audio=QuickAudio(target);
 int end=quickMusic?audio.Sum(c=>c.Ms):target;
 return GenerateDances(audio,end);
 }
 Routine GenerateDances(Clip[] audio,int end){
 var pool=QuickPool();
 if(pool.Length==0&&quickMinSeconds>0)throw new IOException("No unlocked dances match the minimum. Check loop lengths in Movement Library or lower the minimum.");
 if(pool.Length==0&&quickUnknown>0)throw new IOException("No measured dances available. Check animation lengths or try Variety.");
 if(pool.Length==0)throw new IOException("No matching unlocked dances. Try all dances, check your mappings or choose Standard dances.");
 Random.Shared.Shuffle(pool);
 var moves=new List<Move>();int at=0;
 while(at<end){
 var dance=pool[moves.Count%pool.Length];
 int span=Math.Min(dance.Length,end-at);
 // Avoid a last-second emote switch. A single dance can loop through the set.
 if(DanceStyle==QuickStyle.Songs)span=audio[moves.Count].Ms;
 else if(pool.Length==1||DanceStyle==QuickStyle.Variety&&end-at-span<5000)span=end-at;
 moves.Add(dance with{At=at,Length=span,Timing=TimingMode.Fixed});at+=span;
 }
 var draft=Routine.New("Quick Set - "+Clock(end/1000f)) with{Audio=audio,DanceOnly=!quickMusic,Moves=moves.ToArray()};
 if(!draft.Valid())throw new IOException("Check your movement mappings before generating this set.");
 return draft;
 }
 void BeginQuick(){
 if(work!=null)return;
 if(prefs.Quick is {} q){
 quickMinutes=Math.Clamp(q.Minutes,0,180);quickSeconds=Math.Clamp(q.Seconds,0,59);quickMinSeconds=Math.Clamp(q.Minimum,0,3600);
 quickStyle=q.Style;quickMusic=q.Music;quickStars=q.Stars;quickStandard=q.Standard;quickTrim=q.Trim;quickFade=q.Fade;
 quickPlaylist=book.Lists.Any(x=>x.Id==q.Playlist)?q.Playlist:Guid.Empty;
 }
 quickOpen=true;quickDraft=null;quickUnknown=0;quickNote="";eligibilityDue=0;
 }
 long eligibilityDue;
 int eligibleCount,eligibleUnknown;
 void QuickSummary(){
 if(!quickStandard&&scan!=null){Tint("Scanning movements...");return;}
 if(Environment.TickCount64>=eligibilityDue){
 eligibilityDue=Environment.TickCount64+10000;
 eligibleUnknown=0;
 if(quickStandard)eligibleCount=quickMinSeconds>0?0:DanceHosts.Count(h=>Available(h.Id));
 else{
 var ids=new HashSet<int>();
 foreach(var group in QuickCandidates().GroupBy(EffectiveId)){
 if(group.Key is <=0 or >65535||!Available((ushort)group.Key))continue;
 if(quickMinSeconds==0||group.Any(x=>LoopMillis(QuickSeconds(x))>=quickMinSeconds*1000))ids.Add(group.Key);
 else if(group.Any(x=>LoopMillis(QuickSeconds(x))==0&&!measured.ContainsKey(x.Source.File)))eligibleUnknown++;
 }
 eligibleCount=ids.Count;
 }
 }
 Tint($"{eligibleCount} eligible dance emotes   /   {quickMinutes}m {quickSeconds}s",eligibleCount>0?Mint:Amber);
 if(eligibleUnknown>0)Tint($"{eligibleUnknown} more need a length check during generation.");
 else if(eligibleCount==0)ImGui.TextWrapped(quickStandard&&quickMinSeconds>0?"Choose Any length for standard dances.":"Try All dances or lower the minimum.");
 }
 void QuickPanel(){
 if(StudioAction("< Sets")){quickOpen=false;quickRead=null;return;}
 Gap();Title("Quick Motif Set",1.25f);
 ImGui.TextWrapped("Pick your time and soundtrack. Generate a draft, then make it your own.");
 var before=(quickMinSeconds,quickMinutes,quickSeconds,quickMusic,quickPlaylist,quickStars,quickStandard,quickTrim,quickFade,quickStyle);
 Gap();Tint("1   /   How long is your slot?",Mint);FocusItem("slot");
 foreach(int n in new[]{15,20,30}){
 if(n!=15)JoinRow(106);
 if(StudioAction(n+" min",106)){quickMinutes=n;quickSeconds=0;}
 }
 ImGui.SetNextItemWidth(90*s);ImGui.InputInt("Minutes",ref quickMinutes,0);
 JoinRow(175);ImGui.SetNextItemWidth(90*s);ImGui.InputInt("Seconds",ref quickSeconds,0);
 quickMinutes=Math.Clamp(quickMinutes,0,180);quickSeconds=Math.Clamp(quickSeconds,0,59);
 Gap();Tint("2   /   Who brings the music?",Mint);FocusItem("source");
 if(StudioAction("My music",148,quickMusic))quickMusic=true;
 JoinRow(170);if(StudioAction("Live DJ",170,!quickMusic))quickMusic=false;
 if(quickMusic){
 ImGui.SetNextItemWidth(300*s);
 if(ImGui.BeginCombo("##quickSource",book.Lists.FirstOrDefault(x=>x.Id==quickPlaylist)?.Name??"Music Library")){
 if(ImGui.Selectable("Music Library"))quickPlaylist=Guid.Empty;
 foreach(var list in book.Lists)if(ImGui.Selectable(list.Name+"##"+list.Id))quickPlaylist=list.Id;
 ImGui.EndCombo();}
 ImGui.Checkbox("Trim the last song to fit",ref quickTrim);
 Explain("Turn off to use whole songs only. Your set can finish early.");
 ImGui.Checkbox("Fade out the final song (3 seconds)",ref quickFade);
 }
 Gap();Tint("3   /   Choose your dances",Mint);FocusItem("pool");
 if(StudioAction("All dances",128,!quickStandard&&!quickStars)){quickStandard=quickStars=false;}
 JoinRow(130);if(StudioAction("Favorites",130,quickStars)){quickStars=true;quickStandard=false;}
 JoinRow(176);if(StudioAction("Standard dances",176,quickStandard)){quickStandard=true;quickStars=false;}
 ImGui.TextWrapped("Uses unlocked emotes at normal speed. Active mods determine the dance you see. Songs and dances can repeat to fill your time.");
 QuickMinimum();
 Gap();Tint("4   /   Choreography",Mint);FocusItem("style");
 if(!quickStandard){
 if(StudioAction("Full Dances",145,DanceStyle==QuickStyle.Full))quickStyle=QuickStyle.Full;
 JoinRow(150);
 }
 if(quickMusic){
 if(StudioAction("Match Songs",150,DanceStyle==QuickStyle.Songs))quickStyle=QuickStyle.Songs;
 JoinRow(120);
 }
 if(StudioAction("Variety",120,DanceStyle==QuickStyle.Variety))quickStyle=QuickStyle.Variety;
 ImGui.TextWrapped(DanceStyle==QuickStyle.Full?"Play complete animations. Only the final dance may be cut short.":
 DanceStyle==QuickStyle.Songs?"One dance per song. Dances loop or end with the song.":
 "Use shorter blocks up to two minutes. Standard or unmeasured dances get 45 seconds.");
 if(!before.Equals((quickMinSeconds,quickMinutes,quickSeconds,quickMusic,quickPlaylist,quickStars,quickStandard,quickTrim,quickFade,quickStyle))){quickDraft=null;quickNote="";quickUnknown=0;quickRead=null;eligibilityDue=0;}
 Gap();
 QuickSummary();
 bool generate=quickRead!=null;
 if(!generate&&StudioAction(quickDraft==null?"Generate set":"Regenerate",165,true)){
 generate=true;
 if(!quickStandard&&scan==null)ReadQuickLengths();
 }
 if(quickRead is {IsCompleted:false}){ImGui.TextWrapped("Checking animation lengths... Your set will generate automatically.");return;}
 if(generate){
 quickRead=null;
 try{quickDraft=GenerateQuick();quickNote="";eligibilityDue=0;
 prefs.Quick=new(quickMinutes,quickSeconds,quickMinSeconds,quickMusic,quickStars,quickStandard,quickTrim,quickFade,quickPlaylist,quickStyle);SavePrefs();}
 catch(IOException ex){quickNote=ex.Message;quickDraft=null;}
 }
 if(quickNote!="")ImGui.TextWrapped(quickNote);
 if(quickUnknown>0)Tint($"{quickUnknown} unmeasured animation variants. Full Dances skips these.",Amber);
 if(quickDraft==null)return;
 JoinRow(165);if(StudioAction("Open in editor",165)){OpenSet(quickDraft);return;}
 if(quickMusic){JoinRow(180);if(Btn("Regenerate dances")){
 try{quickDraft=GenerateDances(quickDraft.Audio,quickDraft.Length);quickNote="";}
 catch(IOException e){quickNote=e.Message;}
 }Explain("Keep every song and trim. Pick a fresh dance order.");}
 var result=quickDraft;
 Tint(Stamp(result.Length)+"   /   "+result.Audio.Length+" songs   /   "+result.Moves.Length+" dances",Mint);
 int shortBy=(quickMinutes*60+quickSeconds)*1000-result.Length;
 if(shortBy>0)Tint("Finishes "+Stamp(shortBy)+" early. Enable trimming to fill the slot.",Amber);
 foreach(var clip in result.Audio.Take(3))Tint(Fit("Music   /   "+Path.GetFileNameWithoutExtension(clip.Song.RelativeFile),W-6*s),Violet);
 ImGui.TextWrapped("Nothing is saved yet. Open the editor to adjust timing, rehearse and save.");
 foreach(var m in result.Moves.Take(5))Tint(Fit(Stamp(m.At)+"   "+m.Name,W-6*s));
 }
 string workNotes="",scratch="",noteStatus="";
 bool setPad,studioPad,includeNotes;
 void DrawPads(){
 if(setPad)Pad(true,ref setPad,ref workNotes);
 if(studioPad)Pad(false,ref studioPad,ref scratch);
 }
 void Pad(bool local,ref bool open,ref string body){
 ImGui.SetNextWindowSize(Pt(440,315),ImGuiCond.FirstUseEver);
 bool show=ImGui.Begin(local?"Motif   /   Set notes":"Motif   /   Studio notes",ref open,ImGuiWindowFlags.None);
 try{if(show)PadBody(local,ref body);}finally{ImGui.End();}
 }
 void PadBody(bool local,ref string body){
 if(local){
 ImGui.TextUnformatted(workName);
 ImGui.TextWrapped("Save the set in Studio to keep edits. Sharing notes is optional.");
 }else{
 if(Btn("Save studio notes")){
 try{
 if(setError!="")throw new IOException(setError);
 var next=catalog with{StudioNotes=body};
 routineFile.Save(setsPath,next,SetCatalog.Parse);catalog=next;noteStatus="Saved locally.";
 }catch(Exception e){noteStatus="Save failed. "+e.Message;}
 }
 Same();ImGui.TextUnformatted(body!=catalog.StudioNotes?"Unsaved changes":"Private to this studio");
 ImGui.TextWrapped(noteStatus);
 }
 ImGui.InputTextMultiline("##notepad",ref body,32768,new V(-1,-1));
 }
 // Portable sets use opaque mod references. Resolve playable sources from local libraries only.
 sealed record Portable(int Format,Routine Set);
 static readonly JsonSerializerOptions portableJson=new(){IgnoreReadOnlyProperties=true};
 const int ShareLimit=1048576;
 static Routine CheckPortable(Routine set){
 if(!set.Valid()||set.Length>86400000||set.Notes.Length>32767||set.Grid is {Valid:false}
 ||set.Moves.Any(m=>m.Id>65535||m.Range?.Fits(m.LoopMs)==false||m.Expressions.Any(e=>e.OffsetMs<0||e.OffsetMs>=m.Length||e.EmoteId is <=0 or >65535)))
 throw new InvalidDataException("Invalid routine or cue timing.");
 return set;
 }
 // Opaque references distinguish same-emote variants without exporting pack paths.
 static string ModRef(string key)=>"mod-"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(key)));
 static Routine ShareCopy(Routine source,bool notes){
 var clean=source with{Name=source.Name.Trim(),Notes=notes?source.Notes:"",
 Audio=source.Audio.Select(c=>c with{Song=c.Song with{RelativeFile=Path.GetFileName(c.Song.RelativeFile)}}).ToArray(),
 Moves=source.Moves.Select(m=>m with{SourceKey=string.IsNullOrEmpty(m.SourceKey)?"":ModRef(m.SourceKey)}).ToArray()};
 return CheckPortable(clean);
 }
 static byte[] ShareBytes(Routine source,bool notes)=>EncodePortable(new Portable(1,ShareCopy(source,notes)));
 static byte[] EncodePortable(Portable package){
 var bytes=JsonSerializer.SerializeToUtf8Bytes(package,portableJson);
 if(bytes.Length>ShareLimit)throw new InvalidDataException("Set exceeds 1 MiB.");
 return bytes;
 }
 void ExportOptions(Routine source){
 ImGui.TextWrapped("Includes song filenames, movement names, markers, chat and Wardrobe cues. No media or mods.");
 ImGui.Checkbox("Include set notes",ref includeNotes);
 if(!Btn("Export .motif"))return;
 try{
 SavePortable(source.Name,ShareBytes(source,includeNotes));
 }catch(Exception e){feedback=shareStatus="Export failed. "+e.Message;}
 includeNotes=false;ImGui.CloseCurrentPopup();
 }
 void SavePortable(string title,byte[] bytes){
 string name=string.Join("_",title.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.');
 if(name.Length==0)name="Motif Set";
 if(!name.EndsWith(".motif",StringComparison.OrdinalIgnoreCase))name+=".motif";
 picker.SaveFileDialog("Save portable set","Motif{.motif}",name,".motif",(ok,path)=>{
 if(!ok)return;
 try{
 if(!path.EndsWith(".motif",StringComparison.OrdinalIgnoreCase))path+=".motif";
 using(var output=new FileStream(path,FileMode.CreateNew))output.Write(bytes);
 feedback=shareStatus="Exported to "+path;
 }catch(Exception e){feedback=shareStatus="Export failed. "+e.Message;}
 });
 }
 sealed record LocalChoice(string Label,string Key,int Id=0,int Loop=0,string Reference="",string Original="",string Variant="");
 static bool SameDance(Move m,LocalChoice x)=>m.Id==x.Id&&m.SourceKey==x.Reference;
 static string DanceName(string name)=>string.Join(" ",name.Split((char[])null,StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
 sealed class MatchRow(string label,LocalChoice[] options,IEnumerable<LocalChoice> candidates){
 public MatchRow(string label,LocalChoice[] options,Func<LocalChoice,bool> matches):this(label,options,options.Where(matches)){}
 public string Label=label;
 public LocalChoice[] Options=options;
 public LocalChoice Pick=candidates.Take(2).ToArray() is [var only]?only:null;
 }
 sealed class ShareReview(Routine set,string revision){
 public Routine Set=set;
 public string Revision=revision;
 public Dictionary<string,MatchRow> Rows=new();
 public int Area,Editing=-1,Limit=30;
 public string Search="";
 public bool Chat,Outfits;
 }
 ShareReview review;
 string shareStatus="";
 static string MoveRef(Move m)=>$"Movement / {m.Id} / {m.SourceKey} / {m.Name}";
 void LoadPortable(bool ok,string file){
 if(!ok)return;
 review=null;shareStatus="";
 try{
 using var input=File.OpenRead(file);
 if(input.Length>ShareLimit)throw new InvalidDataException("File exceeds 1 MiB.");
 byte[] bytes=new byte[input.Length];input.ReadExactly(bytes);
 var package=JsonSerializer.Deserialize<Portable>(bytes,portableJson);
 if(package.Format==2)throw new InvalidDataException("Group files are paused in this version. Ask the sender to export a single set.");
 if(package.Format!=1)throw new InvalidDataException("Unsupported .motif version.");
 var revision=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))[..12];
 ReviewPortable(CheckPortable(package.Set),revision);
 }catch(Exception e){shareStatus="Cannot open set. "+e.Message;}
 }
 void ReviewPortable(Routine set,string revision){
 var page=new ShareReview(set,revision);
 var songs=tracks.Select(f=>new LocalChoice(Path.GetRelativePath(home,f),Path.GetFileName(f))).ToArray();
 foreach(var clip in set.Audio){
 string name=clip.Song.RelativeFile;
 page.Rows.TryAdd("Music / "+name,new(name,songs,x=>StringComparer.OrdinalIgnoreCase.Equals(name,x.Key)));
 }
 var standardChoices=Standards().Select(x=>new LocalChoice(x.Name,"",x.Id));
 var moves=
 LibraryItems().Where(x=>EffectiveId(x) is >0 and <=65535).Select(x=>new LocalChoice(DisplayMovement(x),x.Key,EffectiveId(x),LoopMillis(QuickSeconds(x)),ModRef(x.Key),MovementName(x.Source),x.PackKey+" / "+x.Source.Group)).Concat(standardChoices).ToArray();
 var exact=moves.ToLookup(x=>(x.Id,x.Reference));
 var byName=moves.Where(x=>x.Key!="").SelectMany(x=>new[]{DanceName(x.Label),DanceName(x.Original)}.Distinct().Select(name=>(name,x))).ToLookup(v=>(v.x.Id,v.name),v=>v.x);
 var distinct=set.Moves.DistinctBy(MoveRef).ToArray();
 var sources=distinct.ToLookup(m=>(m.Id,DanceName(m.Name)));
 foreach(var m in distinct){
 var name=(m.Id,DanceName(m.Name));
 var candidates=exact[(m.Id,m.SourceKey)].AsEnumerable();
 if(!candidates.Any()&&m.SourceKey!=""&&sources[name].Count()==1)candidates=byName[name];
 var row=new MatchRow(m.Name,moves,candidates);
 page.Rows.Add(MoveRef(m),row);
 }
 var designs=ReadDesigns().Select(x=>new LocalChoice(x.Value,x.Key.ToString())).ToArray();
 foreach(var cue in set.Wardrobe.Where(c=>c.Design!=Guid.Empty)){
 page.Rows.TryAdd("Design / "+cue.Name,new(cue.Name,designs,x=>x.Label==cue.Name));
 }
 review=page;
 }
 Routine LocalDraft(ShareReview page){
 var original=page.Set;
 return CheckPortable(original with{Id=Guid.NewGuid(),
 Audio=original.Audio.Select(c=>c with{Song=new(Guid.NewGuid(),page.Rows["Music / "+c.Song.RelativeFile].Pick.Label)}).ToArray(),
 Moves=original.Moves.Select(m=>{
 var choice=page.Rows[MoveRef(m)].Pick;
 var linked=m with{SourceKey=choice.Key};
 if(SameDance(m,choice))return linked;
 if(m.SourceKey=="mod"&&m.Id==choice.Id&&choice.Key!=""&&DanceName(choice.Label)==DanceName(m.Name))return linked;
 return linked with{Id=choice.Id,Name=choice.Label,Range=null,LoopMs=choice.Loop,Timing=TimingMode.Fixed};
 }).ToArray(),
 Stage=page.Chat?original.Stage:[],
 Wardrobe=page.Outfits?original.Wardrobe.Select(c=>c.Design==Guid.Empty?c:c with{Design=Guid.Parse(page.Rows["Design / "+c.Name].Pick.Key),Name=page.Rows["Design / "+c.Name].Pick.Label}).ToArray():[]});
 }
 static int ImportArea(string key)=>key.StartsWith("Music / ")?0:key.StartsWith("Movement / ")?1:2;
 static string ChoiceTitle(int area,LocalChoice choice)=>area switch{
 0=>Path.GetFileName(choice.Label),
 1=>choice.Key==""?"Standard emote / "+choice.Label:"Modded dance / "+choice.Label+" / "+choice.Variant,
 _=>choice.Label};
 static bool SharedStandard(IEnumerable<MatchRow> rows)=>rows.Where(r=>r.Pick is {Key:""}).GroupBy(r=>r.Pick.Id).Any(g=>g.Count()>1);
 void MatchStatus(bool missing,string text){
 var d=ImGui.GetWindowDrawList();var p=ImGui.GetCursorScreenPos()+Pt(9,9);
 uint color=missing?Amber:Mint;
 d.AddCircleFilled(p,8*s,U(color));
 if(missing){
 d.AddLine(p-Pt(0,5),p+Pt(0,1),U(Ink),2*s);
 d.AddCircleFilled(p+Pt(0,4),1.2f*s,U(Ink));
 }else{
 d.AddLine(p-Pt(4,0),p+Pt(-1,3),U(Ink),2*s);
 d.AddLine(p+Pt(-1,3),p+Pt(4,-3),U(Ink),2*s);
 }
 ImGui.Dummy(Pt(18,18));Same();Tint(text,color);
 }
 void ImportPanel(){
 var page=review;var set=page.Set;
 Title("Review shared set");FocusItem("importTitle");
 ImGui.TextUnformatted(set.Name+"   /   Revision "+page.Revision);
 var groups=page.Rows.ToLookup(x=>ImportArea(x.Key),x=>x.Value);
 int Missing(int area)=>groups[area].Count(x=>x.Pick==null);
 int missing=Missing(0)+Missing(1)+(page.Outfits?Missing(2):0);
 MatchStatus(missing>0,missing>0?$"Still to match    Songs {Missing(0)}    Movements {Missing(1)}    Designs {(page.Outfits?Missing(2):0)}":"Ready to open as a separate draft");
 if(SharedStandard(groups[1]))ImGui.TextWrapped("Several dances use the same standard emote. They will all play its active mod. Choose separate modded dances in Movements to keep the choreography.");
 if(missing==0&&Btn("Open as new set")){OpenSet(LocalDraft(page));review=null;return;}
 if(missing==0)Same();
 if(Btn("Cancel import")){review=null;return;}
 Gap(5);
 Tint("Wardrobe "+(page.Outfits?"included":"off")+"     /     Performance cues "+(page.Chat?"included":"off"));
 string[] tabs=[$"Songs ({groups[0].Count()})",$"Movements ({groups[1].Count()})",$"Wardrobe ({set.Wardrobe.Length})",$"Cues ({set.Stage.Length})"];
 float width=(W-3*ImGui.GetStyle().ItemSpacing.X)/4;
 for(int t=0;t<4;t++){
 if(t>0)Same();
 if(ToolTab(tabs[t],page.Area==t,width)){page.Area=t;page.Editing=-1;}FocusItem("match"+t);
 }
 Gap(5);
 if(page.Area==3){
 ImGui.Checkbox("Include performance cues",ref page.Chat);
 foreach(var c in set.Stage)ImGui.TextWrapped((Stamp(c.At)+"   "+c.Line).Replace("%","%%"));
 return;
 }
 if(page.Area==2){
 ImGui.TextWrapped("Match each design to a local Glamourer design. Equipment uses your installed mods. Shared sets include no mods or design files.");
 ImGui.Checkbox("Include Wardrobe",ref page.Outfits);
 foreach(var c in set.Wardrobe)ImGui.TextUnformatted(Stamp(c.At)+"   "+c.Label);
 if(!page.Outfits)return;
 }else ImGui.TextWrapped(page.Area==0?"Check that your songs match the original lengths.":"Choose a modded dance to keep a specific animation. Standard emotes use your active mods. Replacements keep block length and reset trimming.");
 int i=0;
 foreach(var row in groups[page.Area]){
 ImGui.Separator();
 bool pending=row.Pick==null;
 MatchStatus(pending,Fit(row.Label,W-40*s));Explain(row.Label.Replace("%","%%"));
 if(Btn("Match##"+i)){page.Editing=i;page.Search="";page.Limit=30;}
 Same();
 if(pending)Tint("Needs a local match",Amber);
 else{
 string label=ChoiceTitle(page.Area,row.Pick);
 Text(Fit(label==row.Label?"Matched":"Matched to "+label,W-6*s));Explain(label.Replace("%","%%"));
 }
 if(page.Editing==i){
 ImGui.InputTextWithHint("##match","Search local library",ref page.Search,128);
 Same();if(Btn("Close matches"))page.Editing=-1;
 Box("localMatches"+i,0,182*s,()=>{
 int j=0;
 foreach(var x in row.Options.Where(x=>(x.Label+" "+x.Variant+" "+x.Original).Contains(page.Search,StringComparison.OrdinalIgnoreCase)).Take(page.Limit)){
 if(Btn("Use##choice"+j++)){row.Pick=x;page.Editing=-1;}
 Same();Text(Fit(ChoiceTitle(page.Area,x),W-6*s));Explain(ChoiceTitle(page.Area,x).Replace("%","%%"));
 }
 if(j==0)Tint("No matches. Try another name or check your library.");
 if(j==page.Limit&&Btn("Show more matches"))page.Limit+=30;
 },PanelBg,true);
 }
 i++;
 }
 }
 void NotesButton(){if(Btn("Set notes"))setPad=true;}
 void SetPage(){timelineHover=false;
 if(packReturn!="")PackReturnNotice();
 if(wardrobeNotice!=""&&sequence==null){
 Tint(wardrobeNotice,Amber);
 if(Btn("Dismiss Wardrobe notice"))wardrobeNotice="";
 }
#if SOUNDTRACK_LAB
 FinishNotice();
#endif
 if(runSetup){RunSetupPanel();return;}if(labPhase>=PerformanceLifecycle.PacksApplying){PackPanel();return;}if(PairMode&&!pairLive){PairPanel();return;}if(pairLive){Tint("EMOTE REPLACEMENTS   /   LIVE",Mint);Same();if(Btn("Stop and restore")){StopMini();return;}SlotStatus($"A   {pendingPair.First.Name} {pendingPair.First.Id}",beeA,slotsVerifiedA);ShowHosts();SetTimelineReadOnly();return;}
 if(setError!=""){ImGui.TextWrapped(setError);if(Btn("Retry loading sets"))ReadSets();return;}
 if(work==null){
 if(review!=null){ImportPanel();return;}
 Title("Motif Sets");
 if(quickOpen){QuickPanel();return;}
 ImGui.TextWrapped("Build a routine one movement at a time. Add a soundtrack or dance to the room, then schedule your show.");
 Gap(5);
 if(StudioAction("+  New set",148,true)){OpenSet(Routine.New("Untitled set"));return;}FocusItem("newSet");
 JoinRow(196);
 if(StudioAction("Quick Motif Set",196,true)){BeginQuick();return;}FocusItem("quick");
 Explain("Choose a duration and get an editable routine with or without music.");
 JoinRow(160);if(Btn("Studio notes"))studioPad=true;FocusItem("studioPad");
 JoinRow(155);if(Btn("Import .motif"))picker.OpenFileDialog("Review shared set","Motif{.motif}",LoadPortable);FocusItem("importSet");
 ImGui.TextWrapped(shareStatus.Replace("%","%%"));
 if(catalog.Sets.Length==0){
 Gap(12);Box("firstRoutine",0,128*s,()=>{
 Tint("YOUR FIRST SET",Mint);Title("Start with a song or a dance",1.15f);
 ImGui.TextWrapped("Choose Quick Motif Set for an editable draft, or New set to arrange your own music and movements.");
 },0x302941);return;}
 JoinRow(245);
 ImGui.SetNextItemWidth(-1);
 if(ImGui.InputTextWithHint("##findSets","Search sets by name",ref setQuery,90))listDelete=Guid.Empty;FocusItem("setSearch");
 var now=DateTime.Now;
 var nextShows=Upcoming(catalog,now);
 var results=SetResults(catalog,setQuery,bookedOnly,nextShows);
 if(ImGui.Checkbox("Upcoming shows only",ref bookedOnly)){listDelete=Guid.Empty;results=SetResults(catalog,setQuery,bookedOnly,nextShows);}
 if(W>420*s)Same();
 Tint($"{results.Length} of {catalog.Sets.Length} sets   /   {nextShows.Count} with upcoming shows",Mint);
 if(results.Length==0){Text("No sets match.");if(Btn("Show all sets")){setQuery="";bookedOnly=false;}return;}
 Gap(3);
 foreach(var item in results){
 nextShows.TryGetValue(item.Id,out var next);
 if(SetCard(item,next))return;
 if(listDelete==item.Id){
 ImGui.TextWrapped(($"Delete {item.Name} and its linked bookings ({catalog.Bookings.Count(x=>x.SetId==item.Id)})? Music stays in your library.").Replace("%","%%"));
 if(Btn("Cancel##keepSet"))listDelete=Guid.Empty;Same();
 if(Btn("Confirm delete##list")){DeleteFromList(item.Id);return;}
 if(listIssue!="")Text(listIssue);}
 }
 return;
 }
 if(cutIndex>=0){CutPanel();return;} bool dirty=DirtySet;
 if(Btn("< Sets")){warnDraft=null;if(!dirty){OpenSet(null);return;}confirmExit=true;confirmRemove=false;}
 Same();ImGui.SetNextItemWidth(Math.Clamp(W-455*s,90*s,620*s));ImGui.InputText("##setname",ref workName,90);FocusItem("setName");FocusItem("studioTools");FocusItem("studioMoves");
 Same();if(Btn(dirty?"Save *###saveSet":"Save###saveSet")){StoreSet();confirmExit=false;} Same();NotesButton();FocusItem("setNotes");Same();if(Btn("More")){includeNotes=false;warnDraft=null;ImGui.OpenPopup("setActions");}FocusItem("moreSet");if(ImGui.BeginPopup("setActions")){try{bool hide=prefs.HideEmptyCues;
 ExportOptions(work with{Name=workName,Notes=workNotes});
 if(ImGui.Checkbox("Hide empty chat cue lane",ref hide)){prefs.HideEmptyCues=hide;SavePrefs();}
 bool hideWardrobe=prefs.HideEmptyWardrobe;
 if(ImGui.Checkbox("Hide empty Wardrobe lane",ref hideWardrobe)){prefs.HideEmptyWardrobe=hideWardrobe;SavePrefs();}
 if(Btn("Duplicate")){if(dirty)feedback="Save changes before duplicating.";else StoreSet(true);ImGui.CloseCurrentPopup();}
 if(baseline!=null&&Btn("Schedule...")){EditBooking(work.Id);ImGui.CloseCurrentPopup();}if(baseline!=null&&Btn("Delete saved set")){confirmRemove=true;confirmExit=false;ImGui.CloseCurrentPopup();}}finally{ImGui.EndPopup();}}

 if(!hearing&&ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows)&&!ImGui.IsAnyItemActive()&&!ImGui.GetIO().WantTextInput&&ImGui.GetIO().KeyCtrl&&!ImGui.IsPopupOpen("",ImGuiPopupFlags.AnyPopup)){
 if(ImGui.IsKeyPressed(ImGuiKey.Z,false))Travel(ImGui.GetIO().KeyShift);
 else if(ImGui.IsKeyPressed(ImGuiKey.Y,false))Travel(true);
 }
  Same();ImGui.BeginDisabled(past.Count==0);if(Btn("Undo"))Travel(false);ImGui.EndDisabled();Same();ImGui.BeginDisabled(future.Count==0);if(Btn("Redo"))Travel(true);ImGui.EndDisabled();if(confirmExit||confirmRemove){
 Tint(confirmRemove?$"Delete this set and {catalog.Bookings.Count(b=>b.SetId==work.Id)} bookings? Music stays in your library.":"Discard unsaved changes?");
 if(Btn("Cancel"))confirmRemove=confirmExit=false;
 Same();if(Btn(confirmRemove?"Confirm delete":"Discard")){if(confirmRemove)StoreSet(false,true);else OpenSet(null);return;}
 }
 if(ConfirmSilent("editor"))StoreSet(confirmed:true);
 if(ConfirmSilent("duplicate")){StoreSet(true,confirmed:true);return;}
 if(warnDraft==null&&feedback!="")ImGui.TextWrapped(feedback.Replace("%","%%"));if(!Guided||guideStep!=2)ShowGap();
 LayoutEditor();}
 int guideStep;
 bool Guided=>prefs.GuidedSets;
 void StartDanceOnly(){
 if(work==null||hearing||work.Audio.Length!=0)return;
 if(!work.NoSong)ApplySet(work with{DanceOnly=true},chosen);
 SetStage(1);
 }
 void SetStage(int stage){
 guideStep=work==null?0:Math.Clamp(stage,0,work.Length>0?2:work.NoSong?1:0);
 rack=work!=null&&guideStep==0;moveShelf=mapShelf=speedEdit=keyDragging=false;ReleaseItem();ghost=null;
 }
 void ChooseLayout(bool guided){
 if(Guided==guided)return;
 studioReview=false;prefs.GuidedSets=guided;
 try{SavePrefs();}catch(Exception ex){prefs.GuidedSets=!guided;message="Could not save layout. "+ex.Message;return;}
 SetStage(1);
 }
 void LayoutSettings(){
 Accent("Motif Sets layout");
 if(ImGui.RadioButton("Studio",!Guided))ChooseLayout(false);
 Same();if(ImGui.RadioButton("Guided",Guided))ChooseLayout(true);FocusItem("layout");
 ImGui.TextWrapped(Guided?"Work through Music, Movements and Review. You can revisit any step.":"Edit on one timeline. Wider windows show the movement library and selected block beside it.");
 ImGui.Separator();
 }
 void StudioLibrary(){
 Tint("MOVEMENTS",Mint);
 ImGui.SetNextItemWidth(-1);MovementSearch("##studioSearch","Search movements",ref mappingFilter);
 if(!standardRack){SetAnimationToggle();FileSwitch();}
 bool old=mapShelf;mapShelf=true;
 try{Box("studioShelf",0,0,()=>RackList(false),0x1e1c2b,true);}finally{mapShelf=old;}
 }
 bool GuideCard(int i,float width){
 string title=i==0?"Music":i==1?"Movements":"Review";
 string hint=i==0?"Choose songs":i==1?"Arrange dances":"Rehearse or perform";
 bool active=i==guideStep;
 var p=ImGui.GetCursorScreenPos();
 float h=66*s;
 ImGui.PushStyleColor(ImGuiCol.Button,Color(active?Violet:0x343147u));
 ImGui.PushStyleColor(ImGuiCol.ButtonHovered,Color(active?0xd6c1ffu:0x514568u));
 ImGui.PushStyleColor(ImGuiCol.ButtonActive,Color(active?0xc19effu:0x665581u));
 bool click=ImGui.Button("##guideStep"+i,new V(width,h));FocusItem("guide"+i);if(i==1){FocusItem("zoomGuide");FocusItem("snapGuide");FocusItem("chatGuide");FocusItem("outfitGuide");}
 ImGui.PopStyleColor(3);
 var d=ImGui.GetWindowDrawList();
 bool wide=width>=209*s;
 float inset=wide?57*s:41*s;
 var center=p+new V(wide?29*s:20*s,h/2);
 d.AddCircleFilled(center,(wide?18:13)*s,U(active?Ink:0x242136u));
 string number=(i+1).ToString();
 ImGui.SetWindowFontScale(wide?1.42f:1.12f);try{d.AddText(center-ImGui.CalcTextSize(number)*.5f,U(active?Violet:Mint),number);}finally{ImGui.SetWindowFontScale(1);}
 bool subtitle=ImGui.CalcTextSize(hint).X<=width-inset-8*s;
 float scale=Math.Clamp((width-inset-7*s)/ImGui.CalcTextSize(title).X,0.85f,1.35f);
 ImGui.SetWindowFontScale(scale);
 try{d.AddText(p+new V(inset,subtitle?10*s:(h-ImGui.GetFontSize())*.5f),U(active?Ink:White),title);}
 finally{ImGui.SetWindowFontScale(1);}
 if(subtitle)d.AddText(p+new V(inset,38*s),U(active?0x3a2756u:Muted),hint);
 return click;
 }
 bool ToolTab(string text,bool selected,float width){
 ImGui.PushStyleColor(ImGuiCol.Button,Color(selected?0x554378u:0x302e40u));
 var p=ImGui.GetCursorScreenPos();
 bool click=ImGui.Button(text,new V(width,42*s));
 ImGui.PopStyleColor();
 if(selected)ImGui.GetWindowDrawList().AddLine(p+Pt(3,41),p+new V(width-3*s,41*s),U(Mint),2*s);
 return click;
 }

 // Both layouts edit the same draft. Changing layouts must preserve selection, playhead and history.
 void LayoutEditor(){
 if(Guided){
 if(work.Length==0&&guideStep>(work.NoSong?1:0))SetStage(work.NoSong?1:0);
 Gap(3);float cardWidth=MathF.Floor((W-2*ImGui.GetStyle().ItemSpacing.X)/3);int requested=guideStep;ImGui.BeginDisabled(hearing);
 for(int i=0;i<3;i++){
 if(i>0)Same();
 ImGui.BeginDisabled(i>(work.NoSong?1:0)&&work.Length==0);
 if(GuideCard(i,cardWidth))requested=i;
 ImGui.EndDisabled();
 }
 ImGui.EndDisabled();
 if(requested!=guideStep)SetStage(requested);
 ImGui.TextWrapped(guideStep==0?"Add songs in playback order or start without music. You can add music later.":guideStep==1?"Select a block to insert after it. Right-click a block for options, including Remove block.":"Check the running order. Choose Run set to rehearse or perform from the playhead.");
 EditorBody(false);return;
 }
  if(rack||work.Length==0||hearing){EditorBody(false);return;}
 if(W<970*s){
 bool split=W>=650*s;
 EditorBody(split);
 if(!rack&&!hearing&&!speedEdit&&cutIndex<0){
 if(split){
 float lowerHeight=Math.Max(310*s,ImGui.GetContentRegionAvail().Y-4*s);
 Box("studioLowerLibrary",W*.45f,lowerHeight,StudioLibrary,0x222131,true);Same();
 Box("studioLowerInspector",0,lowerHeight,()=>{
 if(chosen>=0)InspectBlock();else ImGui.TextWrapped("Select a movement to edit its timing or trim. Use + Add to insert a dance.");
 },0x252137,true);
 }else if(ImGui.CollapsingHeader("Movement library"))Box("studioCompact",0,330*s,StudioLibrary,0x222131,true);
 }
 return;}
 float total=W,h=Math.Max(490*s,ImGui.GetContentRegionAvail().Y-4*s);
 bool right=total>=1280*s;float library=Math.Clamp(total*.22f,280*s,365*s);
 Box("studioLibrary",library,h,StudioLibrary,0x222131,true);Same();
 float center=right?W-330*s-ImGui.GetStyle().ItemSpacing.X:0;
 Box("studioCenter",center,h,()=>EditorBody(right),PanelBg,true);
 if(right){Same();Box("studioInspector",0,h,()=>{
 if(chosen>=0&&!speedEdit&&!hearing&&!rack)InspectBlock();
 else{Tint("INSPECTOR",Violet);ImGui.TextWrapped(speedEdit?"Use the timing controls below the timeline.":"Select a dance to edit its timing, trim or loop settings.");}
 },0x252137,true);}
 }
 int guideSource=-1;
 // Keep the input distinct from the picker panel in both editor layouts.
 void MovementSearch(string key,string hint,ref string query){
 ImGui.PushStyleColor(ImGuiCol.FrameBg,Color(0x48425e));
 ImGui.PushStyleColor(ImGuiCol.FrameBgHovered,Color(0x554d70));
 ImGui.PushStyleColor(ImGuiCol.FrameBgActive,Color(0x605481));
 try{ImGui.InputTextWithHint(key,hint,ref query,120);}
 finally{ImGui.PopStyleColor(3);}
 }
 void GuidedPicker(){if(guideSource<0)guideSource=packs.Count==0?1:0;
 float area=W;
 bool split=area>=855*s;
 float height=Math.Clamp(ImGui.GetContentRegionAvail().Y-6*s,302*s,480*s);
 float picker=split?MathF.Floor((area-ImGui.GetStyle().ItemSpacing.X)/2):0;
 Box("guidedPicker",picker,height,()=>{
 float width=MathF.Floor((W-2*ImGui.GetStyle().ItemSpacing.X)/3);
 for(int i=0;i<3;i++){
 if(i>0)Same();
 string name=i==0?"Mod packs":i==1?"Standard emotes":"Performances";
 if(ToolTab(name,guideSource==i,width)&&guideSource!=i){
 guideSource=i;resetMovementScroll=true;mappingFilter=moveFilter="";ReleaseItem();
 }
 }
 ImGui.SetNextItemWidth(Math.Max(100*s,W-114*s));
 if(guideSource==2)MovementSearch("##guidePerf","Search performances",ref moveFilter);
 else MovementSearch("##guideFind",guideSource==0?"Search packs, options or emote IDs":"Search names, commands or IDs",ref mappingFilter);
 Same();if(Btn("Options"))ImGui.OpenPopup("guideOpts");
 if(ImGui.BeginPopup("guideOpts")){
 try{
 ImGui.SetNextItemWidth(90*s);ImGui.InputFloat("If unknown (seconds)",ref blockSec,0,0,"%.2f");
 blockSec=float.IsFinite(blockSec)?Math.Clamp(blockSec,.1f,3600):8;
 Text("Known dances use one full loop.");
 if(guideSource==0){
 ImGui.Separator();SetAnimationToggle();FileSwitch();
 if(Btn("Collapse all")){ActiveShelf.All(false);shelfRows=null;resetMovementScroll=true;ImGui.CloseCurrentPopup();}
 Same();if(Btn("Manage movements")){picked=null;ImGui.CloseCurrentPopup();GoToMappings();}
 }
 }finally{ImGui.EndPopup();}
 }
 int at=chosen>=0?work.Moves[chosen].At+work.Moves[chosen].Length:head;
 Tint((chosen>=0?"Insert after selection   ":"Insert at playhead   ")+Stamp(at),Mint);
 if(live>0){if(W>490*s)Same();if(Btn("+ Current emote "+live))AddFromLibrary(live,"Emote "+live,(int)(1000*blockSec));}
 Box("guidedRows"+guideSource,0,0,()=>{
 if(guideSource==0){if(scan!=null)Tint("Scanning...");else if(packs.Count==0)ImGui.TextWrapped("No packs loaded. Choose Standard emotes or scan your Penumbra folder in Settings.");else MovementShelf();}
 else if(guideSource==1)GameRack();
 else{
 bool oldMap=mapShelf,oldMove=moveShelf;
 try{mapShelf=false;moveShelf=true;RackList(false);}finally{mapShelf=oldMap;moveShelf=oldMove;}
 }
 },0x1e1c2b,true);
 },0x222131,true);
 if(split)Same();
 if(chosen>=0)Box("guidedSelection",0,split?height:310*s,()=>{
 ChoreoTools(false);Gap(3);InspectBlock();
 },0x252137,true);
 else if(split)Box("guidedIntro",0,height,()=>{
 Tint("ADD A MOVEMENT",Violet);
 ImGui.TextWrapped("Choose a source on the left. Open a pack or search for a dance, then click + Add. You can also drag a movement onto the timeline.");
 Gap();ImGui.TextWrapped("Select a block to edit it or insert another dance after it. Click the ruler to place the next dance at the playhead.");
 },0x252137,true);
 }

 bool studioReview;
 // Both layouts edit the same playback preferences. Consent belongs only to the live run.
 void ReviewPlayback(){
 Gap();ImGui.Separator();Gap();Tint("PLAYBACK",Mint);
 ImGui.TextWrapped("If you change or cancel a dance");FocusItem("manual");
 ImGui.SetNextItemWidth(Math.Min(W,440*s));
 if(ImGui.BeginCombo("##onManual",responses[(int)intervention])){
 for(int i=0;i<responses.Length;i++)if(ImGui.Selectable(responses[i],i==(int)intervention))intervention=(Intervention)i;
 ImGui.EndCombo();}
 ImGui.TextWrapped(intervention switch{
 Intervention.Stop=>"Music and cues stop together.",
 Intervention.Pause=>"Music pauses. Use Resume cues to rejoin at the paused position.",
 Intervention.Free=>"Music continues. Choose Resume cues when you are ready.",
 _=>"Music continues. Motif tries the next cue once if you are idle."});
 Gap();AutoMiniOption();
 Gap();Tint("TIMELINE",Mint);
 ImGui.TextWrapped("Gaps hold the last dance. Loop timing is estimated. Stop ends music and cues. If others still see you dancing, take a step in XIV when safe.");
 Gap();
 }
 // Keep setup inside Studio. The game must receive outside clicks so the dancer can return to idle.
 bool runSetup;
 void OpenRunSetup(){BeginReportRun();wardrobeConsent=false;wardrobeNotice="";cueConsent=false;EndCast();compatChoice=true;compatConsent=false;danceDetails=false;broadcastLevel=1;playerSyncResult=null;musicMode=1;packReturn="";CheckDances();runSetup=true;
#if SOUNDTRACK_LAB
 PickRun(RunChoices.DefaultMode(work.Audio.Length>0));
#endif
  }
 void CancelRunSetup(){
#if SOUNDTRACK_LAB
 CloseSoundtrack();
#endif

 runSetup=compatChoice=compatConsent=false;
 EndCast();
 }
 void RunSetupPanel(){
 if(Btn("Close Run Set")){CancelRunSetup();return;}FocusItem("closeRun");
 ImGui.TextWrapped("You can click back into XIV to stop your emote. Your choices stay here.");
 Box("runOptions",0,0,ShowRun,PanelBg,true);
 }
 void TrackTiming(){
 JoinRow(144);
 if(StudioAction("+ Speed",144))EditSpeed(Array.FindIndex(work.Speeds,k=>k.At==head),Math.Min(head,work.Length-1));
 Explain("Place a speed key at the playhead.");
 JoinRow(155);
 if(StudioAction("+ Expression",155)){
 int at=Array.FindIndex(work.Moves,b=>head>=b.At&&head<b.At+b.Length);
 if(at<0)feedback="Place the playhead inside a dance first.";
 else{markIndex=-1;chosen=at;expressionOffset=head-work.Moves[at].At;ImGui.OpenPopup("addExpression");}
 }
 if(ImGui.BeginPopup("addExpression")){
 try{ExpressionControls(work.Moves[chosen]);}finally{ImGui.EndPopup();}
 }
 JoinRow(132);ChoreoTools(true);
 JoinRow(330);
 ImGui.SetNextItemWidth(Math.Clamp(W-132*s-ImGui.GetStyle().ItemSpacing.X,80*s,310*s));
 ImGui.InputTextWithHint("##markName","Marker name",ref markerName,48);
 JoinRow(132);if(StudioAction("+ Marker")){
 string name=string.IsNullOrWhiteSpace(markerName)?"Mark "+(work.Marks.Length+1):markerName.Trim();
 if(work.Marks.Any(m=>m.At==head))feedback="A marker already exists here.";
 else{ApplySet(work with{Marks=work.Marks.Append(new CuePoint(head,name)).OrderBy(m=>m.At).ToArray()});markerName="";}}

 if(markIndex>=0){
 if(Btn("Rename marker")&&markerName.Trim()!=""){var a=work.Marks.ToArray();a[markIndex]=a[markIndex] with{Name=markerName.Trim()};ApplySet(work with{Marks=a});}
 JoinRow(150);if(Btn("Remove marker"))ApplySet(work with{Marks=work.Marks.Where((_,i)=>i!=markIndex).ToArray()});
 }
 }
 void EditorBody(bool side){
 if(runSetup){RunSetupPanel();return;}
 bool music=Guided&&guideStep==0,review=Guided?guideStep==2:studioReview;
 if(!Guided){Tint("STUDIO",Mint);Same();Tint(work.Length==0?"Choose music or begin with a movement.":rack?"Choose Movements to arrange dances.":"Click the ruler to seek. Right-click a block for options, including Remove block.");}
 if(music){if(!hearing)rack=true;Tint("SOUNDTRACK",Mint);}
 else if(review)Tint("REVIEW",Mint);
 if(work.Audio.Length==0&&!hearing&&(music||rack||!work.NoSong)){
 if(MainButton(work.NoSong?"Continue without music":"Start without music")){StartDanceOnly();return;}
 ImGui.TextWrapped("The last movement sets the end time. You can add songs later.");
 }
 if(work.Length==0){
 if(work.NoSong&&!rack&&!music){Tint("Choose your first movement",Mint);GuidedPicker();return;}
 EmptyLane();
 rack=true;RackBody();return;}
 ImGui.SetNextItemWidth(W*.43f);
 ImGui.SliderFloat("##scale",ref zoomSet,1,32,"Zoom %.1fx");FocusItem("zoomGuide");zoomSet=float.IsFinite(zoomSet)?Math.Clamp(zoomSet,1,32):1;
 Explain("Scroll over the timeline to zoom at the pointer.");
 Same();ImGui.BeginDisabled(zoomSet<=1);ImGui.SetNextItemWidth(-1);ImGui.SliderInt("##pan",ref windowStart,0,work.Length-(int)(work.Length/zoomSet),"Pan");ImGui.EndDisabled();SetTimeline(review);if(!rack&&!ImGui.IsMouseDown(ImGuiMouseButton.Left))ReleaseItem(); 
 Gap(2);
 if(work.NoSong)Tint("Dance only   /   No soundtrack",Mint);else if(work.SilentMs>0)Tint(SilentWarning(work),Amber);
 if(!music&&!review){if(StudioAction("+ Cue",132)){EndSetAudio();EditCue(null,Math.Min(head,work.Length-1));}FocusItem("chatGuide");JoinRow(160);if(StudioAction("+ Wardrobe",160)){EndSetAudio();EditOutfit(null,Math.Max(0,Math.Min(head,work.Length-1)));}FocusItem("outfitGuide");
 if(!rack&&!hearing&&!speedEdit)TrackTiming();else JoinRow(132);}
 if(!review&&work.Audio.Length>0){if(StudioAction("Trim song")&&TrimTarget()>=0){OpenCut(TrimTarget());return;}Explain(("Trim "+TrimLabel(TrimTarget())).Replace("%","%%"));JoinRow(100);}
 ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,Pt(10,12));ImGui.Checkbox("Snap",ref snapSet);FocusItem("snapGuide");ImGui.PopStyleVar();
 Explain("Align the playhead, moved blocks and resized edges to beats and markers. Turn off for free positioning.");
 if(!hearing&&!review&&work.Audio.Length>0){JoinRow(300);Tint(Fit("Selected song   /   "+TrimLabel(TrimTarget()),W-8*s),Mint);}
 ImGui.Separator();
 Gap(2);if(StudioAction(sequence!=null?"Stop set":hearing?"Stop preview":work.NoSong?"Preview timing":"Play preview",156)){speedEdit=false;if(hearing)StopMini();else PreviewSet(head>=work.Length?0:head);}FocusItem("previewSet");
 Explain(sequence==null?(work.NoSong?"Run the timeline without dancing.":"Preview audio only at the playhead."):"Stop music and cues and try to end the current dance.");JoinRow(156);if(StudioAction("Return to start",156)){speedEdit=false;EndSetAudio();head=0;windowStart=0;}Explain("Stop preview and move the playhead to 00:00.");
 string clock=Stamp(head)+" / "+Stamp(work.Length);JoinRow(ImGui.CalcTextSize(clock).X/s);ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,new V(0,Math.Max(0,(44*s-ImGui.GetFontSize())/2)));ImGui.AlignTextToFramePadding();ImGui.PopStyleVar();Tint(clock,Mint);if(!hearing&&(!Guided||review)){
 if(!Guided){JoinRow(150);if(StudioAction(studioReview?"Back to editing":"Review set",150))studioReview=!studioReview;}
 JoinRow(132);if(StudioAction("Run set",132,true)){OpenRunSetup();return;}FocusItem("run");}
 if(!hearing&&!PairMode){compatChoice=compatConsent=false;if(broadcast)EndCast();}
 if(hearing)return;
 if(review){
 ReviewPlayback();
 Tint($"{work.Audio.Length} tracks   /   {work.Moves.Length} movements   /   {work.Speeds.Length} speed keys",Mint);
 if(work.Moves.Length==0)Tint("Choose Movements to add your first dance.",Amber);
 foreach(var m in work.Moves.OrderBy(m=>m.At))Text(Fit(Stamp(m.At)+"   -   "+Stamp(m.At+m.Length)+"     "+m.Name,W));
 return;}
 if(music){RackBody();return;}
 if(speedEdit){SpeedInspector();return;}
 ImGui.Separator();
 if(Guided){GuidedPicker();return;}
 float tabWidth=MathF.Floor((Math.Min(W,720*s)-ImGui.GetStyle().ItemSpacing.X)/2);
 void SwitchTool(bool songs){
 rack=songs;moveShelf=mapShelf=false;ReleaseItem();
 }
 if(ToolTab("Music",rack,tabWidth))SwitchTool(true);FocusItem("studioTools");
 Explain("Add songs, change their order or right-click a song to trim it.");Same();
 if(ToolTab("Movements",!rack,tabWidth))SwitchTool(false);FocusItem("studioMoves");
 if(rack){RackBody();return;}
 Gap(3);
 if(StudioAction("+ Movement",154,true))ImGui.OpenPopup("moves");

 if(ImGui.BeginPopup("moves")){
 try{
 Tint("MOVEMENT LENGTH",Mint);
 Text("Known dances use one full loop.");
 ImGui.SetNextItemWidth(90*s);ImGui.InputFloat("If unknown (seconds)",ref blockSec,0,0,"%.2f");
 blockSec=float.IsFinite(blockSec)?Math.Clamp(blockSec,.1f,3600):8;
 ImGui.Separator();
 QuickMovements();if(live>0&&ImGui.Selectable("Current emote "+live))AddFromLibrary(live,"Emote "+live,(int)(1000*blockSec));
 foreach(var m in mixes.Where(m=>!m.Disabled&&m.Id>0)){
 if(ImGui.Selectable(m.Name+"  /  "+m.Id+"##"+m.Audio)){AddFromLibrary(m.Id,m.Name,NextLength(m.Duration),LoopMillis(m.Duration));break;}}
 if(live==0&&!mixes.Any(m=>!m.Disabled)&&Choices().Length==0)Tint("No match yet. Capture a dance in Movement library.");
 }finally{ImGui.EndPopup();}}
 if(chosen>=0){
 if(W>480*s)Same();
 ChoreoTools(false);
 Tint("Insert after selection at "+Stamp(work.Moves[chosen].At+work.Moves[chosen].Length),Mint);
 }else{
 if(W>430*s)Same();
 ImGui.AlignTextToFramePadding();Tint("Insert at playhead   "+Stamp(head),Mint);
 }
 Gap(7);if(side)return;
 if(chosen>=0)Box("blockInspector",0,240*s,InspectBlock,0x252137,true);
 else Tint("Select a block to trim, split or repeat it.");
 }
 enum Intervention {Stop,Pause,Free,Rejoin}
 // Protocol v1. A room clock drives independent dancer timelines. No game or network calls.
 sealed record Beat(int Version,Guid Room,Guid Leader,long Number,long Sent,int At,int End,bool Paused);
 interface IBeatLink {void Send(Beat beat);void Pump(long now);}
 sealed class Follower(Guid room,Guid leader){
 public Beat Last{get;private set;}
 public bool Receive(Beat b,long now){
 if(b==null||b.Version!=1||b.Room!=room||b.Leader!=leader||b.Number<1||b.Sent<0||b.Sent>now||now-b.Sent>=1500||
 b.At<0||b.End<=0||b.At>b.End||Last!=null&&(b.Number<=Last.Number||b.Sent<Last.Sent||b.End!=Last.End))return false;
 Last=b;return true;
 }
 // now is in the conductor's monotonic time domain. A remote link will need clock calibration.
 public int Position(long now){
 if(Last==null||now<Last.Sent||now-Last.Sent>=1500)return -1;
 return (int)Math.Min(Last.End,Last.At+(Last.Paused?0L:now-Last.Sent));
 }
 }
 sealed class DelayLink(Follower receiver,int delay):IBeatLink{
 readonly Queue<Beat> pending=new();
 public void Send(Beat beat){if(pending.Count>=32)pending.Dequeue();pending.Enqueue(beat);}
 public void Pump(long now){while(pending.TryPeek(out var b)&&now-b.Sent>=delay)receiver.Receive(pending.Dequeue(),now);}
 }
 // Local rehearsal simulation only. These snapshots never travel through the Motif Live audio relay.
 sealed class Conductor(Guid room,Guid leader,IBeatLink[] links){
 long number;Beat prior;
 public void Tick(long now,int at,int end,bool paused){
 if(prior==null||now-prior.Sent>=100||prior.Paused!=paused||Math.Abs(at-prior.At-(paused?0:now-prior.Sent))>100){
 prior=new Beat(1,room,leader,++number,now,at,end,paused);
 foreach(var link in links)link.Send(prior);
 }
 foreach(var link in links)link.Pump(now);
 }
 }
 sealed class SyncTrial{
 readonly Guid room=Guid.NewGuid(),leader=Guid.NewGuid();
 public readonly Follower A,B;
 readonly Conductor clock;
 public readonly Sequence Score;
 public long SilentUntil;
 public SyncTrial(Routine set,bool ranges){
 Score=new Sequence(set,0,true,Intervention.Stop,0,ranges);
 A=new(room,leader);B=new(room,leader);
 clock=new(room,leader,[new DelayLink(A,60),new DelayLink(B,320)]);
 }
 public void Update(long now,int at,bool paused){
 if(now>=SilentUntil)clock.Tick(now,at,Score.Timeline.Length,paused);
 }
 public int CueAt(int at){
 int i=Array.BinarySearch(Score.Starts,at);return i<0?~i-1:i;
 }
 }
 void SyncPanel(SyncTrial test){
 long now=Environment.TickCount64;
 ImGui.Separator();Tint("GROUP REHEARSAL    /    Local simulation",Mint);
 Text("Leader   "+Stamp(head)+(paused?"   Paused":""));
 void Row(string name,Follower f){
 int pos=f.Position(now);
 if(pos<0){Tint(name+(f.Last==null?"   Connecting...":"   Stale / waiting for update"),Amber);return;}
 int idx=test.CueAt(pos);
 var cue=idx<0?"Lead-in":"Cue "+(idx+1)+" / "+test.Score.Cues[idx].Name;
 string line=$"{name}   {Stamp(pos)}   {pos-head:+0;-0;0} ms   {test.Score.Speed.Value(pos):0.#}%   "+cue;
 Text(Fit(line,W));Explain(line.Replace("%","%%"));
 }
 Row("A   60 ms",test.A);Row("B   320 ms",test.B);
 if(now<test.SilentUntil)Tint("Updates interrupted for test",Amber);
 else if(Btn("Drop updates for 3 seconds"))test.SilentUntil=now+3000;
 Same();Tint("Timing only. No connection or emotes.");
 }
 // Cues are requests. The observed game emote is their acknowledgement. A temporary zero during
 // a transition is different from a confirmed cancellation. Keep the grace period and policy together.
 sealed class Sequence{
 public StageCursor Stage;
#if SOUNDTRACK_LAB
 public int LastSent;
 public ulong RunActor;
#endif
 public SyncTrial Trial;
 public bool Compatible;
 public readonly int[] Starts;public readonly Move[] Cues;public readonly Curve Speed; public bool SpeedBlocked;
 public readonly bool Rehearsal;
 public readonly Intervention Policy;
 public (int Block,int Offset) LastFace=(-1,-1);
 public int Next,Current=-1,Expected;
 public bool Suspended,Stopped,OpenMini;
 public string Status="Ready";
 int observed,prior;
 long pendingUntil,zeroSince=-1,firstConfirmed=-1,confirmedAt;
 int idleLimit=300;
 public Action<int,string,int,int,int> HostTrace;
 public Action<string> Trace;public bool SlotStartup,Detailed;
 void Report(string kind,int at,int live,long now){
 if(Trace==null||Rehearsal)return;
 HostTrace?.Invoke(Expected,kind,Current+1,at,live);
 Trace($"{kind} | cue={Current+1} expected={Expected} live={live} idleMs={(zeroSince<0?0:now-zeroSince)} previous={observed} atMs={at} policy={Policy}"+(Detailed?$" limitMs={idleLimit} retries={retries}":""));
 }
 public readonly bool UseRanges;public Sequence(Routine set,int from,bool rehearsal,Intervention policy,int initial,bool ranges=true){UseRanges=ranges;
  Timeline=set;Stage=new(from);
 Policy=policy;Rehearsal=rehearsal;observed=initial;
 // Work out the same loop boundaries regardless of the playhead position.
 int start=from;
 var plan=new List<Move>();var boundaries=new List<int>();
 foreach(var m in set.Moves.OrderBy(m=>m.At)){
 if(m.Range!=null&&!m.Range.Fits(3600000))throw new InvalidOperationException("Check animation range for "+m.Name);if(m.At+m.Length<=0)continue;
 if(m.Id<1||m.Id>65535)throw new InvalidOperationException("Invalid emote ID. Replace the block.");
 int at=m.At;
 if(plan.Count>0){
 var prev=plan[^1];if(UseRanges&&prev.Range!=null)prev=prev with{LoopMs=prev.Range.SpanMs};
 if(prev.Wait&&prev.Id!=m.Id){
 if(prev.LoopMs<250||prev.LoopMs>3600000)throw new InvalidOperationException("Finish loop needs Loop (ms) in Edit timing for emote "+prev.Id+".");
 long due=HasRates(set)?new Curve(set.Speeds,boundaries,plan).Finish(prev.At,at,prev.LoopMs,m.At+m.Length):prev.At+((at-prev.At+(long)prev.LoopMs-1)/prev.LoopMs)*prev.LoopMs;
 if(due>=m.At+m.Length)throw new InvalidOperationException("Finish loop would skip emote "+m.Id+". Extend its block or disable Finish loop.");
 at=(int)due;
 }}
 boundaries.Add(at);plan.Add(m with{At=at,Length=m.At+m.Length-at,
 Expressions=m.Expressions.Where(e=>e.OffsetMs>=0&&e.OffsetMs<m.Length).OrderBy(e=>e.OffsetMs).ToArray()});
 }
  Speed=new Curve(set.Speeds,boundaries,plan);
 for(int i=0;i<plan.Count;i++){
 var m=plan[i];
 int end=i+1<plan.Count?plan[i+1].At:Math.Max(set.Length,m.At+m.Length);
 plan[i]=m with{Length=end-m.At};
 }
 Cues=plan.Where(m=>m.At+m.Length>start).ToArray();
 Starts=Cues.Select(m=>m.At).ToArray();if(Cues.Length>0&&Cues[0].At<start){
 var m=Cues[0];Cues[0]=m with{At=start,Length=m.At+m.Length-start};
 }
 }
 public readonly Routine Timeline;
 long retryAt;
 int retries;
 public bool Waiting=>pendingUntil!=0||retryAt!=0;
 public string Review(){
 int count=0,first=-1;
 for(int i=0;i+1<Cues.Length;i++){
 if(Cues[i].Id==Cues[i+1].Id||Cues[i].Length>=1000)continue;
 count++;if(first<0)first=Cues[i].At;
 }
 return count==0?"":$"{count} quick change(s) under 1s. Rehearse from {Stamp(first)}.";
 }
  public bool AutoRejoin {get;private set;}
 public void Interrupt(string reason,bool failure=false){
 AutoRejoin=!failure&&Policy==Intervention.Rejoin&&Next<Cues.Length;
 Expected=0;pendingUntil=retryAt=0;zeroSince=-1;
 Suspended=true;Stopped=Policy==Intervention.Stop&&!failure;Status=reason;
 }
 public void Resume(int at,int live){
 AutoRejoin=false;Suspended=false;Expected=0;pendingUntil=retryAt=0;observed=live;zeroSince=-1;
 Next=Array.FindIndex(Cues,m=>m.At+m.Length>at);
 if(Next<0)Next=Cues.Length;
 Current=-1;Status="Cues resumed";
 }
 public void Step(int at,int live,long now,Func<ushort,bool> send){
  if(Stopped)return;
 if(Suspended){
 if(!AutoRejoin||at<Cues[Next].At)return;
 AutoRejoin=false;
 if(live!=0||at-Cues[Next].At>250||at>=Cues[Next].At+Cues[Next].Length){
 Status="Rejoin skipped";return;
 }
 Resume(at,live);
 }
 if(!Rehearsal){
 if(Waiting&&live==Expected){
 pendingUntil=retryAt=0;observed=live;confirmedAt=now;zeroSince=-1;Status=Cues[Current].Name;
 if(Current==0&&firstConfirmed<0)firstConfirmed=now;
 Report("confirmed",at,live,now);
 }else if(retryAt!=0){
 // The previous emote can finish between attempts. Only retry while
 // this cue is current, and never send over a different active emote.
 if(live!=prior&&!LaunchIdle(live)){
 Report("interruption while retrying",at,live,now);
 Interrupt("Movement changed while retrying emote "+Expected);return;
 }else if(at>=Cues[Current].At+Cues[Current].Length||Next<Cues.Length&&at>=Cues[Next].At){
 Report("retry expired",at,live,now);
 retryAt=0;Expected=0;observed=live;Status="Missed dance ended";
 }else{
 if(now<retryAt)return;
 retryAt=0;retries++;Report("retry",at,live,now);
 RequestDance(at,live,now,send);return;
 }
 }else if(pendingUntil!=0){
 if(live!=prior&&!LaunchIdle(live)){Report("unexpected while waiting",at,live,now);Interrupt($"Manual emote detected ({Expected} to {live})");return;}
 else if(now>=pendingUntil){Report("timeout",at,live,now);Interrupt("Emote "+Expected+" was not confirmed",true);return;}
 else return;
 }
 if(live!=observed){
 // Preparation can capture a different standing pose from the one
 // reported at launch. Keep the same rule while waiting between cues.
 if(Expected==0){
 if(live==0||LaunchIdle(observed)&&LaunchIdle(live))observed=live;
 }else if(LaunchIdle(live)){
 bool finishing=CanFinishStanding(Expected,(zeroSince<0?now:zeroSince)-confirmedAt);
 if(live==0||finishing){
 if(zeroSince<0){
 zeroSince=now;
 // Only the first confirmed cue gets startup tolerance. Never retry a cancelled emote.
 idleLimit=SlotStartup&&Current==0&&firstConfirmed>=0&&now-firstConfirmed<1500?900:300;
 Report("idle",at,live,now);
 }
 // A short idle flicker can recover. A completed one-shot releases the
 // movement without replaying it or moving the next cue forward.
 if(finishing){
 if(now-zeroSince<idleLimit&&(Next>=Cues.Length||at<Cues[Next].At))return;
 Report("one-shot complete",at,live,now);
 observed=live;Expected=0;zeroSince=-1;Status="Movement complete";
 }else if(now-zeroSince<120&&Next<Cues.Length&&Cues[Next].At<=at&&at<Cues[Next].At+Cues[Next].Length&&Cues[Next].Id!=Expected){
 observed=0;zeroSince=-1;
 }else if(now-zeroSince<idleLimit)return;
 }
 }
 if(live!=observed){Report("interruption",at,live,now);Interrupt(live==0?$"Emote {observed} went idle for {now-zeroSince} ms":$"Movement changed from {observed} to {live}");return;}
 }else{if(zeroSince>=0)Report("recovered",at,live,now);zeroSince=-1;}
 }
 if(Next>=Cues.Length||Cues[Next].At>at)return;
 while(Next<Cues.Length&&Cues[Next].At+Cues[Next].Length<=at)Next++;
 if(Next>=Cues.Length||Cues[Next].At>at)return;
 Current=Next++;var m=Cues[Current];
 Expected=m.Id;Status=m.Name;confirmedAt=now;retries=0;Report("cue",at,live,now);
 if(Rehearsal||live==Expected)return;
 prior=live;
 RequestDance(at,live,now,send);
 }
 void RequestDance(int at,int live,long now,Func<ushort,bool> send){
 var m=Cues[Current];
 try{
 if(!send((ushort)m.Id)){
 Report(retries>=2?"declined after 3 attempts":"declined",at,live,now);
 if(retries>=2){Interrupt("Game declined emote "+m.Id+" after 3 attempts",true);return;}
 retryAt=now+300;
 Status=$"Emote {m.Id} declined. Retrying {retries+1}/2";
 return;
 }
 Status=m.Name;
 pendingUntil=now+3000;
#if SOUNDTRACK_LAB
 LastSent=m.Id;
#endif
 }catch{Report("send failed",at,live,now);Interrupt("Could not send emote "+m.Id,true);}
 }
 }
 Sequence sequence;
 Intervention intervention=Intervention.Stop;
 int editLoop;
 static readonly string[] responses={"Stop set","Pause set","Keep music, suspend cues","Rejoin at next cue if idle"};
 sealed record Host(ushort Id,string Motion,string Name,bool Cheer=false);
 // Only verified looping Cheer variants participate. Plain /cheer is a one-shot.
 static readonly Host[] CheerHosts=[
 new(65,"sp10","/cheeronblue",true),
 new(66,"sp11","/cheerwaveyellow",true),
 new(67,"sp12","/cheerjumpred",true),
 new(264,"sp47","/cheeronbright",true),
 new(265,"sp48","/cheerwaveviolet",true),
 new(266,"sp49","/cheerjumpgreen",true),
 new(310,"sp73","/cheerrhythmred",true),
 new(311,"sp74","/cheerlightyellow",true),
 new(314,"sp78","/cheeronorange",true),
 new(315,"sp79","/cheerwavepink",true),
 new(316,"sp80","/cheerjumpindigo",true),
 new(321,"sp86","/cheerrhythmviolet",true),
 new(322,"sp87","/cheerrhythmbright",true),
 new(323,"sp88","/cheerlightblue",true),
 new(324,"sp89","/cheerlightgreen",true)];
 static readonly Host[] Hosts=[new(174,"dance10","Side Step"),new(173,"dance09","Box Step"),new(198,"dance15","Manderville Mambo"),new(109,"dance01","Bomb Dance"),new(119,"dance04","Gold Dance"),new(217,"dance18","Lali Hop"),new(118,"dance03","Thavnairian Dance"),new(120,"dance02","Sundrop Dance"),new(126,"dance05","Moogle Dance"),new(129,"dance06","Eastern Dance"),new(145,"dance07","Moonlift Dance"),new(176,"dance08","Yol Dance"),new(185,"dance11","Get Fantasy"),new(186,"dance12","Popoto Step"),new(192,"dance13","Heel Toe"),new(193,"dance14","Goobbue Do"),new(212,"dance17","Flame Dance"),new(269,"dance19","Lop Hop")];
 static readonly Host[] DanceHosts=[new(216,"dance16","Bee's Knees"),..Hosts];
 // These verified standard loops are sources only. Never allocate one as a
 // spare, since its binding is longer than the dance PAP name field.
 static readonly Host[] StandardSources=[
 new(130,"loop_emot01","/rangerpose1r"),
 new(131,"loop_emot03","/rangerpose2r"),
 new(132,"loop_emot02","/rangerpose3r"),
 new(134,"loop_emot04","/rangerpose1l"),
 new(135,"loop_emot06","/rangerpose2l"),
 new(136,"loop_emot05","/rangerpose3l"),
 new(143,"loop_emot07","/playdead"),
 new(155,"loop_emot10","/squats"),
 new(156,"loop_emot08","/pushups"),
 new(157,"loop_emot09","/situps"),
 new(158,"loop_emot11","/breathcontrol"),
 new(164,"loop_emot12","/attention"),
 new(165,"loop_emot13","/atease"),
 new(166,"loop_emot14","/box"),
 new(169,"loop_emot15","/tremble"),
 new(170,"loop_emot16","/winded"),
 new(180,"loop_emot17","/sweat"),
 new(181,"loop_emot18","/shiver"),
 new(187,"loop_emot19","/hum"),
 new(188,"loop_emot20","/confirm"),
 new(189,"loop_emot21","/scheme"),
 new(196,"loop_emot22","/reprimand"),
 new(203,"loop_emot23","/lean"),
 new(214,"loop_emot25","/guard"),
 new(215,"loop_emot26","/malevolence"),
 new(222,"loop_emot24","/wringhands"),
 new(248,"loop_emot27","/spirit"),
 new(273,"loop_emot28","/slump"),
 new(279,"loop_emot29","/attend"),
 new(294,"loop_emot30","/rage"),
 new(328,"loop_emot31","/cackle"),
 new(332,"loop_emot32","/lookback")];
 // Songbird binds to the same length spNN animation names as looping cheers.
 static readonly Host Songbird=new(149,"sp05","Songbird",true);
 static Host Native(int id)=>id==Songbird.Id?Songbird:Array.Find(DanceHosts,h=>h.Id==id)??Array.Find(StandardSources,h=>h.Id==id)??Array.Find(CheerHosts,h=>h.Id==id);
 static string LoopSuffix(Host h)=>(h.Cheer?"/emote_sp/":"/emote/")+h.Motion+"_loop.pap";
 const string CanonicalLoop="/emote/dance16_loop.pap";
 static string Dest(string key,Host h)=>key.Replace(CanonicalLoop,LoopSuffix(h),StringComparison.OrdinalIgnoreCase);
 static void SongbirdStarts(Dictionary<string,string> redirects,string[] paths,Host host,LibraryItem item,string file){
 if(host!=Songbird)return;
 // Only mirror starts explicitly mapped to this same PAP. Preserve separate race-specific intros.
 foreach(var k in paths){
 var start=Dest(k,host).Replace("sp05_loop.pap","sp05_start.pap",StringComparison.OrdinalIgnoreCase);
 if(item.Source.Paths.Contains(start,StringComparer.OrdinalIgnoreCase))redirects[start]=file;
 }
 }
 static string[] Bases(LibraryItem item,Host h)=>item.Source.Paths.Where(k=>SlotPath(k)&&k.EndsWith(LoopSuffix(h),StringComparison.OrdinalIgnoreCase)).Select(k=>k.ToLowerInvariant().Replace(LoopSuffix(h),CanonicalLoop)).Distinct().ToArray();
 sealed record SlotPlan(Routine Routed,LibraryItem[] Items,Host[] Used,Host[] Sources,Dictionary<Host,string[]> FamilyPaths){
 public string[] Paths=>FamilyPaths[First];
 public Host First=>Sources[0];
 public LibraryItem A=>Items[0];public LibraryItem B=>Items.ElementAtOrDefault(1);}
 static unsafe bool Available(ushort id){
 var state=UnlockService();
 return state!=null&&state->IsEmoteUnlocked(id);}
 bool ReadyHosts()=>!PairMode||sheets==null?unlockCheck():HostEligible(pendingPair.First.Id)&&pendingPair.Used.All(h=>HostEligible(h.Id));

 bool HostEligible(ushort id)=>HostUnlocked(id)||prefs.MovementCommandFallback&&MovementCommand(id)!=null;
 // Build a separate routing plan. A temporary host emote must not replace the authored ID in sets.json.
 static SlotPlan RoutePair(Routine set,IEnumerable<LibraryItem> options,Func<ushort,bool> unlocked=null,Func<string,bool> exists=null,HashSet<int> selected=null,Func<ushort,bool> preferred=null){

 var groups=set.Moves.OrderBy(m=>m.At).Where(m=>Native(m.Id)!=null).GroupBy(m=>m.Id)
 .Where(g=>selected?.Contains(g.Key)==true||g.Select(m=>m.SourceKey).Distinct().Count()>1||g.Count()>1&&g.Any(m=>string.IsNullOrWhiteSpace(m.SourceKey))).ToArray();
 if(groups.Length==0)throw new InvalidOperationException("Link two different replacements for the same dance first.");
 var list=options.ToLookup(i=>i.Key);
 var links=new List<(int Id,string Key)>();
 var entries=new List<LibraryItem>();var origins=new List<Host>();
 var families=new Dictionary<Host,string[]>();
 foreach(var g in groups){
 var source=Native(g.Key);
 foreach(var block in g.DistinctBy(m=>m.SourceKey)){
 var key=block.SourceKey;
 if(string.IsNullOrWhiteSpace(key))throw new InvalidOperationException($"Choose Link dance on each unlinked {source.Name} block. For imports, match each dance to a modded option instead of the standard emote.");
 var match=list[key].Where(i=>Bases(i,source).Length>0).ToArray();
 if(match.Length!=1){

 string issue=match.Length==0?"No matching":"More than one matching";
 throw new LoopLinkError(block,$"{issue} {source.Name} loop for {block.Name} at {Stamp(block.At)}.\nRescan the Movement Library. If this persists, relink this block under Advanced.");
 }
 // Only replacements competing for the same emote must agree on a character path.
 var paths=Bases(match[0],source);
 if(families.TryGetValue(source,out var prior)){
 var overlap=prior.Intersect(paths).ToArray();
 if(overlap.Length==0){
 string Codes(string[] keys)=>string.Join(", ",keys.Select(k=>k.Split('/')[2]).Distinct());
 throw new LoopLinkError(block,$"{source.Name} replacements share no character loop paths. {block.Name} at {Stamp(block.At)} uses {Codes(paths)}. Earlier choices use {Codes(prior)}. Relink a matching variant under Advanced.");
 }
 paths=overlap;
 }
 families[source]=paths;
 links.Add((g.Key,key));entries.Add(match[0]);origins.Add(source);
 }}
 var items=entries.ToArray();
 if(items.Select(i=>i.Source.File).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=items.Length)throw new InvalidOperationException("Choose distinct dance files.");
 var pool=origins.Any(h=>h.Cheer)?DanceHosts.Concat(CheerHosts).ToArray():DanceHosts;
 var busy=pool.Where(h=>set.Moves.Any(m=>m.Id==h.Id)).ToArray();
 var free=pool.Except(busy).ToArray();
 var open=free.Where(h=>unlocked?.Invoke(h.Id)??h.Id==174).ToArray();
 if(preferred!=null)open=open.OrderByDescending(h=>preferred(h.Id)).ToArray();
 var native=origins.Distinct().ToArray();
 var locked=native.Where(h=>unlocked!=null&&!unlocked(h.Id)).ToArray();
 if(locked.Length!=0&&exists!=null&&native.Length>1)throw new InvalidOperationException("Unlock "+string.Join(", ",locked.Select(h=>h.Name))+" before performing.");
 // Reserve constrained emotes first, sharing the spare pool across the whole set.
 var targets=origins.ToArray();
 var reserved=new HashSet<Host>();
 var requests=native.Select(source=>{
 var slots=Enumerable.Range(0,origins.Count).Where(i=>origins[i]==source).Skip(1).ToArray();
 var choices=families[source].Where(k=>exists==null||exists(Dest(k,source)))
 .Select(k=>open.Where(h=>h.Cheer==source.Cheer&&(exists==null||exists(Dest(k,h)))).ToArray()).ToArray();
 return (source,slots,choices);
 }).Where(g=>g.slots.Length>0).OrderBy(g=>g.choices.SelectMany(x=>x).Distinct().Count()-g.slots.Length);
 foreach(var (source,slots,choices) in requests){
 int need=slots.Length;
 var used=new List<Host>();var seen=new HashSet<Host>();
 foreach(var match in choices){
 seen.UnionWith(match);
 var candidates=match.Where(h=>!reserved.Contains(h)).Take(need).ToList();
 if(candidates.Count>used.Count)used=candidates;
 if(used.Count==need)break;
 }
 if(used.Count<need){
 string Reason(string why,IEnumerable<Host> group)=>group.Any()?" "+why+": "+string.Join(", ",group.Select(h=>h.Name))+".":"";
 throw new InvalidOperationException($"{source.Name} - Need {need} extra hosts. Found {used.Count} together."+(source.Cheer?$" Requires {need} unused, eligible looping Cheer emote(s).":"")+Reason("Available",used)+Reason("In set",busy)+Reason("Locked",free.Except(open))+Reason("Missing loop",open.Except(seen))+Reason("Reserved",reserved));
 }
 for(int i=0;i<need;i++){targets[slots[i]]=used[i];reserved.Add(used[i]);}
 }
 var map=links.Zip(targets).ToDictionary(p=>p.First,p=>(int)p.Second.Id);
 return new(set with{Moves=set.Moves.Select(m=>map.TryGetValue((m.Id,m.SourceKey),out var id)?m with{Id=id}:m).ToArray()},items,targets.Skip(1).ToArray(),origins.ToArray(),families);












































 }
 SlotPlan pendingPair;
 int pairFrom;
 bool pairLive;
 bool PairMode=>pendingPair!=null;
 sealed class LoopLinkError(Move block,string reason):InvalidOperationException(reason){
 public Move Block=>block;
 }
 Move failedLink;
 void EditFailedLink(){
 int index=Array.FindIndex(work.Moves,m=>ReferenceEquals(m,failedLink));
 if(index<0)return;
 CancelRunSetup();
 studioReview=false;SetStage(1);chosen=index;markIndex=-1;showDetails=true;
 head=windowStart=work.Moves[index].At;
 failedLink=null;
 }
 void OpenPair(int at,HashSet<int> selected=null){
 failedLink=null;
 try{
 if(scan!=null||lab==null||lab.Applied||labPhase!=0)throw new InvalidOperationException("Finish scanning or restore temporary changes in Movement Lab (enable in Settings).");
 var plan=RoutePair(work,LibraryItems().Where(x=>Native(EffectiveId(x)) is Host h&&Bases(x,h).Length>0),HostEligible,hostExists,selected,HostUnlocked);
 var check=new Sequence(plan.Routed,at,false,intervention,live,allowRanges);
 if(check.Cues.Length==0)throw new InvalidOperationException("Return to start to include the dances.");
#if SOUNDTRACK_LAB
 ResetCheck();
#endif
 Stop();ReleaseItem();ghost=null;speedEdit=keyDragging=false;blocked=live;pendingPair=plan;pairFrom=at;pairLive=false;
 beeA=plan.A;beeB=plan.B;slotsVerifiedA=slotsVerifiedB=slotReady=false;slotCleanup=labInfo=feedback="";testCollection=Guid.Empty;labConsent=triggerBee=false;VerifyPair();
 }catch(Exception ex){failedLink=(ex as LoopLinkError)?.Block;feedback=ex.Message;}
 }
  void ShowSlotSpeed(){
 if(sequence is not {} run||!HasRates(work))return;
 if(run.Compatible&&bridge!=null){Tint($"LivePose speed {bridge.Last}%",Mint);return;}
 if(run.SpeedBlocked){Tint("Speed cues stopped. "+rateNote,Amber);return;}
 if(run.Suspended||run.Expected==0||run.Expected!=live){Tint("Speed cues waiting for the next dance.");return;}
 float goal=run.Speed.Value(head);
 Tint($"Speed target {goal:0.#}% / "+(setSpeed?$"Slot {speedSlot} read {observedSpeed*100:0.#}%":Owned(goal,100)?"Normal speed":rateNote),Cyan);
 }
 void SetTimelineReadOnly(){ShowSlotSpeed();Tint(Stamp(head)+" / "+Stamp(work.Length),Cyan);ImGui.BeginDisabled();try{SetTimeline();}finally{ImGui.EndDisabled();}if(sequence!=null)SetStatus(sequence);} void PairPanel(){
 var pair=pendingPair;
 Title("Emote Replacements",1.15f);
 ImGui.TextWrapped("Motif temporarily prioritizes the listed loops and assigns spare emotes when needed. Stop and restore to undo these changes.");
 if(Btn("Back to editor and restore")){RestoreLab("Returned to editor.");return;}
 Same();Tint("Start "+Stamp(pairFrom));
#if SOUNDTRACK_LAB
 if(CheckProgress())return;
 if(ImGui.CollapsingHeader("Dance assignments"))
 {
#endif
 SlotStatus($"A   {pendingPair.First.Name} {pendingPair.First.Id}",pair.A,slotsVerifiedA);
 ShowHosts();
#if SOUNDTRACK_LAB
 }
#endif
 if(labPhase==0){
 Tint("1   Readiness check",Violet);
#if SOUNDTRACK_LAB
 if(DanceRun)Tint("Dance only   /   Set music skipped",Mint);else
#endif
 PairRow("Music",pairMusic,work.NoSong?"Dance only":$"{work.Audio.Length} local tracks found");
 PairRow("Timeline",pairTiming,$"{work.Moves.Length} movements / {work.Speeds.Length} speed keys in set");
 if(pairTiming==""&&pairReview!="")Tint(pairReview,Amber);PairRow("Movement files",testCollection==Guid.Empty?labInfo:"","All source files found in the mods folder");
 PairRow("Emotes",pairHosts,"Eligible hosts and compatible paths found");
 }else Tint(labPhase==PerformanceLifecycle.SlotsReady?"3   Confirm and perform":"2   Preparing slots and verifying paths",Violet);
 Gap();
 if(labPhase==0){
 if(Btn("Rehearse without changes")){
 Sequence rehearsal;try{rehearsal=new Sequence(pair.Routed,pairFrom,true,intervention,live);}catch(InvalidOperationException ex){RestoreLab(ex.Message);feedback=ex.Message;return;}
 pendingPair=null;labConsent=false;testCollection=Guid.Empty;StartSet(rehearsal,pairFrom);return;}
 Same();if(Btn("Recheck"))VerifyPair();
 if(testCollection!=Guid.Empty){
 Tint(Fit("Collection   /   "+collectionName,W-5*s),Amber);
  if(!PairChecked)return;
 Tint("2   Prepare slots",Violet);
 ImGui.TextWrapped(musicMode==1?"Silence music checks recognized packs before playback. Stop restores their settings.":"Original emotes use the selected pack settings.");
 ImGui.TextWrapped("Changes affect everyone using this collection. Preparing and restoring each request one redraw.");
#if SOUNDTRACK_LAB
 if(DanceRun){PrepareCheckedSlots(false);return;}
#endif
 ImGui.Checkbox("This collection is dedicated to my character",ref labConsent);
 ImGui.BeginDisabled(!labConsent||!PrepIdle(live));
 if(MainButton("Prepare slots and redraw"))PrepareSlots(Environment.TickCount64);
 ImGui.EndDisabled();if(!PrepIdle(live)){Same();Tint("Cancel your current emote first.",Amber);}
 }
 }else{
 Tint("Path verification checks file routing. Confirm the visible dances during playback.");
 if(labPhase==PerformanceLifecycle.SlotsReady){
#if SOUNDTRACK_LAB
 if(DanceRun&&slotReady&&OfferCheck(pair.Routed,pairFrom,false))return;
#endif
 ImGui.Checkbox("My character is visible. Request real emotes visible to others",ref triggerBee);
 ImGui.BeginDisabled(!triggerBee||!LaunchIdle(live)||!slotReady);
 if(MainButton("Perform prepared set"))LaunchPair();
 ImGui.EndDisabled();
 }
 if(!LaunchIdle(live))Tint(StandFirst,Amber);Tint($"Preparation expires in {Math.Max(0,(slotLimit-Environment.TickCount64)/1000)}s",Amber);
 }
 if(labPhase!=0&&!string.IsNullOrEmpty(labInfo))ImGui.TextWrapped(labInfo.Replace("%","%%"));
 }
 void LaunchPair(){
 if(!PairMode||pairLive||!triggerBee||!LaunchIdle(live)||labPhase!=PerformanceLifecycle.SlotsReady||!slotReady)return;
 try{
 CheckContext();
 MusicReady(0,PerformanceLifecycle.SlotsApplying);CheckPairAudio();CheckPairTiming();if(!ReadyHosts()||!lab.Matches(slotA)||!lab.Matches(slotB)||performance.Expired(Environment.TickCount64,true))throw new IOException("Slot check expired or changed.");
 var run=new Sequence(pendingPair.Routed,pairFrom,false,intervention,live,allowRanges);
 StartSet(run,pairFrom);
 if(!hearing||sequence!=run)throw new IOException(feedback);
 pairLive=true;performance.RunSlots();
 }catch(Exception ex){RestoreLab("Could not start. "+ex.Message);}
 }


 void AttachTrace(Sequence plan,int from){
#if SOUNDTRACK_LAB
 if(plan!=null){
 plan.RunActor=objects.LocalPlayer?.GameObjectId??0;
 }
#endif
 if(plan==null||plan.Rehearsal)return;
 plan.HostTrace=HostCue;
 plan.Trace=line=>Diagnostic("Movement",line,line.Split(' ')[0] is "declined" or "timeout" or "interruption" or "send" or "unexpected");
 plan.Detailed=detailedEvents;
 plan.Trace($"start | atMs={from} slots={PairMode} live={live} firstMs={(plan.Cues.Length>0?plan.Cues[0].At:-1)} policy={plan.Policy}");
 }
 // Only attach sharing services after validation and successful playback startup. Rehearsal is local.
 void StartSet(Sequence plan,int from){
#if SOUNDTRACK_LAB
 finishedDance=0;
#endif
 EndBridge();if(plan.Rehearsal)EndCast();
 bool usePose=!plan.Rehearsal&&compatChoice;
 if(usePose&&(!compatConsent||!CanBridge())){feedback="Check LivePose, normal speed and sharing consent.";return;}
 compatChoice=compatConsent=false;
 if(broadcast&&(!permission&&!work.NoSong||cast?.Ready!=true||cast.Done)){feedback="Prepare a broadcast room first or turn off broadcasting.";return;}
 if(plan.Cues.Length==0){feedback="No movement remains here. Return to start or add a block.";return;}
#if SOUNDTRACK_LAB
 if(!DanceRun)
#endif
 foreach(var clip in work.Audio)if(!File.Exists(Resolve(clip.Song))){feedback="Restore missing audio before running the set.";return;}
 ArmOutfit(plan,from);plan.Stage.Armed=cueConsent&&!plan.Rehearsal;cueConsent=false;
 string mode=work.NoSong?"Dance only":"Local audio";
#if SOUNDTRACK_LAB
 if(DanceRun)mode="Dance only";
#endif
 Diagnostic("Playback",plan.Rehearsal?"Rehearsal requested":mode+" requested",false,from);
 plan.SlotStartup=PairMode;AttachTrace(plan,from);plan.OpenMini=prefs.AutoMini&&!plan.Rehearsal;
#if SOUNDTRACK_LAB
 if(DanceRun){
    speedEdit=false;Stop();StartSilence(from);sequence=plan;
 }else
#endif
 {speedEdit=false;
#if MOTIF_FIXTURES
 if(PairMode)hearing=true;else
#endif
 PreviewSet(from);
 if(hearing)sequence=plan;}
 if(hearing&&usePose){
 plan.Compatible=true;bridge=new Bridge{Actor=objects.LocalPlayer.GameObjectId};compatNote="";
 }
 if(!hearing&&broadcast){EndCast();return;}
 if(hearing&&broadcast&&!plan.Rehearsal)AttachSetFeed(from);
 }
 // A room can become unavailable while local playback starts.
 void AttachSetFeed(int from){
 var room=cast;
 if(room?.Ready!=true)return;
 try{
 feed=new SetFeed(work.Audio.Select(c=>ClipMix(c,Resolve(c.Song))).ToArray(),work.Length,from){Gain=broadcastLevel};
 if(!room.SetStart.TrySetResult(feed))throw new IOException();
 }catch{EndCast();castNote="Could not start broadcast. Local playback continues.";}
 }
 // Advance the cue before applying its speed or range. Compatible mode delegates speed to LivePose
 // rather than writing a second multiplier to the performer slot.
 // Wait for dance confirmation. A late frame selects only the latest due
 // expression, and a seek never replays cues from before the starting point.
 void ExpressionTick(Sequence run){
 if(run.Current<0||run.Waiting||run.Suspended||run.Rehearsal)return;
 int i=run.Current;var dance=run.Cues[i];int start=run.Starts[i];
 ExpressionCue due=default;
 foreach(var cue in dance.Expressions){
 if(cue.OffsetMs>head-start)break;
 if(cue.OffsetMs>=dance.At-start)due=cue;
 }
 if(due.EmoteId==0||run.LastFace==(i,due.OffsetMs))return;
 run.LastFace=(i,due.OffsetMs);
 Standards();var face=standardIndex.GetValueOrDefault(due.EmoteId);
 if(face==null||!Facial(face)||!SendDance((ushort)face.Id))run.Status="Expression unavailable. Dance continues.";
 }
 void SequenceTick(){
 var run=sequence;if(run==null||paused||!hearing)return;
 if(run.Suspended){run.Stage.SkipTo(head);run.Stage.Outfit?.Skip(head);if(!run.AutoRejoin)return;}
 if(!visible||page!=10){EndSetAudio();return;}if(pairLive){LabTick(Environment.TickCount64,true);if(!pairLive)return;}
 run.Step(head,live,Environment.TickCount64,id=>RequestMovement(id,pairLive));ExpressionTick(run);StageTick(run,Environment.TickCount64);if(!run.Compatible&&HasRates(work)){bool wasBlocked=run.SpeedBlocked;FollowSpeed(run);if(!wasBlocked&&run.SpeedBlocked)feedback="Speed automation stopped. "+rateNote.Replace("%"," percent");}
 FollowRange(run);CheckAutoMini(run);if(run.Stopped){feedback=run.Status+". Set stopped.";blocked=live;EndSetAudio();}
 else if(run.Suspended&&run.Policy==Intervention.Pause)ToggleSetPause();
 }
 // Snapshot on open or explicit refresh. Never query Penumbra every draw frame.
 // Only inspect saved options after the actual resolved animation differs.
 // Temporary redirects may already supply the right file with the pack disabled.
 string DanceReason(LibraryItem item){
 try{
 var state=penApi.Settings(item.PackKey);
 if(state==null)return "Pack settings unavailable.";
 if(!state.Enabled)return "Mod disabled in saved settings.";
 var d=item.Source;
 if(state.Options.TryGetValue(d.Group,out var selected)&&!selected.Contains(d.Option))
 return $"Option not selected in saved settings ({d.Group} / {d.Option}).";
 return "Another file currently wins.";
 }catch{return "Could not read pack settings.";}
 }
 bool danceDetails;
 int routedCount;
 int musicMode=1; // 0 keeps saved choices, 1 silences music, 2 requests bundled music.
 readonly HashSet<string> musicPacks=new(),manualAudio=new();
 readonly HashSet<int> priorityIds=new();
 readonly List<string> danceIssues=new();
 int linkedDances;
 void CheckDances(){
 musicPacks.Clear();manualAudio.Clear();packNotice="";priorityIds.Clear();danceIssues.Clear();linkedDances=routedCount=0;
 try{
 foreach(var m in work.Moves.DistinctBy(m=>(m.Id,m.SourceKey))){
 if(string.IsNullOrWhiteSpace(m.SourceKey))continue;
 linkedDances++;
 var item=ItemByKey(m.SourceKey);
 if(item==null||!File.Exists(item.Source.File)){danceIssues.Add(m.Name+" - missing link or file. Rescan and relink.");continue;}
 var h=Native(m.Id);
 bool Matches(string key)=>RedirectSession.Same(penApi.Resolve(key),item.Source.File);
 if(EffectiveId(item)!=m.Id){danceIssues.Add(m.Name+" - emote link changed. Relink this block.");continue;}
 if(item.Source.Music.Length==1)musicPacks.Add(item.PackKey);
 if(item.Source.OtherAudio||item.Source.Music.Length>1)manualAudio.Add(item.PackKey);
 string[] paths=h==null?[]:Bases(item,h);
 if(paths.Length==0){
 if(item.Source.Paths.Length==0||!item.Source.Paths.All(Matches))danceIssues.Add(m.Name+" - "+DanceReason(item)+" Check this animation manually in Penumbra.");
 continue;}
 if(paths.All(k=>Matches(Dest(k,h)))&&(h!=Songbird||item.Source.Paths.Where(k=>k.EndsWith("/sp05_start.pap",StringComparison.OrdinalIgnoreCase)).All(Matches)))continue;
 priorityIds.Add(m.Id);routedCount++;danceIssues.Add(m.Name+" - "+DanceReason(item)+" Review temporary loop replacement.");
 }
 }catch{priorityIds.Clear();routedCount=0;danceIssues.Add("Penumbra check incomplete. Check your collection and retry.");}
 }
 // Plan the whole set before writing. One Penumbra option can affect several later cues.
 static PackChange PlanPack(IPackApi api,Guid id,string pack,IEnumerable<Dance> dances,int musicMode=0){
 var saved=api.Saved(id,pack)??throw new IOException("Rescan the missing pack "+pack);
 var options=saved.Options.ToDictionary(x=>x.Key,x=>(IReadOnlyList<string>)x.Value.ToArray());
 var available=api.Groups(pack);
 foreach(var group in dances.GroupBy(d=>d.Group)){
 var wanted=group.Select(d=>d.Option).Distinct().ToArray();
 if(group.Key=="Default"&&wanted.SequenceEqual(new[]{"Base"}))continue;
 if(!available.TryGetValue(group.Key,out var meta)||wanted.Except(meta.Names).Any())
 throw new IOException("Rescan and check the option in "+pack+" / "+group.Key);
 if(meta.Type==0&&wanted.Length==1)options[group.Key]=wanted;
 else if(meta.Type==1)options[group.Key]=(options.GetValueOrDefault(group.Key)??[]).Union(wanted).ToArray();
 else throw new IOException("Incompatible options in "+pack+" / "+group.Key+". Try Emote Replacements.");
 }
 var switches=dances.First().Music;
 if(musicMode!=0&&switches.Length==1){
 SelectMusic(api,pack,switches[0],musicMode,options);
 }
 return new(pack,options);
 }
 static void SelectMusic(IPackApi api,string pack,MusicSwitch sw,int musicMode,Dictionary<string,IReadOnlyList<string>> options){
 var available=api.Groups(pack);
 if(!available.TryGetValue(sw.Group,out var group)||group.Type!=(sw.Off==""?1:0)||!group.Names.ToHashSet().SetEquals(sw.Off==""?[sw.On]:new[]{sw.On,sw.Off}))
 throw new IOException("Music options changed. Rescan "+pack);
 options[sw.Group]=musicMode==2?[sw.On]:sw.Off==""?[]:[sw.Off];
 }
 // Check the effective player collection, including competing redirects from other packs.
 (string Pack,string Path)[] mutedPaths=[];
 Sequence preparedRun;
 int preparedFrom;
 // Re-evaluate every frame and again before any Penumbra writes.
 string SoundtrackBlockers(ulong actor,int selected,int end,string packReason){
 var reasons=new List<string>();
 if(actor==0)reasons.Add("Your character is unavailable. Wait until you are back in game.");
 if(hearing)reasons.Add("Motif Set playback is active. Stop set playback in the Mini Player or Studio.");
 else if(playing!=null)reasons.Add("Music player: "+Song(playing.Audio)+(paused?" is paused. Paused tracks still hold the player.":" is playing."));
 if(broadcast)reasons.Add("Motif Live sharing is selected. Turn off broadcasting before preparing PlayerSync audio.");
 if(PairMode)reasons.Add("Emote Replacements are active. Finish or restore them first.");
 if(selected<0||end-selected<100)reasons.Add("Move the playhead earlier so at least 100 ms of music remains.");
 if(packReason!=null)reasons.Add(packReason);
 return string.Join("\n",reasons);
 }
 void RunWarning(string reason){
 ImGui.PushStyleColor(ImGuiCol.Text,Color(Amber));
 ImGui.SetWindowFontScale(1.25f);
 ImGui.PushTextWrapPos(0);
 try{ImGui.TextUnformatted(reason);}
 finally{ImGui.PopTextWrapPos();ImGui.SetWindowFontScale(1);ImGui.PopStyleColor();}
 }
 void SoundtrackWarning(string reason){
 RunWarning(reason);
 if(playing!=null&&!hearing&&!broadcast&&!PairMode&&Btn("Stop playback and continue")){
 blocked=live;Stop();
 }
 }
 string PackBlocker(){
 if(lab==null)return "Pack preparation is unavailable. Reload Motif and check Penumbra.";
 if(labPhase!=0)return "Stop the active test or prepared set and restore its settings first.";
 if(lab.Applied)return "Restoration pending. Check Penumbra, then use Movement Lab > Restore original settings.";
 if(scan!=null)return "Movement Library is scanning. Wait for it to finish, then recheck dances.";
 if(!PrepIdle(live))return $"Emote #{live} is active. Stop the emote and stand idle before preparing.";
 return null;
 }
 string packNotice,packReturn="";
 void PackReturnNotice(){
 Tint("Set did not start",Amber);
 if(packReturn.StartsWith("Penumbra did not resolve the selected animation",StringComparison.Ordinal)){
 var separator=packReturn.IndexOf(" | ",StringComparison.Ordinal);
 string title=separator>0?packReturn["Penumbra did not resolve the selected animation for ".Length..separator]:"The selected dance";
 Tint(Fit(title+" did not load.",W),Amber);
 ImGui.TextWrapped("Check which mod has priority in Penumbra. Reopen Run Set to check the dances again.");
 if(ImGui.CollapsingHeader("Technical details"))ImGui.TextWrapped(packReturn.Replace("%","%%"));
 }else ImGui.TextWrapped(packReturn.Replace("%","%%"));
 if(lab.Applied)ImGui.TextWrapped("Restoration pending. Keep Penumbra enabled while Motif retries.");
 else ImGui.TextWrapped("Temporary settings restored. Open Run Set to try again.");
 if(!lab.Applied&&work!=null&&!hearing&&!PairMode&&labPhase==0&&setError==""){
 if(MainButton("Reopen Run Set")){OpenRunSetup();return;}
 Same();
 }
 if(Btn("Dismiss preparation notice"))packReturn="";
 ImGui.Separator();
 // Avoid duplicating this message without hiding unrelated editor feedback.
 if(feedback.StartsWith("Set did not start. ",StringComparison.Ordinal))feedback="";
 }
 LibraryItem[] LinkedPacks(IEnumerable<Move> moves,string folder,Dictionary<string,string> paths){
 var items=new List<LibraryItem>();
 foreach(var move in moves.DistinctBy(m=>(m.Id,m.SourceKey))){
 if(string.IsNullOrWhiteSpace(move.SourceKey))continue;
 var item=ItemByKey(move.SourceKey);
 if(item==null||EffectiveId(item)!=move.Id)throw new IOException("Relink "+move.Name+" before preparation.");
 var d=item.Source;CheckPap(folder,d.File);
 if(d.Paths.Length==0)throw new IOException("Rescan "+d.Name+" to locate its animation.");
 foreach(var path in d.Paths){
 if(paths.TryGetValue(path,out var other)&&!RedirectSession.Same(other,d.File))
 throw new IOException("Two dances need the same animation path. Use Emote Replacements or relink conflicting variants.");
 paths[path]=d.File;
 }
 items.Add(item);
 }
 return items.ToArray();
 }
 void PreparePacks(Sequence plan,int at,long now){
 Diagnostic("Preparation","Temporary packs requested",false,at);
 packNotice=packReturn="";
 try{
 if(PackBlocker() is {} reason)throw new IOException(reason);
 var ctx=penApi.Context();
 var paths=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 var items=LinkedPacks(work.Moves,ctx.Folder,paths);
 var api=(IPackApi)penApi;
 var changes=items.GroupBy(i=>i.PackKey).Where(g=>musicMode!=0&&g.First().Source.Music.Length==1||g.Any(i=>i.Source.Paths.Any(k=>!RedirectSession.Same(penApi.Resolve(k),i.Source.File))))
 .Select(g=>PlanPack(api,ctx.Id,g.Key,g.Select(i=>i.Source),musicMode) with{Priority=LabPriority-1}).ToArray();
 if(changes.Length==0)throw new IOException("No pack changes needed. Recheck dances.");
 foreach(var change in changes)if(!api.Free(ctx.Id,change.Pack))throw new IOException("Existing temporary settings on "+change.Pack+". Restore them first.");
 testCollection=ctx.Id;testRoot=ctx.Folder;CheckContext();
 mutedPaths=musicMode==1?MusicPaths(items):[];
 preparedRun=plan;preparedFrom=at;performance.BeginPacks(now);
 lab.Activate(ctx.Id,changes,paths);
 labInfo="Verifying selected animations before redraw...";
 }catch(Exception e){
 if(labPhase==PerformanceLifecycle.PacksApplying)RestoreLab(e.Message);
 packNotice=e.Message;
 }
 }
 // 20 waits for resolution, 21 for redraw, 22 for consent to start, 23 monitors playback.
 void PackTick(long now,bool logged){
 try{
 if(!visible||page!=10)throw new IOException("Left Motif Sets.");
 if(labPhase==PerformanceLifecycle.PacksRedraw&&now<labDue)return;
 if(!logged)throw new IOException("Character unavailable.");
 if(labPhase==PerformanceLifecycle.PacksRunning){
 if(!hearing||sequence!=preparedRun)throw new IOException("Performance ended.");
 if(now-lastContextCheck<500)return;
 }else if(performance.Expired(now,false)&&labPhase==PerformanceLifecycle.PacksReady)throw new IOException("Preparation expired. Prepare the set again and start within five minutes.");
 CheckContext();lastContextCheck=now;
 foreach(var path in lab.Active){
 if(RedirectSession.Same(penApi.Resolve(path.Key),path.Value))continue;
 if(labPhase==PerformanceLifecycle.PacksApplying&&now<labDue)return;
 if(labPhase==PerformanceLifecycle.PacksApplying&&!lab.Ticket.WithSlots&&SlotPath(path.Key)){
 var loops=lab.Active.Where(p=>SlotPath(p.Key)&&!RedirectSession.Same(penApi.Resolve(p.Key),p.Value)).ToDictionary(p=>p.Key,p=>p.Value);
 foreach(var file in loops.Values)CheckPap(testRoot,file);
 lab.PinLoops(loops);
 labDue=now+5000;labInfo="Checking temporary dance loops where pack options overlap...";
 return;
 }
 var affected=work?.Moves.FirstOrDefault(m=>!string.IsNullOrEmpty(m.SourceKey)&&ItemByKey(m.SourceKey) is {} linked&&RedirectSession.Same(linked.Source.File,path.Value));
 throw new IOException("Penumbra did not resolve the selected animation for "+(affected==null?"":DanceLabel(affected).Title+" | ")+path.Key+". Check the winning mod and option in Penumbra, then recheck dances.");
 }
 if(!MusicReady(now,PerformanceLifecycle.PacksApplying))return;
 if(labPhase==PerformanceLifecycle.PacksApplying){
 redrawPlayer();Diagnostic("Preparation","Redraw requested");redrawSent=true;performance.Redraw(now,PerformanceLifecycle.PacksRedraw);labInfo="Waiting for your character to return.";
 }else if(labPhase==PerformanceLifecycle.PacksRedraw){performance.VerifyPacks(now);labInfo="Verified. Return to idle before starting.";}
 }catch(Exception e){RestoreLab(e.Message);}
 }
 static (string Pack,string Path)[] MusicPaths(IEnumerable<LibraryItem> items)=>items.Where(i=>i.Source.Music.Length==1)
 .SelectMany(i=>i.Source.Music[0].Paths.Select(k=>(i.PackKey,k))).Distinct().ToArray();
 bool MusicReady(long now,int preparing){
 foreach(var sound in mutedPaths){
 if(string.Equals(penApi.Resolve(sound.Path),sound.Path,StringComparison.OrdinalIgnoreCase))continue;
 if(labPhase==preparing&&now<labDue)return false;
 throw new IOException("Cannot confirm Silence music for "+sound.Pack+" / "+sound.Path+". Check the winning sound file in Penumbra.");
 }
 return true;
 }
 void PackPanel(){
 Tint("TEMPORARY PACK SETTINGS",Mint);
 if(labPhase!=PerformanceLifecycle.PacksRunning)ImGui.TextWrapped("Stay here while Motif checks Penumbra and redraws your character. Once verified, choose Start prepared set within five minutes. If a check fails, Motif restores your settings and explains why on return.");
 foreach(var name in lab.Ticket.Packs)ImGui.TextUnformatted(name);
 ImGui.TextWrapped(labInfo);
 if(Btn("Stop and restore")){
#if SOUNDTRACK_LAB
 NoteFinish(sequence);
#endif
 RestoreLab("Stopped by user.");return;}
#if SOUNDTRACK_LAB
 if(DanceRun&&labPhase==PerformanceLifecycle.PacksReady&&OfferCheck(work,preparedFrom,false))return;
#endif
 if(labPhase==PerformanceLifecycle.PacksReady&&!LaunchIdle(live))Tint(StandFirst,Amber);
 else if(labPhase==PerformanceLifecycle.PacksReady&&MainButton("Start prepared set")){
 PackTick(Environment.TickCount64,true);
 if(labPhase!=PerformanceLifecycle.PacksReady)return;
 performance.RunPacks();StartSet(preparedRun,preparedFrom);
 if(!hearing)RestoreLab(feedback);
 }
 if(labPhase==PerformanceLifecycle.PacksRunning)SetTimelineReadOnly();
 }
 bool RunStartButton(int start){
 JoinRow(156);
 ImGui.BeginDisabled(start==0);
 bool reset=StudioAction("Return to start",156);
 ImGui.EndDisabled();
 if(!reset)return false;
 speedEdit=seekingSet=false;
 head=windowStart=0;
 return true;
 }
 void ShowRun(){
#if SOUNDTRACK_LAB
 if(RunChoicePanel())return;
#endif

 int at=head>=work.Length?0:head;
#if SOUNDTRACK_LAB
 if(!DanceRun)
#endif
 {
 if(work.NoSong)Tint("Dance only   /   No soundtrack",Mint);else if(work.SilentMs>0)Tint(SilentWarning(work),Amber);
 }
#if SOUNDTRACK_LAB
 if(DanceRun)Title("Dance only",1.2f);else
#endif
 Title("Run Motif Set",1.35f);Same();Tint(Fit(workName??"",W-8*s),Violet);
 Gap();Tint($"Start {Stamp(at)}   /   End {Stamp(work.Length)}",Mint);FocusItem("runStart");
 if(RunStartButton(at))return;
 if(work.Moves.Any(m=>m.Range!=null))Tint("Saved dance trims apply automatically.",Mint);
 Sequence plan;
 try{plan=new Sequence(work,at,false,intervention,live,allowRanges);}
 catch(Exception e){Tint(e.Message,Amber);if(Btn("Back to editor"))CancelRunSetup();return;}
 if(plan.Cues.Length==0)Tint("No upcoming movements. Return to start or add a block.",Amber);
 else{
 Tint($"{plan.Cues.Length} remaining cues    /    First at {Stamp(plan.Cues[0].At)}",Cyan);
 if(plan.Cues[0].At>at)ImGui.TextWrapped("The first dance starts after "+Stamp(plan.Cues[0].At-at)+". Set your XIV idle pose delay longer than this lead-in to avoid interrupting the set.");
 if(plan.Review() is {Length:>0} note)Tint(note,Amber);
 Gap();
#if SOUNDTRACK_LAB
 if(DanceRun){
 if(!NeedsSeparateEmotes(work)&&plan.Cues.Length>0){
 Tint($"{plan.Cues.Length} movement cues   /   {linkedDances} linked dances",Mint);
 if(danceIssues.Count>0)Tint($"{danceIssues.Count} to review before performing",Amber);
 Tint("Soundcheck   /   Optional",Mint);FocusItem("check");
 ImGui.TextWrapped("Test active mods now, or prepare packs first to check the selected versions.");
 if(OfferCheck(work,at,false))return;
 }else if(NeedsSeparateEmotes(work)){Tint("Soundcheck is available after preparing Emote Replacements.",Amber);FocusItem("check");}
 }
 if(!DanceRun||ImGui.CollapsingHeader("Rehearse without performing")){
#endif
 if(StudioAction("Rehearse",136)){try{var preview=new Sequence(work,at,true,intervention,live);StartSet(preview,at);}catch(InvalidOperationException ex){feedback=ex.Message;}runSetup=false;return;}
 FocusItem("runRehearse");Same();ImGui.TextWrapped("Local cue preview. No emotes or speed changes.");
#if SOUNDTRACK_LAB
 }
#endif
 Gap();ImGui.Separator();Gap();
#if SOUNDTRACK_LAB
 if(DanceRun){
 DanceSharing();
 }else
#endif
 {CompatibilitySetup();BroadcastSetup();}
 if(compatChoice&&!compatConsent){
 if(!broadcast&&StudioAction("Use Local instead",190))ChooseRunMode(0);
 return;
 }
 if(compatChoice&&(!pi.InstalledPlugins.Any(x=>x.IsLoaded&&x.InternalName=="SimpleHeels")||!pi.GetIpcSubscriber<ushort,string>("LivePose.GetPose").HasFunction)){
 Tint("Enable Simple Heels and LivePose or choose Local.",Amber);return;
 }
 if(broadcast&&cast?.Ready!=true)return;
 Gap();ImGui.Separator();Gap();Tint("PERFORM    /    Other players may see your emotes",Amber);
 var groups=work.Moves.Where(m=>Native(m.Id)!=null).GroupBy(m=>m.Id).Where(g=>g.Count()>1).ToArray();
 int conflicts=groups.Count(g=>g.Select(m=>m.SourceKey).Distinct().Count()>1);
 bool missing=groups.Any(g=>g.Any(m=>string.IsNullOrWhiteSpace(m.SourceKey)));
 if(conflicts>0&&!missing){
 Tint("Emote Replacements required",Amber);
 ImGui.TextWrapped("Different dances share an emote. Assign temporary slots to keep each dance distinct.");
 if(MainButton("Emote Replacements")){OpenPair(at);runSetup=false;return;}
 if(!ImGui.CollapsingHeader("Other playback options"))return;
 }
 if(linkedDances>0){
 ImGui.TextWrapped($"Performance readiness   /   {linkedDances} linked   /   {routedCount} replacement candidates   /   {danceIssues.Count-routedCount} to check");
 if(Btn("Recheck dances"))CheckDances();
 if(danceIssues.Count+musicPacks.Count>0){JoinRow(145);if(Btn(danceDetails?"Hide details":"Show details"))danceDetails=!danceDetails;}
 if(danceDetails)foreach(var issue in danceIssues)ImGui.TextWrapped(issue.Replace("%","%%"));
 foreach(var pack in manualAudio)ImGui.TextWrapped(("Check bundled audio manually in "+pack).Replace("%","%%"));
 if(musicPacks.Count>0){
 Gap();Accent($"Bundled music   /   {musicPacks.Count} packs");
 if(Btn("Silence music"))musicMode=1;JoinRow(145);if(Btn("Keep settings"))musicMode=0;
 if(work.NoSong
#if SOUNDTRACK_LAB
 ||DanceRun
#endif
 ){JoinRow(170);if(Btn("Use dance music"))musicMode=2;}
 Tint(musicMode==1?"Prepare with music off":musicMode==0?"Keep current music options":"Prepare with music on   /   Check sound sync with your partner",Mint);
 if(danceDetails)foreach(var pack in musicPacks)ImGui.TextWrapped(pack.Replace("%","%%"));
 ImGui.TextWrapped("Only recognized music switches change. PlayerSync may share mod sounds with eligible pairs.");
 }
 if((conflicts==0||missing)&&(danceIssues.Count>0||musicPacks.Count>0&&musicMode!=0)){
 ImGui.TextWrapped("Use a dedicated collection. Motif temporarily enables linked packs, selects options, raises priority and redraws you. Stop restores your settings.");
 var blocker=PackBlocker();
 if(blocker!=null){packNotice="";ImGui.TextWrapped("No pack changes applied. "+blocker);}
 ImGui.BeginDisabled(blocker!=null);
 bool prepare=MainButton("Prepare temporary pack settings");
 ImGui.EndDisabled();
 if(prepare){
 PreparePacks(plan,at,Environment.TickCount64);
 if(labPhase==PerformanceLifecycle.PacksApplying){
#if SOUNDTRACK_LAB
 ResetCheck();
#endif
 runSetup=false;return;}
 }
 if(!string.IsNullOrEmpty(packNotice))ImGui.TextWrapped(packNotice.Replace("%","%%"));
 }
 if(conflicts==0&&!missing&&priorityIds.Count>0&&Btn("Emote Replacements")){OpenPair(at,priorityIds);runSetup=false;return;}
 }
 if(missing){
 if(MainButton("Emote Replacements")){OpenPair(at);runSetup=false;return;}
 Same();ImGui.TextWrapped("Link each dance to a mod before choosing replacement emotes.");
 }
 if(musicPacks.Count>0&&musicMode!=0)
 ImGui.TextWrapped("For direct playback, choose Keep settings. To silence recognized music, prepare temporary pack settings.");
 else{
 if(danceIssues.Count>0&&!ImGui.CollapsingHeader("Perform with current mods"))return;
 if(StudioAction("Perform in game",190,true)){StartSet(plan,at);runSetup=false;return;}
 Same();ImGui.TextWrapped("Uses the active mod for each emote throughout the set.");
 }
 Gap();
 }
 if(Btn("Cancel"))CancelRunSetup();
 }
 string CuePreview(Sequence r){
 var c=r.Timeline.Stage.FirstOrDefault(x=>x.At>r.Stage.Through&&x.At>=head);
 return c==null?"":(r.Stage.Armed?"Cue":"Preview")+" in "+((c.At-head)/1000f).ToString("0.0")+"s  /  "+c.Line;
 }
 void SetStatus(Sequence r){
 if(wardrobeNotice!="")Tint(wardrobeNotice,Amber);
 string stage=r.Rehearsal?"REHEARSAL":r.Suspended?"CUES OFF":"PERFORMING";
 if(HasRates(work))stage+=r.SpeedBlocked?" / Speed off":r.Suspended?"":$" / {r.Speed.Value(head):0.#}%";string next=r.Next<r.Cues.Length?$"Next in {Math.Max(0,r.Cues[r.Next].At-head)/1000f:F1}s   /   {r.Cues[r.Next].Name}":"Final cue";
 Tint(Fit(stage+"   /   "+r.Status,W*.49f),r.Suspended?Amber:Mint);
 string preview=CuePreview(r);
 if(preview!=""&&r.Rehearsal&&!r.Suspended){Same();Tint(Fit(preview,W-6*s),Amber);Explain(preview.Replace("%","%%"));return;}
 Same();Tint(Fit(r.AutoRejoin?"Rejoin if idle at "+Stamp(r.Cues[r.Next].At):r.Suspended?"Use Resume cues to rejoin":r.Waiting?"Waiting for emote "+r.Expected:next,W-6*s),White);
 }

 void ShowHosts(){
 foreach(var item in nativeItems){
 Tint("ORIGINAL",Mint);Same();Text(Fit($"Emote #{EffectiveId(item)}   /   "+BeeLabel(item),W-8*s));
 }
 for(int i=0;i<pendingPair.Used.Length;i++){
 var h=pendingPair.Used[i];SlotStatus($"{(char)('B'+i)}   {h.Name} {h.Id}",pendingPair.Items[i+1],slotsVerifiedB);}
 }
 int scrubSet;bool seekingSet;
 // Seeking reconstructs the cue sequence at the destination. Preserve pause, sharing consent and
 // any external-speed conflict instead of treating a seek as a new performance.
 void JumpSet(int at){
#if SOUNDTRACK_LAB
 if(soundClock.Active)return;
#endif
 var old=sequence;bool hold=paused;
 try{
 var next=old==null?null:new Sequence(old.Timeline,at,old.Rehearsal,old.Policy,live,old.UseRanges);
 AttachTrace(next,at);
#if SOUNDTRACK_LAB
 if(next!=null&&old.RunActor==next.RunActor&&!old.Suspended&&!old.Waiting&&old.Expected==live)next.LastSent=old.LastSent;
#endif
 if(old?.Suspended==true)next.Interrupt("Seek complete",true);
 sequence=null;
#if SOUNDTRACK_LAB
 if(old!=null&&DanceRun){EndSetAudio();StartSilence(at);}else
#endif
 PreviewSet(at);
 if(!hearing)return;
 if(next!=null&&old.SpeedBlocked)next.SpeedBlocked=true;
 if(next!=null){next.Stage=old.Stage;next.Stage.SkipTo(at);next.Stage.Outfit?.Seek(at);next.Trial=old.Trial;next.Compatible=old.Compatible;}sequence=next;
 if(labPhase==PerformanceLifecycle.PacksRunning)preparedRun=next;
 if(hold)ToggleSetPause();CastTick(true);
 }catch(Exception e){feedback="Seek failed. "+e.Message;}finally{if(sequence==null)FinishOutfit(old);}
 }
 bool miniSet;
 bool CanMinimizeSet=>visible&&page==10&&work!=null&&hearing;
 void MinimizeSet(){
 if(!CanMinimizeSet)return;
 if(sequence!=null)sequence.OpenMini=false;ReleaseItem();seekingSet=false;miniSet=true;
 }
 void RestoreSetWindow(){miniSet=false;seekingSet=false;}
 void StopMini(){
 Diagnostic("Playback","Stop requested");
#if SOUNDTRACK_LAB
 NoteFinish(sequence);
 if(soundClock.Active){CloseSoundtrack();return;}
#endif
 EndCast();
 bool liveRun=sequence?.Rehearsal==false;
 if(pairLive)RestoreLab("Stopped from mini player.");
 else{EndSetAudio();feedback=liveRun?"Set stopped.":"Playback stopped.";}
 }
 void ToggleSetPause(){
#if SOUNDTRACK_LAB
 if(soundClock.Active)return;
#endif
 if(silentClock){if(paused){audioStart=head;silentSince=Environment.TickCount64;}paused=!paused;return;}
 if(paused)output.Play();else output.Pause();paused=!paused;
 }
 void ResumeSetCues(Sequence r){
 r.Stage.SkipTo(head);r.Stage.Outfit?.Skip(head);r.Resume(head,live);if(paused)ToggleSetPause();
 }
 void MiniSettings(){
 bool compact=prefs.CompactPerformance;
 if(ImGui.Checkbox("Compact performance display",ref compact)){prefs.CompactPerformance=compact;SavePrefs();}
 bool locked=prefs.LockMini;
 if(ImGui.Checkbox("Lock Mini Player position",ref locked)){prefs.LockMini=locked;SavePrefs();}
 int opacity=Math.Clamp(prefs.MiniOpacity,30,100);
 Text("Mini Player background opacity");ImGui.SetNextItemWidth(Math.Min(340*s,W));if(ImGui.SliderInt("##miniBackgroundOpacity",ref opacity,30,100,"%d%%",ImGuiSliderFlags.AlwaysClamp))prefs.MiniOpacity=opacity;
 Explain("Lower values reveal more of the game behind the Mini Player. 100% is fully opaque.");
 if(ImGui.IsItemDeactivatedAfterEdit())SavePrefs();
 }
 static uint CountdownColor(int ms)=>ms<=2000?Amber:ms<=5000?Violet:Mint;
 void MiniSetWindow(){
 ImGui.SetNextWindowBgAlpha(Math.Clamp(prefs.MiniOpacity,30,100)/100f);
 bool open=true;
 ImGui.SetNextWindowSizeConstraints(Pt(405,0),Pt(405,480));
 bool draw=ImGui.Begin(playlistSound!=null?"Motif   /   PlayerSync playlist###MotifSetMini":"Motif   /   Set player###MotifSetMini",ref open,(prefs.LockMini?ImGuiWindowFlags.NoMove:ImGuiWindowFlags.None)|ImGuiWindowFlags.AlwaysAutoResize|ImGuiWindowFlags.NoCollapse);
 try{if(draw&&open)MiniSetBody();}
 finally{ImGui.End();}
 if(!open){
 if(playlistSound!=null){RestoreSetWindow();return;}
 if(hearing)StopMini();RestoreSetWindow();visible=false;}
 }
 string NextFace(Sequence run){
 for(int i=Math.Max(0,run.Current);i<run.Cues.Length;i++){
 foreach(var cue in run.Cues[i].Expressions){
 int due=run.Starts[i]+cue.OffsetMs;
 if(due<head||run.LastFace==(i,cue.OffsetMs))continue;
 return $"Expression in {(due-head)/1000f:0.0}s   /   {GameLabel(cue.EmoteId)}";
 }}
 return "";
 }
 public static (string Text,string Detail,int Due) MiniWardrobe(OutfitCue[] cues,int at,WardrobeRun run,bool rehearsal,bool suspended,string notice){
 if(cues.Length==0)return ("","",-1);
 if(run?.Failed==true)return ("Wardrobe stopped",notice,-1);
 if(!rehearsal&&run==null)return ("Wardrobe off","Enable Wardrobe in Run Set to apply changes.",-1);
 if(suspended)return ("Wardrobe paused","Resume cues to continue.",-1);
 int last=rehearsal?-1:run.LastApplied;
 int next=Array.FindIndex(cues,c=>c.At>=at&&c.At>last);
 int wait=next<0?-1:cues[next].At-at;
 bool applied=last>=0&&at>=last&&at-last<2500&&(wait<0||wait>3000);
 if(!applied&&next<0)return (rehearsal?"Wardrobe preview complete":"Wardrobe   /   No more cues","",-1);
 int target=applied?last:cues[next].At;
 var group=cues.Where(c=>c.At==target).Select(c=>c.Label).ToArray();
 var label=group.Length==1?group[0]:group.Length+" changes";
 string title=applied?"Wardrobe now":(rehearsal?"Wardrobe preview":"Wardrobe")+" in "+(wait/1000f).ToString("0.0")+"s";
 return (title+"   /   "+label,Stamp(target)+"   /   "+string.Join("\n",group),applied?-1:wait);
 }
 enum MiniAudio { Local, DanceOnly, PlayerSync }
 (string Now,string Next) MiniSongs(int at){
 int i=work.Locate(at,out int start);
 if(i<0)return ("","");
 int wait=start+work.Audio[i].Ms-at;
 return ("Music   /   "+TrimLabel(i),i+1<work.Audio.Length?"Next song in "+(wait/1000f).ToString("0.0")+"s   /   "+TrimLabel(i+1):"Final song");
 }
 void MiniSetBody(){
 if(playlistSound!=null){
 Tint(Fit(playlistSound.Name,W),Violet);
#if SOUNDTRACK_LAB
 if(soundPrep?.Ready!=true){RestoreSetWindow();return;}
 PlaylistControls();
 MiniEffects();
#endif
 return;
 }
#if SOUNDTRACK_LAB
 FinishNotice();
 if(soundClock.State==PerformanceClock.Stage.Performing){
 DrawMiniSet(MiniAudio.PlayerSync,MiniEffects);
 return;
 }
#endif
 DrawMiniSet(silentClock?MiniAudio.DanceOnly:MiniAudio.Local,null);
 }
 // Both Run Set paths share the timeline, cue countdowns and button positions.
 // Only the owner of playback can offer pause or volume controls.
 void DrawMiniSet(MiniAudio audio,Action effects){
 if(!hearing){
 Tint(Fit(workName??"Motif",W),Violet);
 Text(Fit(feedback==""?"Playback finished.":feedback,W));Explain(feedback.Replace("%","%%"));
 if(MainButton("Open studio"))RestoreSetWindow();
 return;
 }
 var r=sequence;
 bool shared=audio==MiniAudio.PlayerSync;
 CastBar();string mode=r==null?"PREVIEW":r.Suspended?"CUES OFF":r.Rehearsal?"REHEARSAL":shared?"PLAYERSYNC":audio==MiniAudio.DanceOnly?"DANCE ONLY":pairLive?"LIVE SLOTS":"LIVE";
 Tint(paused?"PAUSED / "+mode:mode,paused||r?.Suspended==true?Amber:Mint);
 if(!prefs.CompactPerformance){Same();Text(Fit(workName??"",W-4*s));}
 int remaining=Math.Max(0,work.Length-head);
 if(!prefs.CompactPerformance)Tint(Clock(head/1000f)+" / "+Clock(work.Length/1000f)+"     "+Clock(remaining/1000f)+" left");
 ImGui.ProgressBar(Math.Clamp(head/(float)Math.Max(1,work.Length),0,1),new V(-1,5*s),"");
 if(r!=null){
 string current=r.Suspended?r.Status:r.Current>=0&&r.Current<r.Cues.Length?DanceLabel(r.Cues[r.Current]).Title:"Waiting for first cue";
 string next=r.Next<r.Cues.Length?(r.AutoRejoin?"Rejoin if idle":"Next")+" in "+(Math.Max(0,r.Cues[r.Next].At-head)/1000f).ToString("0.0")+"s   /   "+DanceLabel(r.Cues[r.Next]).Title:"No more cues";
 Text(Fit((r.Suspended?"Cues off   /   ":r.Waiting?"Waiting   /   ":"Now   /   ")+current,W));Explain(current.Replace("%","%%"));
 if(r.Suspended&&!r.AutoRejoin)Tint("Resume cues to rejoin.",Amber);
 else{Tint(Fit(next,W),r.Next<r.Cues.Length?CountdownColor(r.Cues[r.Next].At-head):Mint);Explain(next.Replace("%","%%"));}
 if(!r.Suspended){var face=NextFace(r);if(face.Length>0)Tint(Fit(face,W),Violet);}
 string upcoming=CuePreview(r);
 if(upcoming!=""&&!r.Suspended){Tint(Fit(upcoming,W),Amber);Explain(upcoming.Replace("%","%%"));}
 var wardrobe=MiniWardrobe(r.Timeline.Wardrobe,head,r.Stage.Outfit,r.Rehearsal,r.Suspended,wardrobeNotice);
 if(wardrobe.Text!=""){
 Tint(Fit(wardrobe.Text,W),wardrobe.Due>=0?CountdownColor(wardrobe.Due):r.Stage.Outfit?.Failed==true?Amber:Violet);
 if(wardrobe.Detail!="")Explain(wardrobe.Detail.Replace("%","%%"));
 }
 if(r.SpeedBlocked)Tint("Speed automation stopped.",Amber);
 }else if(playing!=null)Text(Fit(Song(playing.Audio),W));
 float button=(W-2*ImGui.GetStyle().ItemSpacing.X)/3;
 ImGui.BeginDisabled(shared);
 if(ImGui.Button(paused&&r?.Suspended==true?"Music only":paused?"Resume":"Pause",new V(button,36*s)))ToggleSetPause();
 ImGui.EndDisabled();
 if(shared&&ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))ImGui.SetTooltip("XIV plays the shared soundtrack and cannot pause it.");
 Same();ImGui.PushStyleColor(ImGuiCol.Text,Color(0xffadb7));bool stop=ImGui.Button(pairLive?"Stop slots":"Stop",new V(button,36*s));ImGui.PopStyleColor();
 if(stop){StopMini();return;}
 Same();if(ImGui.Button("Open studio",new V(button,36*s)))RestoreSetWindow();Explain("Return to the full timeline. Closing this mini window stops playback.");
 if(r?.Suspended==true&&Btn("Resume cues"))ResumeSetCues(r);
 NotesButton();
 if(audio==MiniAudio.DanceOnly)return;
 var songs=MiniSongs(head);
 if(songs.Now!=""){
 Text(Fit(songs.Now,W));Explain(songs.Now.Replace("%","%%"));
 Tint(Fit(songs.Next,W),Mint);Explain(songs.Next.Replace("%","%%"));
 }
 if(shared){effects();return;}
 if(Btn(muted?"Unmute":"Mute")){muted=!muted;Volume();}
 Same();ImGui.SetNextItemWidth(-1);VolumeControl("##miniVolume");
 }

 void CenterControls(float width){
 var p=ImGui.GetCursorScreenPos();ImGui.SetCursorScreenPos(p+new V(Math.Max(0,(W-width)*.5f),0));
 }
 static readonly int[] StartDelays=[3,6,10,15];
 int CountdownSeconds=>StartDelays.Contains(prefs.PerformanceCountdown)?prefs.PerformanceCountdown:6;
 void CountdownOptions(){
 Accent("Performance countdown");
 float width=Math.Min(92*s,(W-3*ImGui.GetStyle().ItemSpacing.X)/4);
 foreach(int seconds in StartDelays){
 if(seconds!=3)Same();
 if(ToolTab(seconds+" s##startDelay"+seconds,CountdownSeconds==seconds,width)){
 prefs.PerformanceCountdown=seconds;SavePrefs();
 }
 }
 ImGui.TextWrapped("Choose before preparing. Restore and prepare again to change the countdown.");
 }
 void AutoMiniOption(){
 bool value=prefs.AutoMini;
 if(ImGui.Checkbox("Open Mini Player when the first live dance starts",ref value)){
 prefs.AutoMini=value;try{SavePrefs();}catch(Exception ex){prefs.AutoMini=!value;message="Could not save Mini Player preference. "+ex.Message;}
 }
 Explain("Applies to live sets and emote replacements. Rehearsal and audio preview stay in Studio.");
 }
 void CheckAutoMini(Sequence r){
 if(!r.OpenMini||r.Rehearsal||r.Suspended||r.Stopped||r.Current<0||r.Waiting||r.Expected==0||r.Expected!=live||!CanMinimizeSet||sequence!=r)return;
 MinimizeSet();
 }
 void SetPlayer(){
#if SOUNDTRACK_LAB
 if(soundClock.Active){SoundControls();return;}
#endif
 CastBar();
 var r=sequence;
 if(r==null)Tint("SET PREVIEW   /   Audio only",Mint);else SetStatus(r);
 bool suspended=r?.Suspended==true;
 float width=W,gap=ImGui.GetStyle().ItemSpacing.X;
 float pause=124*s,stop=(pairLive?144:124)*s,mini=182*s,mute=90*s;
 float vol=Math.Clamp(width-pause-stop-mini-mute-4*gap,112*s,pause+stop-mute);
 CenterControls(pause+stop+mini+mute+vol+4*gap);
 if(ImGui.Button(paused&&suspended?"Music only":paused?"Resume":"Pause",new V(pause,44*s)))ToggleSetPause();
 Same();ImGui.PushStyleColor(ImGuiCol.Text,Color(0xffadb7));
 bool halt=ImGui.Button(pairLive?"Stop + restore":"Stop",new V(stop,44*s));ImGui.PopStyleColor();
 if(halt){StopMini();return;}
 Same();ImGui.PushStyleColor(ImGuiCol.Button,Color(Violet));ImGui.PushStyleColor(ImGuiCol.Text,Color(Ink));
 ImGui.PushStyleColor(ImGuiCol.ButtonHovered,Color(0xd6c1ff));ImGui.PushStyleColor(ImGuiCol.ButtonActive,Color(0xb195ec));
 ImGui.SetWindowFontScale(1.18f);
 try{if(ImGui.Button("Mini Player",new V(mini,44*s)))MinimizeSet();}finally{ImGui.SetWindowFontScale(1);ImGui.PopStyleColor(4);}
 Explain("Hide Studio and keep playing. Closing Studio during a set also opens the mini player.");
 Same();if(ImGui.Button(muted?"Unmute":"Mute",new V(mute,44*s))){muted=!muted;Volume();}
 Same();ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,new V(8*s,Math.Max(0,(44*s-ImGui.GetFontSize())/2)));
 ImGui.SetNextItemWidth(vol);try{VolumeControl("##setVol");}finally{ImGui.PopStyleVar();}
 if(suspended){if(Btn("Resume cues"))ResumeSetCues(r);Same();}
 SetScrubber(head,JumpSet);
 if(r?.Trial!=null)SyncPanel(r.Trial);
 }
 void SetScrubber(int position,Action<int> apply){
 float gap=ImGui.GetStyle().ItemSpacing.X;
 if(!seekingSet)scrubSet=position;
 ImGui.AlignTextToFramePadding();Tint(Stamp(scrubSet),Mint);Same();
 ImGui.SetNextItemWidth(Math.Max(60*s,W-ImGui.CalcTextSize(Stamp(work.Length)).X-gap-4*s));
 ImGui.SliderInt("##setSeek",ref scrubSet,0,Math.Max(0,work.Length-1),"",ImGuiSliderFlags.NoInput);
 seekingSet=ImGui.IsItemActive();if(ImGui.IsItemDeactivatedAfterEdit())apply(scrubSet);
 Same();ImGui.AlignTextToFramePadding();Tint(Stamp(work.Length));
 }

 void Content(){if(profileNotice!="")ImGui.TextWrapped(profileNotice);
 if(message!=""){Tint(Fit(message,W-45*s),0xffcf9d);if(ImGui.IsItemHovered())ImGui.SetTooltip(message.Replace("%","%%"));Same();if(ImGui.SmallButton("x"))message="";}
 if(page is 0 or 1 or 7 or 2)Steps();
 switch(page){
 case 6:Home();break;
 case 11:MovementPage();break;case 10:SetPage();break;case 9:if(prefs.ShowMovementLab)MovementLab();else Go(6);break;case 8:Playlists();break;
 case 3:Performances();break;
 case 0:Title("Choose your movement");ImGui.TextWrapped("Start with a dance. Next, pick the song you want to hear when it plays.");Browse();break;
 case 1:Library(true);break;
 case 4:Library(false);break;
 case 7:case 2:Fine(page==2);break;
 case 13:AboutPage();break;case 12:if(prefs.ShowMotifLive)LivePage();else Go(6);break;case 5:Settings();break;
 }
 }
 // Runs once per UI frame. Keep scan and import completion here. Do not wait on unfinished jobs.
 void Panel(){FinishImport();TourFrame();
 if(scan!=null&&scan.IsCompleted){var job=scan;scan=null;packs=job.GetAwaiter().GetResult();cached=null;InvalidateLibrary();prefs.Root=scanningRoot;SavePrefs();}
 float h=ImGui.GetContentRegionAvail().Y-(hearing?(sequence?.Trial!=null?310:feed!=null||castNote!=""?233:156):Listening?123:88)*s;
 if(TopNav){
 float bar=36*s+2*ImGui.GetStyle().WindowPadding.Y+2*s;
 Box("galleryNav",0,bar,GalleryNav,0x16151f,true);
 h=Math.Max(80*s,h-bar-ImGui.GetStyle().ItemSpacing.Y);
 }else{Box("sidebar",(SlimNav?74:214)*s,h,Sidebar,0x16151f,true);Same();}
 Box("view"+page,0,h,()=>{Content();ShadeTour();},0x101016,true);BookingPopup();
 Box("player",0,0,Player,0x1c1b27,sequence?.Trial!=null);TourCard();
 }
 void Draw(){
 var previous=skin;bool prior=daylight;
 skin=ResolvePalette(prefs.ThemeKey);daylight=prefs.LightTheme;
 try{DrawStudio();}finally{skin=previous;daylight=prior;}
 }
 void DrawStudio(){
 if(backupJob!=null||reloadNeeded){
 if(visible){if(ImGui.Begin("Motif   /   Backup & Restore",ref visible)){
 ImGui.TextUnformatted(reloadNeeded?backupNote:restoring?"Restoring your library...":"Creating and checking your backup...");
 }ImGui.End();}return;
 }
 poseDrawn=false;if(!visible){CloseFloat();ReleaseItem();if(Listening)AudienceWindow();return;}
#if !MOTIF_FIXTURES
 picker.Draw();
#endif
 s=Math.Max(.7f,ImGui.GetFontSize()/17f);

 int colors=0,vars=0;
 void Paint(ImGuiCol n,uint c){ImGui.PushStyleColor(n,Color(c));colors++;}
 void Style(ImGuiStyleVar n,float v){ImGui.PushStyleVar(n,v*s);vars++;}
 try{
 Paint(ImGuiCol.PopupBg,PanelBg);Paint(ImGuiCol.TextDisabled,Muted);Paint(ImGuiCol.Separator,0x48425e);
 Paint(ImGuiCol.SliderGrab,Violet);Paint(ImGuiCol.SliderGrabActive,Mint);
 Paint(ImGuiCol.ScrollbarBg,0x16151f);Paint(ImGuiCol.ScrollbarGrab,Muted);
 Paint(ImGuiCol.WindowBg,0x101016);Paint(ImGuiCol.Text,White);Paint(ImGuiCol.Border,0x282635);
 Paint(ImGuiCol.Button,0x2b293b);Paint(ImGuiCol.ButtonHovered,0x483966);Paint(ImGuiCol.ButtonActive,0x654ca0);
 Paint(ImGuiCol.FrameBg,0x232231);Paint(ImGuiCol.FrameBgHovered,0x312c46);Paint(ImGuiCol.FrameBgActive,0x403656);
 Paint(ImGuiCol.Header,0x30284a);Paint(ImGuiCol.HeaderHovered,0x443762);Paint(ImGuiCol.HeaderActive,0x503b79);
 Paint(ImGuiCol.PlotHistogram,Violet);Paint(ImGuiCol.CheckMark,Violet);Paint(ImGuiCol.TitleBg,0x171621);Paint(ImGuiCol.TitleBgActive,0x211e30);
 Style(ImGuiStyleVar.WindowRounding,14);Style(ImGuiStyleVar.ChildRounding,11);Style(ImGuiStyleVar.FrameRounding,7);
 ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,Pt(9,6));vars++;
 ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding,Pt(12,11));vars++;
 ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing,prefs.CompactSpacing?Pt(6,4):Pt(9,8));vars++;
 DrawPads();
 if(miniSet){try{MiniSetWindow();}catch(Exception e){RestoreSetWindow();RestoreLab("Mini player error.");Stop();message=e.Message;}return;}
 if(!miniStudio){
 ImGui.SetNextWindowSizeConstraints(Pt(815,590),new V(10000,10000));
 ImGui.SetNextWindowSize(Pt(990,755),ImGuiCond.FirstUseEver);
 float opacity=Math.Clamp(prefs.StudioOpacity,30,100)/100f;
 ImGui.PushStyleVar(ImGuiStyleVar.Alpha,ImGui.GetStyle().Alpha*opacity);
 studioAlpha=(uint)Math.Round(255*opacity)<<24;
 try{
 bool show=ImGui.Begin("Motif   /   Performance studio###MotifStudio",ref visible,ImGuiWindowFlags.NoScrollbar|ImGuiWindowFlags.NoScrollWithMouse);
 try{if(show)Panel();}catch(Exception e){RestoreLab("UI error.");Stop();message=e.Message;}finally{ImGui.End();FinishStudioFrame();}
 }finally{studioAlpha=0;ImGui.PopStyleVar();}
 } try{FloatingEditor();}catch(Exception e){CloseFloat();feedback=e.Message;}if(poseBlock!=null&&(!poseDrawn||!visible))ReleasePose(); }finally{ImGui.PopStyleVar(vars);ImGui.PopStyleColor(colors);}
 }

 bool unloading;
 public void Dispose(){
 if(unloading)return;
 unloading=true;
#if SOUNDTRACK_LAB
 Cleanup(StopObservingRedraw);
 Cleanup(()=>CloseSoundtrack(true));
#endif

 if(backupJob!=null)Cleanup(()=>backupJob.GetAwaiter().GetResult());
 // Each owner gets a cleanup attempt even if a game service has already shut down.
 Cleanup(()=>EndBridge());Cleanup(EndCast);Cleanup(LeaveLive);Cleanup(()=>RestoreLab("Unloading."));
 Cleanup(shapeCancel.Cancel);Cleanup(shapeCancel.Dispose);Cleanup(()=>cancelWave?.Cancel());Cleanup(()=>cancelWave?.Dispose());
 Cleanup(()=>framework.Update-=Tick);Cleanup(()=>pi.UiBuilder.Draw-=Draw);
 Cleanup(()=>pi.UiBuilder.OpenMainUi-=Show);
 Cleanup(()=>pi.UiBuilder.OpenConfigUi-=ShowSettings);Cleanup(()=>commands.RemoveHandler("/motif"));Cleanup(Stop);
 }

 void Cleanup(Action action){
 try{action();}catch{Diagnostic("Cleanup","Step failed",true);}
 }
}




// Legacy migration must leave the source library intact and avoid overwriting a populated destination.
public static class Legacy {
 public static bool Import(string dest){
 dest=Path.TrimEndingDirectorySeparator(Path.GetFullPath(dest));
 string old=Path.Combine(Path.GetDirectoryName(dest),"Encore");
 string music=Path.Combine(old,"Music"),target=Path.Combine(dest,"Music");
 string assignments=Path.Combine(old,"assignments.json"),prefs=Path.Combine(old,"browser.json");
 if(!Directory.Exists(music)||File.Exists(Path.Combine(dest,"assignments.json"))||File.Exists(Path.Combine(dest,"browser.json"))||Directory.Exists(target)&&Directory.EnumerateFileSystemEntries(target).Any())return false;
 if(!File.Exists(assignments)&&!File.Exists(prefs))return false;
 var entries=File.Exists(assignments)?JsonSerializer.Deserialize<List<Mix>>(File.ReadAllText(assignments)):new List<Mix>();
 if(entries==null)return false;
 var mapped=new List<Mix>();
 foreach(var m in entries){
 if(m==null||string.IsNullOrEmpty(m.Audio)||!Path.IsPathFullyQualified(m.Audio)||!Path.GetFullPath(m.Audio).StartsWith(music+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return false;
 mapped.Add(m with{Audio=Path.Combine(target,Path.GetRelativePath(music,m.Audio))});
 }
 if(File.Exists(prefs))JsonSerializer.Deserialize<Preferences>(File.ReadAllText(prefs));
 Directory.CreateDirectory(dest);
 var stage=Directory.CreateDirectory(Path.Combine(dest,"import-"+Guid.NewGuid().ToString("N"))).FullName;
 var staged=Directory.CreateDirectory(Path.Combine(stage,"Music")).FullName;
 foreach(string f in Directory.EnumerateFiles(music,"*",new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=false})){
 if(!Management.AudioFile(f))continue;
 var copy=Path.Combine(staged,Path.GetRelativePath(music,f));Directory.CreateDirectory(Path.GetDirectoryName(copy));File.Copy(f,copy);
 }
 File.WriteAllText(Path.Combine(stage,"assignments.json"),JsonSerializer.Serialize(mapped));
 if(File.Exists(prefs))File.Copy(prefs,Path.Combine(stage,"browser.json"));
 if(Directory.Exists(target))Directory.Delete(target,false);
 Directory.Move(staged,target);
 File.Move(Path.Combine(stage,"assignments.json"),Path.Combine(dest,"assignments.json"));
 if(File.Exists(Path.Combine(stage,"browser.json")))File.Move(Path.Combine(stage,"browser.json"),Path.Combine(dest,"browser.json"));
 Directory.Delete(stage,false);
 return true;
 }
}




public static class Sound {
 public static WaveStream Reader(string path){
 if(!File.Exists(path)||!Path.IsPathFullyQualified(path)||path.StartsWith(@"\\"))throw new IOException("Choose a local audio file.");
 var ext=Path.GetExtension(path).ToLowerInvariant();
 if(!new[]{".mp3",".wav",".flac",".m4a",".ogg"}.Contains(ext))throw new IOException("Unsupported audio format.");
 if(ext==".wav"){
 var w=new WaveFileReader(path);
 if(w.WaveFormat.Encoding==WaveFormatEncoding.Pcm||w.WaveFormat.Encoding==WaveFormatEncoding.IeeeFloat)return w;
 w.Dispose();
 }
 if(ext==".mp3"){try{return new Mp3FileReaderBase(path,w=>new AcmMp3FrameDecompressor(w));}catch{}}
 return new MediaFoundationReader(path);
 }
 public static int Length(string file){
 using var r=Reader(file);int n=checked((int)Math.Round(r.TotalTime.TotalMilliseconds));
 if(n<100)throw new IOException("This track is too short.");return n;
 }
 public static bool Interrupt(int active,int now,bool musicDriven)=>!musicDriven&&active!=now;
}
// Audio callback path. Work in samples here, not game frames. Keep UI, file discovery and IPC
// out of the sample loop to avoid audible stalls.
public sealed class Score:ISampleProvider,IDisposable {
 readonly WaveStream input;readonly ISampleProvider samples;
 readonly int rate,channels;readonly long first,section,cycle;
 readonly float gain,fadeIn,fadeOut;
 long frame;bool reposition=true;
 public volatile float Master=1;
 public volatile bool Loop;
 internal volatile string Error;
 internal void OnPlaybackStopped(object sender,StoppedEventArgs args){
 if(args.Exception!=null)Error=args.Exception.Message;
 }
 internal volatile bool Completed;
 public WaveFormat WaveFormat=>samples.WaveFormat;
 public Score(Mix m,bool loop,double seek=0){
 input=Sound.Reader(m.Audio);
 try{
 samples=input.ToSampleProvider();rate=WaveFormat.SampleRate;channels=WaveFormat.Channels;
 if(channels>2)throw new IOException("Please use mono or stereo audio.");
 first=(long)Math.Round((double)m.Start*rate);
 long limit=input.Length/input.WaveFormat.BlockAlign;
 section=Math.Min(limit,m.End>0?(long)Math.Round((double)m.End*rate/1000d):limit)-first;
 cycle=(long)Math.Round(m.Duration*rate);
 if(first<0||cycle<1||section<1)throw new IOException("Check the selected time range.");
 gain=Math.Clamp(m.Gain,0,1);fadeIn=m.FadeIn*rate;fadeOut=m.FadeOut*rate;
 frame=Math.Clamp((long)(seek*rate),0,cycle-1);Loop=loop;
 }catch{input.Dispose();throw;}
 }
 public int Read(float[] buffer,int offset,int count){
 int written=0;bool retry=false;
 while(count-written>=channels){
 if(frame>=cycle){if(!Loop)break;frame=0;reposition=true;}
 long local=frame%section;
 if(reposition||local==0){input.Position=(first+local)*input.WaveFormat.BlockAlign;reposition=false;}
 int want=(int)Math.Min(Math.Min(cycle-frame,section-local),(count-written)/channels)*channels;
 int got=samples.Read(buffer,offset+written,want);
 if(got==0){
 if(retry)throw new IOException("Could not decode this selection.");
 retry=true;
 int pad=(int)Math.Min(want/channels,Math.Min(section-local,cycle-frame));
 Array.Clear(buffer,offset+written,pad*channels);written+=pad*channels;frame+=pad;continue;
 }
 retry=false;float level=Master*gain;
 for(int i=0;i<got;i+=channels){
 float amp=level;
 if(fadeIn>0)amp*=Math.Min(1,frame/fadeIn);
 if(fadeOut>0)amp*=Math.Min(1,(cycle-frame)/fadeOut);
 for(int ch=0;ch<channels;ch++)buffer[offset+written+i+ch]*=amp;
 frame++;
 }
 written+=got;
 }
 // Only a fully decoded, non-looping clip may advance to another song.
 Completed=!Loop&&frame>=cycle;
 return written;
 }
 public void Dispose()=>input.Dispose();
}


public record Tag(string Title,string Artist,string Album,int Ms,string Art){
 public int Number {get;init;}
 static int TrackNo(string s)=>int.TryParse(s.Split('/')[0],out var n)&&n>0?n:0;
 static string Clean(string value)=>value.Trim('\0',' ','\ufeff').Replace('\0',' ').Replace('\n',' ').Replace('\r',' ');
 static string Cover(byte[] b,string cache){
 if(b.Length<10)return "";
 string ext=b[0]==255&&b[1]==216?".jpg":b[0]==137&&b[1]==80?".png":"";
 if(ext=="")return "";
 Directory.CreateDirectory(cache);var path=Path.Combine(cache,Convert.ToHexString(SHA256.HashData(b))+ext);
 if(!File.Exists(path))File.WriteAllBytes(path,b);return path;
 }
 static Tag Container(FileStream f,string fallback,int ms,string cache){
 string title=fallback,artist="",album="",group="",art="";int number=0;
 void Assign(string key,string raw){
 string value=Clean(raw);if(value=="")return;
 switch(key.ToUpperInvariant()){
 case "TITLE":case "INAM":case "\u00a9NAM":title=value;break;
 case "ARTIST":case "IART":case "\u00a9ART":artist=value;break;
 case "ALBUMARTIST":case "ALBUM ARTIST":case "AART":group=value;break;
 case "ALBUM":case "IPRD":case "\u00a9ALB":album=value;break;
 case "TRACKNUMBER":case "ITRK":number=TrackNo(value);break;
 }}
 void Comments(byte[] b){
 using var r=new BinaryReader(new MemoryStream(b));int vendor=r.ReadInt32();if(vendor<0||vendor>b.Length-8)return;r.BaseStream.Position+=vendor;
 int count=r.ReadInt32();for(int i=0;i<count&&i<4096;i++){
 int n=r.ReadInt32();if(n<0||n>b.Length-r.BaseStream.Position)return;
 var field=Encoding.UTF8.GetString(r.ReadBytes(n));int split=field.IndexOf('=');if(split>0)Assign(field[..split],field[(split+1)..]);
 }}
 int budget=50000;
 void Boxes(long begin,long end,string parent,int depth){
 if(depth>7)return;byte[] h=new byte[16];
 while(begin<=end-8&&--budget>0){
 f.Position=begin;f.ReadExactly(h.AsSpan(0,8));long size=BinaryPrimitives.ReadUInt32BigEndian(h);
 string key=Encoding.Latin1.GetString(h,4,4);
 if(size==1){if(end-f.Position<8)return;f.ReadExactly(h.AsSpan(8,8));size=BinaryPrimitives.ReadInt64BigEndian(h.AsSpan(8));}
 if(size==0)size=end-begin;
 if(size<f.Position-begin||size>end-begin)return;
 long next=begin+size;begin=next;
 if(key is "moov" or "udta" or "meta" or "ilst"||parent=="ilst"&&key is "\u00a9nam" or "\u00a9ART" or "\u00a9alb" or "aART" or "trkn" or "covr"){
 Boxes(f.Position+(key=="meta"?4:0),next,key,depth+1);continue;}
 if(key!="data"||next-f.Position<9||next-f.Position>12582912)continue;
 f.ReadExactly(h.AsSpan(0,8));var payload=new byte[next-f.Position];f.ReadExactly(payload);
 if(parent=="covr"){if(art=="")art=Cover(payload,cache);}
 else if(parent=="trkn"){if(payload.Length>=4)number=BinaryPrimitives.ReadUInt16BigEndian(payload.AsSpan(2));}
 else Assign(parent,(h[3]==2?Encoding.BigEndianUnicode:Encoding.UTF8).GetString(payload));
 }}
 try{
 f.Position=0;var header=new byte[12];f.ReadExactly(header);
 var format=Encoding.ASCII.GetString(header,0,4);
 if(format=="RIFF"){
 while(f.Position+8<=f.Length&&--budget>0){
 f.ReadExactly(header.AsSpan(0,8));string id=Encoding.ASCII.GetString(header,0,4);long n=BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4));
 if(n>f.Length-f.Position)break;
 long next=f.Position+n+(n%2);
 if(id=="LIST"&&n>=4){f.ReadExactly(header.AsSpan(0,4));if(Encoding.ASCII.GetString(header,0,4)=="INFO"){
 while(f.Position+8<=next&&--budget>0){f.ReadExactly(header.AsSpan(0,8));int len=BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4));if(len<0||len>65536||len>next-f.Position)break;
 var raw=new byte[len];f.ReadExactly(raw);f.Position+=len%2;Assign(Encoding.ASCII.GetString(header,0,4),Encoding.UTF8.GetString(raw));}}}
 f.Position=next;}
 }else if(format=="fLaC"){
 f.Position=4;
 while(f.Position+4<=f.Length&&--budget>0){
 f.ReadExactly(header.AsSpan(0,4));int type=header[0]&127;int len=header[1]<<16|header[2]<<8|header[3];
 if(len>f.Length-f.Position)break;
 if(type==4){var b=new byte[len];f.ReadExactly(b);Comments(b);}else f.Position+=len;
 if(header[0]>=128)break;}
 }else if(format=="OggS"){
 f.Position=0;using var packets=new MemoryStream();var page=new byte[27];
 while(f.Position+27<=f.Length&&packets.Length<4194304&&--budget>0){
 f.ReadExactly(page);if(!page.AsSpan(0,4).SequenceEqual("OggS"u8))break;
 var segments=new byte[page[26]];f.ReadExactly(segments);foreach(byte len in segments){var raw=new byte[len];f.ReadExactly(raw);packets.Write(raw);if(len<255){
 var packet=packets.ToArray();packets.SetLength(0);
 int skip=packet.AsSpan().StartsWith("OpusTags"u8)?8:packet.AsSpan().StartsWith("\u0003vorbis"u8)?7:0;
 if(skip>0){Comments(packet[skip..]);budget=0;break;}}}}
 }else Boxes(0,f.Length,"",0);
 }catch{}
 return new Tag(title,artist==""?group:artist,album,ms,art){Number=number};
 }
 public static Tag Read(string file,string cache){
 string title=Path.GetFileNameWithoutExtension(file),artist="",album="",art="";int ms=0,trackNo=0;
 try{ms=Sound.Length(file);}catch{}
 try{
 using var f=File.OpenRead(file);
 byte[] head=new byte[10];f.ReadExactly(head);
 if(!head.AsSpan(0,3).SequenceEqual("ID3"u8)||head[3] is not (3 or 4))return Container(f,title,ms,cache);
 static int Sync(byte[] h,int i)=>h[i]<<21|h[i+1]<<14|h[i+2]<<7|h[i+3];
 int size=Sync(head,6);long stop=Math.Min(f.Length,10L+Math.Min(size,12582912));
 while(f.Position+10<=stop){
 var h=new byte[10];f.ReadExactly(h);string id=Encoding.ASCII.GetString(h,0,4);
 int len=head[3]==4?Sync(h,4):BinaryPrimitives.ReadInt32BigEndian(h.AsSpan(4,4));
 if(len<=0||f.Position+len>stop)break;
 if(id is not ("TIT2" or "TPE1" or "TALB" or "TRCK" or "APIC")){f.Position+=len;continue;}
 var b=new byte[len];f.ReadExactly(b);
 if(id=="APIC"){
 int k=Array.IndexOf(b,(byte)0,1)+2;if(k<3)continue;
 int inc=b[0] is 1 or 2?2:1;
 while(k+inc<=len&&(b[k]!=0||(inc==2&&b[k+1]!=0)))k+=inc;
 k+=inc;if(k>=len-8)continue;
 string ext=b[k]==255&&b[k+1]==216?".jpg":b[k]==137&&b[k+1]==80?".png":"";
 if(ext!=""){
 Directory.CreateDirectory(cache);string path=Path.Combine(cache,Convert.ToHexString(SHA256.HashData(b.AsSpan(k)))+ext);
 if(!File.Exists(path))File.WriteAllBytes(path,b[k..]);art=path;
 }continue;
 }
 var enc=b[0] switch{0=>Encoding.Latin1,1 when len>2&&b[1]==254=>Encoding.BigEndianUnicode,1=>Encoding.Unicode,2=>Encoding.BigEndianUnicode,_=>Encoding.UTF8};
 string text=enc.GetString(b,1,len-1).Trim('\uFEFF','\0',' ').Replace('\0',' ').Replace('\n',' ').Replace('\r',' ');
 if(text.Length==0)continue;if(id=="TIT2")title=text;else if(id=="TPE1")artist=text;else if(id=="TRCK")trackNo=TrackNo(text);else album=text;
 }
 }catch{}
 return new Tag(title,artist,album,ms,art){Number=trackNo};
 }
}


public sealed record Peaks(float[] Values,float Step,float Peak){
 public static Peaks Decode(string file,System.Threading.CancellationToken token){
 using var input=Sound.Reader(file);
 return DecodeSamples(input.ToSampleProvider(),input.TotalTime,token);
 }
 internal static Peaks DecodeSamples(ISampleProvider reader,TimeSpan duration,System.Threading.CancellationToken token){
 int channels=reader.WaveFormat.Channels,rate=reader.WaveFormat.SampleRate;
 int bucket=Math.Max(rate/250,(int)Math.Ceiling(duration.TotalSeconds*rate/250000d));
 var values=new List<float>();float peak=0,overall=0;
 var buf=new float[8192*channels];int frames=0;
 while(true){
 token.ThrowIfCancellationRequested();int n=reader.Read(buf,0,buf.Length);if(n==0)break;
 for(int i=0;i<n;i+=channels){
 for(int c=0;c<channels&&i+c<n;c++){
 float a=Math.Abs(buf[i+c]);if(float.IsFinite(a)&&a>peak)peak=a;}
 if(++frames==bucket){AppendPeak();frames=0;peak=0;}
 }
 }
 // A final partial bucket counts toward the same limit as a complete one.
 if(frames!=0)AppendPeak();
 void AppendPeak(){
 if(values.Count>=500000)throw new IOException("Track exceeds waveform size limit.");
 values.Add(peak);overall=Math.Max(overall,peak);
 }
 return new(values.ToArray(),(float)bucket/rate,overall);
 }
 public float Height(float a,float b){
 int i=Math.Max(0,(int)(a/Step)),end=Math.Min(Values.Length,(int)Math.Ceiling(b/Step));
 float v=0;for(;i<end;i++)v=Math.Max(v,Values[i]);return Math.Clamp(v/Math.Max(.01f,Peak),0,1);
 }
}
public record StudioState(float Start,float End,float Duration,float Gain,float FadeIn,float FadeOut,float[] Marks);
public static class StudioMath{
 public static float Snap(float x,string mode,float[] marks,float anchor,float cycle,float limit){
 if(mode=="0.1 sec")x=MathF.Round(x*10)/10;
 else if(mode=="1 sec")x=MathF.Round(x);
 else if(mode=="Markers"&&marks.Length>0)x=marks.MinBy(m=>Math.Abs(m-x));
 else if(mode=="Movement"&&cycle>.01f)x=anchor+MathF.Round((x-anchor)/cycle)*cycle;
 return Math.Clamp(x,0,limit);
 }
 public static float Envelope(float x,float duration,float input,float output){
 return (input>0?Math.Clamp(x/input,0,1):1)*(output>0?Math.Clamp((duration-x)/output,0,1):1);
 }
 public static float Playhead(Mix m,float pos)=>m.Start+pos%Math.Max(.001f,(m.End>0?m.End:m.Length)/1000f-m.Start);
}

public record SongRef(Guid Id,string RelativeFile);
public record Playlist(Guid Id,string Name,bool Favorite,SongRef[] Items){
 public static Playlist Empty(string name)=>new(Guid.NewGuid(),name,false,Array.Empty<SongRef>());
 public Playlist Copy(string label)=>new(Guid.NewGuid(),label,false,Items.Select(t=>t with{Id=Guid.NewGuid()}).ToArray());
 public Playlist Move(int from,int to){
 var items=Items.ToList();var item=items[from];items.RemoveAt(from);items.Insert(to,item);return this with{Items=items.ToArray()};
 }
}
// Each open library remembers the document it actually parsed. A stale window
// must never rotate a newer file into the backup or replace it with an old draft.
internal sealed class CatalogFile {
 string snapshot;
 bool loaded;
 static string Current(string path){
 try{return File.ReadAllText(path);}
 catch(FileNotFoundException){
 if(File.Exists(path+".bak")||File.Exists(path+".tmp"))
 throw new IOException($"Missing {Path.GetFileName(path)}. Check its .bak and .tmp files before restoring a copy.");
 return null;
 }
 }
 public T Load<T>(string path,Func<string,T> parse,T empty,bool recovering=false){
 var text=Current(path);
 if(text==null&&recovering)throw new IOException("Restore the original file before retrying.");
 var value=text==null?empty:parse(text);
 snapshot=text;loaded=true;
 return value;
 }
 public bool Unchanged(string path){
 try{return loaded&&!File.Exists(path+".tmp")&&Current(path)==snapshot;}
 catch(Exception e) when(e is IOException or UnauthorizedAccessException){return false;}
 }
 public void Save<T>(string path,T data,Func<string,T> parse){
 string text=JsonSerializer.Serialize(data);
 parse(text);
 var temp=path+".tmp";
 var before=Current(path);
 if(loaded&&before!=snapshot)throw new IOException("File changed since loading. Preserve your draft and reload before saving.");
 if(!loaded&&before!=null)parse(before);
 // Reserve the staging name exclusively. Never truncate an interrupted save.
 if(File.Exists(temp))throw new IOException($"Check the unfinished save in {Path.GetFileName(temp)} before retrying.");
 bool created=false;
 try{
 using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
 created=true;
 stream.Write(Encoding.UTF8.GetBytes(text));stream.Flush(true);
 }
#if MOTIF_INTEGRATION
 Plugin.SimulateSaveEdit(path,temp);
#endif
 if(File.ReadAllText(temp)!=text)throw new IOException("Incomplete save.");
 if(before==null)File.Move(temp,path);
 else{
 if(Current(path)!=before)throw new IOException("File changed during save. Reload before retrying.");
 File.Replace(temp,path,path+".bak");
 }
 created=false;snapshot=text;loaded=true;
 }finally{if(created)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
}
public record Book(int Version,Playlist[] Lists){
 public static Book Read(string path)=>new CatalogFile().Load(path,Parse,new Book(1,[]));
 internal static Book Parse(string text){
 var b=JsonSerializer.Deserialize<Book>(text);
 if(b?.Version!=1||b.Lists==null||b.Lists.Any(p=>p==null||string.IsNullOrWhiteSpace(p.Name)||p.Items==null||p.Items.Any(i=>i==null||string.IsNullOrWhiteSpace(i.RelativeFile))))throw new InvalidDataException("Invalid playlist data");
 return b;
 }
 public void Write(string path)=>new CatalogFile().Save(path,this,Parse);
}
// The active queue has its own traversal order. Shuffle changes what plays next without rewriting
// the saved playlist or reordering the music library.
public sealed class PlayQueue{
 readonly SongRef[] original;
 public void SetShuffle(bool value){
 if(Shuffled==value)return;
 Shuffled=value;
 if(value)Random.Shared.Shuffle(Order.AsSpan(Index+1));
 else{
 var consumed=Order.Take(Index+1).Select(x=>x.Id).ToHashSet();
 Order=Order.Take(Index+1).Concat(original.Where(x=>!consumed.Contains(x.Id))).ToArray();
 }
 }
 public Guid ListId;public string Name;public SongRef[] Order;public int Index;public bool Shuffled;
 public PlayQueue(Playlist list,int at,bool shuffle){
 ListId=list.Id;Name=list.Name;original=list.Items.ToArray();Order=original.ToArray();Shuffled=shuffle;
 Index=Math.Max(0,at);
 if(shuffle){
 if(at>=0){(Order[0],Order[at])=(Order[at],Order[0]);Random.Shared.Shuffle(Order.AsSpan(1));}
 else Random.Shared.Shuffle(Order.AsSpan());
 Index=0;
 }}
 public bool Step(int direction,bool wrap){
 int n=Index+direction;
 if(n<0||n>=Order.Length){
 if(!wrap)return false;
 if(n>=Order.Length&&!Shuffled)Order=original.ToArray();
 if(n>=Order.Length&&Shuffled&&Order.Length>1){
 var old=Order[^1].Id;Random.Shared.Shuffle(Order.AsSpan());
 if(Order[0].Id==old)(Order[0],Order[1])=(Order[1],Order[0]);
 }
 n=n<0?Order.Length-1:0;
 }
 Index=n;return true;
 }
}
