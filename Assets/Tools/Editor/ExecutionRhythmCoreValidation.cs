using System;
using System.Linq;
using GundamGame.Combat.Rhythm;

public static class ExecutionRhythmCoreValidation
{
    static RhythmChart Single()=>new(new[]{new RhythmNote(0,2)},RhythmDifficulty.Standard,550,.5,0);
    public static void Run(Action<bool,string> check)
    {
        float shieldAfter;
        float protectedDamage=GundamGame.Story.Boss.BossDamageRules.Project(100,10,100,0,1,out shieldAfter);
        check(Math.Abs(protectedDamage-50)<.001&&Math.Abs(shieldAfter-90)<.001,"Restored Story Armor halves HP damage and still takes Break damage");
        foreach(var entry in new[]{(.065,RhythmJudgment.Perfect,100),(.065001,RhythmJudgment.Great,70),
            (.130,RhythmJudgment.Great,70),(.130001,RhythmJudgment.Good,40),(.200,RhythmJudgment.Good,40)})
        foreach(int sign in new[]{-1,1})
        {
            var round=new ExecutionRhythmRound(Single());var r=round.Press(0,2+entry.Item1*sign);
            check(r.Judgment==entry.Item2&&round.Score==entry.Item3,"Inclusive judgment boundary "+(entry.Item1*sign));
        }
        var early=new ExecutionRhythmRound(Single());early.Press(0,1.78);
        check(early.Score==-30&&early.Misses==1,"A 220 ms early attempt consumes exactly one MISS");
        var late=new ExecutionRhythmRound(Single());late.Press(0,2.22);late.Advance(3);
        check(late.Misses==1&&late.Score==-30,"Expired note and late press do not double-charge MISS");
        var mash=new ExecutionRhythmRound(Single());mash.Press(1,1.3);
        check(mash.Score==-10&&mash.EmptyPresses==1&&mash.States[0]==RhythmNoteState.Pending,"Empty lane costs 10 without consuming another lane");
        mash.Press(0,2);mash.Press(0,2);
        check(mash.Perfects==1&&mash.Score==80,"Duplicate hit cannot score twice and pays anti-mash penalty");
        var ready=new ExecutionRhythmRound(Single());ready.Press(0,.4);
        check(ready.Score==0&&ready.EmptyPresses==0,"Countdown inputs are harmless");
        var combo=new ExecutionRhythmRound(new RhythmChart(new[]{new RhythmNote(0,2),new RhythmNote(1,3),new RhythmNote(2,4),new RhythmNote(3,5)},RhythmDifficulty.Standard,550,.5,0));
        combo.Press(0,2);combo.Press(1,3.1);combo.Press(2,4.18);
        check(combo.Combo==2&&combo.Goods==1,"GOOD preserves combo; PERFECT/GREAT increment it");
        combo.Advance(5.25);check(combo.Combo==0&&combo.MaxCombo==2,"MISS resets combo and preserves best combo");
        var chord=new ExecutionRhythmRound(new RhythmChart(new[]{new RhythmNote(0,2),new RhythmNote(3,2)},RhythmDifficulty.Advanced,650,.44,0));
        chord.Press(0,2);chord.Press(3,2);chord.Advance(2.3);
        check(chord.Score==200&&chord.Won,"Two simultaneous independent lane inputs resolve a chord");
        var allKeys=new ExecutionRhythmRound(chord.Chart);allKeys.PressBatch(15,2);allKeys.Advance(2.3);
        check(allKeys.Perfects==0&&!allKeys.Won&&allKeys.EmptyPresses==4,"Four-key mash cannot farm a chord");
        var validChord=new ExecutionRhythmRound(chord.Chart);validChord.PressBatch(9,2);validChord.Advance(2.3);
        check(validChord.Won&&validChord.Score==200,"Two-key batch preserves a valid chord");
        bool rejected=false;try{new RhythmChart(new[]{new RhythmNote(0,2),new RhythmNote(0,2)},RhythmDifficulty.Standard,550,.5,0);}catch(ArgumentException){rejected=true;}
        check(rejected,"Pattern rejects duplicate lanes at the same timestamp");
        var timedNotes=Enumerable.Range(0,10).Select(i=>new RhythmNote(i%4,2+i*.5)).ToArray();
        var exact=new ExecutionRhythmRound(new RhythmChart(timedNotes,RhythmDifficulty.Standard,550,.5,0));
        for(int i=0;i<6;i++)exact.Press(timedNotes[i].Lane,timedNotes[i].TargetTime);
        for(int i=6;i<8;i++)exact.Press(timedNotes[i].Lane,timedNotes[i].TargetTime+.1);
        exact.Press(timedNotes[8].Lane,timedNotes[8].TargetTime+.18);exact.Advance(exact.Chart.Duration);
        check(exact.Score==750&&exact.Won,"Exactly 75 percent wins, including penalties");
        var below=new ExecutionRhythmRound(exact.Chart);
        for(int i=0;i<6;i++)below.Press(timedNotes[i].Lane,timedNotes[i].TargetTime);
        for(int i=6;i<8;i++)below.Press(timedNotes[i].Lane,timedNotes[i].TargetTime+.1);
        below.Press(timedNotes[8].Lane,timedNotes[8].TargetTime+.18);below.Press((timedNotes[8].Lane+1)%4,timedNotes[8].TargetTime+.2);
        below.Advance(below.Chart.Duration);check(below.Score==740&&!below.Won,"Below 75 percent fails");
        int before=exact.Score;exact.Press(0,99);exact.Advance(99);check(exact.Score==before,"Finished round ignores further input");
        foreach(RhythmDifficulty tier in Enum.GetValues(typeof(RhythmDifficulty)))
        for(int seed=0;seed<12;seed++)
        {
            var chart=RhythmPatternGenerator.Generate(tier,seed);
            int expected=tier==RhythmDifficulty.Standard?15:tier==RhythmDifficulty.Advanced?18:22;
            check(chart.Notes.Length==expected&&chart.Duration>=7&&chart.Duration<=9,"Chart count/duration "+tier+" seed "+seed);
            check(chart.Notes.All(n=>n.Lane>=0&&n.Lane<4)&&chart.Notes.GroupBy(n=>n.TargetTime).All(g=>g.Count()<=(tier==RhythmDifficulty.Standard?1:2)),"No impossible chord: "+tier+" seed "+seed);
            check(chart.Notes.Select(n=>(n.Lane,n.TargetTime)).SequenceEqual(RhythmPatternGenerator.Generate(tier,seed).Notes.Select(n=>(n.Lane,n.TargetTime))),"Reproducible chart seed "+tier+" / "+seed);
            foreach(int fps in new[]{30,60,120})
            {
                var round=new ExecutionRhythmRound(chart);int cursor=0;
                for(int frame=0;frame<Math.Ceiling(chart.Duration*fps)+2;frame++)
                {
                    double now=frame/(double)fps;
                    while(cursor<chart.Notes.Length&&chart.Notes[cursor].TargetTime<=now)
                    {round.Press(chart.Notes[cursor].Lane,now);cursor++;}
                    round.Advance(now);
                }
                check(round.Won&&round.Perfects==expected&&round.Score==expected*100,"Frame-rate independent judgment at "+fps+" FPS: "+tier+" / "+seed);
            }
        }
        RhythmValidationSupport.Rules(check);
    }
}
