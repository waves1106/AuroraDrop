// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Buffers.Binary;
using System.Text.Json;
using System.Text;
using System.Runtime.InteropServices;
using NekoDrop;
internal static class Program {
 [DllImport("mscms.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool GetStandardColorSpaceProfileW(string? machine,uint space,StringBuilder path,ref uint count);
 [STAThread] static int Main(string[] args){
  var root=Path.GetFullPath(args[0]);var checks=new List<string>();var failures=new List<string>();
  void Require(bool value,string why){if(!value)throw new Exception(why);}
  void Test(string name,Action action){try{action();checks.Add(name);}catch(Exception e){failures.Add(name+": "+e.Message);}}
  foreach(var path in Directory.GetFiles(root,"*.expected")){
   var name=Path.GetFileNameWithoutExtension(path);
   Test("pixel equality "+name,()=>{
    var image=Jpeg2000Decoder.Decode(Path.ChangeExtension(path,".jp2"));Require(image is not null,"no image");Require(image!.PixelWidth==64&&image.PixelHeight==32,"dimensions");
    var pixels=new byte[64*32*4];image.CopyPixels(pixels,64*4,0);Require(pixels.SequenceEqual(File.ReadAllBytes(path)),"BGRA/precision/alpha changed");
   });
  }
  Test("Unicode path",()=>{var file=Path.Combine(root,"图标.jp2");File.Copy(Path.Combine(root,"rgba.jp2"),file);Require(Jpeg2000Decoder.Decode(file) is not null,"Unicode path failed");});
  Test("malformed and truncated images fail closed",()=>{
   foreach(var data in new[]{new byte[20],File.ReadAllBytes(Path.Combine(root,"rgb.jp2"))[..100]}){var file=Path.Combine(root,Guid.NewGuid()+".jp2");File.WriteAllBytes(file,data);Require(Jpeg2000Decoder.Decode(file) is null,"bad image accepted");}
  });
  Test("oversized SIZ rejected before codec allocation",()=>{
   var data=File.ReadAllBytes(Path.Combine(root,"raw.jp2"));BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8),uint.MaxValue);
   var file=Path.Combine(root,"oversized.jp2");File.WriteAllBytes(file,data);Require(Jpeg2000Decoder.Decode(file) is null,"dimension limit bypassed");
  });
  Test("encoded size limit",()=>{var file=Path.Combine(root,"encoded-limit.jp2");using(var f=File.Create(file))f.SetLength(16*1024*1024+1);Require(Jpeg2000Decoder.Decode(file) is null,"size limit bypassed");});
  Test("parallel decoders",()=>Parallel.For(0,16,i=>Require(Jpeg2000Decoder.Decode(Path.Combine(root,"rgb.jp2")) is not null,"parallel failure")));
  Test("ICC sRGB mapping",()=>{
   var buffer=new StringBuilder(1024);uint count=1024;Require(GetStandardColorSpaceProfileW(null,0x73524742,buffer,ref count),"standard profile discovery");var profile=buffer.ToString();
   var source=File.ReadAllBytes(Path.Combine(root,"rgb.jp2"));var icc=File.ReadAllBytes(profile);
   static byte[] Box(uint type,byte[] content){var output=new byte[8+content.Length];BinaryPrimitives.WriteInt32BigEndian(output,output.Length);BinaryPrimitives.WriteUInt32BigEndian(output.AsSpan(4),type);content.CopyTo(output,8);return output;}
   using var output=new MemoryStream();
   for(int p=0;p<source.Length;){int size=BinaryPrimitives.ReadInt32BigEndian(source.AsSpan(p));uint type=BinaryPrimitives.ReadUInt32BigEndian(source.AsSpan(p+4));
    if(type==0x6a703268){using var nested=new MemoryStream();for(int q=p+8;q<p+size;){int length=BinaryPrimitives.ReadInt32BigEndian(source.AsSpan(q));uint child=BinaryPrimitives.ReadUInt32BigEndian(source.AsSpan(q+4));if(child==0x636f6c72){var content=new byte[3+icc.Length];content[0]=2;icc.CopyTo(content,3);nested.Write(Box(child,content));}else nested.Write(source,q,length);q+=length;}output.Write(Box(type,nested.ToArray()));}else output.Write(source,p,size);p+=size;
   }
   var file=Path.Combine(root,"icc.jp2");File.WriteAllBytes(file,output.ToArray());var image=Jpeg2000Decoder.Decode(file);Require(image is not null,"ICC image failed");
   var actual=new byte[64*32*4];image!.CopyPixels(actual,64*4,0);var expected=File.ReadAllBytes(Path.Combine(root,"rgb.expected"));var difference=actual.Zip(expected).Max(pair=>Math.Abs(pair.First-pair.Second));Require(difference<=1,"sRGB profile pixel difference "+difference);
  });
  File.WriteAllText(Path.Combine(root,"results.json"),JsonSerializer.Serialize(new{checks,failures},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine($"JPEG tests: {checks.Count} passed, {failures.Count} failed");foreach(var f in failures)Console.Error.WriteLine(f);return failures.Count==0?0:1;
 }
}
