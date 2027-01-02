param([switch]$SourceOnly,[switch]$Offline,[switch]$Tester746,
 [ValidateSet('PreAlpha','Alpha')][string]$Channel='PreAlpha',[switch]$Plan)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot

$manifest=Get-Content Motif.json -Raw|ConvertFrom-Json
$v=$manifest.AssemblyVersion
if($v -notmatch '^\d+\.\d+\.\d+\.\d+$' -or $manifest.InternalName -ne 'Motif'){throw 'Invalid manifest'}
$alpha=$Channel -eq 'Alpha'
$repo='https://github.com/WholeHorizon/Motif-PreAlpha'
$base='https://raw.githubusercontent.com/WholeHorizon/Motif-PreAlpha/main'
$folder="dist/$v"
if($alpha){
 if($Tester746 -or $v -cne '0.12.13.0'){throw 'Alpha requires 0.12.13.0 and the full release check'}
 $repo='https://github.com/WholeHorizon/Motif'
 $base="$repo/releases/download/v0.12.13.0"
 $folder="dist/alpha/$v"
 if($manifest.Changelog -notmatch '^0\.12\.13\.0\b'){throw 'Update the Alpha changelog'}
} elseif([version]$v -ge [version]'0.8.0.0'){throw 'Select the Alpha channel explicitly'}
$expectedIcon=if($alpha){"https://raw.githubusercontent.com/WholeHorizon/Motif/2c8a90790b4b3d03c47838ac95009f2e091f1ff1/icon.png"}else{"$base/icon.png"}
if($manifest.IconUrl -cne $expectedIcon){throw 'Icon URL does not match channel'}
$name="Motif-$v.zip"
$source="Motif-Source-v$v.zip"
$meta=[ordered]@{RepoUrl=$repo;DownloadLinkInstall="$base/$name";DownloadLinkUpdate="$base/$name";DownloadLinkTesting="$base/$name";IsHide=$false;IsTestingExclusive=$false;LastUpdate=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds().ToString();DownloadCount=0}
foreach($item in $meta.GetEnumerator()){$manifest|Add-Member -NotePropertyName $item.Key -NotePropertyValue $item.Value}
$feed=ConvertTo-Json -InputObject @($manifest) -Depth 8
if($Plan){$feed;return}
if($alpha -and (Test-Path $folder)){throw 'Archive the previous Alpha staging folder first'}
$options=@();if($Tester746){$options+='-Tester746'};if($Offline){$options+= "-Offline"};if(!$SourceOnly){pwsh -NoProfile -File release-check.ps1 @options;if($LASTEXITCODE){throw "Windows release check failed"}}
.\build.ps1
if([Reflection.AssemblyName]::GetAssemblyName("$pwd\Motif.dll").Version.ToString() -ne $v){throw 'Version mismatch'}
$out=New-Item -ItemType Directory -Force -Path $folder
Copy-Item icon.png $out
# Keep source inputs explicit so test data and local settings stay out of releases.
$inputs='.gitignore','SECURITY.md','RELEASING.md','.github/ISSUE_TEMPLATE/bug.md','.github/ISSUE_TEMPLATE/feature.md','.github/ISSUE_TEMPLATE/config.yml','Tests/repository.cjs','Motif.cs','Motif.json','build.ps1','package.ps1','deps.ps1','check.ps1','live-test.ps1','harness.txt','NAudio.Core.dll','NAudio.Wasapi.dll','NAudio.WinMM.dll','NAudio-LICENSE.txt','OggVorbisEncoder.dll','OggVorbisEncoder-LICENSE.txt','THIRD-PARTY-NOTICES.txt','LICENSE','NOTICE.txt','BUILD.md','icon.png','Motif.svg','logo.ps1','Contribution-Standards-DRAFT.md','Alpha-Milestones.md','Motif-In-Game-Acceptance.md','offline-tests.ps1','unit-tests.ps1','Sync.md','README.md','CONTRIBUTING.md','wiki.ps1','wiki-template.html','Motif-Wiki.md','Motif-Wiki.html','relay/LICENSE','relay/README.md','relay/relay.cjs','relay/Start-Relay.cmd'
$inputs+=@('Integration/Shipping/Shipping.csproj','Integration/Shipping/ShippingTests.cs',
 'docs/maintainers/README.md','docs/maintainers/architecture.md','docs/maintainers/performance.md',
 'docs/maintainers/verification.md','docs/maintainers/decisions.md','docs/maintainers/release-record.md',
 'docs/maintainers/roadmap.md','docs/maintainers/tools/Show-MotifSnapshot.ps1',
 'DOWNLOADS.md','.github/downloads.cjs','.github/downloads.test.cjs','.github/downloads.svg','.github/workflows/downloads.yml')
