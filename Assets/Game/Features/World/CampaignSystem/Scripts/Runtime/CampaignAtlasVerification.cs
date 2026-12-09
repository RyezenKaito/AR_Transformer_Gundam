#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TurnBasedBattle;

namespace GundamCampaign
{
    public sealed class CampaignAtlasVerification : MonoBehaviour
    {
        CampaignFlow flow;
        CampaignProgress original;
        int checks;
        const string Review="D:/AR_Transformer_Gundam/Assets/CampaignSystem/Documentation/ReviewLandscape/";
        void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);checks++;}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);var routine=Run();
            while(true)
            {
                bool more;object step=null;
                try{more=routine.MoveNext();if(more)step=routine.Current;}
                catch(Exception e){Debug.LogError("CAMPAIGN_2D_TEST_FAILED: "+e);File.WriteAllText(Review+"AtlasPlayVerification.txt","FAIL\n"+e);Restore();Destroy(gameObject);yield break;}
                if(!more)break;yield return step;
            }
            File.WriteAllText(Review+"AtlasPlayVerification.txt","PASS · "+checks+" assertions\nLandscape aspect, full-window viewport, unobscured node raycasts, six region views, actual UI button events, mission marker UVs after zoom/pan, locked mission, volcano battle, victory, region return, world return.\nPlayer save not used.\n"+DateTime.Now.ToString("s"));
            Debug.Log("CAMPAIGN_2D_PLAY_TESTS_PASS: "+checks+" assertions");Restore();Destroy(gameObject);
        }
        void Click(Button button)
        {
            Check(button!=null,"Missing UI button");var e=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerClickHandler);
        }
        void CheckPresentation(CampaignAtlasMap map)
        {
            float sourceAspect=(float)map.CurrentArtwork.width/map.CurrentArtwork.height;
            Check(sourceAspect>1.7f&&sourceAspect<1.85f,"Expected desktop landscape art");
            Check(Mathf.Abs(sourceAspect-map.ContentRect.rect.width/map.ContentRect.rect.height)<.001f,"Artwork distorted");
            var root=map.GetComponentInChildren<Canvas>().GetComponent<RectTransform>();
            Check(map.ViewportRect.rect.width/root.rect.width>.98f,"Map viewport still narrow");
            foreach(var node in map.GetComponentsInChildren<CampaignAtlasMarker>())
            {
                Vector2 uv=node.region?flow.Definition.regions[node.index].worldUV:flow.Definition.missions[node.index].mapUV;
                var hits=new List<RaycastResult>();var pointer=new PointerEventData(EventSystem.current){position=map.ScreenPointForUV(uv)};EventSystem.current.RaycastAll(pointer,hits);
                Check(hits.Count>0 && hits[0].gameObject.GetComponentInParent<CampaignAtlasMarker>()==node,"UI covers node: "+node.name);
            }
        }
        IEnumerator Run()
        {
            flow=CampaignFlow.Ensure();var sandbox=new CampaignProgress(Path.GetFullPath("Temp/CampaignVerification/atlas-"+Guid.NewGuid().ToString("N")+".json"));original=flow.UseVerificationProgress(sandbox);
            var map=FindAnyObjectByType<CampaignAtlasMap>();Check(map!=null,"Atlas missing");map.ShowWorldImmediate();yield return null;
            Check(!map.IsRegionView,"Expected world view");Check(map.VisibleMarkerCount==6,"Expected six world pins");Check(map.CurrentArtwork==flow.Definition.worldArtwork,"Original image not used");
            CheckPresentation(map);
            Check(FindAnyObjectByType<CampaignMap>()==null,"Legacy diorama active");Check(FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length==0,"3D map renderers active");
            yield return new WaitForEndOfFrame();yield return null;ScreenCapture.CaptureScreenshot(Review+"World_2D.png");yield return new WaitForEndOfFrame();
            for(int r=0;r<6;r++)
            {
                var pin=Array.Find(map.GetComponentsInChildren<CampaignAtlasMarker>(),p=>p.region&&p.index==r);Click(pin.GetComponent<Button>());
                yield return null;float deadline=Time.realtimeSinceStartup+10;while(map.IsAnimating&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(map.SelectedRegion==r,"Wrong region image");Check(map.VisibleMarkerCount==5,"Expected only five mission markers");Check(map.CurrentArtwork==flow.Definition.regions[r].artwork,"Wrong region painting");
                CheckPresentation(map);
                var nodes=map.GetComponentsInChildren<CampaignAtlasMarker>();
                foreach(var node in nodes)
                {
                    var mission=flow.Definition.missions[node.index];var expected=map.ScreenPointForUV(mission.mapUV);var actual=RectTransformUtility.WorldToScreenPoint(null,node.transform.position);Check(Vector2.Distance(expected,actual)<1,"Marker UV mismatch");
                }
                map.ScrollAt(map.ScreenPointForUV(new Vector2(.5f,.5f)),3);map.StartDrag();map.Drag(new Vector2(30,-25));map.EndDrag();yield return null;
                foreach(var node in nodes){var expected=map.ScreenPointForUV(flow.Definition.missions[node.index].mapUV);Check(Vector2.Distance(expected,RectTransformUtility.WorldToScreenPoint(null,node.transform.position))<1,"Marker drift after pan/zoom");}
                map.Fit();yield return new WaitForSecondsRealtime(.2f);ScreenCapture.CaptureScreenshot(Review+flow.Definition.regions[r].id+"_2D.png");yield return new WaitForEndOfFrame();
                // All but city-01 are locked in this fresh sandbox. Clicking a locked node must stay on the image.
                var locked=Array.Find(nodes,p=>!flow.Progress.Unlocked(flow.Definition.missions[p.index]));if(locked){Click(locked.GetComponent<Button>());Check(!flow.Busy&&!CampaignSession.Active,"Locked mission launched");}
                var back=Array.Find(map.GetComponentsInChildren<Button>(),b=>b.name=="Back to world");Click(back);yield return null;while(map.IsAnimating)yield return null;Check(!map.IsRegionView,"Back did not restore world");yield return null;
            }
            for(int i=0;i<20;i++)sandbox.Complete(flow.Definition.missions[i]);
            map.OpenRegion(4);yield return null;while(map.IsAnimating)yield return null;yield return null;
            var first=Array.Find(map.GetComponentsInChildren<CampaignAtlasMarker>(),p=>p.index==20);Click(first.GetComponent<Button>());yield return null;
            float limit=Time.realtimeSinceStartup+90;while(flow.Busy&&Time.realtimeSinceStartup<limit)yield return null;
            Check(!flow.Busy,"Battle loading timeout");var battle=FindAnyObjectByType<TurnBattleManager>();Check(battle!=null,"Battle missing");Check(CampaignSession.Mission.id=="volcano-01","Wrong mission launched");Check(battle.initialEnemies==1,"Wrong roster");
            battle.manualSimulation=true;battle.Select(BattleActionKind.Guard);Check(battle.Confirm(),"Could not run combat action");foreach(var enemy in battle.enemies)if(enemy.gameObject.activeSelf)enemy.Damage(enemy.maxHP+1);battle.AdvanceForTest(battle.Current.duration+.1f);
            Check(battle.Phase==BattlePhase.Victory,"Victory did not finish");Check(sandbox.Completed("volcano-01"),"Win not saved");yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Review+"Volcano_Victory.png");yield return new WaitForEndOfFrame();
            var returnButton=Array.Find(flow.GetComponentsInChildren<Button>(),b=>b.name=="Result return to region");Click(returnButton);yield return null;while(flow.Busy)yield return null;map=FindAnyObjectByType<CampaignAtlasMap>();Check(map!=null&&map.SelectedRegion==4,"Battle return lost region");Check(sandbox.Unlocked(flow.Definition.Find("volcano-02")),"Next mission not opened");
            Check(FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"Duplicate EventSystems");Check(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length==1,"Duplicate audio");
            yield return null;ScreenCapture.CaptureScreenshot(Review+"Volcano_Completed.png");yield return new WaitForEndOfFrame();
            Restore();map.ShowWorldImmediate();yield return null;ScreenCapture.CaptureScreenshot(Review+"World_2D.png");
        }
        void Restore(){if(original!=null&&flow){flow.UseVerificationProgress(original);original=null;}}
        void OnDestroy(){Restore();}
    }
}
#endif
