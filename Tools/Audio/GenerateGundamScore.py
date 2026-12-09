"""Original mecha score: MIDI composition -> FluidSynth/GeneralUser GS -> mastered loops.
No melody, audio or MIDI from the reference games is included.
Usage: python Tools/Audio/GenerateGundamScore.py --synth PATH --soundfont PATH --ffmpeg PATH
"""
from pathlib import Path
import argparse,json,struct,subprocess,wave,random
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/Game/Resources/AudioBank/bgm'
WORK=ROOT/'work/MusicV2/render';WORK.mkdir(parents=True,exist_ok=True)
TPQ=480;RATE=44100

def vlq(n):
    b=[n&127];n>>=7
    while n:b.insert(0,(n&127)|128);n>>=7
    return bytes(b)

def midi(path,events,bpm,end):
    data=bytearray(b'\x00\xff\x51\x03'+int(60000000/bpm).to_bytes(3,'big'));prev=0
    for tick,priority,msg in sorted(events):
        data+=vlq(max(0,tick-prev))+msg;prev=tick
    data+=vlq(max(0,int(end*TPQ)-prev))+b'\xff\x2f\x00'
    path.write_bytes(b'MThd'+struct.pack('>IHHH',6,0,1,TPQ)+b'MTrk'+struct.pack('>I',len(data))+data)

# Chord voicings are written explicitly, so the score has intentional voice leading.
C_MINOR=[(48,[60,63,67,70]),(44,[60,63,67,68]),(51,[58,62,65,67]),(46,[58,62,65,69]),(53,[60,63,65,68]),(44,[60,63,67,68]),(55,[59,62,65,68]),(55,[59,62,65,67])]
E_MINOR=[(40,[55,59,62,66]),(36,[55,59,60,64]),(43,[55,59,62,66]),(38,[54,57,62,64]),(45,[55,60,64,67]),(36,[55,59,60,64]),(47,[54,59,62,66]),(47,[54,57,59,63])]
D_MAJOR=[(38,[57,61,64,66]),(45,[57,61,64,69]),(47,[57,62,66,69]),(43,[55,59,62,66])]
CONFIG={
 'login':(88,24,E_MINOR,'space',5,89,11),
 'lobby':(100,32,C_MINOR,'hangar',5,89,81),
 'shop':(108,32,D_MAJOR,'groove',4,48,11),
 'briefing':(114,24,E_MINOR,'tactical',98,48,80),
 'battle':(138,32,E_MINOR,'combat',30,48,81),
 'boss':(150,32,C_MINOR,'boss',30,48,61),
 'domain':(126,24,C_MINOR,'domain',98,91,81),
 'victory':(128,8,D_MAJOR,'victory',61,48,11),
 'defeat':(74,8,E_MINOR,'defeat',0,48,11),
}
# Original four-bar motifs, MIDI pitches. None are transcriptions.
MOTIFS={
 'hangar':[[72,0,79,0,77,0,75,74],[72,0,70,0,67,0,70,0],[75,0,79,82,79,0,77,75],[74,0,70,0,69,0,67,0]],
 'groove':[[78,0,81,83,81,78,76,0],[76,0,73,0,76,78,81,0],[78,81,85,0,83,81,78,0],[78,0,76,73,74,0,73,0]],
 'space':[[71,0,0,74,0,78,0,0],[76,0,0,71,0,67,0,0],[74,0,0,78,0,79,0,0],[78,0,76,0,74,0,0,0]],
 'combat':[[76,0,79,83,81,79,78,0],[76,0,74,71,74,0,76,78],[79,0,83,86,83,81,79,78],[78,0,76,74,71,0,74,0]],
 'boss':[[72,0,75,79,82,0,79,77],[75,0,72,70,67,0,70,0],[75,79,84,0,82,79,77,75],[74,0,71,74,79,0,77,71]],
 'tactical':[[71,0,74,0,78,0,74,0],[71,0,67,0,64,0,67,0],[74,0,78,0,79,0,78,0],[74,0,71,0,66,0,0,0]],
 'domain':[[72,0,0,79,0,0,75,0],[71,0,0,77,0,0,74,0],[75,0,0,82,0,0,79,0],[74,0,0,80,0,0,77,0]],
 'victory':[[74,78,81,86,0,0,85,0],[83,0,81,78,76,0,78,0],[79,0,83,86,88,0,86,0],[85,0,81,0,86,0,0,0]],
 'defeat':[[71,0,0,67,0,0,66,0],[64,0,0,62,0,0,59,0],[67,0,0,66,0,0,64,0],[63,0,0,59,0,0,0,0]],
}

