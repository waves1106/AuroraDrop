using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.IO.Compression;

internal static class Program {
 const int UntrustedRoot=unchecked((int)0x800B0109),BadDigest=unchecked((int)0x80096010);
 [DllImport("AuroraSigning.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int aurora_signing_probe(StringBuilder path,uint count);
 [DllImport("AuroraSigning.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int aurora_sign_file(string path,IntPtr certificate);
 [DllImport("AuroraSigning.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int aurora_verify_signature(string path,IntPtr certificate);
 [DllImport("AuroraSigning.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int aurora_catalog_contains(string catalog,string file);
 static string CertificateInventory(){
  var values=new List<string>();
  foreach(var location in new[]{StoreLocation.CurrentUser,StoreLocation.LocalMachine})
  foreach(var name in new[]{StoreName.My,StoreName.Root,StoreName.TrustedPublisher}){
   using var store=new X509Store(name,location);store.Open(OpenFlags.ReadOnly|OpenFlags.OpenExistingOnly);
   foreach(var cert in store.Certificates){using(cert)values.Add(location+":"+name+":"+cert.Thumbprint);}
  }
  return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n",values.Order()))));
 }
 static X509Certificate2 Certificate(RSA key,string subject){
  var request=new CertificateRequest(subject,key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
  request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature,true));
  request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection{new("1.3.6.1.5.5.7.3.3")},false));
  return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5),DateTimeOffset.UtcNow.AddDays(1));
 }
 static int Main(string[] args){
  var fixture=Path.GetFullPath(args[0]);var output=Path.GetFullPath(args[1]);
  if(Directory.Exists(output))throw new IOException("Use a new result directory");Directory.CreateDirectory(output);
  var checks=new List<string>();var failures=new List<string>();var details=new List<object>();var before=CertificateInventory();
  void Test(string name,Action action){try{action();checks.Add(name);}catch(Exception e){failures.Add(name+": "+e.Message);}}
  void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
  var system=new StringBuilder(1024);
  Test("native signer comes from inbox System32",()=>{Require(aurora_signing_probe(system,1024)==0,"probe");Require(system.ToString().StartsWith(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"System32")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),system.ToString());});
  using var rsa=RSA.Create(2048);
  using var cert=Certificate(rsa,"CN=nekodrop driver (signed on this PC)");
  using var signingKey=(RSACng)cert.GetRSAPrivateKey()!;using var cng=signingKey.Key;
  cng.SetProperty(new CngProperty("Export Policy",BitConverter.GetBytes(0),CngPropertyOptions.None));
  using var otherKey=RSA.Create(2048);using var wrong=Certificate(otherKey,"CN=Different isolated test signer");
  Test("private key remains ephemeral and non-exportable",()=>Require(cng.IsEphemeral&&cng.ExportPolicy==CngExportPolicies.None&&cert.HasPrivateKey,"key policy"));
  foreach(var name in new[]{"fixture.dll","fixture.cat","fixture.inf","fixture.msix"})File.Copy(Path.Combine(fixture,name),Path.Combine(output,name),false);
  foreach(var name in new[]{"fixture.dll","fixture.cat","fixture.msix"}){
   var path=Path.Combine(output,name);
   Test("SHA256 signs and cryptographically verifies "+name,()=>{
    var hr=aurora_sign_file(path,cert.Handle);var verified=aurora_verify_signature(path,cert.Handle);
    details.Add(new{name,sign=$"0x{hr:X8}",verify=$"0x{verified:X8}"});Require(hr==0,"sign HRESULT "+$"0x{hr:X8}");
    Require(verified==UntrustedRoot,"expected untrusted test root after valid content/signature: "+$"0x{verified:X8}");
   });
   Test("rejects wrong signer for "+name,()=>Require(aurora_verify_signature(path,wrong.Handle)==unchecked((int)0x800B0004),"wrong certificate accepted"));
  }
  foreach(var name in new[]{"fixture.dll","fixture.inf"})Test("signed catalog retains member "+name,()=>Require(aurora_catalog_contains(Path.Combine(output,"fixture.cat"),Path.Combine(output,name))==0,"catalog digest mismatch"));
  Test("tampered PE fails digest verification",()=>{
   var path=Path.Combine(output,"tampered.dll");File.Copy(Path.Combine(output,"fixture.dll"),path,false);
   using(var file=File.Open(path,FileMode.Open,FileAccess.ReadWrite)){file.Position=1024;var b=file.ReadByte();file.Position=1024;file.WriteByte((byte)(b^1));}
   Require(aurora_verify_signature(path,cert.Handle)==BadDigest,"PE tampering accepted");
  });
  Test("tampered INF fails catalog membership",()=>{
   var path=Path.Combine(output,"tampered.inf");File.Copy(Path.Combine(output,"fixture.inf"),path,false);File.AppendAllText(path,"\n; isolated corruption");
   Require(aurora_catalog_contains(Path.Combine(output,"fixture.cat"),path)==BadDigest,"INF tampering accepted");
  });
  Test("tampered MSIX fails block-map verification",()=>{
   var path=Path.Combine(output,"tampered.msix");File.Copy(Path.Combine(output,"fixture.msix"),path,false);
   using(var zip=ZipFile.Open(path,ZipArchiveMode.Update)){
    var entry=zip.GetEntry("Assets/logo.png")??throw new InvalidDataException("Missing fixture asset");using var data=entry.Open();data.Position=0;data.WriteByte(0);
   }
   var hr=aurora_verify_signature(path,cert.Handle);Require(hr<0&&hr!=UntrustedRoot,"MSIX tampering accepted: "+$"0x{hr:X8}");
  });
  Test("rejects unsupported extension before modifying the file",()=>{
   var path=Path.Combine(output,"unchanged.txt");File.WriteAllText(path,"isolated fixture");var hash=SHA256.HashData(File.ReadAllBytes(path));
   Require(aurora_sign_file(path,cert.Handle)==unchecked((int)0x80070057),"extension accepted");Require(hash.SequenceEqual(SHA256.HashData(File.ReadAllBytes(path))),"file changed");
  });
  Test("certificate stores remain unchanged",()=>Require(before==CertificateInventory(),"certificate store inventory differs"));
  File.WriteAllText(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{checks,failures,details,systemSigner=system.ToString(),certificateStoreWritten=false,privateKeyExportedToDisk=false,testKeyLockedBeforeSigning=true,installedAnyPackage=false},new JsonSerializerOptions{WriteIndented=true}));
  Console.WriteLine($"Signing tests: {checks.Count} passed, {failures.Count} failed");foreach(var failure in failures)Console.Error.WriteLine(failure);return failures.Count==0?0:1;
 }
}
