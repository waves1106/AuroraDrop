"""Check the tracked current tree; run a separate scanner over reachable history."""
import pathlib, subprocess, re, hashlib
root=pathlib.Path(__file__).resolve().parents[1]
paths=subprocess.check_output(['git','ls-files','-z'],cwd=root).decode().split('\0')
approved_audio={
    'app/assets/sounds/Arrival.wav':'b31fdccbb7b93d7c51fdbe88d8fae78df0450274130d1dc22718aa4e917311fc',
    'app/assets/sounds/Completion.wav':'e61a4f0ebe15f5cf551a1472fd7cef61bd0585288640bca64bdc2394dfd699db',
    'app/assets/sounds/requested/Completion.mp3':'9e926de501f2c5cdabd38754b7a87bff0973731e85641b739f8a877840e927fe',
}
for name in filter(None,paths):
    if name.startswith(('build/','third_party/','docs/aurora/phase04/','docs/aurora/phase05/','docs/aurora/phase06/')):
        raise SystemExit('Private/build path: '+name)
    if pathlib.Path(name).suffix.lower() in {'.mp3','.wav','.m4a','.pfx','.p12','.pem','.key','.mp4','.mov'}:
        if name in approved_audio:
            assert hashlib.sha256((root/name).read_bytes()).hexdigest()==approved_audio[name]
            assert (root/('app/assets/sounds/requested/NOTICE.md' if name.endswith('.mp3') else 'app/assets/sounds/LICENSE.txt')).is_file()
            continue
        raise SystemExit('Media asset requires recorded redistribution approval: '+name)
text=(root/'README.md').read_text(encoding='utf-8')
assert not re.search(r'[\u3400-\u9fff]',text)
assert all(f'docs/assets/glass02-{name}.png' in text for name in ('nearby', 'appearance'))
assert 'https://github.com/zheznanohana/nekodrop' in text
assert 'https://github.com/zheznanohana' in text
assert '<video' not in text
print('Public source policy checks passed')
