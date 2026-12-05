"""Complete local source delivery: current tracked application + unchanged dependency source baseline."""
import argparse,hashlib,json,subprocess,zipfile,xml.etree.ElementTree as ET
from pathlib import Path
parser=argparse.ArgumentParser();parser.add_argument('--baseline',required=True);parser.add_argument('--output',required=True);args=parser.parse_args()
repo=Path(__file__).resolve().parents[1];baseline=Path(args.baseline);output=Path(args.output)
if output.exists():raise SystemExit('Preserving existing source archive')
commit=subprocess.check_output(['git','rev-parse','HEAD'],cwd=repo,text=True).strip()
if subprocess.check_output(['git','status','--porcelain'],cwd=repo):raise SystemExit('Commit source changes before packaging')
files=subprocess.check_output(['git','ls-files','-z'],cwd=repo).decode().split('\0')
manifest={name:hashlib.sha256((repo/name).read_bytes()).hexdigest() for name in files if name}
base_hash=hashlib.sha256(baseline.read_bytes()).hexdigest()
version=ET.parse(repo/'app/client/NekoDrop.csproj').findtext('PropertyGroup/Version')
note=f'''AuroraDrop {version} corresponding source, local NO-GO candidate.
ApplicationSource/ is the current application, service, native render/audio/signing, installer and build scripts at {commit}.
DependencySourceBase/ contains the exact previously audited v1.0.1 complete source archive (SHA256 {base_hash}). Reused dependency binaries retain their source from that archive. Unpack it and follow its corresponding-source build documentation to provide the pinned dependencies; build the changed application/service/native code from ApplicationSource/. No NVIDIA binary, credentials or private test logs are bundled. Maintainer-selected audio is included with its separate notice.
This package is self-contained for local source delivery; it does not claim every proprietary Windows component is open source. Maintainer-selected audio retains its separate notices; local delivery does not establish public redistribution clearance. See original notices and source availability documentation. Release acceptance remains NO-GO.
'''
with zipfile.ZipFile(output,'x',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
 for name in manifest:z.write(repo/name,'ApplicationSource/'+name)
 z.write(baseline,'DependencySourceBase/'+baseline.name,compress_type=zipfile.ZIP_STORED)
 z.writestr('README-SOURCE.txt',note)
 z.writestr('SOURCE-MANIFEST.json',json.dumps(dict(commit=commit,baselineSHA256=base_hash,files=manifest),indent=2))
with zipfile.ZipFile(output) as z:assert z.testzip() is None
print(commit,hashlib.sha256(output.read_bytes()).hexdigest(),len(manifest))
