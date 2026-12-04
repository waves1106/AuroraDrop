param([Parameter(Mandatory)][string]$Native,[Parameter(Mandatory)][string]$OutDir,[string]$RuntimeStage='')
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
if(Test-Path -LiteralPath $OutDir){throw 'Use a new signing test directory'}
[void][IO.Directory]::CreateDirectory($OutDir)
$fixture=Join-Path $OutDir 'fixture';[void][IO.Directory]::CreateDirectory($fixture)
if($RuntimeStage) {
  Copy-Item -LiteralPath "$RuntimeStage/driver/winawdl_regproxy.dll" -Destination "$fixture/fixture.dll"
  Copy-Item -LiteralPath "$RuntimeStage/driver/winawdl_regproxy.cat" -Destination "$fixture/fixture.cat"
  Copy-Item -LiteralPath "$RuntimeStage/driver/winawdl_regproxy.inf" -Destination "$fixture/fixture.inf"
  Copy-Item -LiteralPath "$RuntimeStage/shell/nekodrop-shell.msix" -Destination "$fixture/fixture.msix"
}else {
  # Only local data fixtures. No device/service/certificate installation.
  $members=Join-Path $OutDir 'members';[void][IO.Directory]::CreateDirectory($members)
  Copy-Item -LiteralPath $Native -Destination "$members/fixture.dll"
  [IO.File]::WriteAllText("$members/fixture.inf",'; Isolated catalog hashing fixture, never installed.')
  & "$env:windir/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -Command "New-FileCatalog -Path '$members' -CatalogFilePath '$fixture/fixture.cat' -CatalogVersion 2.0 | Out-Null"
  if($LASTEXITCODE){throw 'Data-only catalog generation failed'}
  Copy-Item -LiteralPath "$members/fixture.dll","$members/fixture.inf" -Destination $fixture
  . "$PSScriptRoot/toolchain.ps1";$tools=Initialize-Toolchain
  $package=Join-Path $OutDir 'package';[void][IO.Directory]::CreateDirectory("$package/Assets")
  Copy-Item -LiteralPath "$repo/installer/sparse/AppxManifest.xml" -Destination $package
  Copy-Item -LiteralPath "$repo/app/assets/auroradrop.png" -Destination "$package/Assets/logo.png"
  & (Join-Path (Split-Path $tools.SignTool) 'makeappx.exe') pack /nv /d $package /p "$fixture/fixture.msix" | Out-Null
  if($LASTEXITCODE){throw 'Data-only MSIX packing failed'}
}
dotnet publish "$repo/tests/Signing/SigningTests.csproj" -c Release -o "$OutDir/runner" --self-contained true
if($LASTEXITCODE){throw 'Signing test compilation failed'}
Copy-Item -LiteralPath $Native -Destination "$OutDir/runner/AuroraSigning.dll"
& "$OutDir/runner/SigningTests.exe" $fixture "$OutDir/results"
if($LASTEXITCODE){throw 'Native signing test failed; fixtures retained'}
