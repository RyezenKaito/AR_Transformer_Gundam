"""Deterministic, original DSP score and layered mecha SFX. No downloaded audio.
Run with the project's Python runtime (numpy). Manifest drives Unity catalog import.
"""
from pathlib import Path
import json
import sys
import wave
import numpy as np

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/Game/Resources/AudioBank'
RATE=24000
rng=np.random.default_rng(20261208)
manifest=[]

def write(key,data,group,loop=False):
    data=np.asarray(data,dtype=float)
    if data.ndim==1:data=np.column_stack((data,data))
    data=np.nan_to_num(data)
    peak=max(1,float(np.max(np.abs(data))))
    pcm=(np.clip(data/peak,-1,1)*28000).astype('<i2')
    path=OUT/(key+'.wav');path.parent.mkdir(parents=True,exist_ok=True)
    with wave.open(str(path),'wb') as f:
        f.setnchannels(2);f.setsampwidth(2);f.setframerate(RATE);f.writeframes(pcm.tobytes())
    manifest.append(dict(id=key,path='AudioBank/'+key,group=group,loop=loop))

def tone(freq,duration,decay=5):
    t=np.arange(int(RATE*duration))/RATE
    return np.sin(2*np.pi*freq*t)*np.minimum(1,t/.008)*np.exp(-t*decay)

