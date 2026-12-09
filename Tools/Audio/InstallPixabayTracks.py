"""Finish the approved Pixabay selection once official downloads are available locally.
Usage: python Tools/Audio/InstallPixabayTracks.py --ffmpeg PATH
"""
from pathlib import Path
import argparse,json,shutil
from PrepareLicensedMusicLoop import prepare
ROOT=Path(__file__).resolve().parents[2]
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--ffmpeg',required=True);args=p.parse_args()
 metadata=ROOT/'SourceArt/Audio/Pixabay/MusicSources.json';sources=json.loads(metadata.read_text(encoding='utf-8-sig'))
 cache=ROOT/'work/PixabayMusic/Originals';cache.mkdir(parents=True,exist_ok=True)
 for track in sources['tracks']:
  key=track['role'];matches=list((Path.home()/'Downloads').glob('*'+str(track['pixabayId'])+'*.mp3'))
  if key=='lobby' and 'processed' in track['status']:continue
  if not matches:print('MISSING:',key,track['url']);continue
  original=cache/matches[0].name;shutil.copy2(matches[0],original)
  start,end=(16,112) if key=='battle' else (24,168)
  report=prepare(original,key,start,end,1.5,args.ffmpeg)
  track['status']='Downloaded and processed; imported into existing '+key+'.wav asset';track['audioCheck']=report
  print('READY:',key,report['loop_seconds'],'seconds. Refresh AudioCatalog in Unity and run playback validation.')
 metadata.write_text(json.dumps(sources,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
