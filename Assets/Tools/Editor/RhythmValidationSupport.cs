using System;
using System.Linq;
using GundamGame.Combat.Rhythm;

public static class RhythmValidationSupport
{
    public static void Drive(ExecutionRhythmSession session,bool lose)
    {
        if(session.Round.Finished)return;
        if(!lose)
            for(int i=0;i<session.Round.Chart.Notes.Length;i++)
            {
                if(session.Round.States[i]!=RhythmNoteState.Pending)continue;
                var note=session.Round.Chart.Notes[i];
                session.SetElapsedForTest(note.TargetTime);session.PressLane(note.Lane);
            }
        session.EvaluateForTest(session.Round.Chart.Duration+.01);
    }
    public static void Rules(Action<bool,string> check)
    {
        foreach(RhythmDifficulty tier in Enum.GetValues(typeof(RhythmDifficulty)))
        {
            var chart=RhythmPatternGenerator.Generate(tier,37);
            var perfect=new ExecutionRhythmRound(chart);
            foreach(var note in chart.Notes)perfect.Press(note.Lane,note.TargetTime);
            perfect.Advance(chart.Duration);
            check(perfect.Won&&perfect.Score==chart.Notes.Length*100,"Falling-arrow perfect chart wins: "+tier);
            var miss=new ExecutionRhythmRound(chart);miss.Advance(chart.Duration);
            check(miss.Finished&&!miss.Won&&miss.Misses==chart.Notes.Length,"Unplayed chart expires every note exactly once: "+tier);
            check(chart.Duration>=7&&chart.Duration<=9,"Chart including countdown lasts 7-9 seconds: "+tier);
            check(chart.Notes.GroupBy(n=>n.TargetTime).All(g=>g.Count()<=(tier==RhythmDifficulty.Standard?1:2)),"Difficulty limits simultaneous chord size: "+tier);
        }
    }
}
