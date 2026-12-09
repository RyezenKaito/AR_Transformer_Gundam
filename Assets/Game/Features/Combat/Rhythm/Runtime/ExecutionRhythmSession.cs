using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GundamGame.Combat.Rhythm
{
    public sealed class ExecutionRhythmSession : MonoBehaviour
    {
        public ExecutionRhythmRound Round {get;private set;}
        public ExecutionRhythmPanel View {get;private set;}
        public ExecutionRhythmSettings Settings {get;private set;}
        public bool Running {get;private set;}
        public bool Suspended {get;private set;}
        public double Elapsed=>Suspended?suspendedAt:Math.Max(0,Clock-startedAt);
        public event Action<bool> Completed;
        public event Action<RhythmResult> Judged;
        Transform parent;
        AudioSource music,feedback;
        AudioClip song,perfectSound,greatSound,goodSound,missSound;
        double startedAt,suspendedAt;
        bool resuming,completed;
        int pendingLanes;
#if UNITY_EDITOR
        double? testElapsed;
#endif
        double Clock=>Time.unscaledTimeAsDouble;

        public void Initialize(Transform canvas)
        {
            parent=canvas;Settings=Resources.Load<ExecutionRhythmSettings>("ExecutionRhythm/Settings");
            View=Settings&&Settings.panelPrefab?Instantiate(Settings.panelPrefab,parent,false):ExecutionRhythmPanel.Create(parent);
            View.gameObject.SetActive(false);
            music=gameObject.AddComponent<AudioSource>();feedback=gameObject.AddComponent<AudioSource>();
            foreach(var source in new[]{music,feedback}){source.playOnAwake=false;source.spatialBlend=0;source.ignoreListenerPause=true;}
            music.volume=Settings?Settings.musicVolume:.20f;feedback.volume=Settings?Settings.feedbackVolume:.28f;
            var mixer=Resources.Load<UnityEngine.Audio.AudioMixer>("GundamMasterMixer");
            if(mixer){var groups=mixer.FindMatchingGroups("BGM");if(groups.Length>0)music.outputAudioMixerGroup=groups[0];groups=mixer.FindMatchingGroups("UI");if(groups.Length>0)feedback.outputAudioMixerGroup=groups[0];}
            perfectSound=RhythmSoundtrack.Feedback("Perfect link",1244,.12f,.55f);
            greatSound=RhythmSoundtrack.Feedback("Great link",932,.09f,.43f);
            goodSound=RhythmSoundtrack.Feedback("Good link",622,.07f,.33f);
            missSound=RhythmSoundtrack.Feedback("Link warning",155,.09f,.34f);
        }
        public void Begin(RhythmDifficulty difficulty,int seed,string bossName)
        {
            if(Running)return;
            if(!View)throw new InvalidOperationException("Initialize the rhythm session before Begin.");
            if(Round!=null)Round.Judged-=OnJudged;
            Round=new ExecutionRhythmRound(RhythmPatternGenerator.Generate(difficulty,seed));Round.Judged+=OnJudged;
            completed=false;Suspended=resuming=false;Running=true;pendingLanes=0;
            AudioManager.ExternalMusic(true);
#if UNITY_EDITOR
            testElapsed=null;
#endif
            View.Bind(this,Round.Chart,bossName);View.SetPaused(false);
            if(song)Destroy(song);song=RhythmSoundtrack.Build(Round.Chart);music.clip=song;
            const double lead=.06;
            startedAt=Clock+lead;music.PlayScheduled(AudioSettings.dspTime+lead);
            View.Tick(Round,0,false);
        }
        double CurrentElapsed
        {
            get
            {
#if UNITY_EDITOR
                if(testElapsed.HasValue)return testElapsed.Value;
#endif
                return Elapsed;
            }
        }
        public void PressLane(int lane)
        {
            if(!Running||Suspended||resuming||lane<0||lane>3)return;
            View.Pulse(lane);
            double offset=(Settings?Settings.inputOffsetMilliseconds:0)/1000.0;
            Round.Press(lane,CurrentElapsed-offset);
        }
        public void QueueLane(int lane)
        {
            if(!Running||Suspended||resuming||lane<0||lane>3)return;
            View.Pulse(lane);pendingLanes|=1<<lane;
        }
        void Update()
        {
            if(!Running||Round==null)return;
            if(!Suspended&&!resuming)
            {
                var k=Keyboard.current;
                // Four independent tests, so simultaneous chord inputs are not discarded.
                if(k!=null)
                {
                    if(k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame)QueueLane(0);
                    if(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame)QueueLane(1);
                    if(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame)QueueLane(2);
                    if(k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame)QueueLane(3);
                }
            }
        }
        void LateUpdate()
        {
            if(!Running||Round==null)return;
            if(!Suspended&&!resuming)
            {
                double judgmentTime=CurrentElapsed-(Settings?Settings.inputOffsetMilliseconds:0)/1000.0;
                if(pendingLanes!=0)Round.PressBatch(pendingLanes,judgmentTime);
                pendingLanes=0;Round.Advance(judgmentTime);
            }
            View.Tick(Round,CurrentElapsed,Suspended||resuming);
            if(Round.Finished&&!completed)
            {
                completed=true;Running=false;music.Stop();AudioManager.ExternalMusic(false);View.ShowResult(Round,Round.Won);Completed?.Invoke(Round.Won);
            }
        }
        void OnJudged(RhythmResult result)
        {
            View.Feedback(result);
            AudioClip clip=result.Judgment==RhythmJudgment.Perfect?perfectSound:result.Judgment==RhythmJudgment.Great?greatSound:
                result.Judgment==RhythmJudgment.Good?goodSound:missSound;
            feedback.PlayOneShot(clip,result.Judgment==RhythmJudgment.Empty?.42f:1);
            Judged?.Invoke(result);
        }
        public void Suspend()
        {
            if(!Running||Suspended)return;
            suspendedAt=Elapsed;Suspended=true;pendingLanes=0;music.Pause();feedback.Stop();View.SetPaused(true);
        }
        public void Resume()
        {if(!Running||!Suspended||resuming)return;StartCoroutine(ResumeCountdown());}
        IEnumerator ResumeCountdown()
        {
            resuming=true;View.SetPaused(true,true);yield return new WaitForSecondsRealtime(.65f);
            startedAt=Clock-suspendedAt;Suspended=false;resuming=false;music.UnPause();View.SetPaused(false);
        }
        public void Stop(bool hide=true)
        {
            AudioManager.ExternalMusic(false);
            StopAllCoroutines();Running=false;Suspended=resuming=false;pendingLanes=0;
            if(music)music.Stop();if(feedback)feedback.Stop();if(View&&hide)View.gameObject.SetActive(false);
        }
        void OnApplicationPause(bool paused){if(paused)Suspend();}
        void OnApplicationFocus(bool focused){if(!Application.isEditor&&!focused)Suspend();}
#if UNITY_EDITOR
        public void SetElapsedForTest(double time)
        {if(Round!=null&&time+1e-8<Round.CurrentTime)throw new ArgumentException("Rhythm test clock cannot rewind.");testElapsed=time;}
        public void EvaluateForTest(double time,bool readKeyboard=false){SetElapsedForTest(time);if(readKeyboard)Update();LateUpdate();}
#endif
        void OnDisable(){Stop();}
        void OnDestroy()
        {
            if(Round!=null)Round.Judged-=OnJudged;
            foreach(var clip in new[]{song,perfectSound,greatSound,goodSound,missSound})if(clip)Destroy(clip);
        }
    }
}
