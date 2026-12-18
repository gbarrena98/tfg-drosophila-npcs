"""Start the opt-in Windows Player experiment and verify that it terminated normally."""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess
import sys
import zipfile

ROOT = Path(__file__).resolve().parents[2]

def main():
    archive, out = map(lambda a:Path(a).resolve(),sys.argv[1:])
    player=out.parent/'player'
    player.mkdir(parents=True,exist_ok=False)
    with zipfile.ZipFile(archive) as z:
        z.extractall(player)
    app=player/'DrosophilaNavigationLab'
    log=out.parent/'unity.log'
    p = subprocess.run([str(app/'DrosophilaNavigationLab.exe'),'-batchmode','-nographics','-logFile',str(log),
                        '--pec4-study',str(ROOT/'Validation/PEC4/cases.csv'),str(out)],cwd=app,timeout=240)
    if p.returncode or not (out/'complete.txt').is_file():
        if log.exists():
            print(log.read_text(errors='replace')[-2500:])
        raise RuntimeError(f'Unity exit {p.returncode}, missing or incomplete study')
    shutil.copyfile(app/'build_info.json',out/'build_info.json')
    print((out/'environment.json').read_text())
    print('Build SHA256',hashlib.sha256(archive.read_bytes()).hexdigest())
    print((out/'complete.txt').read_text())

if __name__=='__main__':
    main()
