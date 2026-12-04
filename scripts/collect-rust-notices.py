"""Collect checksum-verified Cargo.lock sources and original license files.

All locked registry packages are included (a conservative superset of the two
Windows Apple ID helpers). No Cargo configuration or credentials are read.
"""
import argparse, concurrent.futures, hashlib, io, json, pathlib, subprocess, tarfile, tomllib, zipfile

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--lock',type=pathlib.Path,required=True)
    parser.add_argument('--cache',type=pathlib.Path,required=True)
    parser.add_argument('--output',type=pathlib.Path,required=True)
    args=parser.parse_args();args.output.mkdir(parents=True,exist_ok=False)
    packages=[p for p in tomllib.loads(args.lock.read_text())['package'] if p.get('source','').startswith('registry+')]
    downloads=args.output/'crates';downloads.mkdir()
    def collect(package):
        name=package['name']+'-'+package['version'];filename=name+'.crate'
        cached=args.cache/filename
        if cached.is_file():data=cached.read_bytes()
        else:
            url='https://static.crates.io/crates/'+package['name']+'/'+package['version']+'/download'
            # Windows curl uses native TLS; certificate validation stays enabled.
            data=subprocess.check_output(['curl.exe','--fail','--silent','--show-error','--location','--retry','2','--max-time','45',url])
        if hashlib.sha256(data).hexdigest()!=package['checksum']:raise ValueError('Crate checksum mismatch: '+name)
        (downloads/filename).write_bytes(data)
        notices=[]
        with tarfile.open(fileobj=io.BytesIO(data),mode='r:gz') as archive:
            entries=archive.getmembers();metadata=tomllib.loads(archive.extractfile(name+'/Cargo.toml').read().decode())['package']
            for entry in entries:
                if entry.isfile() and any(word in pathlib.PurePosixPath(entry.name).name.lower() for word in ('license','licence','copying','copyright','notice','authors')):
                    notices.append((entry.name,archive.extractfile(entry).read()))
        return {'name':package['name'],'version':package['version'],'sha256':package['checksum'],'license':metadata.get('license'),'licenseFile':metadata.get('license-file'),'noticeFiles':[n for n,_ in notices]},notices
    with concurrent.futures.ThreadPoolExecutor(max_workers=10) as executor:
        results=list(executor.map(collect,packages))
    with zipfile.ZipFile(args.output/'rust-original-notices.zip','x',zipfile.ZIP_DEFLATED) as archive:
        for _,notices in results:
            for path,data in notices:archive.writestr(path,data)
    (args.output/'rust-lock-inventory.json').write_text(json.dumps([p for p,_ in results],indent=2)+'\n',encoding='utf-8')
    print('Verified crates:',len(results),'original notice files:',sum(len(n) for _,n in results))

if __name__=='__main__':main()
