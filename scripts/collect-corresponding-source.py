"""Export pinned, patched GPL inputs without altering dependency checkouts.

The output is evidence/material for review, not an automatic license clearance.
Run only after fetch-deps and the checked-in patch scripts have prepared inputs.
"""
import argparse, hashlib, json, pathlib, subprocess, zipfile

PINS = [
    ('winawdl', '0db7031589dc2bca03c0893db341176376962047', 'https://github.com/raph559/winawdl'),
    ('winawdl/upstream/devourer', '5392cec53545c352c12bdf42880c4941c844d592', 'https://github.com/xiaoyueRX/devourer'),
    ('winawdl/upstream/owl', 'da255a70f221784c836d943dd3f243bc798f223b', 'https://github.com/seemoo-lab/owl'),
    ('winawdl/upstream/owl/radiotap', '94984dd829a605a2d7af55241145c159607f3b30', 'https://github.com/radiotap/radiotap-library'),
    ('androp', 'e16323d9adfc14af0683b5e8f602a14760516e45', 'https://github.com/TakeruF/androp'),
    ('WirDrop', '7c5308ca7fb9ee3d375e4c4ca93f7f9d6a7542a6', 'https://github.com/JungyoKim/WirDrop'),
    ('quickshare-cli', '891c73b88720587470cec602bfe5a9cc321ef25a', 'https://github.com/adityatelange/quickshare-cli-py'),
]

def git(repo, *args):
    return subprocess.check_output(['git', '-C', str(repo), *args])

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--dependencies', type=pathlib.Path, required=True)
    parser.add_argument('--output', type=pathlib.Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=False)
    components = []
    with zipfile.ZipFile(args.output/'patched-dependencies.zip', 'x', zipfile.ZIP_DEFLATED) as archive:
        for name, pin, url in PINS:
            repo = args.dependencies/name
            head = git(repo, 'rev-parse', 'HEAD').decode().strip()
            if head != pin:
                raise SystemExit('Unexpected dependency revision: '+name+' '+head)
            # gitlinks are exported independently, never follow caches or .git.
            entries = git(repo, 'ls-files', '--stage', '-z').split(b'\0')
            files = []
            for entry in filter(None, entries):
                meta, raw = entry.split(b'\t', 1)
                mode = meta.split(b' ')[0]
                if mode == b'160000':
                    continue
                path = raw.decode()
                if name == 'androp' and not (path.startswith(('Sources/', 'scripts/', 'tests/', 'ThirdPartyNotices/')) or path in ('LICENSE', 'NOTICE.md', 'NOTICE.en.md', 'requirements.txt', 'docs/licensing.md', 'docs/licensing.en.md')):
                    # Only the Python worker is reused. Manufacturer branding,
                    # macOS UI, screenshots and Sparkle are unrelated inputs.
                    continue
                content = (repo/path).read_bytes()
                archive.writestr('third_party/'+name+'/'+path, content)
                files.append({'path':path, 'sha256':hashlib.sha256(content).hexdigest()})
            patch = git(repo, 'diff', '--binary', '--no-ext-diff', '--ignore-submodules=all', pin, '--')
            patch_name = name.replace('/', '_')+'.patch'
            (args.output/patch_name).write_bytes(patch)
            components.append({'path':name, 'revision':pin, 'upstream':url,
                               'scope':'Python worker inputs only' if name=='androp' else 'tracked snapshot',
                               'patch':patch_name, 'files':files})
    (args.output/'dependency-lock.json').write_text(json.dumps(components, indent=2)+'\n', encoding='utf-8')
    print('Exported',len(components),'pinned dependency snapshots and exact tracked patches')

if __name__ == '__main__':
    main()
