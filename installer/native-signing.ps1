# SPDX-License-Identifier: GPL-2.0-only
# The installer uses its own helper and inbox Windows APIs. No SDK signing tools.
function Initialize-AuroraSigning([string]$Source) {
  if(-not [Environment]::Is64BitProcess){throw 'Native signing requires x64 PowerShell'}
  $path=[IO.Path]::GetFullPath((Join-Path $Source 'AuroraSigning.dll'))
  if(-not(Test-Path -LiteralPath $path -PathType Leaf)){throw "Required signing helper missing: $path"}
  if(-not('AuroraDrop.InstallSigning' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
namespace AuroraDrop {
 public static class InstallSigning {
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadLibraryExW(string path,IntPtr file,uint flags);
  [DllImport("AuroraSigning.dll",CallingConvention=CallingConvention.Cdecl)] static extern int aurora_signing_abi();
  [DllImport("AuroraSigning.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int aurora_signing_probe(StringBuilder path,uint count);
  [DllImport("AuroraSigning.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] public static extern int aurora_sign_file(string path,IntPtr certificate);
  [DllImport("AuroraSigning.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] public static extern int aurora_verify_signature(string path,IntPtr certificate);
  [DllImport("AuroraSigning.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] public static extern int aurora_catalog_contains(string catalog,string path);
  public static string Initialize(string path) {
   if(LoadLibraryExW(path,IntPtr.Zero,0x900)==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
   if(aurora_signing_abi()!=1)throw new InvalidOperationException("Signing helper ABI mismatch");
   var result=new StringBuilder(1024);Marshal.ThrowExceptionForHR(aurora_signing_probe(result,1024));
   var expected=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"System32")+System.IO.Path.DirectorySeparatorChar;
   if(!result.ToString().StartsWith(expected,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Signing API is not from native System32");
   return result.ToString();
  }
 }
}
'@
  }
  [pscustomobject]@{Helper=$path;SystemSigner=[AuroraDrop.InstallSigning]::Initialize($path);Process64=[Environment]::Is64BitProcess;SDKToolsUsed=$false}
}
function Assert-AuroraCatalog([string]$Catalog,[string[]]$Files) {
  foreach($file in $Files) {
    $hr=[AuroraDrop.InstallSigning]::aurora_catalog_contains([IO.Path]::GetFullPath($Catalog),[IO.Path]::GetFullPath($file))
    if($hr -lt 0){throw ('Catalog membership failed for {0}: HRESULT 0x{1:X8}' -f $file,$hr)}
  }
}
function Invoke-AuroraSigning([string]$Path,[Security.Cryptography.X509Certificates.X509Certificate2]$Certificate) {
  $full=[IO.Path]::GetFullPath($Path)
  $hr=[AuroraDrop.InstallSigning]::aurora_sign_file($full,$Certificate.Handle)
  if($hr -lt 0){throw ('Native signing failed for {0}: HRESULT 0x{1:X8}' -f $full,$hr)}
  $verified=[AuroraDrop.InstallSigning]::aurora_verify_signature($full,$Certificate.Handle)
  if($verified -lt 0){throw ('Native signature verification failed for {0}: HRESULT 0x{1:X8}' -f $full,$verified)}
}

function Test-AuroraTrustMatch($Entry,$Expected) {
  return ($null -ne $Entry -and $null -ne $Expected -and $Expected.Thumbprint -match '^[a-fA-F0-9]{40}$' -and
          $Entry.Thumbprint -eq $Expected.Thumbprint -and $Expected.RawData.Length -gt 0 -and
          [Convert]::ToBase64String($Entry.RawData) -ceq [Convert]::ToBase64String($Expected.RawData))
}

function Remove-AuroraTrustEntry([ValidateSet('Root','TrustedPublisher')][string]$Store,$Expected) {
  if ($Expected.Thumbprint -notmatch '^[a-fA-F0-9]{40}$') { throw 'Invalid signing thumbprint' }
  $exact = "Cert:\LocalMachine\$Store\$($Expected.Thumbprint)"
  if (!(Test-Path -LiteralPath $exact -ErrorAction Stop)) { return }
  $entry = Get-Item -LiteralPath $exact -ErrorAction Stop
  if (!(Test-AuroraTrustMatch $entry $Expected)) { throw 'Trust entry does not belong to this transaction' }
  Remove-Item -LiteralPath $exact -ErrorAction Stop
}
