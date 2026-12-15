# SPDX-License-Identifier: GPL-2.0-only
"""Export matching non-libusb inputs, shortening no CodeView records or sections."""
from pathlib import Path
import hashlib, re, sys
def export(build, out):
    out.mkdir(parents=True, exist_ok=False)
    for rel, expected in [
        ('devourer/devourer.lib','af7211536c2254f8ac0bce72822325fc7d609bc5f7e9e37658ddd14669b42482'),
        ('CMakeFiles/winawdl_radio.dir/winawdl_radio.cpp.obj','5e46176ba32e65c2860f86103a1f1eeb277a6cae5094261b5a8fd2ac504fdfbc')]:
        raw = (build/rel).read_bytes()
        if hashlib.sha256(raw).hexdigest()!=expected:
            raise ValueError('Unexpected relink input '+rel)
        def clean(m):
            # S_OBJNAME record. Preserve the byte count of the original object name.
            prefix = m[2]
            return m[1]+b'obj/'+b'_'*(len(prefix)-5)+b'/'
        safe, count = re.subn(rb'(\x01\x11\0\0\0\0)([A-Za-z]:[\\/][^\0]*?\\rtlradio\\)',clean,raw,flags=re.I)
        if not count or len(safe)!=len(raw) or re.search(rb'[A-Za-z]:[\\/]',safe):
            raise ValueError('Unmapped object record '+rel)
        with (out/Path(rel).name).open('xb') as f:
            f.write(safe)
        print(rel, count)
if __name__=='__main__':
    export(Path(sys.argv[1]), Path(sys.argv[2]))
