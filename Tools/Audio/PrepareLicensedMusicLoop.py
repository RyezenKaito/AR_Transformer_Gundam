"""Make a continuous, level-matched gameplay loop from a legitimately downloaded file.
Original downloads stay in ignored work/; game assets retain their existing GUIDs.
"""
import argparse,subprocess,wave,json,hashlib
from pathlib import Path
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
RATE=44100

def write(path,a):
 with wave.open(str(path),'wb') as f:f.setnchannels(2);f.setsampwidth(2);f.setframerate(RATE);f.writeframes((np.clip(a,-1,1)*32767).astype('<i2').tobytes())

def prepare(source,target,start,end,crossfade,ffmpeg):
 work=ROOT/'work/PixabayMusic';work.mkdir(parents=True,exist_ok=True)
 decoded=work/(target+'_decoded.wav')
 subprocess.run([ffmpeg,'-y','-v','error','-i',str(source),'-ar',str(RATE),'-ac','2','-c:a','pcm_s16le',str(decoded)],check=True)
 with wave.open(str(decoded),'rb') as f:a=np.frombuffer(f.readframes(f.getnframes()),dtype='<i2').reshape(-1,2).astype(float)/32768
 if end>len(a)/RATE:raise ValueError('Loop end exceeds source length.')
 a=a[round(start*RATE):round(end*RATE)];n=round(crossfade*RATE)
 if len(a)<=2*n:raise ValueError('Loop too short for crossfade.')
 t=np.linspace(0,np.pi/2,n)[:,None]
 a=np.concatenate([a[n:-n],a[-n:]*np.cos(t)+a[:n]*np.sin(t)])
 mixed=work/(target+'_loop.wav');write(mixed,a)
 output=ROOT/'Assets/Game/Resources/AudioBank/bgm'/(target+'.wav')
 subprocess.run([ffmpeg,'-y','-v','error','-i',str(mixed),'-af','loudnorm=I=-19:TP=-2:LRA=9','-ar',str(RATE),'-c:a','pcm_s16le',str(output)],check=True)
 with wave.open(str(output),'rb') as f:a=np.frombuffer(f.readframes(f.getnframes()),dtype='<i2').reshape(-1,2).astype(float)/32768
 # Mastering can vary gain at opposite ends. Remove a possible single-sample click.
 n=round(.004*RATE);a[:n]+=(a[-1]-a[0])[None,:]*(1-np.linspace(0,1,n))[:,None];write(output,a)
 return dict(target=target,source=Path(source).name,source_sha256=hashlib.sha256(Path(source).read_bytes()).hexdigest(),start_seconds=start,end_seconds=end,crossfade_seconds=crossfade,loop_seconds=round(len(a)/RATE,3),channels=2,sample_rate=RATE,clipped_samples=int(np.count_nonzero(abs(a)>=.9999)),seam_delta=float(np.max(abs(a[-1]-a[0]))),master_target_lufs=-19)

if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('source');p.add_argument('--target',required=True,choices=['lobby','battle','boss']);p.add_argument('--start',type=float,required=True);p.add_argument('--end',type=float,required=True);p.add_argument('--crossfade',type=float,default=1.5);p.add_argument('--ffmpeg',required=True);args=p.parse_args()
 r=prepare(args.source,args.target,args.start,args.end,args.crossfade,args.ffmpeg)
 out=ROOT/'Docs/Reports/PixabayMusic';out.mkdir(parents=True,exist_ok=True);(out/(args.target+'_AudioCheck.json')).write_text(json.dumps(r,indent=2));print(json.dumps(r))
