param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
# Compile against 1.37.1. Legacy 1.29.1 uses runtime adapters for changed APIs.
$versionFile=Join-Path $Game 'BeatSaberVersion.txt'
$baseline=if(Test-Path $versionFile){(Get-Content $versionFile -Raw).Trim().Split('_')[0]}else{Split-Path $Game -Leaf}
if ($baseline -ne '1.37.1') { throw 'Use a modded Beat Saber 1.37.1 instance to build the shared DLL.' }
$managed=Join-Path $Game 'Beat Saber_Data/Managed'
$refs='UnityEngine.CoreModule','UnityEngine.AnimationModule','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.TextRenderingModule','Unity.TextMeshPro','IPA.Loader','HMUI','Main','Zenject','Newtonsoft.Json','netstandard' | ForEach-Object {"/r:$managed/$_.dll"}
$refs+="/r:$Game/Plugins/CustomAvatar.dll","/r:$Game/Plugins/BSML.dll"
$sdk=dotnet --version
$csc=Join-Path (Split-Path (Get-Command dotnet).Source) "sdk/$sdk/Roslyn/bincore/csc.dll"
$fx="\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$fx=$env:SystemDrive+$fx
New-Item bin/Plugins -ItemType Directory -Force | Out-Null
$manifest=Get-Content manifest.json -Raw | ConvertFrom-Json
if ($manifest.version -notmatch '^(\d{4})\.(\d{3,4})\.([1-9]\d*)$') {throw 'Expected year.monthday.build in manifest'}
$date=[datetime]::ParseExact(($Matches[1]+$Matches[2].PadLeft(4,'0')),'yyyyMMdd',[cultureinfo]::InvariantCulture)
$version=$date.ToString('yyyy.MM.dd',[cultureinfo]::InvariantCulture)+'.'+$Matches[3]
@"
[assembly:System.Reflection.AssemblyTitle("$($manifest.name)")]
[assembly:System.Reflection.AssemblyProduct("$($manifest.name)")]
[assembly:System.Reflection.AssemblyVersion("$($manifest.version)")]
[assembly:System.Reflection.AssemblyFileVersion("$version")]
[assembly:System.Reflection.AssemblyInformationalVersion("$($manifest.version)")]
"@ | Set-Content bin/Version.cs
dotnet $csc /nologo /deterministic /target:library /optimize /nostdlib "/r:$fx/mscorlib.dll" "/r:$fx/System.dll" "/r:$fx/System.Core.dll" @refs /resource:manifest.json,BSFaceTracking.manifest.json /resource:Panel.bsml,BSFaceTracking.Panel.bsml /out:bin/Plugins/BSFaceTracking.dll bin/Version.cs *.cs
if ($LASTEXITCODE) {throw 'Compile failed'}
$archive="bin/BSFaceTracking-$version-universal.zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$stream=[IO.File]::Create((Join-Path $PSScriptRoot $archive))
try {
    $zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
    try {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$PSScriptRoot/bin/Plugins/BSFaceTracking.dll","Plugins/BSFaceTracking.dll") | Out-Null
    } finally { $zip.Dispose() }
} finally { $stream.Dispose() }
