
# Compile against the installed Dalamud runtime. Keep these references aligned with the target game client.
param([switch]$Smoke)
Set-Location $PSScriptRoot
$ErrorActionPreference='Stop'
$d="$env:APPDATA\XIVLauncher\addon\Hooks\dev"
$r="$env:APPDATA\XIVLauncher\runtime\shared\Microsoft.NETCore.App\10.0.14"
Add-Type -AssemblyName Microsoft.CodeAnalysis.CSharp
$encoder="$pwd/OggVorbisEncoder.dll"
if((Get-FileHash -LiteralPath $encoder).Hash -ne '5C3C602BED65FA22915D4D56FE62C3ED584DFAF48FD2C31B49519ED211F77FF1'){throw 'Unexpected Vorbis encoder'}
$refs=[Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
foreach($f in @("$r\netstandard.dll",$encoder)+@((Get-ChildItem NAudio*.dll).FullName)+@((Get-ChildItem "$r\System*.dll" -Exclude *.Native.dll).FullName)+@('Dalamud','Dalamud.Bindings.ImGui','FFXIVClientStructs','InteropGenerator.Runtime','Newtonsoft.Json','Lumina','Lumina.Excel' | ForEach-Object {"$d\$_.dll"})){
try{$refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($f))}catch{}
}
if($Smoke){$refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile("$d/HexaGen.Runtime.dll"))}
$timing=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText("$pwd/Core/Timing.cs"))
$o=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary).WithAllowUnsafe($true)


 $lab="$pwd/Experiments/Soundtrack"
 $labSource=[IO.File]::ReadAllText("$pwd/Motif.cs")
 $defines="#define SOUNDTRACK_LAB`n"
 if($Smoke){$defines+="#define MOTIF_FIXTURES`n"}
 $tree=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($defines+$labSource)
 $trees=@($tree,$timing)
 if($Smoke){
    if([regex]::Matches($labSource,'\[assembly:').Count -ne 1){throw 'Expected one assembly header in Motif.cs'}
    $header=$labSource.Substring(0,$labSource.IndexOf('[assembly:',[StringComparison]::Ordinal))
    $fixture=$defines+$header+"namespace Motif; public sealed partial class Plugin {`n"+[IO.File]::ReadAllText("$pwd/harness.txt")+"`n}"
    $trees+=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($fixture)
 }
 $assets="static class SoundAssets {"
 $files=@{
 Header=@('header.bin','76C34B8226C8CA4466F20432AED10AA00D9F47B5767B3649C17116F2DD8BE7A3')
 Stop=@('match.scd','1713AE062EF7E0F2DDE7E2AB2130DA912494F3360CB5CE35C7367465476F3CD3')
 Beam=@('beam.tmb','DF3D5BC71F8BA6FFBD210BA7FEC1314DC7556893B31CD244716BBFD36B42B37A')
 Smirk=@('smirk.tmb','F9F57AB10F7C89A5A2800BAF7D0C2F8236DA9B6A5149EAA1E9CE0E573295660B')
 }
 foreach($name in $files.Keys){
    $file,$hash=$files[$name];$path="$lab/Assets/$file"
    if((Get-FileHash $path).Hash -ne $hash){throw "Unexpected soundtrack asset $name"}
    $data=[IO.File]::ReadAllBytes($path)
    if($name -eq 'Header'){$data=$data[0..639]}
    $assets+='public static readonly byte[] '+$name+'=System.Convert.FromBase64String("'+[Convert]::ToBase64String($data)+'");'
 }
 $trees+=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($assets+'}')
 foreach($file in 'Compiler.cs','SetBank.cs','SoundPreparation.cs','UploadWatch.cs','PerformanceClock.cs','Panel.txt'){
    $text=[IO.File]::ReadAllText("$lab/$file")
    if($file -eq 'Compiler.cs'){
        if([regex]::Matches($text,[regex]::Escape('    static void Main(')).Count -ne 1){throw 'Expected one compiler entry point'}
        $text="using System;using System.IO;using System.Threading;using System.Linq;`n"+$text.Substring(0,$text.IndexOf('    static void Main('))+"}"
    }
    $trees+=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text)
 }
$assemblyName=if($Smoke){'Smoke'}else{'Motif'}
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($assemblyName,[Microsoft.CodeAnalysis.SyntaxTree[]]$trees,$refs,$o)
$m=[IO.MemoryStream]::new()
$result=$c.Emit($m)
$result.Diagnostics | Where-Object Severity -eq Error | Select-Object -First 12 | ForEach-Object ToString
$destination=if($Smoke){"$pwd/artifacts/Smoke633.dll"}else{"$pwd/Motif.dll"}
if($result.Success){[void][IO.Directory]::CreateDirectory((Split-Path $destination));[IO.File]::WriteAllBytes($destination,$m.ToArray());'Built'}else{throw 'Compilation failed'}
