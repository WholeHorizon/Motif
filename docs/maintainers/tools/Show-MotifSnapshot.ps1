# PowerShell 7. Local Git reads only. No fetch, build, profile access or file writes.
param([string]$Repo = '.', [string]$Ref = 'HEAD')
$ErrorActionPreference = 'Stop'
function Read-MotifGit {
    $result = & git --no-optional-locks -C $Repo @args 2>$null
    if ($LASTEXITCODE) { throw "Could not read Git object or path for $args" }
    $result
}
function Get-MotifVersion([string]$Revision, [string]$Path) {
    try {
        $raw = (Read-MotifGit show ("${Revision}:" + $Path)) -join "`n"
        $entry = @($raw | ConvertFrom-Json | Where-Object InternalName -eq 'Motif')
        if ($entry.Count -eq 1) { return $entry[0].AssemblyVersion }
    } catch {}
    return 'unknown'
}
$id = Read-MotifGit rev-parse --verify --end-of-options ($Ref + '^{commit}')
$version = Get-MotifVersion $id 'Motif.json'
if ($version -eq 'unknown') { throw 'Missing or invalid source manifest' }
$main = Get-MotifVersion 'origin/main' 'Motif.json'
$feed = Get-MotifVersion 'origin/alpha-feed' 'repo.json'
$tag = try { Read-MotifGit rev-parse --verify ("v$version" + '^{commit}') } catch { 'unknown' }
$build = (Read-MotifGit show "$id`:build.ps1") -join "`n"
$subject = (Read-MotifGit show "$id`:Integration/Subject/Subject.csproj") -join "`n"
$instrument = (Read-MotifGit show "$id`:integration-tests.ps1") -join "`n"
[pscustomobject]@{
    SourceCommit = $id
    Manifest = $version
    LocalTagTarget = $tag
    MatchesTag = if ($tag -eq 'unknown') {'unknown'} else {$tag -eq $id}
    CachedMain = $main
    CachedAlphaFeed = $feed
    ProductionDefinesSoundtrack = $build.Contains('#define SOUNDTRACK_LAB')
    IntegrationMentionsPanel = ($subject + $instrument).Contains('Panel.txt')
    ShippingTestGate = ((Read-MotifGit show ($id + ":release-check.ps1")) -join " ").Contains('dotnet run --project Integration/Shipping')
    ReplacementCallSites = [regex]::Matches($instrument,'\.Replace\(').Count
    MotifSourceLines = @(Read-MotifGit show "$id`:Motif.cs").Count
    WorkingTreeEntries = @(Read-MotifGit status --porcelain).Count
    Scope = 'Committed files and cached refs only. Text indicators do not certify coverage or remote freshness.'
}
