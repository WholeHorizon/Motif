# Run only on a trusted Windows development machine with Dalamud installed.
param([switch]$Offline)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$env:MotifRoot=$pwd.Path
if(!$env:MotifDev){$env:MotifDev="$env:APPDATA/XIVLauncher/addon/Hooks/dev"}
if(!(Test-Path "$env:MotifDev/Dalamud.dll")){throw 'Missing MotifDev path'}
$dir=New-Item -ItemType Directory -Force Integration/Subject/obj
$source=Get-Content Motif.cs -Raw
$harness=($source.Substring(0,$source.IndexOf('[assembly:')))+"namespace Motif; public sealed partial class Plugin {`n"+((Get-Content harness.txt -Raw).Replace(" public Plugin(string path)", " [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage] public Plugin(string path)")+(Get-Content Integration/Recovery.txt -Raw)+"`n"+(Get-Content Integration/Performance.txt -Raw)+"`n"+(Get-Content Integration/Timeline.txt -Raw)+"`n"+(Get-Content Integration/Media.txt -Raw)+"`n"+(Get-Content Integration/Movement.txt -Raw)+"`n"+(Get-Content Integration/Schedule.txt -Raw)+"`n"+(Get-Content Integration/Startup.txt -Raw)+"`n"+(Get-Content Integration/Failure.txt -Raw)+"`n"+(Get-Content Integration/Integrity.txt -Raw)+"`n"+(Get-Content Integration/Backup.txt -Raw)+"`n"+(Get-Content Integration/Experience.txt -Raw)+"`n"+(Get-Content Integration/Interactions.txt -Raw)+"`n"+(Get-Content Integration/Workflow.txt -Raw)+"`n"+(Get-Content Integration/Ownership.txt -Raw)+"`n"+(Get-Content Integration/Journey.txt -Raw)+"`n"+(Get-Content Integration/Boundary.txt -Raw))+"`n}"
[IO.File]::WriteAllText("$dir/Harness.cs",$harness)
$s=$source
# Use the same test seams as check.ps1, keeping the harness out of the production line counts.
$modified=$s.Replace("void WritePose(Bridge b,int goal){","void WritePose(Bridge b,int goal){if(testPose!=null){testPose(goal);b.Last=goal;return;}").Replace("picker.Draw();","").Replace("float target=run.Speed.Value(head);","float target=run.Speed.Value(head);if(testRateOutput!=null){testRateOutput(target);return;}").Replace("speedEdit=false;PreviewSet(from);if(hearing)sequence=plan;","speedEdit=false;if(PairMode)hearing=true;else PreviewSet(from);if(hearing)sequence=plan;")
# Inject a failed WASAPI constructor and observe endpoint cleanup in the integration build.
$modified=$modified.Replace('new WasapiOut(endpoint,NAudio.CoreAudioApi.AudioClientShareMode.Shared,true,60)','TestOutput(endpoint)').Replace('catch{endpoint.Dispose();throw;}','catch{ReleaseDevice(endpoint);throw;}')
# Capture the actual Studio window bounds for title-bar input tests.
# Feed synthetic world rows through the production venue filter.
$modified=$modified.Replace('sheets.GetExcelSheet<Lumina.Excel.Sheets.World>()','fixtureWorlds')
$modified=$modified.Replace('if(show)Panel();','if(show)ObservePanel();')
# Capture OS dialog callbacks without opening windows or touching user files.
$modified=$modified.Replace('readonly Dalamud.Interface.ImGuiFileDialog.FileDialogManager picker=new();','readonly TestDialogs picker=new();')
# Substitute external slot calls, slot capacities and emote sheet reads. Keep the actual
# ownership checks, release decisions and character struct layout under test.
foreach($method in 'GetSlotSpeed','GetSlotTimeline','SetSlotSpeed'){
 $modified=$modified.Replace("seq.$method(","testSlots.$method(")
}
$lookup='sheets.GetExcelSheet<Lumina.Excel.Sheets.Emote>().TryGetRow('
if(([regex]::Matches($modified,[regex]::Escape($lookup))).Count -ne 3){throw 'Check emote adapter'}
$modified=$modified.Replace($lookup,'testSlots.TryGetRow(')
# SetRate must respect the shorter of the two buffers, even if the game API changes.
# Limit substitution to that method so other tests still exercise the native layout.
$capacity='Math.Min(seq.TimelineIds.Length,seq.TimelineSpeeds.Length)'
$guard=$modified.IndexOf('if(count==0){rateNote="No timeline slots available."')
if($guard -lt 0 -or !$modified.Substring(0,$guard).TrimEnd().EndsWith("$capacity);")){throw 'Check SetRate slot capacity adapter'}
$modified=$modified.Remove($modified.LastIndexOf($capacity,$guard),$capacity.Length).Insert($modified.LastIndexOf($capacity,$guard),'Math.Min(testSlots.Lines.Length,testSlots.Rates.Length)')
# An open popup can be clipped by the UI backend for a frame.
$modified=$modified.Replace('ImGui.BeginPopup("Schedule a set###schedule")','BeginSchedulePopup("Schedule a set###schedule")')
# Record actual widget bounds for mouse tests. The underlying ImGui button
# still controls activation, disabled state and popup handling.
$modified=$modified.Replace('ImGui.SmallButton(', 'ObserveSmall(').Replace('ImGui.Button(', 'ObserveButton(').Replace('ImGui.BeginCombo(', 'ObserveCombo(').Replace('ImGui.Selectable(', 'ObserveChoice(')
# Supply sheet-shaped input to the same filtering and indexing bodies.
$modified=$modified.Replace('IEnumerable<Lumina.Excel.Sheets.Emote>', 'IEnumerable<FixtureEmote>').Replace('StandardRows(sheets.GetExcelSheet<Lumina.Excel.Sheets.Emote>())','StandardRows(fixtureRows)').Replace('MotionIndex(sheets.GetExcelSheet<Lumina.Excel.Sheets.Emote>())','MotionIndex(MotionRows)')
# Keep the AccessLoop traversal and clock logic. Substitute only the external
# model and controller types so tests cannot dereference a game-owned model.
$first=$modified.IndexOf(' unsafe string AccessLoop(')
$last=$modified.IndexOf(' static string AdjustRange(',$first)
$loop=$modified.Substring($first,$last-$first)
$loop=$loop.Replace('actor->DrawObject','testModel').Replace('FFXIVClientStructs.FFXIV.Client.Graphics.Scene.CharacterBase*','ModelDouble*').Replace('FFXIVClientStructs.Havok.Animation.Playback.Control.Default.hkaDefaultAnimationControl*','ControlDouble*')
if($loop.Contains('DrawObject') -or !$loop.Contains('ModelDouble*') -or !$loop.Contains('ControlDouble*')){throw 'Check animation doubles'}
$modified=$modified.Substring(0,$first)+$loop+$modified.Substring($last)
$modified=$modified.Replace('if(observed==0&&!SendDance((ushort)m.Id))','if(observed==0&&!previewSend((ushort)m.Id))')
$modified=$modified.Replace('ImGui.CollapsingHeader(', 'ObserveHeader(')
$modified=$modified.Replace('bool accepted=SendDance(216);','bool accepted=previewSend(216);')
# Keep the real subscription and capture the callback to replay a delayed device error.
$modified=$modified.Replace('device.PlaybackStopped+=(_,args)=>{','device.PlaybackStopped+=testStopped=(_,args)=>{')
# Read real disk attributes, with optional reparse flags on fixture directories only.
$modified=$modified.Replace('File.GetAttributes(', 'Plugin.TestAttributes(').Replace('dir.Attributes&FileAttributes.ReparsePoint','Plugin.TestAttributes(dir.FullName)&FileAttributes.ReparsePoint').Replace('dir.Parent.Attributes&FileAttributes.ReparsePoint','Plugin.TestAttributes(dir.Parent.FullName)&FileAttributes.ReparsePoint')
# Test concurrent edits after flushing a temporary save or publishing a restore journal.
$modified=$modified.Replace('if(File.ReadAllText(temp)!=text)', 'Plugin.SimulateSaveEdit(path,temp);if(File.ReadAllText(temp)!=text)').Replace('if(item.Existed&&Fingerprint(dest)!=Fingerprint(', 'Plugin.SimulateRestoreEdit(dest);if(item.Existed&&Fingerprint(dest)!=Fingerprint(')
# Isolate clipboard writes and unlock checks from Windows and the live character.
$modified=$modified.Replace('ImGui.SetClipboardText(', 'CopyTestCode(').Replace('bool HostUnlocked(ushort id)=>Available(id);','bool HostUnlocked(ushort id)=>testUnlock(id);')
$modified=$modified.Replace('bool draw=ImGui.Begin("Motif   /   Audience','bool draw=ObserveMini("Motif   /   Audience').Replace('bool draw=ImGui.Begin(playlistSound!=null?','bool draw=ObserveMini(playlistSound!=null?')
$modified=$modified.Replace('ImGui.InputText("##stamp"+title,ref value,16,','ObserveStamp("##stamp"+title,ref value,16,')
$modified=$modified.Replace('ImGui.InputTextWithHint("##designSearch"','ObserveSearch("##designSearch"').Replace('ImGui.InputTextWithHint("##gearSearch"','ObserveSearch("##gearSearch"').Replace('ImGui.InputTextWithHint(key,hint,ref query,120)','ObserveSearch(key,hint,ref query,120)').Replace('ImGui.InputTextWithHint("##findSets"', 'ObserveSearch("##findSets"')
$modified=$modified.Replace('ImGui.InputFloat(label,ref value,0,0,"%.3f")','TrackControl("field:"+label,ImGui.InputFloat(label,ref value,0,0,"%.3f"))')
foreach($inputCall in 'ImGui.InputInt("In (ms)",ref cutIn,0)','ImGui.InputInt("Out (ms)",ref cutOut,0)','ImGui.InputInt("Emote ID",ref mapId)','ImGui.InputText("Search options",ref search,200)'){
 $modified=$modified.Replace($inputCall,('TrackControl("field:'+$inputCall.Split('"')[1]+'",'+$inputCall+')'))
}
$modified=$modified.Replace('ImGui.SliderFloat(', 'ObserveFloat(').Replace('ImGui.SliderInt(', 'ObserveInt(').Replace('ImGui.RadioButton(', 'ObserveRadio(')
$modified=$modified.Replace('ImGui.Checkbox(', 'ObserveCheck(')
$modified=$modified.Replace('FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance()', 'testGame').Replace('FFXIVClientStructs.FFXIV.Client.Game.Control.EmoteManager.Instance()', 'testGame')
# Replace only native loop reads/writes and the tick source. Keep correction decisions intact.
$a=$modified.IndexOf(' void MatchLoop(')
$b=$modified.IndexOf(' int followRetries;',$a)
$body=$modified.Substring($a,$b-$a).Replace('LoopClock(','SimulatedClock(').Replace('Environment.TickCount64','simulatedNow')
if(([regex]::Matches($body,'SimulatedClock\(')).Count -ne 2){throw 'Check phase adapter'}
$modified=$modified.Substring(0,$a)+$body+$modified.Substring($b)
# Exercise dispatch without accessing XIV or sending chat.
$modified=$modified.Replace('FFXIVClientStructs.FFXIV.Client.UI.UIModule.Instance()', 'cueUI').Replace('new FFXIVClientStructs.FFXIV.Client.System.String.Utf8String(line)', 'new CueTextDouble(line)').Replace('!cue.Valid(run.Timeline.Length)||objects.LocalPlayer==null','!cue.Valid(run.Timeline.Length)||!cueActor')
# Supply sheet rows, character identity and IPC endpoints on the offline Wardrobe fixture.
$lo=$modified.IndexOf(' static bool FitsSlot(')
$hi=$modified.IndexOf(' void OutfitOptions()', $lo)
$ward=$modified.Substring($lo,$hi-$lo)
$ward=$ward.Replace('sheets.GetExcelSheet<Lumina.Excel.Sheets.Item>()','fixtureGear').Replace('sheets.GetExcelSheet<Lumina.Excel.Sheets.Stain>()','fixtureStains').Replace('Lumina.Excel.Sheets.Item item','FixtureGear item').Replace('sheets==null','fixtureGear==null')
$ward=$ward.Replace('textures==null','iconFixture==null').Replace('textures.GetFromGameIcon(new Dalamud.Interface.Textures.GameIconLookup(icon)).GetWrapOrDefault()','iconFixture(icon)')
$ward=$ward.Replace('pi.GetIpcSubscriber<','fixtureApi.GetIpcSubscriber<')
$modified=$modified.Substring(0,$lo)+$ward+$modified.Substring($hi)
$modified=$modified.Replace('objects.LocalPlayer?.GameObjectId??0,restoreOutfit','fixtureActor?.Id??0,restoreOutfit').Replace('Finish(objects.LocalPlayer?.GameObjectId??0,ResetOutfit)','Finish(fixtureActor?.Id??0,ResetOutfit)').Replace('objects.LocalPlayer?.GameObjectId??0,CaptureOutfit','fixtureActor?.Id??0,CaptureOutfit')
$modified=$modified.Replace('Available((ushort)id)&&!PerformanceBusy','testUnlock((ushort)id)&&!PerformanceBusy').Replace('libraryNotice=SendDance((ushort)id)?','libraryNotice=previewSend((ushort)id)?')

