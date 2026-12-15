// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;

namespace NekoDrop;

static class SecurityOfflineSelfTest
{
    public static int Run()
    {
        int passed=0;
        void Check(bool condition,string label)
        {
            if (!condition) throw new InvalidOperationException(label);
            Console.WriteLine("PASS " + label);
            passed++;
        }
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=Offline",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        var now = DateTimeOffset.UtcNow;
        using var cert = req.CreateSelfSigned(now.AddMinutes(-1),now.AddMinutes(5));
        using var other = req.CreateSelfSigned(now.AddMinutes(-2),now.AddMinutes(5));
        var pin = Convert.ToHexString(SHA256.HashData(cert.RawData));
        Check(LocalSendEngine.MatchesPeerCertificate(pin.ToLowerInvariant(),cert),"matching pin");
        Check(!LocalSendEngine.MatchesPeerCertificate(pin,other),"different cert even for same key");
        Check(!LocalSendEngine.MatchesPeerCertificate(pin,null),"missing cert");
        Check(!LocalSendEngine.IsSecurePeer("http",pin),"reject downgrade");
        Check(!LocalSendEngine.IsSecurePeer("https","invalid"),"invalid digest");
        Check(LocalSendEngine.IsSecurePeer("https",pin),"secure announcement");
        Check(ProtocolCatalog.Create().Single(spec=>spec.Name==LocalSendEngine.ProtocolName).UntrustedNames,"untrusted name");
        var ls=new RelayEnd(RelayEnd.LocalSend,"ls:fixture","Fixture");
        var air=new RelayEnd(RelayEnd.AirDrop,"Air","Air");
        var settings=new Settings{LocalSendOn=true,Discoverable=true};
        Check(Relay.Blocker(new(ls,air),settings)==L.T("relay.localSendSource"),"LocalSend relay source denied");
        Check(Relay.Blocker(new(air,ls),settings)=="","destination retained");
        Check(!QuickShareBluetooth.ConstantTimeEquals("bad","new") && QuickShareBluetooth.ConstantTimeEquals("abc","abc"),"BT token comparison");
        var path=Path.Combine(Path.GetTempPath(),"acl-"+Guid.NewGuid().ToString("N")+".fixture");
        using (var file = new FileInfo(path).Create(FileMode.CreateNew,FileSystemRights.Write,FileShare.None,
            4096,FileOptions.WriteThrough,Identity.PrivateSecurity())) file.Write("non-secret fixture"u8);
        Identity.LockToCurrentUser(path);
        var acl=new FileInfo(path).GetAccessControl();
        using var user=WindowsIdentity.GetCurrent();
        var ids=acl.GetAccessRules(true,true,typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>()
            .Where(r=>r.AccessControlType==AccessControlType.Allow).Select(r=>r.IdentityReference).ToHashSet();
        Check(acl.AreAccessRulesProtected && ids.SetEquals([user.User!,new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null)]),"isolated file ACL");
        Console.WriteLine($"Passed {passed}");
        return 0;
    }
}
