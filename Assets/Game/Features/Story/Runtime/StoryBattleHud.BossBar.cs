using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GundamGame.Story.StoryHudUi;

namespace GundamGame.Story
{
    /// <summary>
    /// Centered top-of-screen boss vitals: emblem + name plate, segmented HP bar with a
    /// trailing damage ghost, and an armor bar that flips to a red "armor broken" state.
    /// </summary>
    public sealed partial class StoryBattleHud
    {
        static readonly Color BossRed=new(1f,.23f,.30f), BossRedDeep=new(.55f,.04f,.10f), BossGhost=new(1f,.78f,.34f,.92f),
            BossTrack=new(.07f,.035f,.05f,.96f), ArmorTrack=new(.035f,.075f,.11f,.96f);

        DemoFighter bossUnit;
        RectTransform bossBarRoot;
        MechaPlateGraphic bossPlate, bossEmblem;
        Image bossHpFill, bossHpGhost, bossHpShine, bossArmorFill, bossFlash;
        TMP_Text bossNameText, bossTagText, bossHpText, bossHpPercent, bossArmorText, bossArmorLabel;
        CanvasGroup bossGroup;
        float bossGhostRatio=1, bossFlashTime, lastBossHealth=-1, lastBossArmor=-1;
        bool lastArmorBroken;
        string bossTagVi, bossTagEn;
        GameLanguage bossBarLanguage=(GameLanguage)(-1);

        /// <summary>Shows the boss bar for <paramref name="boss"/>. Call after Bind.</summary>
        public void ShowBossBar(DemoFighter boss,Sprite portrait,string tagVi,string tagEn)
        {
            if(!boss || !safeRoot)return;
            bossUnit=boss;bossTagVi=tagVi;bossTagEn=tagEn;
            if(!bossBarRoot)BuildBossBar(portrait);
            if(overhead!=null)
                for(int i=0;i<overhead.Length;i++)
                    if(battle.Opponents[i]==boss)overhead[i].HideVitals=true;
            bossGhostRatio=Ratio(boss.Health,boss.maxHealth);
            lastBossHealth=lastBossArmor=-1;
            RefreshBossBar();
        }

        void BuildBossBar(Sprite portrait)
        {
            // 1920x1080 reference: ~840 px wide, centered, just under the top edge.
            bossBarRoot=Area(safeRoot,"Boss Vitals",.281f,.862f,.719f,.978f);
            bossGroup=bossBarRoot.gameObject.AddComponent<CanvasGroup>();
            bossGroup.interactable=false;bossGroup.blocksRaycasts=false;

            // The stage name plate sits top-right at the same height; tuck it under the BGM/Pause row.
            if(safeRoot.Find("Stage Identity") is RectTransform identity)
            {identity.anchorMin=new Vector2(.791f,.858f);identity.anchorMax=new Vector2(.978f,.910f);}

            bossPlate=Plate(bossBarRoot,"Boss Plate",.075f,.02f,1f,.98f,BossRed,14);
            bossPlate.top=new Color(.085f,.05f,.075f,.94f);
            bossPlate.bottom=new Color(.016f,.022f,.038f,.97f);
            bossFlash=Image(bossPlate.transform,"Hit Flash",.006f,.03f,.994f,.97f,new Color(1f,.35f,.35f,0));

            // Accent rails left and right of the name.
            Image(bossPlate.transform,"Top rail L",.035f,.935f,.30f,.955f,new Color(BossRed.r,BossRed.g,BossRed.b,.75f));
            Image(bossPlate.transform,"Top rail R",.70f,.935f,.965f,.955f,new Color(BossRed.r,BossRed.g,BossRed.b,.75f));

            // Emblem hexagon with portrait.
            // FitInParent sizes against the direct parent, so the emblem gets its own slot.
            var emblemSlot=Area(bossBarRoot,"Boss Emblem Slot",0f,0f,.15f,1f);
            var emblemArea=Area(emblemSlot,"Boss Emblem",0f,0f,1f,1f);
            var fit=emblemArea.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1f;
            Mark(emblemArea,"Emblem Halo",-.06f,-.06f,1.06f,1.06f,StoryHudGraphic.Mark.Hexagon,Color.clear,BossRed,3);
            var emblemCore=Mark(emblemArea,"Emblem Core",0,0,1,1,StoryHudGraphic.Mark.Hexagon,new Color(.10f,.03f,.05f,.97f),Line,2);
            var art=Art(emblemCore.transform,"Boss Portrait",.14f,.14f,.86f,.86f,portrait);
            if(!portrait)
                Text(emblemCore.transform,"Boss Glyph","BOSS",displayFont,.1f,.3f,.9f,.7f,24,BossRed,TextAlignmentOptions.Center,true);
            else art.color=new Color(1,1,1,.96f);

            // Name row.
            bossTagText=Text(bossPlate.transform,"Boss Tag","",displayFont,.11f,.705f,.52f,.905f,17,BossRed,bold:true);
            bossNameText=Text(bossPlate.transform,"Boss Name","",displayFont,.11f,.47f,.66f,.75f,32,White,bold:true);
            bossHpPercent=Text(bossPlate.transform,"Boss HP Percent","",displayFont,.66f,.47f,.965f,.75f,30,BossRed,
                TextAlignmentOptions.MidlineRight,true);

            // HP bar (segmented) with ghost trail.
            var hpTrack=Image(bossPlate.transform,"Boss HP Track",.11f,.255f,.965f,.445f,BossTrack);
            bossHpGhost=Image(hpTrack.transform,"Boss HP Ghost",0,0,1,1,BossGhost);
            bossHpFill=Image(hpTrack.transform,"Boss HP",0,0,1,1,BossRed);
            Image(bossHpFill.transform,"HP Under Shade",0,0,1,.42f,new Color(BossRedDeep.r,BossRedDeep.g,BossRedDeep.b,.55f));
            bossHpShine=Image(bossHpFill.transform,"HP Shine",0,.70f,1,.92f,new Color(1f,.75f,.75f,.32f));
            for(int i=1;i<10;i++)
            {
                float x=i/10f;
                Image(hpTrack.transform,"HP Tick "+i,x-.0012f,i==5?0:.38f,x+.0012f,1,new Color(.02f,.02f,.04f,i==5?.9f:.65f));
            }
            bossHpText=Text(hpTrack.transform,"Boss HP Amount","",displayFont,.015f,.02f,.985f,.98f,19,White,
                TextAlignmentOptions.MidlineRight,true);
            bossHpText.outlineColor=new Color32(10,6,12,230);bossHpText.outlineWidth=.22f;

            // Armor bar.
            bossArmorLabel=Text(bossPlate.transform,"Boss Armor Label","",displayFont,.11f,.06f,.215f,.235f,16,Cyan,bold:true);
            var armorTrack=Image(bossPlate.transform,"Boss Armor Track",.225f,.105f,.80f,.19f,ArmorTrack);
            bossArmorFill=Image(armorTrack.transform,"Boss Armor",0,0,1,1,Cyan);
            Image(bossArmorFill.transform,"Armor Shine",0,.55f,1,.95f,new Color(.85f,1f,1f,.28f));
            for(int i=1;i<5;i++)Image(armorTrack.transform,"Armor Tick "+i,i/5f-.0015f,0,i/5f+.0015f,1,new Color(.02f,.03f,.05f,.8f));
            bossArmorText=Text(bossPlate.transform,"Boss Armor Amount","",displayFont,.81f,.06f,.965f,.235f,17,Cyan,
                TextAlignmentOptions.MidlineRight,true);
        }

