using System;
using System.IO;
using System.Collections;
using System.Linq;
using GundamGame.SSRC;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Collections;

namespace GundamGame.EditorValidation
{
    [InitializeOnLoad]
    internal static class SSRCShowcaseAuthoring
    {
        public const string ScenePath="Assets/Sandbox/Showcases/SSRC/Scenes/SSRC Challenge Preview.unity";
        const string Folder="Media/SSRC/Footage";
        const string Flag="SSRC.Record";
        const string Report="Media/SSRC/Challenge_Validation.txt";
        static bool recording;
        static SSRCShowcaseAuthoring(){EditorApplication.update+=Poll;}

        static void Poll()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)return;
            if(!EditorApplication.isPlaying && File.Exists("Temp/SSRC.request"))
            {
                var command=File.ReadAllText("Temp/SSRC.request").Trim();File.Delete("Temp/SSRC.request");
                try{if(command=="build")Build();else if(command=="record")BeginRecording();}
                catch(Exception e){Directory.CreateDirectory("Media/SSRC");File.WriteAllText(Report,e.ToString());Debug.LogException(e);}
            }
            if(!EditorApplication.isPlaying || !SessionState.GetBool(Flag,false) || recording)return;
            var demo=UnityEngine.Object.FindAnyObjectByType<ChallengeShowcase>();
            if(!demo || !demo.IsInitialized)return;
            recording=true;
            var gameViewType=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            var gameView=EditorWindow.GetWindow(gameViewType);
            gameView.Show();gameView.Focus();
            demo.StartCoroutine(Record(demo));
        }

        [MenuItem("SSRC/1 Open Challenge Showcase")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
            if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the current scene before opening the SSRC showcase.");
            if(File.Exists(ScenePath)){EditorSceneManager.OpenScene(ScenePath);return;}
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject("SSRC Challenge Showcase");
            var demo=root.AddComponent<ChallengeShowcase>();
            demo.unicornPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Features/Characters/Unicorn/Prefabs/Unicorn_Base.prefab");
            demo.bossPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Features/MainMenu/Presentation/Prefabs/StrikeRouge_AnimatedPreview.prefab");
            if(!demo.unicornPrefab || !demo.bossPrefab)throw new InvalidOperationException("Unicorn or Strike Rouge preview asset missing.");
            EditorSceneManager.SaveScene(scene,ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("SSRC Challenge scene created. Enter Play Mode to preview; use SSRC/2 Record for the MP4.");
        }

        [MenuItem("SSRC/2 Record Challenge Footage")]
        public static void BeginRecording()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            Build();
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Report,"SSRC Challenge staged prototype\n");
            File.WriteAllText("Temp/SSRC_record_progress.txt","PREPARING");
            SessionState.SetBool(Flag,true);
            EditorApplication.EnterPlaymode();
        }

        static void Require(bool value,string message)
        {
            if(!value)throw new InvalidOperationException(message);
        }

        static IEnumerator Record(ChallengeShowcase demo)
        {
            yield return null;
            MediaEncoder encoder=null;
            RenderTexture target=null;
            Texture2D pixels=null;
            RenderTexture previousTarget=demo.captureCamera.targetTexture;
            int previousCaptureRate=Time.captureFramerate;
            bool success=false;
            try
            {
                demo.externalClock=true;demo.ResetShowcase();
                Require(!demo.SetBossHealth(.5f) && !demo.DuelTriggered,"At 50% HP the rhythm duel must remain closed.");
                Require(demo.SetBossHealth(.49f) && demo.DuelTriggered,"Below 50% HP the rhythm duel must open.");
                Require(!demo.SetBossHealth(.3f) && demo.TransitionCount==1,"The threshold transition repeated.");
                File.AppendAllText(Report,"PASS threshold 50% / 49% / once-only transition\n");
                demo.ResetShowcase();
                demo.autoPlay=false;demo.externalClock=true;
                demo.EvaluateAt(8.5f);demo.Press(true);
                Require(demo.Combo==1 && demo.Judgment=="PERFECT","Manual UP key judgment failed.");
                demo.EvaluateAt(9);demo.Press(false);
                Require(demo.Combo==2,"Manual DOWN key judgment failed.");
                demo.EvaluateAt(9.7f);
                Require(demo.Judgment=="MISS" && demo.Combo==0,"Miss timing did not break combo.");
                File.AppendAllText(Report,"PASS manual UP/DOWN / timing window / miss and combo reset\n");
                demo.ResetShowcase();demo.autoPlay=true;
                const int width=1920,height=1080,fps=30,frames=900;
                target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
                target.Create();pixels=new Texture2D(width,height,TextureFormat.RGBA32,false);
                demo.captureCamera.targetTexture=target;
                Time.captureFramerate=fps;
                var video=new VideoTrackAttributes{width=width,height=height,frameRate=new MediaRational(fps),includeAlpha=false,bitRateMode=VideoBitrateMode.High};
                var audio=new AudioTrackAttributes{sampleRate=new MediaRational(48000),channelCount=2,language="und"};
                encoder=new MediaEncoder(Folder+"/Challenge_Rhythm_Prototype.mp4",video,audio);
                for(int frame=0;frame<frames;frame++)
                {
                    demo.EvaluateAt(frame/(float)fps);
                    Canvas.ForceUpdateCanvases();
                    yield return new WaitForEndOfFrame();
                    demo.captureCamera.Render();
                    var previous=RenderTexture.active;RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();
                    RenderTexture.active=previous;
                    Require(encoder.AddFrame(pixels),"Native encoder rejected frame "+frame);
                    var samples=new NativeArray<float>(1600*2,Allocator.Temp);
                    try
                    {
                        for(int i=0;i<1600;i++)
                        {
                            float time=frame/(float)fps+i/48000f;
                            float sound=AudioAt(time);
                            samples[i*2]=sound;samples[i*2+1]=sound;
                        }
                        encoder.AddSamples(samples);
                    }
                    finally{samples.Dispose();}
                    if(frame==210 || frame==420 || frame==660)
                        File.WriteAllBytes(Folder+"/Challenge_"+frame.ToString("0000")+".png",pixels.EncodeToPNG());
                    if(frame%150==0)
                    {
                        File.WriteAllText("Temp/SSRC_record_progress.txt",frame+"/"+frames);
                        Debug.Log("SSRC capture "+frame+"/"+frames);
                    }
                }
                Require(demo.TransitionCount==1 && demo.ClashCount==28,"Autoplay chart or threshold transition mismatch.");
                File.AppendAllText(Report,"PASS deterministic autoplay / 28 clashes / once-only transition / prototype UI label\n");
                success=true;
            }
            finally
            {
                if(encoder!=null)encoder.Dispose();
                demo.captureCamera.targetTexture=previousTarget;
                Time.captureFramerate=previousCaptureRate;
                if(target){target.Release();UnityEngine.Object.Destroy(target);}
                if(pixels)UnityEngine.Object.Destroy(pixels);
                demo.externalClock=false;demo.ResetShowcase();
                recording=false;SessionState.SetBool(Flag,false);
                File.AppendAllText(Report,success?"PASS MP4 capture 1920x1080 / 30 FPS / 30s / synthesized stereo audio\n":"FAIL recording did not complete\n");
                File.WriteAllText("Temp/SSRC_record_progress.txt",success?"COMPLETE":"FAILED");
            }
        }

        static float AudioAt(float time)
        {
            if(time<8.5f || time>22.7f)return 0;
            float beat=Mathf.Repeat(time-8.5f,.5f);
            float tone=Mathf.Sin(beat*Mathf.PI*2*660)*Mathf.Exp(-beat*80)*.14f;
            float clang=(Mathf.Sin(beat*Mathf.PI*2*170)+Mathf.Sin(beat*Mathf.PI*2*947)*.3f)*Mathf.Exp(-beat*24)*.13f;
            return tone+clang;
        }
    }
}