[IO.File]::WriteAllText("$dir/Instrumented.cs",$modified)
$cases=foreach($line in Get-Content check.ps1){
 if($line -match '\[Motif.Plugin\]::(\w+)\('){$Matches[1]}
 elseif($line -match 'foreach.*\[Motif.Plugin\]::\$'){[regex]::Matches($line,'[''"](\w+)[''"]')|ForEach-Object {$_.Groups[1].Value}}
}
if($cases.Count -lt 30){throw "Check smoke discovery $($cases.Count)"}
$cases+=@("JournalCases","PageCases","TimelinePointer","LibraryPages","MovementPages","SchedulePages","PlaylistTests","ShuffleTests","BeeTests","MediaCases");$cases|Set-Content "$dir/cases.txt"
$env:MOTIF_PORT='17893'
$env:MOTIF_HOST_KEY=[guid]::NewGuid().ToString('N')
$relay=Start-Process node -ArgumentList 'relay/relay.cjs' -WindowStyle Hidden -PassThru
try {
 Start-Sleep -Milliseconds 500
 if($relay.HasExited){throw 'Local relay failed'}
 $extra=@()
 if($Offline){$extra=@('--no-restore')}
 $out=if($env:MOTIF_CHECK_ID){"artifacts/release-$env:MOTIF_CHECK_ID/integration"}else{"artifacts/integration-$([guid]::NewGuid())"}
 dotnet test Integration/Integration.csproj -c Release @extra --settings Integration/coverage.runsettings --collect 'XPlat Code Coverage' --results-directory $out
 if($LASTEXITCODE){throw 'Integration tests failed'}
} finally {if(!$relay.HasExited){$relay.Kill()}}
