param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$managed=Join-Path $Game 'Beat Saber_Data/Managed'
$refs='UnityEngine.CoreModule','UnityEngine.AnimationModule','UnityEngine.UI','UnityEngine.UIModule','Unity.TextMeshPro','IPA.Loader','BeatSaber.ViewSystem','HMUI','Main','Zenject','Newtonsoft.Json','netstandard' | ForEach-Object {"/r:$managed/$_.dll"}
$refs+="/r:$Game/Plugins/CustomAvatar.dll","/r:$Game/Plugins/BSML.dll"
$sdk=dotnet --version
$csc=Join-Path (Split-Path (Get-Command dotnet).Source) "sdk/$sdk/Roslyn/bincore/csc.dll"
$fx="\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$fx=$env:SystemDrive+$fx
New-Item bin/Plugins -ItemType Directory -Force | Out-Null
dotnet $csc /nologo /target:library /optimize /nostdlib "/r:$fx/mscorlib.dll" "/r:$fx/System.dll" "/r:$fx/System.Core.dll" @refs /resource:manifest.json,BSFaceTracking.manifest.json /resource:Panel.bsml,BSFaceTracking.Panel.bsml /out:bin/Plugins/BSFaceTracking.dll *.cs
if ($LASTEXITCODE) {throw 'Compile failed'}
Compress-Archive bin/Plugins bin/BSFaceTracking-0.1.0-bs1.43.0.zip -Force
