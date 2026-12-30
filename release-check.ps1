# SPDX-License-Identifier: AGPL-3.0-only
# Trusted Windows checkout only. Never run incoming PRs on a game PC.
param([switch]$Offline,[switch]$Tester746)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if($Tester746 -and (Get-Content Motif.json -Raw|ConvertFrom-Json).AssemblyVersion -cne '0.7.4.6'){throw 'Tester exception is limited to 0.7.4.6'}
$extra=@()
if($Offline){$extra=@('-Offline')}
$id=[guid]::NewGuid().ToString()
$dir=New-Item -ItemType Directory -Path "artifacts/release-$id"
$env:MOTIF_CHECK_ID=$id
try {
 pwsh -NoProfile -File unit-tests.ps1 @extra
 if($LASTEXITCODE){throw 'Timing failed'}
 node --test .github/downloads.test.cjs Tests/test-changes.cjs Tests/repository.cjs
 if($LASTEXITCODE){throw 'Test update policy checks failed'}
 node --test --experimental-test-coverage '--test-coverage-include=**/relay/relay.cjs' --test-reporter=lcov Tests/relay.test.cjs > "$dir/relay.lcov"
 if($LASTEXITCODE){throw 'Relay failed'}
 pwsh -NoProfile -File integration-tests.ps1 @extra
 if($LASTEXITCODE){throw 'Windows suite failed'}
 # Compile the shipping plugin and exercise the soundtrack with the bundled encoder.
 pwsh -NoProfile -File build.ps1
 if($LASTEXITCODE){throw 'Release plugin build failed'}
 dotnet run --project Integration/Shipping -c Release
 if($LASTEXITCODE){throw 'Shipping plugin Soundcheck checks failed'}
 Push-Location Experiments/Soundtrack
 try {
  pwsh -NoProfile -File build.ps1
  if($LASTEXITCODE){throw 'Soundtrack suite build failed'}
  dotnet bin/Release/net10.0-windows/Soundtrack.dll --test
  if($LASTEXITCODE){throw 'Soundtrack suite failed'}
 }finally{Pop-Location}
} finally {Remove-Item Env:MOTIF_CHECK_ID -ErrorAction SilentlyContinue}
$lc=Get-Content "$dir/relay.lcov"
if(@($lc -match '^SF:').Count -ne 1 -or !($lc -match '^SF:.*relay[\\/]relay\.cjs$')){throw 'Wrong relay scope'}
function Get-RelayCount($tag){
 $value=@($lc -match "^$tag`:\d+$")
 if($value.Count -ne 1){throw "Missing relay metric $tag"}
 [int]$value[0].Split(':')[1]
}
$complete=$true
foreach($type in 'L','BR','FN'){
 $hit=Get-RelayCount ($type+'H')
 $total=Get-RelayCount ($type+'F')
 "Relay $type $hit/$total"
 if($total -le 0 -or $hit -ne $total){$complete=$false}
}
foreach($scope in 'timing','integration'){
 $files=@(Get-ChildItem "$dir/$scope" -Recurse -Filter coverage.cobertura.xml)
 if(!$files.Count -or @($files|Get-FileHash|Select-Object -ExpandProperty Hash -Unique).Count -ne 1){throw "Check coverage inputs for $scope"}
 $c=([xml](Get-Content $files[0].FullName -Raw)).coverage
 if($scope -eq 'integration'){
   $names=$c.packages.package.classes.class.filename
   if(!($names -match 'Instrumented.cs$') -or !($names -match 'Timing.cs$') -or ($names -match 'Harness.cs$')){throw 'Invalid plugin scope'}
 }
 foreach($metric in 'lines','branches'){
   $total=[int]$c."$metric-valid"
   $hit=[int]$c."$metric-covered"
   "$scope $metric $hit/$total"
   $required=100
   if($Tester746 -and $scope -eq 'integration'){$required=if($metric -eq 'lines'){95}else{80}}
   if($total -le 0 -or $hit -gt $total -or 100L*$hit -lt $required*$total){$complete=$false}
 }
}
if(!$complete){throw 'Alpha held. Coverage gaps remain.'}
