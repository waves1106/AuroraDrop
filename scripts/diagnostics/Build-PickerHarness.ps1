param(
    [Parameter(Mandatory)][string]$CandidateDirectory,
    [Parameter(Mandatory)][string]$OutputDirectory
)
$ErrorActionPreference='Stop'
$candidate=[IO.Path]::GetFullPath($CandidateDirectory)
$output=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $output){throw 'Use a new output directory; previous evidence is preserved.'}
if(!(Test-Path -LiteralPath "$candidate/nekodrop.dll")){throw 'Complete candidate runtime not found'}
dotnet publish "$PSScriptRoot/PickerHarness/PickerHarness.csproj" -c Release -o $output "-p:CandidateDirectory=$candidate" "-p:BaseIntermediateOutputPath=$output/intermediate/"
if($LASTEXITCODE){throw 'PickerHarness build failed'}
foreach($name in @('AuroraSpectral.dll','Spectral.hlsl','Phase02Legacy.hlsli')){Copy-Item -LiteralPath "$candidate/$name" -Destination $output}
Copy-Item "$candidate/Spectral.*.cso" -Destination $output
Copy-Item -LiteralPath "$candidate/Sounds" -Destination "$output/Sounds" -Recurse
$hash=(Get-FileHash -LiteralPath "$candidate/nekodrop.dll" -Algorithm SHA256).Hash
if((Get-FileHash -LiteralPath "$output/nekodrop.dll" -Algorithm SHA256).Hash -ne $hash){throw 'Production assembly hash changed'}
@{candidateDirectory=$candidate;candidateAssemblySHA256=$hash;scope='Independent UIA diagnostic host; production application and shader unchanged'} |
    ConvertTo-Json | Set-Content -LiteralPath "$output/HARNESS-BUILD.json"
