using System;

namespace GundamGame.Combat.Rhythm
{
    public enum RhythmDifficulty { Standard, Advanced, Expert }
    public enum RhythmJudgment { None, Perfect, Great, Good, Miss, Empty }
    public enum RhythmNoteState { Pending, Hit, Missed }

    public readonly struct RhythmNote
    {
        public readonly int Lane;
        public readonly double TargetTime;
        public RhythmNote(int lane, double targetTime) { Lane=lane; TargetTime=targetTime; }
    }

    public sealed class RhythmChart
    {
        public readonly RhythmNote[] Notes;
        public readonly RhythmDifficulty Difficulty;
        public readonly double ReadyDuration, Duration, BeatInterval;
        public readonly float NoteSpeed;
        public readonly int Seed;
        public RhythmChart(RhythmNote[] notes, RhythmDifficulty difficulty, float speed,
            double beatInterval, int seed, double readyDuration=1.2)
        {
            if(notes==null||notes.Length==0)throw new ArgumentException("A chart needs notes.");
            Notes=(RhythmNote[])notes.Clone();Difficulty=difficulty;NoteSpeed=speed;
            BeatInterval=beatInterval;ReadyDuration=readyDuration;Seed=seed;
            for(int i=0;i<Notes.Length;i++)
            {
                if(Notes[i].Lane<0||Notes[i].Lane>3||Notes[i].TargetTime<readyDuration)
                    throw new ArgumentException("Invalid lane or note during countdown.");
                if(i>0&&Notes[i].TargetTime<Notes[i-1].TargetTime)throw new ArgumentException("Notes must be ordered.");
                for(int j=i-1;j>=0&&Math.Abs(Notes[i].TargetTime-Notes[j].TargetTime)<1e-8;j--)
                    if(Notes[i].Lane==Notes[j].Lane)throw new ArgumentException("Duplicate lane in a chord.");
            }
            Duration=Notes[Notes.Length-1].TargetTime+.25;
        }
    }

    public static class RhythmPatternGenerator
    {
        public static RhythmDifficulty ForPlanet(int planet) => planet<=0?RhythmDifficulty.Standard:
            planet<=2?RhythmDifficulty.Advanced:RhythmDifficulty.Expert;

        public static RhythmChart Generate(RhythmDifficulty difficulty,int seed)
        {
            int tier=(int)difficulty,groups=tier==0?15:tier==1?15:17;
            double interval=tier==0?.50:tier==1?.44:.36;
            int[] chordGroups=tier==0?Array.Empty<int>():tier==1?new[]{5,10,14}:new[]{4,7,10,13,16};
            var notes=new System.Collections.Generic.List<RhythmNote>(groups+chordGroups.Length);
            int shift=(int)((uint)seed%4),mirror=((uint)seed&4)!=0?-1:1;
            int[] expert={0,3,0,3,1,2,1,2,0,3,1,2,3,0,2,1,3};
            for(int i=0;i<groups;i++)
            {
                int lane=tier==2?expert[i]:(i%4);
                lane=(shift+lane*mirror+8)%4;
                double time=1.65+i*interval;
                notes.Add(new RhythmNote(lane,time));
                if(Array.IndexOf(chordGroups,i)>=0)
                    notes.Add(new RhythmNote((lane+(i%2==0?2:1))%4,time));
            }
            return new RhythmChart(notes.ToArray(),difficulty,tier==0?550:tier==1?650:750,interval,seed);
        }
    }
}
