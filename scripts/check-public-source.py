"""Check the tracked current tree; run a separate scanner over reachable history."""
import pathlib, subprocess, re
root=pathlib.Path(__file__).resolve().parents[1]
paths=subprocess.check_output(['git','ls-files','-z'],cwd=root).decode().split('\0')
for name in filter(None,paths):
    if name.startswith(('build/','third_party/','docs/aurora/phase04/','docs/aurora/phase05/','docs/aurora/phase06/')):
        raise SystemExit('Private/build path: '+name)
    if pathlib.Path(name).suffix.lower() in {'.mp3','.wav','.m4a','.pfx','.p12','.pem','.key','.mp4','.mov'}:
        raise SystemExit('Private/media file: '+name)
text=(root/'README.md').read_text(encoding='utf-8')
assert not re.search(r'[\u3400-\u9fff]',text)
assert text.count('docs/assets/')==3
assert 'https://github.com/zheznanohana/nekodrop' in text
assert 'https://github.com/zheznanohana' in text
assert '<video' not in text
print('Public source policy checks passed')
