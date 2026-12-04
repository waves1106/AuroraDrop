from pathlib import Path
script=Path(__file__).with_name('probe-native.py').read_text(encoding='utf-8')
old="lib=c.CDLL(sys.argv[1]);lib.spectral_create.argtypes=[c.c_int]*4+[c.c_wchar_p,c.POINTER(c.c_void_p)];lib.spectral_destroy.argtypes=[c.c_void_p]"
new='''d3d=c.WinDLL('d3d11');d3d.D3D11CreateDevice.argtypes=[c.c_void_p,c.c_uint,c.c_void_p,c.c_uint,c.c_void_p,c.c_uint,c.c_uint,c.c_void_p,c.c_void_p,c.c_void_p]
def release(pointer):
    vt=c.cast(pointer,c.POINTER(c.POINTER(c.c_void_p))).contents
    c.WINFUNCTYPE(c.c_ulong,c.c_void_p)(vt[2])(pointer)
objects={}
class Func:
    def __init__(self,fn):self.fn=fn
    def __call__(self,*args):return self.fn(*args)
def create(x,y,w,h,shader,out):
    device=c.c_void_p();context=c.c_void_p();level=c.c_uint()
    hr=d3d.D3D11CreateDevice(None,1,None,0x20,None,0,7,c.byref(device),c.byref(level),c.byref(context))
    if hr==0:
        objects[device.value]=context
        c.cast(out,c.POINTER(c.c_void_p))[0]=device
    return hr
def destroy(device):
    release(objects.pop(device.value));release(device)
class Lib:pass
lib=Lib();lib.spectral_create=Func(create);lib.spectral_destroy=Func(destroy)
'''
assert old in script
exec(compile(script.replace(old,new),str(Path(__file__).with_name('probe-native.py')),'exec'))
