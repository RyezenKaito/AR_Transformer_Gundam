namespace GundamGame.Challenge
{
    /// <summary>Three 4/5/6-note waves; any two passes win, including a missed final wave.</summary>
    public sealed class ExecutionBeatRound
    {
        public int Wave {get;private set;}
        public int Passed {get;private set;}
        public int Misses {get;private set;}
        public int Entered {get;private set;}
        public bool Finished {get;private set;}
        public bool Won {get;private set;}
        public bool RedFinal=>false;
        public int[] Sequence {get;private set;}
        public ExecutionBeatRound(){Build();}
        void Build(){Sequence=Wave==0?new[]{0,1,2,3}:Wave==1?new[]{1,0,3,2,1}:new[]{0,1,3,2,0,3};Entered=0;}
        public bool Arrow(int direction)
        {if(Finished||Entered>=Sequence.Length)return false;if(Sequence[Entered]!=direction){Resolve(false);return false;}Entered++;return true;}
        public void Beat(float error,float window){if(!Finished)Resolve(Entered==Sequence.Length&&System.Math.Abs(error)<=window);}
        public void Timeout(){if(!Finished)Resolve(false);}
        void Resolve(bool pass)
        {
            if(pass)Passed++;else Misses++;
            if(Wave==2){Finished=true;Won=Passed>=2;return;}
            Wave++;Build();
        }
    }
}
