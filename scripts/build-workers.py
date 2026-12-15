# SPDX-License-Identifier: GPL-2.0-only
"""Build isolated Python workers. All inputs are pinned. Never launches discovery."""
import hashlib, re, shutil, subprocess, sys, zipfile
from pathlib import Path
root=Path(__file__).resolve().parents[1]
scripts=root/'scripts'
src=root/'third_party'
stage=Path(sys.argv[1]).resolve()
downloads=Path(sys.argv[2]).resolve()
stage.mkdir(parents=True,exist_ok=False)

def unpack(file,sha,dest):
    if hashlib.sha256(file.read_bytes()).hexdigest()!=sha:
        raise ValueError(f"unexpected digest {file}")
    with zipfile.ZipFile(file) as z:
        for member in z.namelist():
            target=(dest/member).resolve()
            if not target.is_relative_to(dest) or target.is_file(): raise ValueError(member)
            z.extract(member,dest)
    print(file.name,sha)

def patch(script,target):
    subprocess.run([sys.executable,'-I',str(scripts/script),str(target)],check=True)

unpack(downloads/'python-3.12.8-embed-amd64.zip','8d3f33be9eb810f23c102f08475af2854e50484b8e4e06275e937be61ce3d2fb',stage/'python')
pth,=(stage/'python').glob('python*._pth')
with pth.open('a',encoding='ascii') as stream:
    stream.write('\n..\\airdrop\n')
for lock,directory in [('shared-crypto','pydeps'),('quickshare','quickshare')]:
    for line in (scripts/f'{lock}-wheels.txt').read_text().splitlines():
        if not line.strip() or line.startswith('#'): continue
        name,version,sha=re.fullmatch(r'([\w-]+)==([\d.]+) --hash=sha256:([0-9a-f]{64})',line).groups()
        wheel,=downloads.glob(f'{name}-{version}-*.whl')
        unpack(wheel,sha,stage/directory)

def copy(s,d):
    d.parent.mkdir(parents=True,exist_ok=True)
    if d.exists(): raise FileExistsError(d)
    shutil.copyfile(s,d)

air=stage/'airdrop'
for f in (src/'winawdl/airdrop').iterdir():
    if f.suffix=='.py' or f.name=='LICENSE': copy(f,air/f.name)
copy(root/'installer/nekodrop_identity.py',air/'nekodrop_identity.py')
copy(root/'installer/airdrop-beacon.ps1',stage/'scripts/airdrop-beacon.ps1')
patch('patch-engine.py',air)
patch('patch-discovery.py',air)
quick=stage/'quickshare'
shutil.copytree(src/'quickshare-cli/src/quickshare',quick/'quickshare')
copy(src/'quickshare-cli/LICENSE',quick/'LICENSE.quickshare-cli.txt')
copy(src/'quickshare-cli/README.md',quick/'UPSTREAM.quickshare-cli.md')
copy(root/'installer/quickshare-bridge.py',quick/'quickshare-bridge.py')
patch('patch-quickshare.py',quick/'quickshare/send.py')
hw=stage/'huaweishare'
shutil.copytree(root/'installer/huaweishare/shims',hw/'androp/Sources')
for f in ['huawei_runtime.py','huawei_tcp.py']: copy(src/'androp/Sources'/f,hw/'androp/Sources'/f)
for f in ['transfer-probe','receive-probe','receive-channels','auth-probe','file-batch']:
    name='huawei-'+f+'.py'
    copy(src/'androp/scripts'/name,hw/'androp/scripts'/name)
for f in ['huaweishare-bridge.py','win_compat.py']: copy(root/'installer/huaweishare'/f,hw/f)
copy(src/'androp/LICENSE',hw/'LICENSE.androp.txt')
copy(src/'androp/NOTICE.en.md',hw/'NOTICE.androp.md')
for f in stage.rglob('*.py'): compile(f.read_bytes(),str(f),'exec')
print('Compiled worker sources without importing or starting workers')
