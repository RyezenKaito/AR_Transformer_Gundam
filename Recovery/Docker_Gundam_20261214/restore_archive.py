import argparse, io, json, hashlib, zipfile
from pathlib import Path
from cryptography.fernet import Fernet
p=argparse.ArgumentParser(); p.add_argument('--key',required=True); p.add_argument('--output',required=True); a=p.parse_args()
root=Path(a.output).resolve()
if root.exists() and any(root.iterdir()): raise SystemExit('Output must be empty')
data=Fernet(Path(a.key).read_bytes().strip()).decrypt(Path(__file__).with_name('gundam_docker_backup.fernet').read_bytes())
with zipfile.ZipFile(io.BytesIO(data)) as z:
    manifest=json.loads(z.read('INTERNAL_MANIFEST.json'))
    for name,item in manifest.items():
        target=(root/name).resolve()
        if root not in target.parents: raise SystemExit('Invalid archive path')
        content=z.read(name)
        if hashlib.sha256(content).hexdigest()!=item['sha256']: raise SystemExit('Checksum mismatch')
    root.mkdir(parents=True,exist_ok=True)
    for name in manifest:
        target=root/name; target.parent.mkdir(parents=True,exist_ok=True); target.write_bytes(z.read(name))
print('Archive decrypted; all file checksums verified. Keep recovered data private.')