        static float Ratio(float value,float max) => Mathf.Clamp01(value/Mathf.Max(1f,max));

        void SetIfChanged(TMP_Text label,string value){if(label && label.text!=value)label.text=value;}

        void RefreshBossBar()
        {
            if(!bossBarRoot)return;
            if(!bossUnit){bossBarRoot.gameObject.SetActive(false);return;}
            bool vi=LocalizationManager.Language==GameLanguage.Vietnamese;
            if(bossBarLanguage!=LocalizationManager.Language)
            {
                bossBarLanguage=LocalizationManager.Language;
                SetIfChanged(bossTagText,vi?bossTagVi:bossTagEn);
                SetIfChanged(bossNameText,CleanBossName(bossUnit.displayName));
                lastBossArmor=-1;
            }

            float dt=battle!=null && battle.Paused?0:Time.unscaledDeltaTime;
            float hpRatio=Ratio(bossUnit.Health,bossUnit.maxHealth);
            if(lastBossHealth>=0 && bossUnit.Health<lastBossHealth)bossFlashTime=.32f;
            bossGhostRatio=hpRatio>=bossGhostRatio?hpRatio:Mathf.MoveTowards(bossGhostRatio,hpRatio,dt*(bossFlashTime>0?.05f:.42f));
            Fill(bossHpFill,hpRatio);
            Fill(bossHpGhost,bossGhostRatio);
            if(bossUnit.Health!=lastBossHealth)
            {
                lastBossHealth=bossUnit.Health;
                SetIfChanged(bossHpText,$"{bossUnit.Health:N0} / {bossUnit.maxHealth:N0}");
                SetIfChanged(bossHpPercent,$"{Mathf.CeilToInt(hpRatio*100f)}%");
            }

            bool broken=bossUnit.ArmorBroken || bossUnit.Armor<=0;
            if(!Mathf.Approximately(bossUnit.Armor,lastBossArmor) || broken!=lastArmorBroken)
            {
                lastBossArmor=bossUnit.Armor;lastArmorBroken=broken;
                Fill(bossArmorFill,Ratio(bossUnit.Armor,bossUnit.maxArmor));
                SetIfChanged(bossArmorLabel,broken?(vi?"GIÁP VỠ":"BROKEN"):(vi?"GIÁP":"ARMOR"));
                bossArmorLabel.color=broken?BossRed:Cyan;
                SetIfChanged(bossArmorText,$"{Mathf.CeilToInt(bossUnit.Armor):N0} / {bossUnit.maxArmor:N0}");
                bossArmorText.color=broken?BossRed:Cyan;
            }

            // Low HP pulse + hit flash.
            bool low=hpRatio<=.3f && bossUnit.IsAlive;
            float pulse=low?.5f+.5f*Mathf.Sin(Time.unscaledTime*7f):0;
            bossHpFill.color=Color.Lerp(BossRed,new Color(1f,.55f,.45f),pulse*.6f);
            bossPlate.TintEdge(Color.Lerp(BossRed,White,pulse*.35f+(bossFlashTime>0?.4f:0)));
            if(bossFlashTime>0)bossFlashTime=Mathf.Max(0,bossFlashTime-dt);
            var flash=bossFlash.color;flash.a=bossFlashTime/.32f*.22f;bossFlash.color=flash;
            if(bossHpShine)bossHpShine.enabled=hpRatio>.01f;

            float targetAlpha=bossUnit.IsAlive?1f:0f;
            bossGroup.alpha=Mathf.MoveTowards(bossGroup.alpha,targetAlpha,Time.unscaledDeltaTime*1.6f);
            bossBarRoot.gameObject.SetActive(bossGroup.alpha>.001f || bossUnit.IsAlive);
        }

        static string CleanBossName(string raw)
        {
            if(string.IsNullOrEmpty(raw))return "";
            return raw.Replace("[BOSS]","").Trim().ToUpperInvariant();
        }
    }
}
