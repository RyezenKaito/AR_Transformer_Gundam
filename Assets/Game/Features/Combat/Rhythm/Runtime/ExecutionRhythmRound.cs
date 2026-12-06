using System;

namespace GundamGame.Combat.Rhythm
{
    public readonly struct RhythmResult
    {
        public readonly RhythmJudgment Judgment;
        public readonly int Lane,NoteIndex,Points;
        public readonly double Error;
        public RhythmResult(RhythmJudgment judgment,int lane,int index,int points,double error)
        {Judgment=judgment;Lane=lane;NoteIndex=index;Points=points;Error=error;}
    }

    /// <summary>Deterministic score/state only; no transforms, frame-rate integration or Unity clock.</summary>
    public sealed class ExecutionRhythmRound
    {
        public const double PerfectWindow=.065,GreatWindow=.130,GoodWindow=.200,MashWindow=.250;
        const double Epsilon=1e-8;
        public readonly RhythmChart Chart;
        public readonly RhythmNoteState[] States;
        public readonly double[] ResolvedAt;
        public int Score {get;private set;}
        public int Combo {get;private set;}
        public int MaxCombo {get;private set;}
        public int Perfects {get;private set;}
        public int Greats {get;private set;}
        public int Goods {get;private set;}
        public int Misses {get;private set;}
        public int EmptyPresses {get;private set;}
        public bool Finished {get;private set;}
        public bool Won => Finished&&(long)Score*4>= (long)MaximumScore*3;
        public int MaximumScore=>Chart.Notes.Length*100;
        public double Accuracy=>Math.Max(0,Math.Min(1,Score/(double)MaximumScore));
        public double CurrentTime {get;private set;}
        public event Action<RhythmResult> Judged;

        public void PressBatch(int laneMask,double elapsed)
        {
            laneMask&=15;int count=0;for(int i=0;i<4;i++)if((laneMask&(1<<i))!=0)count++;
            if(count<=2){for(int i=0;i<4;i++)if((laneMask&(1<<i))!=0)Press(i,elapsed);return;}
            Advance(elapsed);if(Finished||CurrentTime<Chart.ReadyDuration)return;
            // Every authored chord has at most two lanes. Reject an impossible
            // 3/4-lane mash while preserving the documented -10 per empty input.
            for(int i=0;i<4;i++)if((laneMask&(1<<i))!=0)
            {Score-=10;EmptyPresses++;Judged?.Invoke(new RhythmResult(RhythmJudgment.Empty,i,-1,-10,0));}
        }

        public ExecutionRhythmRound(RhythmChart chart)
        {Chart=chart??throw new ArgumentNullException(nameof(chart));States=new RhythmNoteState[chart.Notes.Length];ResolvedAt=new double[chart.Notes.Length];}

        public void Advance(double elapsed)
        {
            if(Finished||double.IsNaN(elapsed)||double.IsInfinity(elapsed))return;
            CurrentTime=Math.Max(CurrentTime,elapsed);
            for(int i=0;i<States.Length;i++)
                if(States[i]==RhythmNoteState.Pending&&CurrentTime-Chart.Notes[i].TargetTime>GoodWindow+Epsilon)
                    Resolve(i,RhythmJudgment.Miss,-30,CurrentTime-Chart.Notes[i].TargetTime);
            if(CurrentTime>=Chart.Duration-Epsilon)Finished=true;
        }

        public RhythmResult Press(int lane,double elapsed)
        {
            if(lane<0||lane>3||Finished||double.IsNaN(elapsed)||double.IsInfinity(elapsed))
                return new RhythmResult(RhythmJudgment.None,lane,-1,0,0);
            Advance(elapsed);
            if(Finished||CurrentTime<Chart.ReadyDuration)
                return new RhythmResult(RhythmJudgment.None,lane,-1,0,0);
            int closest=-1;double distance=double.MaxValue;
            for(int i=0;i<States.Length;i++)
            {
                if(States[i]!=RhythmNoteState.Pending||Chart.Notes[i].Lane!=lane)continue;
                double d=Math.Abs(Chart.Notes[i].TargetTime-CurrentTime);
                if(d<distance){distance=d;closest=i;}
            }
            if(closest<0||distance>MashWindow+Epsilon)
            {
                // A late press near an expired note must not pay a second penalty.
                for(int i=0;i<States.Length;i++)
                    if(States[i]==RhythmNoteState.Missed&&Chart.Notes[i].Lane==lane&&
                        Math.Abs(Chart.Notes[i].TargetTime-CurrentTime)<=MashWindow+Epsilon)
                        return new RhythmResult(RhythmJudgment.None,lane,i,0,0);
                Score-=10;EmptyPresses++;
                var empty=new RhythmResult(RhythmJudgment.Empty,lane,-1,-10,0);Judged?.Invoke(empty);return empty;
            }
            RhythmJudgment judgment=distance<=PerfectWindow+Epsilon?RhythmJudgment.Perfect:
                distance<=GreatWindow+Epsilon?RhythmJudgment.Great:distance<=GoodWindow+Epsilon?RhythmJudgment.Good:RhythmJudgment.Miss;
            int points=judgment==RhythmJudgment.Perfect?100:judgment==RhythmJudgment.Great?70:judgment==RhythmJudgment.Good?40:-30;
            return Resolve(closest,judgment,points,CurrentTime-Chart.Notes[closest].TargetTime);
        }

        RhythmResult Resolve(int index,RhythmJudgment judgment,int points,double error)
        {
            if(States[index]!=RhythmNoteState.Pending)return new RhythmResult(RhythmJudgment.None,Chart.Notes[index].Lane,index,0,error);
            States[index]=judgment==RhythmJudgment.Miss?RhythmNoteState.Missed:RhythmNoteState.Hit;
            ResolvedAt[index]=CurrentTime;Score+=points;
            if(judgment==RhythmJudgment.Miss){Misses++;Combo=0;}
            else if(judgment==RhythmJudgment.Good)Goods++; // GOOD preserves the existing combo.
            else {if(judgment==RhythmJudgment.Perfect)Perfects++;else Greats++;Combo++;MaxCombo=Math.Max(MaxCombo,Combo);}
            var result=new RhythmResult(judgment,Chart.Notes[index].Lane,index,points,error);Judged?.Invoke(result);return result;
        }
    }
}
