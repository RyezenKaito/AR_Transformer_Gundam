using UnityEngine;
using UnityEngine.UI;
using TurnBasedBattle;

namespace GundamCampaign
{
    public sealed class CampaignBattleMenu : MonoBehaviour
    {
        Canvas canvas;
        GameObject result;
        Text heading,description,primaryText;
        Button primary;
        CampaignFlow flow;
        TurnBattleManager battle;
        Font font;
        RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
        Text Text(string name,Transform parent,string value,int size,Vector2 min,Vector2 max)
        {
            var t=Rect(name,parent,min,max).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.text=value;t.alignment=TextAnchor.MiddleCenter;t.color=Color.white;t.raycastTarget=false;return t;
        }
        Button Button(string name,Transform parent,string label,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action)
        {
            var r=Rect(name,parent,min,max);var image=r.gameObject.AddComponent<Image>();image.color=new Color(.06f,.15f,.18f,.98f);var b=r.gameObject.AddComponent<Button>();Text("Label",r,label,19,Vector2.zero,Vector2.one);b.onClick.AddListener(action);return b;
        }
        public void Build(CampaignFlow owner)
        {
            flow=owner;font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root=Rect("Campaign battle navigation",transform,Vector2.zero,Vector2.one);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=1500;root.gameObject.AddComponent<GraphicRaycaster>();var scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            Button("Return to lobby",root,"← SẢNH CHỜ",new Vector2(.585f,.919f),new Vector2(.718f,.984f),()=>flow.OpenLobby());
            Button("Return to region",root,"VỀ KHU VỰC",new Vector2(.73f,.919f),new Vector2(.872f,.984f),()=>flow.ReturnToMap());
            var panel=Rect("Campaign result",root,Vector2.zero,Vector2.one);result=panel.gameObject;var shade=result.AddComponent<Image>();shade.color=new Color(.006f,.02f,.035f,.88f);
            var card=Rect("Result card",panel,new Vector2(.29f,.28f),new Vector2(.71f,.72f));var backing=card.gameObject.AddComponent<Image>();backing.color=new Color(.018f,.055f,.07f,.99f);
            heading=Text("Result title",card,"",30,new Vector2(.05f,.72f),new Vector2(.95f,.93f));description=Text("Mission summary",card,"",19,new Vector2(.06f,.48f),new Vector2(.94f,.70f));
            primary=Button("Next or retry",card,"",new Vector2(.09f,.27f),new Vector2(.91f,.43f),Primary);primaryText=primary.GetComponentInChildren<Text>();
            Button("Result return to region",card,"VỀ BẢN ĐỒ KHU VỰC",new Vector2(.09f,.08f),new Vector2(.56f,.24f),()=>flow.ReturnToMap());
            Button("Result return to lobby",card,"← SẢNH CHỜ",new Vector2(.58f,.08f),new Vector2(.91f,.24f),()=>flow.OpenLobby());canvas.enabled=false;
        }
        void Primary()
        {
            if(flow.Busy||!battle||!CampaignSession.Active)return;
            if(battle.Phase==BattlePhase.Defeat)battle.Restart(CampaignSession.Mission.EnemyCount);
            else{var next=flow.Definition.Next(CampaignSession.Mission.id);if(next!=null)flow.Enter(next);}
        }
        void LateUpdate()
        {
            if(!canvas)return;canvas.enabled=CampaignSession.Active&&!flow.Busy;if(!canvas.enabled){battle=null;return;}
            if(!battle)battle=FindAnyObjectByType<TurnBattleManager>();if(!battle){result.SetActive(false);return;}
            bool ended=battle.Phase==BattlePhase.Victory||battle.Phase==BattlePhase.Defeat;result.SetActive(ended);if(!ended)return;
            bool won=battle.Phase==BattlePhase.Victory;var m=CampaignSession.Mission;var next=flow.Definition.Next(m.id);
            heading.text=won?"NHIỆM VỤ HOÀN THÀNH":"NHIỆM VỤ THẤT BẠI";heading.color=won?new Color(.4f,.95f,.72f):new Color(1,.72f,.35f);
            description.text=m.title+"\n"+flow.Progress.Count(flow.Definition)+" / 30 nhiệm vụ hoàn thành";
            primary.gameObject.SetActive(!won||next!=null);primaryText.text=won?"MÀN TIẾP THEO · "+next?.title:"THỬ LẠI";
            if(won&&next==null)description.text+="\nBẠN ĐÃ HOÀN THÀNH CHIẾN DỊCH";
        }
    }
}
