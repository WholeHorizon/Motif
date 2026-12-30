# SPDX-License-Identifier: AGPL-3.0-only
# These hooks observe ImGui layout and clicks. Services use compile-time adapters.
param([switch]$Offline,[switch]$ValidateBindings)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$source=[IO.File]::ReadAllText("$PSScriptRoot/Motif.cs")
$modified=$source
function Set-MotifWidgetHook([string]$Anchor,[string]$Replacement,[int]$Expected=1){
 $found=[regex]::Matches($script:modified,[regex]::Escape($Anchor)).Count
 if($found -ne $Expected){throw "Motif UI hook '$Anchor' expected $Expected matches, found $found. Review the call sites and fixture."}
 $script:modified=$script:modified.Replace($Anchor,$Replacement)
}
# Keep the expected counts independent of the source under test.
Set-MotifWidgetHook 'if(show)Panel();' 'if(show)ObservePanel();'
Set-MotifWidgetHook 'ImGui.BeginPopup("Schedule a set###schedule")' 'BeginSchedulePopup("Schedule a set###schedule")'
Set-MotifWidgetHook 'ImGui.SmallButton(' 'ObserveSmall(' 6
Set-MotifWidgetHook 'ImGui.Button(' 'ObserveButton(' 28
Set-MotifWidgetHook 'ImGui.BeginCombo(' 'ObserveCombo(' 22
Set-MotifWidgetHook 'ImGui.Selectable(' 'ObserveChoice(' 49
Set-MotifWidgetHook 'ImGui.CollapsingHeader(' 'ObserveHeader(' 16
Set-MotifWidgetHook 'bool draw=ImGui.Begin("Motif   /   Audience' 'bool draw=ObserveMini("Motif   /   Audience'
Set-MotifWidgetHook 'bool draw=ImGui.Begin(playlistSound!=null?' 'bool draw=ObserveMini(playlistSound!=null?'
Set-MotifWidgetHook 'ImGui.InputText("##stamp"+title,ref value,16,' 'ObserveStamp("##stamp"+title,ref value,16,'
Set-MotifWidgetHook 'ImGui.InputTextWithHint("##designSearch"' 'ObserveSearch("##designSearch"'
Set-MotifWidgetHook 'ImGui.InputTextWithHint("##gearSearch"' 'ObserveSearch("##gearSearch"'
Set-MotifWidgetHook 'ImGui.InputTextWithHint(key,hint,ref query,120)' 'ObserveSearch(key,hint,ref query,120)'
Set-MotifWidgetHook 'ImGui.InputTextWithHint("##findSets"' 'ObserveSearch("##findSets"'
Set-MotifWidgetHook 'ImGui.InputFloat(label,ref value,0,0,"%.3f")' 'TrackControl("field:"+label,ImGui.InputFloat(label,ref value,0,0,"%.3f"))' 2
foreach($inputCall in 'ImGui.InputInt("In (ms)",ref cutIn,0)','ImGui.InputInt("Out (ms)",ref cutOut,0)','ImGui.InputInt("Emote ID",ref mapId)','ImGui.InputText("Search options",ref search,200)'){
 Set-MotifWidgetHook $inputCall ('TrackControl("field:'+$inputCall.Split('"')[1]+'",'+$inputCall+')')
}
Set-MotifWidgetHook 'ImGui.SliderFloat(' 'ObserveFloat(' 7
Set-MotifWidgetHook 'ImGui.SliderInt(' 'ObserveInt(' 6
Set-MotifWidgetHook 'ImGui.RadioButton(' 'ObserveRadio(' 2
Set-MotifWidgetHook 'ImGui.Checkbox(' 'ObserveCheck(' 60
$assembly='[assembly:'
if([regex]::Matches($source,[regex]::Escape($assembly)).Count -ne 1){throw 'Expected one assembly header in Motif.cs'}
if($ValidateBindings){'Motif UI bindings verified';return}
$env:MotifRoot=$pwd.Path
if(!$env:MotifDev){$env:MotifDev="$env:APPDATA/XIVLauncher/addon/Hooks/dev"}
if(!(Test-Path "$env:MotifDev/Dalamud.dll")){throw 'Missing MotifDev path'}
$dir=New-Item -ItemType Directory -Force Integration/Subject/obj
$fixtures='Recovery','Performance','Timeline','Media','Movement','Schedule','Startup','Failure','Integrity','Backup','Experience','Interactions','Workflow','Ownership','Journey','Boundary'
$parts=@($source.Substring(0,$source.IndexOf($assembly,[StringComparison]::Ordinal)),
 'namespace Motif; public sealed partial class Plugin {',
 (Get-Content harness.txt -Raw))
foreach($fixture in $fixtures){$parts+=Get-Content "Integration/$fixture.txt" -Raw}
$parts+='}'
[IO.File]::WriteAllText("$dir/Harness.cs",($parts -join [Environment]::NewLine))
[IO.File]::WriteAllText("$dir/Instrumented.cs",$modified)
$cases=foreach($line in Get-Content check.ps1){
 if($line -match '\[Motif.Plugin\]::(\w+)\('){$Matches[1]}
 elseif($line -match 'foreach.*\[Motif.Plugin\]::\$'){[regex]::Matches($line,'[''"](\w+)[''"]')|ForEach-Object {$_.Groups[1].Value}}
}
if($cases.Count -ne 32 -or ($cases | Sort-Object -Unique).Count -ne 32){throw "Check smoke discovery $($cases.Count)"}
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