def score(key,bpm,root,kind):
    beat=60/bpm;bars=6 if key=='victory' else 3 if key=='defeat' else 8;duration=beat*4*bars;n=int(duration*RATE)
    t=np.arange(n)/RATE;music=np.zeros((n,2))
    chords=[(0,7,10),(5,12,15),(3,10,14),(7,14,17)]
    for bar in range(bars):
        start=int(bar*4*beat*RATE);end=min(n,int((bar+1)*4*beat*RATE))
        x=np.arange(end-start)/RATE
        env=np.sin(np.pi*np.arange(len(x))/max(1,len(x)))**.5
        for j,semitone in enumerate(chords[(bar//2)%4]):
            f=root*2**(semitone/12)
            pad=.045*(np.sin(2*np.pi*f*x)+.3*np.sin(2*np.pi*(f*1.003)*x))*env
            music[start:end,j%2]+=pad
        for step in range(8):
            index=int((bar*4+step*.5)*beat*RATE)
            note=chords[(bar//2)%4][step%3]+12+(12 if step%4==3 else 0)
            arp=tone(root*2**(note/12),beat*.42,12)*(.07 if kind=='ambient' else .13)
            length=min(len(arp),n-index)
            music[index:index+length,step%2]+=arp[:length]
        for b in range(4):
            index=int((bar*4+b)*beat*RATE)
            ktime=np.arange(int(RATE*.28))/RATE
            kick=np.sin(2*np.pi*(48*ktime+9*(1-np.exp(-ktime*30))))*np.exp(-ktime*20)*(.12 if kind=='ambient' else .3)
            length=min(len(kick),n-index);music[index:index+length]+=kick[:length,None]
            if b%2 and kind!='ambient':
                sn=rng.normal(0,.12,int(RATE*.12))*np.exp(-np.arange(int(RATE*.12))/RATE*35)
                length=min(len(sn),n-index);music[index:index+length]+=sn[:length,None]
    # Equal-power starts/ends avoid clicks without making adjacent samples discontinuous.
    edge=min(int(RATE*.025),n//2);music[:edge]*=np.linspace(0,1,edge)[:,None];music[-edge:]*=np.linspace(1,0,edge)[:,None]
    write('bgm/'+key,music,'BGM',key not in ['victory','defeat'])

def effect(key,freq,duration,weight=.4,shape='energy',group='SFX'):
    t=np.arange(int(RATE*duration))/RATE
    env=np.minimum(1,t/.005)*np.exp(-t*(5/duration))
    sweep=freq*(1-.65*t/max(.01,duration))
    phase=2*np.pi*np.cumsum(sweep)/RATE
    noise=rng.normal(0,1,len(t));noise=np.convolve(noise,np.ones(5)/5,'same')
    signal=(np.sin(phase)*.48+np.sin(phase*1.501)*.18+noise*(.55 if shape=='impact' else .16))*env*weight
    if shape=='impact':signal+=tone(58,duration,15)*weight*.6
    if key.startswith('combat/'):
        # Character identities: crystal EXA pulses, mechanical Psycho-Frame,
        # and missile/anti-ship hardware. Cue timing remains controlled in Unity.
        if '/Extreme/' in key:
            signal+=np.sin(phase*2.7)*env*.12
            if 'skill3_charge' in key or 'skill1_fire' in key:
                signal*=np.maximum(0,np.sin(2*np.pi*(3/duration)*t))**2
        if '/Unicorn/' in key:
            if 'skill1_fire' in key:signal=(noise*.7+np.sin(phase)*.2)*env*(np.maximum(0,np.sin(2*np.pi*18*t))**6)
            if 'skill2_charge' in key:signal+=noise*.22*env*(np.maximum(0,np.sin(2*np.pi*11*t))**8)
            if 'skill3_fire' in key:signal+=tone(47,duration,8)*.7+noise*env*.45
        if '/StrikeRouge/' in key:
            if 'skill3_fire' in key:signal*=np.maximum(0,np.sin(2*np.pi*(7/duration)*t))**2
            if 'skill2_fire' in key:signal+=noise*env*.35
            if 'skill4_fire' in key:signal+=tone(61,duration,4)*.6
    stereo=np.column_stack((signal,np.roll(signal,int(RATE*.003))))
    # A short multi-tap reflection adds space without extending timing of the attack.
    for delay,gain in [(.06,.16),(.13,.07)]:
        d=int(RATE*delay)
        if d<len(signal):stereo[d:]+=stereo[:-d]*gain
    write(key,stereo,group)

def soft_hover():
    # Airy UI swipe: filtered broadband noise, no pitched beep or impact layer.
    # The noise band moves down gently, like air passing over a glass interface.
    count=round(RATE*.18)
    noise=np.random.default_rng(20261209).normal(0,1,count)
    spectrum=np.fft.rfft(noise);frequency=np.fft.rfftfreq(count,1/RATE)
    def air(center):
        band=np.exp(-.5*(np.log((frequency+1)/center)/.52)**2)
        band[frequency<450]=0
        band[frequency>4500]=0
        return np.fft.irfft(spectrum*band,n=count)
    position=np.linspace(0,1,count)
    signal=(air(2100)*(1-position)+air(1100)*position)*np.sin(np.pi*position)**2
    signal*=.065/max(1e-9,np.max(np.abs(signal)))
    write('ui/hover',signal,'UI')

def main():
    for row in [('login',85,55,'ambient'),('lobby',96,65.406,'ambient'),('shop',96,73.416,'ambient'),
                ('briefing',112,65.406,'tactical'),('battle',136,55,'combat'),('boss',148,49,'combat'),
                ('domain',120,73.416,'combat'),('victory',120,65.406,'tactical'),('defeat',85,49,'ambient')]:
        # Preserve the separately composed SoundFont score on normal SFX regeneration.
        if (OUT/'bgm'/(row[0]+'.wav')).exists() and '--prototype-bgm' not in sys.argv:
            manifest.append(dict(id='bgm/'+row[0],path='AudioBank/bgm/'+row[0],group='BGM',loop=row[0] not in ['victory','defeat']))
        else:score(*row)
    ui=['hover','click','back','confirm','cancel','error','open','close','tab','select','purchase','upgrade','equip','reward','chest','notify','ready','countdown']
    for i,name in enumerate(ui):
        if name=='hover':soft_hover()
        else:effect('ui/'+name,440*2**((i%8)/12),.22,.26,group='UI')
    for unit,base in [('Extreme',800),('Unicorn',360),('StrikeRouge',520)]:
        for skill in range(4):
            for phase in ['charge','fire','impact','recovery']:
                heavy=skill==3
                freq=base*(1+skill*.22)*(1.3 if phase=='charge' else .55 if phase=='impact' else 1)
                effect(f'combat/{unit}/skill{skill+1}_{phase}',freq,1.1 if heavy else .48,.75 if heavy else .5,'impact' if phase=='impact' else 'energy')
    for i,name in enumerate(['hit','armor_break','dodge','parry','footstep','land','boost','death','counter','saber_ignite','saber_clash','warning']):
        effect('combat/shared/'+name,220+i*70,.65,.6,'impact' if name in ['hit','armor_break','land','death','saber_clash'] else 'energy')
    for i,name in enumerate(['hangar','desert','city','space','volcano','storm']):
        t=np.arange(RATE*8)/RATE;noise=rng.normal(0,.08,len(t));noise=np.convolve(noise,np.ones(45)/45,'same')
        write('ambience/'+name,noise+.012*np.sin(2*np.pi*(35+7*i)*t),'Ambience',True)
    (OUT/'manifest.json').write_text(json.dumps({'clips':manifest},ensure_ascii=False,indent=2),encoding='utf-8')
    print(f'Generated {len(manifest)} original audio assets in {OUT}')

if __name__=='__main__':main()
