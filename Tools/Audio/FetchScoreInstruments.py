"""Download portable, offline score-rendering instruments. No Unity runtime plugin required."""
from pathlib import Path
import hashlib,urllib.request,zipfile,json
ROOT=Path(__file__).resolve().parents[2];CACHE=ROOT/'work/MusicV2';CACHE.mkdir(parents=True,exist_ok=True)
FILES={
 'fluidsynth.zip':'https://github.com/FluidSynth/fluidsynth/releases/download/v2.6.3/fluidsynth-v2.6.3-win10-x64-cpp11.zip',
 'GeneralUser-GS.sf2':'https://raw.githubusercontent.com/mrbumpy409/GeneralUser-GS/main/GeneralUser-GS.sf2',
 'GeneralUser-LICENSE.txt':'https://raw.githubusercontent.com/mrbumpy409/GeneralUser-GS/main/documentation/LICENSE.txt',
}
if __name__=='__main__':
 lock=json.loads((ROOT/'Tools/Audio/Instruments.lock.json').read_text())
 for name,url in FILES.items():
  path=CACHE/name
  if not path.exists():urllib.request.urlretrieve(url,path)
  digest=hashlib.sha256(path.read_bytes()).hexdigest()
  if name in lock and digest!=lock[name]:raise RuntimeError('Instrument version changed: '+name+'. Review upstream before updating Instruments.lock.json.')
  print(name,digest)
 with zipfile.ZipFile(CACHE/'fluidsynth.zip') as z:z.extractall(CACHE/'fluidsynth')
 print('Use GenerateGundamScore.py with the downloaded fluidsynth.exe and GeneralUser-GS.sf2.')