def compose(key):
    bpm,bars,chords,style,main,pad,lead=CONFIG[key];rng=random.Random(681+sum(map(ord,key)));events=[]
    def msg(t,priority,*b):events.append((max(0,round(t*TPQ)),priority,bytes(b)))
    programs={0:main,1:pad,2:33 if style in ['groove','hangar'] else 38,3:lead,4:46,5:48,6:62}
    for ch,program in programs.items():
        msg(0,0,0xC0|ch,program);msg(0,0,0xB0|ch,7,{0:83,1:62,2:84,3:78,4:58,5:60,6:67}[ch]);msg(0,0,0xB0|ch,10,{0:45,1:83,2:64,3:72,4:28,5:102,6:64}[ch]);msg(0,0,0xB0|ch,91,48 if ch!=2 else 10)
    msg(0,0,0xB9,7,88)
    def note(ch,p,t,d,v=80):
        # Humanization is deterministic and repeated identically on both loop passes.
        t=max(0,t+rng.uniform(-.014,.014));v=max(1,min(120,v+rng.randrange(-5,6)));msg(t,2,0x90|ch,p,v);msg(t+max(.05,d),1,0x80|ch,p,0)
    quiet=style in ['space','defeat'];heavy=style in ['combat','boss','domain'];oneshot=key in ['victory','defeat']
    for bar in range(bars):
        t=bar*4;root,voicing=chords[(bar//2)%len(chords)];section=bar//8;lift=(section%3==1);outro=section==3
        # Wide sustained bed, occasional orchestral answer.
        for p in voicing:note(1,p,t,3.75,50 if quiet else 61 if lift else 53)
        if lift and heavy:
            for p in voicing[1:]:note(6,p+12,t+2,1.6,61)
        # Bass groove avoids the repetitive four-on-the-floor pattern of the previous bank.
        bass=[(0,root,.65),(1.5,root,.35),(2,root+12,.65),(3.25,root+7,.5)] if not quiet else [(0,root,3.4)]
        for start,p,length in bass:note(2,p,t+start,length,84 if heavy else 70)
        # Harmonic rhythm: broken piano voicings in hangar; syncopated stabs in battle.
        if style in ['space','defeat','hangar','groove','tactical','victory']:
            for j in range(8):
                if style=='defeat' and j%2:continue
                p=voicing[(j+bar%2)%len(voicing)]+(12 if j%4==3 else 0)
                note(0,p,t+j*.5,.65 if quiet else .28,62 if quiet else 68 if style=='groove' else 55)
        else:
            for j in [0,.75,1.5,2,2.75,3.5]:
                for p in [root+12,root+19]:note(0,p,t+j,.22,57 if style=='domain' else 70)
            for j in range(16):
                if (j+bar)%3==0:note(4,voicing[j%4]+12,t+j*.25,.18,44)
        # A/B phrase: melody has rests and answers, not a constant arpeggiator.
        if not (style=='hangar' and section in [0,3] and bar%4<2) and not (style=='space' and bar%2):
            phrase=MOTIFS[style][bar%4]
            for j,p in enumerate(phrase):
                if not p:continue
                if not lift and heavy and bar%2==1 and j>4:continue
                note(3,p+(12 if lift and style in ['hangar','space'] else 0),t+j*.5,.8 if quiet else .38,65 if quiet else 76 if lift else 67)
        # Evolving drums, ghost notes, fills; sparse in menus and no harsh top-end.
        if style!='defeat':
            kicks=[0,2.5] if quiet else [0,1.75,2.5] if style in ['hangar','groove'] else [0,.75,2,2.75,3.5]
            for b in kicks:note(9,36,t+b,.13,65 if quiet else 91 if heavy else 76)
            if not quiet:
                for b in ([2] if style=='domain' else [1,3]):note(9,38,t+b,.15,87 if heavy else 65)
                for j in range(8 if not heavy else 16):note(9,42,t+j*(.5 if not heavy else .25),.06,40+(14 if j%2 else 0))
                if style=='groove':
                    for j in [1.5,3.5]:note(9,75,t+j,.08,46)
                if bar%8==7:
                    for j,p in enumerate([45,47,50,38]):note(9,p,t+3+j*.25,.15,62+j*6)
            if bar%8==0 and not quiet:note(9,49,t,.7,67)
            if heavy and bar%4==0:note(9,41,t,.6,87)
    length=bars*4
    if not oneshot:
        original=events[:];events=original+[(tick+int(length*TPQ),priority,msg) for tick,priority,msg in original if tick>0 or (msg[0]&0xF0)==0x90]
    midi(WORK/(key+'.mid'),events,bpm,length*(1 if oneshot else 2)+4)
    return bpm,bars,oneshot

def render(args,key):
    bpm,bars,oneshot=compose(key);seconds=bars*4*60/bpm
    raw=WORK/(key+'_raw.wav')
    subprocess.run([args.synth,'-ni','-q','-r',str(RATE),'-g','.65','-o','synth.reverb.active=1','-o','synth.reverb.room-size=.65','-o','synth.reverb.damp=.45','-o','synth.reverb.level=.20','-o','synth.chorus.active=1','-F',str(raw),args.soundfont,str(WORK/(key+'.mid'))],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
    with wave.open(str(raw),'rb') as f:data=np.frombuffer(f.readframes(f.getnframes()),dtype='<i2').reshape(-1,2).astype(np.float32)/32768
    start=0 if oneshot else round(seconds*RATE);n=round((seconds+1.8 if oneshot else seconds)*RATE);data=data[start:start+n].copy()
    # Remove DC; soft saturation catches isolated drum transients before mastering.
    data-=data.mean(axis=0);data=np.tanh(data*1.08)/1.08
    if oneshot:
        fade=min(len(data),int(1.6*RATE));data[-fade:]*=np.linspace(1,0,fade)[:,None]
    else:
        # Match the boundary over 4ms without a silence dip between repeats.
        edge=int(.004*RATE);delta=data[-1]-data[0];data[:edge]+=delta[None,:]*(1-np.linspace(0,1,edge))[:,None]
    temp=WORK/(key+'_mix.wav')
    with wave.open(str(temp),'wb') as f:f.setnchannels(2);f.setsampwidth(2);f.setframerate(RATE);f.writeframes((np.clip(data,-1,1)*32767).astype('<i2').tobytes())
    # Keep music quieter than combat transients; -18 LUFS / -2 dBTP is deliberate.
    output=OUT/(key+'.wav');OUT.mkdir(parents=True,exist_ok=True)
    subprocess.run([args.ffmpeg,'-y','-v','error','-i',str(temp),'-af','loudnorm=I=-18:TP=-2:LRA=9','-ar',str(RATE),'-c:a','pcm_s16le',str(output)],check=True)
    with wave.open(str(output),'rb') as f:
        mastered=np.frombuffer(f.readframes(f.getnframes()),dtype='<i2').reshape(-1,2).astype(float)/32768
    if not oneshot:
        edge=int(.004*RATE);mastered[:edge]+=(mastered[-1]-mastered[0])[None,:]*(1-np.linspace(0,1,edge))[:,None]
        with wave.open(str(output),'wb') as f:f.setnchannels(2);f.setsampwidth(2);f.setframerate(RATE);f.writeframes((np.clip(mastered,-1,1)*32767).astype('<i2').tobytes())
    duration=len(mastered)/RATE;peak=np.max(abs(mastered))
    print(f'{key}: {duration:.2f}s, {bpm} BPM, {bars} bars, peak={20*np.log10(max(peak,1e-9)):.1f}dBFS',flush=True)
    return dict(id=key,bpm=bpm,bars=bars,seconds=round(duration,3),peak_dbfs=round(float(20*np.log10(max(peak,1e-9))),2),loop=not oneshot)

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--synth',required=True);p.add_argument('--soundfont',required=True);p.add_argument('--ffmpeg',required=True);p.add_argument('--only',nargs='*');args=p.parse_args()
    report=[render(args,k) for k in (args.only or CONFIG)]
    (WORK/'ScoreReport.json').write_text(json.dumps(report,indent=2))
