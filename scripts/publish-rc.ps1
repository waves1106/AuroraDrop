param([Parameter(Mandatory)][string]$FrozenRuntime,[Parameter(Mandatory)][string]$Output,[Parameter(Mandatory)][string]$Packages)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$Output=[IO.Path]::GetFullPath($Output)
if(Test-Path -LiteralPath $Output){throw 'Choose an unused build directory'}
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:NUGET_PACKAGES=$Packages
foreach($project in 'flclash-link/FlClashLink','service/NekoDrop.Service','client/NekoDrop'){
 $part=$project.Split('/')[0]
 $argsList=@('publish',"$root/app/$project.csproj",'-c','Release','-r','win-x64','--self-contained','true','-o',"$Output/$part",'--nologo','-v:q','-p:NuGetAudit=false',"-p:RestoreSources=$Packages",'-p:IncludeSourceRevisionInInformationalVersion=false','-p:DebugType=none','-p:DebugSymbols=false',"-p:PathMap=$root=/_/src","-p:AuroraNativeOutput=$FrozenRuntime")
 & dotnet @argsList
 if($LASTEXITCODE){throw "Publish failed for $part"}
}