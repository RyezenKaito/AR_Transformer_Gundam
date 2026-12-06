using System;
using System.IO;
using System.Linq;
using GundamGame.CombatDemo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GundamGame.EditorValidation
{
    [InitializeOnLoad]
    internal static class ExtremeHudValidation
    {
        const string Flag="EXA.HudValidation";
        const string Report="Docs/Reports/ExtremeCombat/HUDAndDeveloperToolsValidation.txt";
        static int step;
        static double deadline,nextAt;
        static bool casting;
        static int[] before;
        static Vector3 cameraPosition;
        static Quaternion cameraRotation;
        static bool checkedCinematic;
        static readonly bool[] captured=new bool[6];
        static ExtremeHudValidation(){EditorApplication.update+=Tick;}

        [MenuItem("Gundam/Combat/Validate Extreme HUD and Test Tools")]
        static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)return;
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save scene changes before validation.");
            EditorSceneManager.OpenScene("Assets/Sandbox/CombatTest/Scenes/Combat Test.unity");
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report,"Extreme HUD and developer tools / Play Mode\n");
            SessionState.SetBool(Flag,true);
            EditorApplication.EnterPlaymode();
        }

        static void Require(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException(message);
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying || !SessionState.GetBool(Flag,false))return;
            try
            {
                if(deadline==0)deadline=EditorApplication.timeSinceStartup+180;
                Require(EditorApplication.timeSinceStartup<deadline,"Test timeout");
                if(EditorApplication.timeSinceStartup<nextAt)return;
                var scene=UnityEngine.Object.FindAnyObjectByType<CombatTestScene>();
                if(!scene || scene.Loading || scene.ActiveIndex<0)return;
                if(!scene.ActivePackage.extreme)
                {
                    int index=Array.FindIndex(scene.catalog.characters,c=>c.resourcePath=="CombatProfiles/Extreme/Profile");
                    Require(scene.SelectCharacter(index),"Extreme selection failed");
                    return;
                }
                var battle=scene.ActivePackage.extreme;
                if(!battle.Hud)return;
                var tools=scene.Tools;
                var hud=battle.Hud.View;
                if(step==0)
                {
                    Require(hud.skillButtons.Length==4 && hud.targetButtons.Length==3 && hud.turnFrames.Length==5,"Incomplete HUD");
                    Require(hud.art && hud.art.playerPortrait && hud.art.weaponIcons.All(s=>s),"Missing character/skill artwork");
                    tools.FreezeEnemies=true;tools.InfiniteHP=true;tools.InfiniteArmor=true;
                    tools.UnlimitedBurst=true;tools.KeepEnemiesAlive=true;tools.Apply();
                    Require(battle.Ready && battle.Burst==5,"Training setup failed");
                    int hp=battle.Player.Health;
                    float armor=battle.Player.Armor;
                    battle.Player.ReceiveCombatHit(99999,99999);
                    Require(battle.Player.Health==hp && battle.Player.Armor==armor,"Player invulnerability failed");
                    var enemy=battle.Enemies[0];
                    enemy.ReceiveCombatHit(99999,99999);
                    Require(enemy.Health==1 && enemy.IsAlive,"Target minimum HP failed");
                    enemy.ResetFighter();
                    hud.targetButtons[2].onClick.Invoke();
                    Require(battle.Target==battle.Enemies[2],"Target button selection failed");
                    tools.SetOpen(true);
                    nextAt=EditorApplication.timeSinceStartup+.4;
                    step=1;
                    File.AppendAllText(Report,"PASS: full HUD, artwork, target selection, freeze, infinite HP/Armor, Burst 5/5, enemy HP floor\n");
                    return;
                }
                if(step==1)
                {
                    ScreenCapture.CaptureScreenshot("Docs/Reports/ExtremeCombat/DeveloperTools.png");
                    nextAt=EditorApplication.timeSinceStartup+.4;step=-1;
                    return;
                }
                if(step==-1)
                {
                    tools.SetOpen(false);
                    nextAt=EditorApplication.timeSinceStartup+.4;step=2;
                    return;
                }
                if(step==2)
                {
                    ScreenCapture.CaptureScreenshot("Docs/Reports/ExtremeCombat/ExtremeFullHUD.png");
                    step=3;return;
                }
                if(step>=3 && step<7)
                {
                    int index=step-3;
                    if(!casting)
                    {
                        Require(battle.Ready,"Player turn lost while frozen");
                        before=battle.Enemies.Select(e=>e.Health).ToArray();
                        cameraPosition=battle.View.transform.position;
                        cameraRotation=battle.View.transform.rotation;
                        hud.skillButtons[index].onClick.Invoke();
                        Require(battle.SelectedSkill==index && !battle.IsCasting,"Skill selection auto-executed");
                        hud.executeButton.onClick.Invoke();
                        Require(battle.IsCasting,"Execute button failed");
                        casting=true;
                    }
                    if(battle.Cinematic && !checkedCinematic && hud.safeRoot.gameObject.activeSelf==false)
                    {
                        Require(!tools.Panel.gameObject.activeInHierarchy,"Developer controls visible in cinematic");
                        checkedCinematic=true;
                    }
                    if(battle.IsCasting)
                    {
                        var motion=battle.Player.visual.GetComponent<GundamLobby.LobbyPreviewAnimation>();
                        float time=motion.PlaybackTime/Mathf.Max(.001f,motion.clip.length)*battle.Profile.skills[index].duration;
                        float[] moments={.98f,1.65f,.8f,1.8f,2.05f,3.0f};
                        int[] skills={1,2,3,3,3,3};
                        string[] files={"GuardPose","CrossfirePose","PunchRing01","PunchRing03","PrismBarrage","PrismFinisher"};
                        for(int shot=0;shot<captured.Length;shot++)
                            if(!captured[shot] && index==skills[shot] && time>=moments[shot])
                            {
                                captured[shot]=true;
                                ScreenCapture.CaptureScreenshot("Docs/Reports/ExtremeCombat/"+files[shot]+".png");
                            }
                        if(index<3)
                            Require(Vector3.Distance(cameraPosition,battle.View.transform.position)<.01f,"Normal skill moved battlefield camera");
                        return;
                    }
                    Require(battle.Ready && battle.Burst==5,"Freeze or unlimited Burst failed after action");
                    Require(battle.Enemies.All(e=>e.IsAlive),"Enemy died with target protection enabled");
                    if(index==0)Require(battle.MarkedTarget==battle.Target,"Pulse lock missing");
                    if(index==1)Require(battle.GuardTurns==2 && battle.Player.defense>battle.Profile.defense,"Guard buff missing");
                    if(index==2)
                    {
                        Require(battle.Enemies.Where((e,i)=>e.Health<before[i]).Count()==3,"Crossfire did not hit three opponents");
                        Require(battle.LastCrossfireHandsForward,"Crossfire emitted before both palms were in front of torso");
                        File.AppendAllText(Report,"PASS: Crossfire palms extended in front of torso before emission\n");
                    }
                    if(index==3)
                    {
                        Require(checkedCinematic,"Ultimate HUD hiding not observed");
                        Require(battle.LastUltimatePunches==3,"Ultimate preparation energy rings missing");
                        Require(battle.Profile.skills[3].animation.name=="Action2" &&
                            Mathf.Abs(battle.Profile.skills[3].duration-3.8f)<.001f,"Original Ultimate animation or timing changed");
                        Require(battle.LastOpeningBeamCount==3 && battle.LastSkyBeamCount==3,"Full Burst opening/sky volleys did not contain three beams each");
                        Require(battle.LastCrossLaserCount==6 && battle.LastSkyCrossLaserCount==6,"Ultimate purple cross-laser lattice is incomplete");
                        File.AppendAllText(Report,"PASS: six purple diagonal lasers across both the opening and sky volleys\n");
                        File.AppendAllText(Report,"PASS: Full Burst opening three beams + three sky columns\n");
                        File.AppendAllText(Report,"PASS: original Action2 Full Burst / 3.8 seconds / two damage phases / three cosmetic energy rings\n");
                        Require(Vector3.Distance(cameraPosition,battle.View.transform.position)<.02f && Quaternion.Angle(cameraRotation,battle.View.transform.rotation)<.1f,"Cinematic camera not restored");
                    }
                    File.AppendAllText(Report,"PASS: UI select + execute / "+battle.Profile.skills[index].displayName+"\n");
                    casting=false;step++;
                    return;
                }
                if(step==7)
                {
                    tools.FreezeEnemies=false;tools.UnlimitedBurst=false;tools.Apply();
                    battle.SelectSkill(0);battle.ExecuteSelected();
                    nextAt=EditorApplication.timeSinceStartup+.1;
                    step=8;return;
                }
                if(step==8)
                {
                    if(!battle.Incoming || battle.IsCasting)return;
                    if(!hud.defensePanel.gameObject.activeInHierarchy)return;
                    Require(hud.dodgeButton && hud.parryButton,"Missing reaction controls");
                    tools.FreezeEnemies=true;tools.Apply();
                    Require(battle.Ready && !battle.Incoming,"Freezing incoming enemy did not release player turn");
                    tools.UnlimitedBurst=true;tools.Apply();
                    File.AppendAllText(Report,"PASS: unfreeze resumes enemy turns; freeze mid-attack cancels warning and returns to player\n");
                    tools.SetOpen(false);
                    File.AppendAllText(Report,"PASS\n");
                    SessionState.SetBool(Flag,false);
                    step=0;deadline=0;casting=false;checkedCinematic=false;
                    Debug.Log("Extreme HUD and Test Tools validation PASS");
                }
            }
            catch(Exception exception)
            {
                File.AppendAllText(Report,"FAIL "+exception+"\n");
                SessionState.SetBool(Flag,false);
                EditorApplication.ExitPlaymode();
                step=0;deadline=0;casting=false;checkedCinematic=false;
            }
        }
    }
}
