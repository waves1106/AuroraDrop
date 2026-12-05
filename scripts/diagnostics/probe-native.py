import ctypes as c,struct,json,time,sys,os
from collections import Counter
from pathlib import Path
n=c.WinDLL('ntdll');k=c.WinDLL('kernel32');p=c.WinDLL('psapi')
n.NtQueryInformationProcess.argtypes=[c.c_void_p,c.c_ulong,c.c_void_p,c.c_ulong,c.c_void_p]
n.NtSetInformationProcess.argtypes=[c.c_void_p,c.c_ulong,c.c_void_p,c.c_ulong]
k.GetCurrentProcess.restype=c.c_void_p;k.GetModuleFileNameW.argtypes=[c.c_void_p,c.c_wchar_p,c.c_ulong]
me=k.GetCurrentProcess()
enable=(c.c_ulong*2)(0,65536);trace_status=n.NtSetInformationProcess(me,32,enable,8)
def types():
 b=c.create_string_buffer(1<<20);ret=c.c_ulong();assert n.NtQueryObject(None,3,b,len(b),c.byref(ret))==0
 count=struct.unpack_from('I',b)[0];offset=8;result={}
 for _ in range(count):
  length,maximum=struct.unpack_from('HH',b,offset);ptr=struct.unpack_from('Q',b,offset+8)[0]
  index=b[offset+90];index=index[0] if isinstance(index,bytes) else index
  result[index]=c.wstring_at(ptr,length//2);offset=(offset+104+maximum+7)&~7
 return result
type_names=types()
def handles():
 b=c.create_string_buffer(1<<20);ret=c.c_ulong();status=n.NtQueryInformationProcess(me,51,b,len(b),c.byref(ret));assert status==0,hex(status&0xffffffff)
 count=struct.unpack_from('Q',b)[0];result={}
 for i in range(count):
  h,refs,pointers,access,kind,attrs,reserved=struct.unpack_from('QQQIIII',b,16+40*i)
  result[h]=type_names.get(kind,str(kind))
 return result
def symbol(addr):
 # Resolve only modules, without reading names/contents of other handles.
 class MBI(c.Structure):_fields_=[('base',c.c_void_p),('allocation',c.c_void_p),('protect',c.c_ulong),('partition',c.c_ushort),('size',c.c_size_t),('state',c.c_ulong),('protection',c.c_ulong),('type',c.c_ulong)]
 info=MBI();k.VirtualQuery(c.c_void_p(addr),c.byref(info),c.sizeof(info))
 name=c.create_unicode_buffer(1024)
 if info.allocation and k.GetModuleFileNameW(info.allocation,name,1024):return Path(name.value).name+'+0x'+format(addr-info.allocation,'x')
 return hex(addr)
def traces(h):
 b=c.create_string_buffer(65536);struct.pack_into('Q',b,0,h);ret=c.c_ulong()
 status=n.NtQueryInformationProcess(me,32,b,len(b),c.byref(ret))
 if status!=0:return {'status':hex(status&0xffffffff)}
 count=struct.unpack_from('I',b,8)[0];rows=[]
 for i in range(min(count,300)):
  offset=16+i*160;handle,pid,tid,kind=struct.unpack_from('QQQI',b,offset)
  if kind==1:rows.append([symbol(a) for a in struct.unpack_from('16Q',b,offset+32) if a])
 return rows
def object_name(h):
 b=c.create_string_buffer(65536);ret=c.c_ulong()
 status=n.NtQueryObject(c.c_void_p(h),1,b,len(b),c.byref(ret))
 if status!=0:return hex(status&0xffffffff)
 length=struct.unpack_from('H',b)[0];ptr=struct.unpack_from('Q',b,8)[0]
 return c.wstring_at(ptr,length//2) if ptr else ''
lib=c.CDLL(sys.argv[1]);lib.spectral_create.argtypes=[c.c_int]*4+[c.c_wchar_p,c.POINTER(c.c_void_p)];lib.spectral_destroy.argtypes=[c.c_void_p]
output=Path(sys.argv[2]);output.mkdir(exist_ok=False)
samples=[];baseline=None;last=None
for i in range(31):
 hs=handles();samples.append(dict(cycle=i,time=time.time(),total=len(hs),types=dict(Counter(hs.values()))))
 if i==5:baseline=hs
 if i==30:last=hs;break
 instance=c.c_void_p();hr=lib.spectral_create(0,0,300,300,str(Path(sys.argv[1]).parent/'Spectral.hlsl'),c.byref(instance))
 assert hr==0,hex(hr&0xffffffff)
 time.sleep(.03);lib.spectral_destroy(instance)
 time.sleep(.05)
delta={h:t for h,t in last.items() if h not in baseline};examples={}
for h,t in delta.items():
 if len(examples.setdefault(t,[]))<3:examples[t].append(dict(handle=hex(h),name=object_name(h) if t in ('Section','Mutant') else 'not queried',stacks=traces(h)))
time.sleep(10);cool=handles()
result=dict(pid=os.getpid(),traceEnable=hex(trace_status&0xffffffff),samples=samples,deltaTypes=dict(Counter(delta.values())),examples=examples,cooldownTypes=dict(Counter(cool.values())))
(output/'native.json').write_text(json.dumps(result,indent=2),encoding='utf-8');print(json.dumps({'deltaTypes':result['deltaTypes'],'examples':examples}))
