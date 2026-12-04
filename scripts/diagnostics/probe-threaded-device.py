from pathlib import Path
s=Path(__file__).with_name('probe-device.py').read_text(encoding='utf-8')
s=s.replace("script=Path(__file__).with_name('probe-native.py').read_text(encoding='utf-8')", "script=Path(__file__).with_name('probe-native.py').read_text(encoding='utf-8');script=script.replace('instance=c.c_void_p();hr=lib.spectral_create', 'instance=c.c_void_p();hr=lib.spectral_create')")
s=s.replace("class Lib:pass",'''import threading
def create_on_thread(*args):
    answer=[]
    def task():
        hr=create(*args)
        if hr==0:
            ptr=c.cast(args[-1],c.POINTER(c.c_void_p))[0]
            destroy(c.c_void_p(ptr))
        answer.append(hr)
    worker=threading.Thread(target=task);worker.start();worker.join();return answer[0]
def already_destroyed(pointer):pass
create=create_on_thread if False else create
original_create=create
original_destroy=destroy
def threaded_create(*args):
    answer=[]
    def task():
        hr=original_create(*args)
        if hr==0:original_destroy(c.c_void_p(c.cast(args[-1],c.POINTER(c.c_void_p))[0]))
        answer.append(hr)
    worker=threading.Thread(target=task);worker.start();worker.join();return answer[0]
create=threaded_create;destroy=already_destroyed
class Lib:pass''')
exec(compile(s,str(Path(__file__).with_name('probe-device.py')),'exec'))
