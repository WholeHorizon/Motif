# SPDX-License-Identifier: AGPL-3.0-only
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $src=Get-Content ../../Motif.cs -Raw
    function Read-SourceSpan($start,$end){
        $a=$src.IndexOf($start,[StringComparison]::Ordinal)
        if($a -lt 0 -or $src.LastIndexOf($start,[StringComparison]::Ordinal) -ne $a){throw "Expected one source marker $start"}
        $b=$src.IndexOf($end,$a,[StringComparison]::Ordinal)
        if($b -le $a -or $src.LastIndexOf($end,[StringComparison]::Ordinal) -ne $b -or $src.IndexOf($end,[StringComparison]::Ordinal) -ne $b){throw "Expected one $end after $start"}
        $src.Substring($a,$b-$a)
    }
    $original=Read-SourceSpan 'static byte[] OriginalPCM(' 'bool demoImport;'
    if([regex]::Matches($original,'static void RenderOriginal').Count -ne 1){throw 'Expected one RenderOriginal declaration'}
    $parts=@(
        '#nullable disable'
        'using NAudio.Wave; using NAudio.Wave.SampleProviders; namespace Motif;'
        (Read-SourceSpan 'public record Mix(' 'public record Pack(')
        (Read-SourceSpan 'public static class Sound {' 'public record Tag(')
        'static class Demo {'
        (Read-SourceSpan 'static readonly (string Title,double Root,int Seconds)[] Originals=' '// Private set wire')
        $original.Replace('static void RenderOriginal','public static void RenderOriginal')
        '}'
    )
    New-Item -ItemType Directory -Force obj|Out-Null
    $parts|Set-Content obj/Playback.g.cs
    dotnet build -c Release -p:NuGetAudit=false
    if($LASTEXITCODE){throw 'Lab build failed'}
}finally{Pop-Location}
