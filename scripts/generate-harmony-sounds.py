"""Original deterministic PCM chimes, dedicated to CC0 1.0; no source samples."""
from pathlib import Path
import math, struct, wave
root=Path(__file__).resolve().parents[1]/'app/assets/sounds'
root.mkdir(exist_ok=True)
for name,duration in [('Arrival',1.3),('Completion',4.8)]:
    path=root/(name+'.wav')
    if path.exists():
        raise SystemExit('Preserving existing asset: '+str(path))
    with wave.open(str(path),'wb') as w:
        w.setparams((1,2,44100,0,'NONE','not compressed'))
        data=[]
        for n in range(int(duration*44100)):
            t=n/44100;v=0
            for i,hz in enumerate([523.25,659.25,783.99]):
                x=t-i*(.15 if name=='Arrival' else 1.3)
                if x>=0:v+=.16*(1-math.exp(-x*80))*math.exp(-x*3)*math.sin(2*math.pi*hz*x)
            v*=min(1,(duration-t)*30)
            data.append(struct.pack('<h',int(max(-1,min(1,v))*32767)))
        w.writeframes(b''.join(data))
