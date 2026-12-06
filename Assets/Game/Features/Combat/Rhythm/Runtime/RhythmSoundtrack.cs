using UnityEngine;

namespace GundamGame.Combat.Rhythm
{
    // Original synthesized audio; no external music, downloads or licensing dependency.
    public static class RhythmSoundtrack
    {
        public static AudioClip Build(RhythmChart chart)
        {
            const int rate=22050;int length=Mathf.CeilToInt((float)(chart.Duration+.2)*rate);
            var samples=new float[length];
            void Tone(double start,float hz,float duration,float gain,bool kick=false)
            {
                int first=Mathf.RoundToInt((float)start*rate),count=Mathf.RoundToInt(duration*rate);
                for(int n=0;n<count&&first+n<length;n++)
                {
                    if(first+n<0)continue;float t=n/(float)rate;
                    float wave=kick?Mathf.Sin(2*Mathf.PI*(48*t+2.5f*(1-Mathf.Exp(-t*24)))):
                        Mathf.Sin(2*Mathf.PI*hz*t)+.22f*Mathf.Sin(2*Mathf.PI*hz*2*t);
                    samples[first+n]+=wave*Mathf.Exp(-t/(duration*.22f))*gain;
                }
            }
            Tone(0,660,.12f,.18f);Tone(.4,660,.12f,.18f);Tone(.8,880,.14f,.2f);
            double previous=-1;
            int beat=0;
            foreach(var note in chart.Notes)
            {
                if(System.Math.Abs(note.TargetTime-previous)<1e-6)continue;
                previous=note.TargetTime;
                Tone(note.TargetTime,60,.19f,.36f,true);
                Tone(note.TargetTime,beat%4==0?196:beat%4==1?146.83f:beat%4==2?164.81f:130.81f,.24f,.12f);
                Tone(note.TargetTime+chart.BeatInterval*.5,4200,.022f,.055f);
                beat++;
            }
            for(int i=0;i<samples.Length;i++)samples[i]=Mathf.Clamp(samples[i],-.8f,.8f);
            var clip=AudioClip.Create("Execution rhythm / "+chart.Difficulty,length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        public static AudioClip Feedback(string name,float frequency,float duration,float gain)
        {
            const int rate=22050;var samples=new float[Mathf.CeilToInt(rate*duration)];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;float envelope=Mathf.Exp(-t/(duration*.22f));
                samples[i]=(Mathf.Sin(2*Mathf.PI*frequency*t)+.2f*Mathf.Sin(2*Mathf.PI*frequency*1.5f*t))*envelope*gain;
            }
            var clip=AudioClip.Create(name,samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
    }
}
