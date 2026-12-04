"""Own-process IAT tracing only. Does not change a driver, registry, or another process."""
import ctypes as c,json
from pathlib import Path
trace_kernel=c.WinDLL('kernel32');trace_kernel.GetModuleHandleW.restype=c.c_void_p
trace_kernel.VirtualProtect.argtypes=[c.c_void_p,c.c_size_t,c.c_ulong,c.c_void_p]
records=[];keep=[];imports=[]
signatures={
 'OpenFileMappingW':([c.c_ulong,c.c_int,c.c_wchar_p],2),
 'OpenFileMappingA':([c.c_ulong,c.c_int,c.c_char_p],2),
 'CreateFileMappingW':([c.c_void_p,c.c_void_p,c.c_ulong,c.c_ulong,c.c_ulong,c.c_wchar_p],5),
 'CreateFileMappingA':([c.c_void_p,c.c_void_p,c.c_ulong,c.c_ulong,c.c_ulong,c.c_char_p],5),
 'OpenMutexW':([c.c_ulong,c.c_int,c.c_wchar_p],2),
 'OpenMutexA':([c.c_ulong,c.c_int,c.c_char_p],2),
 'CreateMutexW':([c.c_void_p,c.c_int,c.c_wchar_p],2),
 'CreateMutexA':([c.c_void_p,c.c_int,c.c_char_p],2),
}
def install(symbol):
 base=trace_kernel.GetModuleHandleW('nvspcap64.dll')
 if not base:return False
 u32=lambda a:c.c_uint.from_address(a).value
 pe=base+u32(base+0x3c);optional=pe+24;descriptor=base+u32(optional+120)
 while u32(descriptor+12):
  first=base+u32(descriptor+16);original=base+(u32(descriptor) or u32(descriptor+16));i=0
  while c.c_uint64.from_address(original+i*8).value:
   lookup=c.c_uint64.from_address(original+i*8).value
   if lookup>>63==0:
    name=c.string_at(base+lookup+2).decode('ascii',errors='replace');imports.append(name)
    if name in signatures:
     args,index=signatures[name];proto=c.WINFUNCTYPE(c.c_void_p,*args);slot=first+i*8;real=proto(c.c_void_p.from_address(slot).value)
     def make(real,name,index,proto):
      def wrapper(*values):
       result=real(*values);error=trace_kernel.GetLastError();label=values[index]
       if isinstance(label,bytes):label=label.decode(errors='replace')
       if label and '2627E361' in label:
        frames=(c.c_void_p*32)();count=trace_kernel.RtlCaptureStackBackTrace(0,32,frames,None)
        records.append(dict(api=name,name=label,handle=result,stack=[symbol(a) for a in frames[:count] if a]))
       trace_kernel.SetLastError(error);return result
      return proto(wrapper)
     callback=make(real,name,index,proto);old=c.c_ulong()
     if trace_kernel.VirtualProtect(c.c_void_p(slot),8,4,c.byref(old)):
      c.c_void_p.from_address(slot).value=c.cast(callback,c.c_void_p).value
      ignored=c.c_ulong();trace_kernel.VirtualProtect(c.c_void_p(slot),8,old,c.byref(ignored));keep.append(callback)
   i+=1
  descriptor+=20
 return True

script=Path(__file__).with_name('probe-native.py').read_text(encoding='utf-8')
script=script.replace('if i==5:baseline=hs','if i==5:baseline=hs;install(symbol)')
script=script.replace("result=dict(pid=os.getpid()", "(output/'nv-iat.json').write_text(json.dumps(dict(imports=imports,records=records),indent=2),encoding='utf-8')\nresult=dict(pid=os.getpid()")
exec(compile(script,str(Path(__file__).with_name('probe-native.py')),'exec'))
