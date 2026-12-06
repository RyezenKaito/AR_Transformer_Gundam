using System;
using System.IO;
using System.Linq;
using GundamGame.CombatDemo;
using GundamLobby;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GundamGame.EditorValidation
{
    [InitializeOnLoad]
    internal static class ExtremeBattleValidation
    {
        const string Scene = "Assets/Sandbox/CombatTest/Scenes/Combat Test.unity";
        const string Report = "Temp/ExtremeBattleValidation.txt";
        const string Session = "EXA.Test.Running";
        static readonly int[] Sequence = {1,0,2,0,3};
        static int step;
        static bool awaitingRecovery;
        static double deadline;
        static Vector3 cameraStart;
        static Quaternion cameraRotation;
        static int[] previousHP;
        static int originalDefense;
        static int previousBurst;
        static float previousArmor;
        static bool sawGuard, sawUltimate, sawMotion, capturedFinisher;

        static ExtremeBattleValidation()
        {
            EditorApplication.update+=Tick;
            if(SessionState.GetBool("EXA.ValidateAfterReload",false))
            {
                SessionState.EraseBool("EXA.ValidateAfterReload");
                EditorApplication.delayCall+=Run;
            }
        }

        [MenuItem("Gundam/Combat/Validate Extreme Skills")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)return;
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save scene changes before the combat test.");
            EditorSceneManager.OpenScene(Scene);
            File.WriteAllText(Report,"Started combat test\n");
            SessionState.SetBool(Session,true);
            EditorApplication.EnterPlaymode();
        }

        static void Require(bool value,string description)
        {
            if(!value)throw new InvalidOperationException(description);
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying || !SessionState.GetBool(Session,false))return;
            try
            {
                if(deadline==0)deadline=EditorApplication.timeSinceStartup+180;
                Require(EditorApplication.timeSinceStartup<deadline,"Play Mode timed out");
                var scene=UnityEngine.Object.FindAnyObjectByType<CombatTestScene>();
                if(!scene || scene.Loading || scene.ActiveIndex<0)return;
                if(!scene.ActivePackage.extreme)
                {
                    int index=Array.FindIndex(scene.catalog.characters,c=>c.resourcePath=="CombatProfiles/Extreme/Profile");
                    Require(index>=0 && scene.SelectCharacter(index),"Unable to select Extreme in test catalog");
                    return;
                }
                var combat=scene.ActivePackage.extreme;
                if(combat.ReactionWindowOpen)combat.Defend(true);
                if(step==0 && previousHP==null && combat.Ready)
                {
                    Require(combat.icons.Length==4 && combat.icons.All(i=>i),"Missing skill icons");
                    Require(combat.Profile.skills.All(s=>s.animation),"Missing animation references");
                    Require(combat.Enemies.Length==3 && combat.Burst==2,"Invalid setup");
                    originalDefense=combat.Player.defense;
                    cameraStart=combat.View.transform.position;
                    cameraRotation=combat.View.transform.rotation;
                    var renderers=combat.Player.visual.GetComponentsInChildren<Renderer>();
                    var bounds=renderers[0].bounds;
                    foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    File.AppendAllText(Report,"Model bounds "+bounds+"\n");
                    Require(bounds.size.y>.5f && bounds.size.y<4,"Model scale out of combat range");
                    ScreenCapture.CaptureScreenshot("Temp/ExtremeBattleHUD.png");
                }
                if(awaitingRecovery)
                {
                    sawMotion |= combat.Player.visual.GetComponent<LobbyPreviewAnimation>().PlaybackTime>.02f;
                    if(combat.Cinematic && !sawUltimate && Vector3.Distance(cameraStart,combat.View.transform.position)>.12f)
                    {
                        sawUltimate=true;
                    }
                    if(combat.Cinematic && !capturedFinisher && combat.Player.visual.GetComponent<LobbyPreviewAnimation>().PlaybackTime >
                        combat.Profile.skills[3].animation.length*.78f)
                    {
                        capturedFinisher=true;
                        ScreenCapture.CaptureScreenshot("Temp/ExtremeBattleUltimate.png");
                    }
                    if(!combat.Ready && !scene.ActivePackage.Victory)
                    {
                        Require(!scene.ActivePackage.Defeat,"Player defeated during sequence");
                        if(Sequence[step]==1 && combat.Player.defense>originalDefense && combat.Player.Armor>=previousArmor)sawGuard=true;
                        return;
                    }
                    int index=Sequence[step];
                    int expected=Mathf.Min(5,previousBurst-combat.Profile.skills[index].burstCost+1+(index==0?1:0));
                    Require(combat.Burst==expected && sawMotion,"Burst or animation mismatch");
                    Require(Vector3.Distance(cameraStart,combat.View.transform.position)<.01f && Quaternion.Angle(cameraRotation,combat.View.transform.rotation)<.1f,"Camera restoration failed");
                    int hit=combat.Enemies.Where((e,i)=>e.Health<previousHP[i]).Count();
                    Require(index==1?sawGuard&&hit==0:index==0?hit==1:hit>=1,"Unexpected hit pattern for skill "+index);
                    if(index==0)Require(combat.MarkedTarget,"Pulse did not apply lock");
                    if(index>=2)Require(!combat.MarkedTarget,"Area skill left the lock active");
                    if(index==2)Require(hit==previousHP.Count(h=>h>0),"Crossfire missed a live opponent");
                    File.AppendAllText(Report,combat.Profile.skills[index].displayName+" | Burst "+previousBurst+" -> "+expected+" | targets damaged "+hit+"\n");
                    awaitingRecovery=false;
                    if(++step==Sequence.Length)
                    {
                        Require(sawUltimate,"Missing cinematic movement");
                        Finish("PASS");return;
                    }
                }
                if(!combat.Ready)return;
                previousHP=combat.Enemies.Select(e=>e.Health).ToArray();
                previousBurst=combat.Burst;
                previousArmor=combat.Player.Armor;
                if(step==0)Require(!combat.Cast(3),"Ultimate accepted at 2 Burst");
                Require(combat.Cast(Sequence[step]),"Cast rejected at step "+step);
                Require(combat.Cinematic==(Sequence[step]==3),"Unexpected cinema state");
                sawMotion=false;
                awaitingRecovery=true;
            }
            catch(Exception e){ Finish("FAIL "+e); }
        }

        static void Finish(string message)
        {
            File.AppendAllText(Report,message+"\n");
            SessionState.SetBool(Session,false);
            EditorApplication.ExitPlaymode();
            step=0;deadline=0;awaitingRecovery=false;previousHP=null;
            sawGuard=false;sawUltimate=false;sawMotion=false;capturedFinisher=false;
        }
    }
}
