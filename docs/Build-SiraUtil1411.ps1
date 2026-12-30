# Optional local dependency build for Beat Saber 1.41.1 only.
param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference='Stop'
$Game=(Resolve-Path $Game).Path
if((Get-Content "$Game/BeatSaberVersion.txt" -Raw).Split('_')[0].Trim() -ne '1.41.1'){throw 'Expected Beat Saber 1.41.1'}
$work=Join-Path $PSScriptRoot '../bin/SiraUtil-1411'
if(Test-Path $work){throw "Use a fresh work folder. Already present: $work"}
git clone --quiet --depth 1 --branch v3.4.0 https://github.com/Auros/SiraUtil.git $work
if($LASTEXITCODE -or (git -C $work rev-parse HEAD) -ne '4e5ae2de5817c80cb192ef3371b59153381731ba'){throw 'Unexpected SiraUtil revision'}
$src=Join-Path $work 'SiraUtil'
# Use local assembly paths and an explicit manifest in place of the original packaging task.
$project=Get-Content "$src/SiraUtil.csproj" -Raw
$project=$project -replace '(?s)<PackageReference Include="(?:nicoco007|Microsoft.Unity).*?</PackageReference>',''
$project=$project.Replace('1.42.0','1.41.1').Replace('<TargetFramework>','<AssemblySearchPaths>$(AssemblySearchPaths);$(Game)\Beat Saber_Data\Managed;$(Game)\Libs</AssemblySearchPaths><TargetFramework>')
$project.Replace('<EmbeddedResource Include="Resources','<EmbeddedResource Include="manifest.json" /><EmbeddedResource Include="Resources') | Set-Content "$src/Local.csproj" -Encoding utf8
$util=Get-Content "$src/Extras/Utilities.cs" -Raw
$util.Replace("path[..path.IndexOf('.')]","path.Substring(0,path.IndexOf('.'))") | Set-Content "$src/Extras/Utilities.cs" -Encoding utf8
@{
    id='SiraUtil'
    name='SiraUtil'
    author='Auros'
    version='3.4.0+local.bs.1.41.1'
    gameVersion='1.41.1'
    description='Local 1.41.1 compatibility build of SiraUtil.'
    dependsOn=@{BSIPA='^4.3.6'}
} | ConvertTo-Json | Set-Content "$src/manifest.json" -Encoding utf8
dotnet build "$src/Local.csproj" -c Release "-p:Game=$Game" "-p:RestorePackagesPath=$work/packages" --source https://api.nuget.org/v3/index.json
if($LASTEXITCODE){throw 'SiraUtil build failed'}
$out="$src/bin/Release/net472"
Copy-Item "$work/LICENSE" "$out/SiraUtil-LICENSE.txt"
Write-Output "Built $out/SiraUtil.dll. No files were installed."