# Preserve dot directories, and never bundle bin, obj or test results.
$zip=[IO.Compression.ZipArchive]::new([IO.File]::Create("$out/$source"),[IO.Compression.ZipArchiveMode]::Create)
try {
 $soundInputs=@('Assets/header.bin','Assets/beam.tmb','Assets/smirk.tmb','Assets/match.scd',
 'Compiler.cs','SetBank.cs','SoundPreparation.cs','UploadWatch.cs','PerformanceClock.cs','Panel.txt',
 'Checks.cs','CountdownChecks.cs','PreparationChecks.cs','Soundtrack.csproj','build.ps1','README.md') |
 ForEach-Object {"Experiments/Soundtrack/$_"}
foreach($path in $inputs+$soundInputs+@('AGENTS.md','.github/test-changes.cjs','Tests/test-changes.cjs','integration-tests.ps1','release-check.ps1','coverage-summary.ps1','Tests/relay.test.cjs','Integration/Integration.csproj','Integration/Subject/Subject.csproj','Integration/Windows.cs','Integration/Subject/Windows.cs','Integration/SmokeTests.cs','Integration/LibraryTests.cs','Integration/Recovery.txt','Integration/Performance.txt','Integration/Timeline.txt','Integration/Media.txt','Integration/Movement.txt','Integration/Boundary.txt','Integration/BoundaryTests.cs','Integration/Journey.txt','Integration/WardrobeTests.cs','Integration/JourneyTests.cs','Integration/Ownership.txt','Integration/OwnershipTests.cs','Integration/Workflow.txt','Integration/WorkflowTests.cs','Integration/Interactions.txt','Integration/InteractionTests.cs','Integration/Experience.txt','Integration/ExperienceTests.cs','Integration/Backup.txt','Integration/BackupTests.cs','Integration/Integrity.txt','Integration/IntegrityTests.cs','Integration/Failure.txt','Integration/FailureTests.cs','Integration/Startup.txt','Integration/StartupTests.cs','Integration/Schedule.txt','Integration/ScheduleTests.cs','Integration/MovementTests.cs','Integration/MediaTests.cs','Integration/TimelineTests.cs','Integration/PerformanceTests.cs','Integration/coverage.runsettings','Core/Timing.cs','Core/Motif.Timing.csproj','Tests/TimingTests.cs','Tests/Motif.Tests.csproj','.github/workflows/timing.yml','.github/pull_request_template.md','.config/dotnet-tools.json')){
  foreach($file in Get-ChildItem -LiteralPath $path -Recurse -File){
   $entry=[IO.Path]::GetRelativePath($pwd.Path,$file.FullName).Replace('\','/')
   [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$entry)|Out-Null
  }
 }
} finally {$zip.Dispose()}
if($SourceOnly){return}
$files='Motif.dll','Motif.json','icon.png','NAudio.Core.dll','NAudio.Wasapi.dll','NAudio.WinMM.dll','NAudio-LICENSE.txt','OggVorbisEncoder.dll','OggVorbisEncoder-LICENSE.txt','THIRD-PARTY-NOTICES.txt'
$files+=@('LICENSE','NOTICE.txt',"$out\$source")
Compress-Archive -LiteralPath $files -DestinationPath "$out\$name" -Force
$feed | Set-Content "$out/repo.json" -Encoding utf8NoBOM
if($alpha){
 $hashes=foreach($asset in @($name,$source,'icon.png','repo.json')){
  $hash=(Get-FileHash -Algorithm SHA256 "$out/$asset").Hash.ToLowerInvariant()
  "$hash  $asset"
 }
 $hashes | Set-Content "$out/SHA256SUMS" -Encoding ascii
}
Get-FileHash "$out/$name"
