namespace GundamGame.Story.Boss
{
    /// <summary>Pure rule model, shared by runtime UI and editor validation.</summary>
    public sealed class AuditionRules
    {
        public int Wave {get;private set;}
        public int Passed {get;private set;}
        public int Misses {get;private set;}
        public int Entered {get;private set;}
        public bool Finished {get;private set;}
        public bool Won {get;private set;}
        public int[] Sequence {get;private set;}
        public bool RedFinal=>Wave==2;
        public AuditionRules(){Build();}
        void Build()
        {
            // Stable authored patterns make the first boss learnable. Red final arrow is reversed on input.
            Sequence=Wave==0?new[]{0,1,2,3}:Wave==1?new[]{1,0,3,2,1,3}:new[]{0,1,3,2,0,3,1,2};Entered=0;
        }
        public bool Arrow(int direction)
        {
            if(Finished||Entered>=Sequence.Length)return false;
            int expected=Sequence[Entered];
            if(RedFinal&&Entered==Sequence.Length-1)expected=expected==0?3:expected==3?0:expected==1?2:1;
            if(direction!=expected){Resolve(false);return false;}
            Entered++;return true;
        }
        public void Beat(float errorSeconds,float allowedSeconds)
        {if(!Finished)Resolve(Entered==Sequence.Length&&System.Math.Abs(errorSeconds)<=allowedSeconds);}
        public void Timeout(){if(!Finished)Resolve(false);}
        void Resolve(bool pass)
        {
            if(pass)Passed++;else Misses++;
            if(Misses>=2 || Wave==2){Finished=true;Won=Wave==2&&pass&&Passed>=2;return;}
            Wave++;Build();
        }
    }
}
