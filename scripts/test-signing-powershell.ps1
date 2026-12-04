# Windows PowerShell 5.1 / STA interop; isolated copies and in-memory keys only.
param([Parameter(Mandatory)][string]$Native,[Parameter(Mandatory)][string]$Fixture,[Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutDir){throw 'Preserve existing tests; use a new directory'}
[void][IO.Directory]::CreateDirectory($OutDir)
Copy-Item -LiteralPath $Native -Destination "$OutDir/AuroraSigning.dll"
. "$PSScriptRoot/../installer/native-signing.ps1"
$probe=Initialize-AuroraSigning $OutDir
Add-Type -TypeDefinition @'
using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
public static class MemorySigningFixture {
 public static X509Certificate2 Create() {
  using(var key=new RSACng(2048)) {
   var request=new CertificateRequest("CN=nekodrop driver (signed on this PC)",key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
   request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature,true));
   var usages=new OidCollection();usages.Add(new Oid("1.3.6.1.5.5.7.3.3"));
   request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(usages,false));
   var cert=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5),DateTimeOffset.UtcNow.AddDays(1));
   using(var signer=(RSACng)RSACertificateExtensions.GetRSAPrivateKey(cert))using(var cng=signer.Key) {
    cng.SetProperty(new CngProperty("Export Policy",BitConverter.GetBytes(0),CngPropertyOptions.None));
    if(cng.ExportPolicy!=CngExportPolicies.None||!cng.IsEphemeral)throw new InvalidOperationException("Test key policy");
   }
   return cert;
  }
 }
}
'@
$certificate=[MemorySigningFixture]::Create()
try {
 $checks=@()
 foreach($name in @('fixture.dll','fixture.cat','fixture.msix')) {
  $path=Join-Path $OutDir $name;Copy-Item -LiteralPath (Join-Path $Fixture $name) -Destination $path
  $signed=[AuroraDrop.InstallSigning]::aurora_sign_file($path,$certificate.Handle)
  $verified=[AuroraDrop.InstallSigning]::aurora_verify_signature($path,$certificate.Handle)
  if($signed -ne 0 -or $verified -ne -2146762487){throw ('Signing fixture failed: {0} sign={1:X8} verify={2:X8}' -f $name,$signed,$verified)}
  $checks+=@{file=$name;sign='0x00000000';verify='0x800B0109 (isolated untrusted root)'}
 }
 @{checks=$checks;probe=$probe;apartment=[Threading.Thread]::CurrentThread.ApartmentState.ToString();version=$PSVersionTable.PSVersion.ToString();certificateStoreWritten=$false} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$OutDir/results.json" -Encoding UTF8
 'Windows PowerShell signing interop passed'
}finally{$certificate.Dispose()}
