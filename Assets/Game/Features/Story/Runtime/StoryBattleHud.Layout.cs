using System;
using GundamGame.CombatDemo;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GundamGame.Story.StoryHudUi;

namespace GundamGame.Story
{
    public sealed partial class StoryBattleHud
    {
        readonly TimelineCard[] timeline=new TimelineCard[5];
        readonly SkillCard[] skills=new SkillCard[4];
        readonly MechaPlateGraphic[] burstCells=new MechaPlateGraphic[CharacterCombatProfile.MaximumBurst];
        readonly Color[] skillColors={Cyan,new(.57f,.76f,1),new(.77f,.54f,1),Amber};
        RectTransform skillsPanel;
        MechaPlateGraphic burstFrame, advisorStrip, advisorShowPill;
        Image advisorAccentBar;
        TMP_Text turnLabel, healthText, armorText, burstText, burstReadyText, fullLabel, previewText, inputHint;
        TMP_Text advisorHeaderText, advisorReasonText, advisorWinText, musicToggleText, advisorHideText, advisorShowText;
        MechaPlateGraphic musicTogglePlate;
        Image healthFill, armorFill;
        StoryHudGraphic fullBurstHalo;
        float glow;

        static string LocalizeEnemyDisplay(string raw)
        {
            if(string.IsNullOrEmpty(raw))return "";
            string s=raw.ToUpperInvariant();
            if(s.Contains("[ELITE]"))s=s.Replace("[ELITE]",GundamGame.Loc.Get("enemy.elite"));
            if(s.Contains("RANGED"))s=s.Replace("RANGED",GundamGame.Loc.Get("enemy.ranged"));
            if(s.Contains("MELEE"))s=s.Replace("MELEE",GundamGame.Loc.Get("enemy.melee"));
            return s.ToUpperInvariant();
        }

        static string L(string key)=>GundamGame.Loc.Get(key);
        static string LF(string key,params object[] args)=>GundamGame.Loc.Format(key,args);
        string SkillTitle(int slot)=>GundamGame.Loc.Text(battle.SkillName(slot)).ToUpperInvariant();

        // Labels below are written in the active language by this HUD. Marking them keeps the
        // automatic translator from rewriting them a frame later (the EN/VI flicker).
        static TMP_Text Owned(TMP_Text label){GundamGame.CodeLocalizedText.Mark(label);return label;}

        void RefreshLocalizedStaticLabels()
        {
            if(stageNameLabel)stageNameLabel.text=stage.stageId+" // "+GundamGame.Loc.Text(stage.locationName).ToUpperInvariant();
            if(pauseTextLabel)pauseTextLabel.text=GundamGame.Loc.Get("legacy.label295");
            if(armorTitleLabel)armorTitleLabel.text=GundamGame.Loc.Get("legacy.label106");
            if(burstReadyText)burstReadyText.text=GundamGame.Loc.Get("text.641534bf0454");
            if(fullBurstTitleLabel)fullBurstTitleLabel.text=GundamGame.Loc.Get("text.32da951b9b2c");
            for(int i=0;i<3;i++)if(skillScopeLabels[i])skillScopeLabels[i].text=battle.SkillScope(i);
            for(int i=0;i<3;i++)if(skills[i].Name)skills[i].Name.text=GundamGame.Loc.Text(battle.SkillName(i)).ToUpperInvariant();
        }

        RectTransform timelinePanel;
        TMP_Text stageNameLabel,pauseTextLabel,armorTitleLabel,fullBurstTitleLabel;
        readonly TMP_Text[] skillScopeLabels=new TMP_Text[3];

        void BuildTimeline()
        {
            var panel=Area(safeRoot,"Action Order",.022f,.518f,.176f,.972f);
            timelinePanel=panel;
            Image(panel,"Timeline guide",.026f,.025f,.033f,.881f,new Color(.28f,.59f,.72f,.52f));
            turnLabel=Owned(Text(panel,"Turn Phase","",displayFont,.043f,.914f,.985f,1,32,Cyan,bold:true));
            for(int i=0;i<timeline.Length;i++)
            {
                float top=.888f-.17f*i;
                var plate=Plate(panel,i==0?"Current Turn Card":$"Upcoming Turn {i+1:00}",.072f,top-.143f,.934f,top,Line,11);
                var number=Text(plate.transform,"Order Position",i==0?"NOW":$"{i+1:00}",displayFont,
                    .058f,.11f,.245f,.91f,24,Muted,bold:true);
                var portrait=Art(plate.transform,"Actor portrait",.255f,.05f,.493f,.95f,null);
                var name=Text(plate.transform,"Actor call sign","",displayFont,.505f,.08f,.942f,.92f,21,White,bold:true);
                var arrow=Mark(plate.transform,"Current Turn Arrow",-.126f,.31f,-.024f,.69f,
                    StoryHudGraphic.Mark.Arrow,Cyan,Color.clear);
                arrow.gameObject.SetActive(i==0);
                timeline[i]=new TimelineCard(plate,number,portrait,name,arrow);
            }
            if(GundamLobby.SortieSession.IsPvP || GundamLobby.SortieSession.IsChallenge)
                panel.gameObject.SetActive(false);
        }

        void BuildStageIdentity()
        {
            var operation=Plate(safeRoot,"Stage Identity",.622f,.919f,.782f,.973f,Line,12);
            Text(operation.transform,"Stage Name",stage.stageId+" // "+stage.locationName.ToUpperInvariant(),displayFont,
                .07f,.05f,.94f,.95f,23,White,TextAlignmentOptions.Center,true);
            musicTogglePlate=Plate(safeRoot,"BGM Toggle",.791f,.919f,.888f,.973f,Cyan,12);
            Button(musicTogglePlate,GundamLobby.GundamBgmManager.ToggleMute);
            musicToggleText=Owned(Text(musicTogglePlate.transform,"BGM Text","",displayFont,.06f,.05f,.94f,.95f,21,Cyan,TextAlignmentOptions.Center,true));
            RefreshMusicToggleLabel();
            var button=Plate(safeRoot,"PAUSE",.897f,.919f,.978f,.973f,Cyan,12);
            Button(button,()=>pause?.Invoke());
            pauseTextLabel=Owned(Text(button.transform,"Pause Text",L("hud.pause"),displayFont,.06f,.05f,.94f,.95f,24,Cyan,TextAlignmentOptions.Center,true));
        }

        void RefreshMusicToggleLabel()
        {
            if(!musicToggleText)return;
            bool muted=GundamLobby.GundamBgmManager.IsMuted;
            musicToggleText.text=muted?L("hud.music_off"):L("hud.music_on");
            musicToggleText.color=muted?Muted:Cyan;
            if(musicTogglePlate)musicTogglePlate.TintEdge(muted?Line:Cyan);
        }

        void BuildTelemetry(CharacterCombatProfile profile)
        {
            var panel=Plate(safeRoot,"Cockpit Telemetry",.023f,.036f,.388f,.265f,Line,25);
            panel.rectTransform.localEulerAngles=new Vector3(0,0,-1.4f);
            panel.raycastTarget=true;
            Image(panel.transform,"Telemetry accent",.026f,.890f,.040f,.957f,Cyan);
            var portrait=Plate(panel.transform,"Pilot portrait plate",.037f,.272f,.265f,.908f,Line,18);
            Art(portrait.transform,"Player portrait",.045f,.02f,.955f,.98f,battle.Art?battle.Art.playerPortrait:null);
            Text(panel.transform,"Gundam name",profile.displayName.ToUpperInvariant(),displayFont,
                .297f,.704f,.843f,.945f,40,White,bold:true);
            string badge=profile.gradeBadge;
            int start=string.IsNullOrEmpty(badge)?-1:badge.LastIndexOf('[');
            if(start>=0)
            {
                var grade=Plate(panel.transform,"Gundam Grade",.846f,.785f,.958f,.928f,Cyan,7);
                Text(grade.transform,"Grade",badge.Substring(start),displayFont,.06f,.04f,.94f,.96f,24,Cyan,
                    TextAlignmentOptions.Center,true);
            }
            Text(panel.transform,"HP Label","HP",displayFont,.298f,.591f,.435f,.723f,23,Green,bold:true);
            healthText=Text(panel.transform,"Player HP amount","",displayFont,.460f,.591f,.956f,.725f,26,White,
                TextAlignmentOptions.MidlineRight,true);
            healthFill=Meter(panel.transform,"Player HP",.298f,.548f,.958f,.589f,Green);
            armorText=Owned(Text(panel.transform,"Player Armor amount","",displayFont,.460f,.353f,.956f,.482f,25,Cyan,
                TextAlignmentOptions.MidlineRight,true));
            Text(panel.transform,"Armor Label","ARMOR",displayFont,.298f,.353f,.454f,.482f,22,Cyan,bold:true);
            armorFill=Meter(panel.transform,"Player Armor",.298f,.310f,.958f,.350f,Cyan);

            burstFrame=Plate(panel.transform,"Burst Frame",.037f,.055f,.961f,.235f,Line,11);
            Text(burstFrame.transform,"Burst Label","BURST",displayFont,.044f,.10f,.195f,.90f,25,Amber,bold:true);
            for(int i=0;i<burstCells.Length;i++)
            {
                float x=.198f+i*.101f;
                burstCells[i]=Plate(burstFrame.transform,"Burst Cell "+(i+1),x,.179f,x+.090f,.819f,Line,8);
            }
            burstText=Text(burstFrame.transform,"Burst amount","",displayFont,.718f,.075f,.968f,.925f,25,Amber,
                TextAlignmentOptions.MidlineRight,true);
            burstReadyText=Text(panel.transform,"Full Burst Ready","FULL BURST READY",displayFont,
                .361f,.240f,.954f,.305f,18,Amber,TextAlignmentOptions.MidlineRight,true);
        }

        void BuildSkills()
        {
            skillsPanel=Area(safeRoot,"Direct Cast Skills",.426f,.037f,.982f,.302f);
            var preview=Plate(skillsPanel,"Selected Skill Preview",.004f,.752f,.812f,.993f,Line,10);
            preview.raycastTarget=true;
            previewText=Owned(Text(preview.transform,"Damage and Burst Preview","",displayFont,.034f,.46f,.969f,.93f,26,White,bold:true));
            inputHint=Owned(Text(preview.transform,"Cast Input Hint","",bodyFont,.035f,.085f,.968f,.447f,20,Muted));
            for(int i=0;i<3;i++)
            {
                int slot=i;
                float x=.004f+i*.268f;
                var plate=Plate(skillsPanel,"Skill "+(i+1),x,0,x+.255f,.708f,Line,16);
                Button(plate,()=>SelectSkill(slot,true));
                Image(plate.transform,"Skill accent",.035f,.929f,.306f,.960f,skillColors[i]);
                var artwork=Art(plate.transform,"Skill icon",.07f,.285f,.930f,.905f,GetSkillIcon(i));
                var tag=Plate(plate.transform,"Burst Cost Tile",.78f,.71f,.957f,.932f,skillColors[i],6);
                Text(tag.transform,"Skill Burst cost",battle.Cost(i).ToString(),displayFont,.04f,.02f,.96f,.98f,29,skillColors[i],
                    TextAlignmentOptions.Center,true);
                var name=Text(plate.transform,"Skill name",GundamGame.Loc.Text(battle.SkillName(i)).ToUpperInvariant(),displayFont,
                    .067f,.12f,.946f,.345f,26,White,bold:true);
                Text(plate.transform,"Skill description",battle.SkillScope(i),displayFont,.068f,.033f,.938f,.146f,16,Muted,bold:true);
                var aiBadge=Plate(plate.transform,"AI Skill Badge",.035f,.735f,.758f,.928f,Amber,6);
                aiBadge.top=new Color(.20f,.14f,.03f,.95f);
                aiBadge.bottom=new Color(.05f,.08f,.13f,.97f);
                var aiBadgeText=Owned(Text(aiBadge.transform,"AI Badge Label","",displayFont,
                    .06f,.04f,.94f,.96f,16,Amber,TextAlignmentOptions.Center,true));
                aiBadge.gameObject.SetActive(false);
                skills[i]=new SkillCard(plate,artwork,name,aiBadge,aiBadgeText);
            }

            var ultimateArea=Area(skillsPanel,"Full Burst Slot",.816f,0,1,.965f);
            var iconFrame=Area(ultimateArea,"Full Burst Hexagon Sizing",0,.135f,1,.985f);
            var aspect=iconFrame.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;aspect.aspectRatio=1.08f;
            fullBurstHalo=Mark(iconFrame,"Full Burst Halo",-.045f,-.045f,1.045f,1.045f,
                StoryHudGraphic.Mark.Hexagon,Color.clear,Amber,6);
            var full=Mark(iconFrame,"Full Burst Skill",0,0,1,1,StoryHudGraphic.Mark.Hexagon,Ink,Line,3);
            Button(full,()=>SelectSkill(3,true));
            var fullPicture=Art(full.transform,"Full Burst Icon",.15f,.19f,.85f,.83f,GetSkillIcon(3));
            var fullTitle=Text(full.transform,"Full Burst Title","FULL BURST",displayFont,.095f,.120f,.905f,.336f,23,Amber,
                TextAlignmentOptions.Center,true);
            fullBurstTitleLabel=fullTitle;
            fullBurstTitleLabel.enableAutoSizing=true;fullBurstTitleLabel.fontSizeMin=12;fullBurstTitleLabel.fontSizeMax=20;
            Text(full.transform,"Full Burst Cost",battle.Cost(3).ToString(),displayFont,.39f,.745f,.62f,.952f,29,Amber,
                TextAlignmentOptions.Center,true);
            var statusPlate=Plate(ultimateArea,"Ultimate Status Plate",-.055f,0,1.055f,.122f,Line,6);
            fullLabel=Owned(Text(statusPlate.transform,"Ultimate Status","",displayFont,.04f,.06f,.96f,.94f,17,Amber,
                TextAlignmentOptions.Center,true));
            var ultAiBadge=Plate(ultimateArea,"AI Ultimate Badge",-.02f,.93f,1.02f,1.09f,Amber,6);
            ultAiBadge.top=new Color(.22f,.14f,.03f,.95f);
            ultAiBadge.bottom=new Color(.06f,.08f,.13f,.97f);
            var ultAiBadgeText=Owned(Text(ultAiBadge.transform,"AI Ult Badge Label","",displayFont,
                .05f,.04f,.95f,.96f,16,Amber,TextAlignmentOptions.Center,true));
            ultAiBadge.gameObject.SetActive(false);
            skills[3]=new SkillCard(full,fullPicture,fullTitle,ultAiBadge,ultAiBadgeText);
        }

        void BuildAdvisor()
        {
            advisorStrip=Plate(safeRoot,"Deep Skill Advisor Strip",.426f,.312f,.982f,.394f,Cyan,12);
            advisorStrip.top=new Color(.045f,.102f,.155f,.94f);
            advisorStrip.bottom=new Color(.016f,.034f,.058f,.96f);
            Button(advisorStrip,ApplyAdvisorSelection);
            advisorAccentBar=Image(advisorStrip.transform,"Advisor Accent",.006f,.12f,.013f,.88f,Amber);
            advisorHeaderText=Owned(Text(advisorStrip.transform,"Advisor Header","",displayFont,
                .022f,.50f,.705f,.95f,22,White,bold:true));
            advisorWinText=Owned(Text(advisorStrip.transform,"Advisor WinProb","",displayFont,
                .708f,.50f,.842f,.95f,20,Green,TextAlignmentOptions.MidlineRight,true));
            advisorReasonText=Owned(Text(advisorStrip.transform,"Advisor Reason","",bodyFont,
                .022f,.07f,.842f,.49f,18,Muted));

            var hideBtn=Plate(advisorStrip.transform,"Advisor Hide Button",.854f,.18f,.986f,.82f,Line,8);
            hideBtn.top=new Color(.09f,.16f,.22f,.94f);
            hideBtn.bottom=new Color(.03f,.06f,.10f,.96f);
            Button(hideBtn,()=>TurnBasedBattle.AI.BossSkillAdvisorController.Active?.ToggleAdvisorVisible());
            advisorHideText=Owned(Text(hideBtn.transform,"Advisor Hide Text",L("hud.advisor_hide"),displayFont,
                .05f,.05f,.95f,.95f,17,Cyan,TextAlignmentOptions.Center,true));
            advisorStrip.gameObject.SetActive(false);

            advisorShowPill=Plate(safeRoot,"Advisor Toggle Pill",.842f,.312f,.982f,.354f,Line,8);
            advisorShowPill.top=new Color(.05f,.11f,.16f,.88f);
            advisorShowPill.bottom=new Color(.02f,.04f,.07f,.92f);
            Button(advisorShowPill,()=>TurnBasedBattle.AI.BossSkillAdvisorController.Active?.ToggleAdvisorVisible());
            advisorShowText=Owned(Text(advisorShowPill.transform,"Advisor Show Text",L("hud.advisor_show"),displayFont,
                .06f,.05f,.94f,.95f,17,Cyan,TextAlignmentOptions.Center,true));
            advisorShowPill.gameObject.SetActive(false);
        }

        void ApplyAdvisorSelection()
        {
            if(!battle.PlayerTurn || currentAdvice==null)return;
            int tIdx=currentAdvice.recommendedTargetIndex;
            if(tIdx>=0 && tIdx<battle.Opponents.Length && battle.Opponents[tIdx] && battle.Opponents[tIdx].IsAlive)
                battle.SelectTarget(tIdx);
            int sIdx=currentAdvice.recommendedSkillIndex;
            if(sIdx>=0 && sIdx<skills.Length)
                SelectSkill(sIdx,false);
        }

        void UpdateAdvisorVisibility(bool fieldActive)
        {
            bool hasCtrl=TurnBasedBattle.AI.BossSkillAdvisorController.Active!=null;
            bool showStrip=fieldActive && advisorShown && currentAdvice!=null;
            if(advisorStrip)advisorStrip.gameObject.SetActive(showStrip);
            if(advisorShowPill)advisorShowPill.gameObject.SetActive(fieldActive && hasCtrl && !showStrip);
        }

        void RefreshAdvisorUi()
        {
            if(!advisorStrip || currentAdvice==null)return;
            int sIdx=Mathf.Clamp(currentAdvice.recommendedSkillIndex,0,3);
            int pct=Mathf.RoundToInt(Mathf.Clamp01(currentAdvice.skillProbabilities[sIdx])*100f);
            int winPct=Mathf.RoundToInt(Mathf.Clamp01(currentAdvice.winProbability)*100f);
            string tag=L("hud.advisor_tag_ai");
            advisorHeaderText.text=LF("hud.advisor_header",tag,SkillTitle(sIdx),sIdx+1,pct);
            advisorWinText.text=LF("hud.advisor_win",winPct);
            advisorWinText.color=winPct>=60?Green:(winPct>=40?Amber:Red);

            // The advisor model emits Vietnamese reasons; show them in the active language.
            string reason=GundamGame.Loc.Text(string.IsNullOrEmpty(currentAdvice.reasonHeadline)?currentAdvice.reasonDetail:currentAdvice.reasonHeadline);
            if(currentAdvice.isCloseDecision && currentAdvice.secondSkillIndex>=0 && currentAdvice.secondSkillIndex<4)
            {
                int s2=currentAdvice.secondSkillIndex;
                int pct2=Mathf.RoundToInt(Mathf.Clamp01(currentAdvice.skillProbabilities[s2])*100f);
                reason+=LF("hud.advisor_alt",GundamGame.Loc.Text(battle.SkillName(s2)),s2+1,pct2);
            }
            else if(currentAdvice.recommendedTargetIndex>=0 && currentAdvice.recommendedTargetIndex<battle.Opponents.Length)
            {
                int living=0;
                for(int i=0;i<battle.Opponents.Length;i++)
                    if(battle.Opponents[i] && battle.Opponents[i].IsAlive)living++;
                if(living>=2 && battle.Opponents[currentAdvice.recommendedTargetIndex])
                    reason+=LF("hud.advisor_target",LocalizeEnemyDisplay(battle.Opponents[currentAdvice.recommendedTargetIndex].displayName));
            }
            advisorReasonText.text=reason;
            Color accent=currentAdvice.isCloseDecision?Cyan:Amber;
            advisorAccentBar.color=accent;
            advisorStrip.TintEdge(accent);
        }

        Sprite GetSkillIcon(int slot)
        {
            var art=battle.Art;
            return art&&art.weaponIcons!=null&&slot<art.weaponIcons.Length?art.weaponIcons[slot]:null;
        }

        void RefreshTimeline()
        {
            battle.PreviewTurns(order);
            var actor=battle.Actor;
            bool own=actor==battle.Player;
            Color accent=own?Cyan:RedOrange;
            turnLabel.text=L(actor ? own ? battle.PlayerTurn ? "legacy.label290" : "legacy.label291" : "legacy.label292" : "legacy.label293");
            turnLabel.color=actor?accent:Muted;
            for(int i=0;i<timeline.Length;i++)
            {
                var card=timeline[i];
                var fighter=i<order.Count?order[i]:null;
                card.Plate.gameObject.SetActive(fighter);
                if(!fighter)continue;
                var portrait=fighter==battle.Player?battle.Art?battle.Art.playerPortrait:null:EnemyPortrait(fighter);
                card.Portrait.enabled=portrait;
                card.Portrait.sprite=portrait;
                card.Name.text=fighter==battle.Player?battle.CallSign:
                    LocalizeEnemyDisplay(fighter.displayName.Replace("RX-78-2 ",""));
                card.Number.color=i==0?accent:Muted;
                card.Plate.TintEdge(i==0?accent:Line);
                card.Plate.edgeWidth=i==0?3.5f:1.5f;
                card.Arrow.color=accent;
            }
        }

        Sprite EnemyPortrait(DemoFighter fighter)
        {
            int index=Array.IndexOf(battle.Opponents,fighter);
            return index>=0?stage.opponents[index].portrait:null;
        }

        void RefreshTelemetry()
        {
            var player=battle.Player;
            healthText.text=$"{player.Health} / {player.maxHealth}";
            armorText.text=player.ArmorBroken?LF("text.71b6bbeea9d7",player.maxArmor):
                $"{Mathf.CeilToInt(player.Armor)} / {player.maxArmor}";
            armorText.color=player.ArmorBroken?Red:Cyan;
            Fill(healthFill,player.Health/(float)Mathf.Max(1,player.maxHealth));
            Fill(armorFill,player.Armor/Mathf.Max(1,player.maxArmor));
            var armorTrack=armorFill.transform.parent.GetComponent<UnityEngine.UI.Image>();
            armorTrack.color=player.ArmorBroken?new Color(.48f,.086f,.112f):new Color(.11f,.19f,.25f);
            burstText.text=$"{battle.Burst} / {burstCells.Length}";
            for(int i=0;i<burstCells.Length;i++)
            {
                bool charged=i<battle.Burst;
                var cell=burstCells[i];
                cell.top=charged?new Color(1,.83f,.37f):new Color(.108f,.170f,.202f);
                cell.bottom=charged?new Color(.88f,.39f,.08f):Ink;
                cell.TintEdge(charged?Amber:Line);
                cell.SetVerticesDirty();
            }
        }

        void RefreshBurstGlow()
        {
            bool full=battle.Burst==burstCells.Length;
            glow=.5f+.5f*Mathf.Sin(Time.unscaledTime*7.1f);
            burstFrame.TintEdge(full?Color.Lerp(Amber,White,glow*.62f):Line);
            burstReadyText.gameObject.SetActive(full);
            fullBurstHalo.SetEdge(full?new Color(Amber.r,Amber.g,Amber.b,.28f+.56f*glow):Color.clear);

            if(battle.PlayerTurn && advisorShown && currentAdvice!=null)
            {
                int rec=currentAdvice.recommendedSkillIndex;
                if(rec>=0 && rec<skills.Length && battle.Burst>=battle.Cost(rec))
                {
                    Color pulse=Color.Lerp(Amber,Cyan,glow*.55f);
                    if(skills[rec].Surface is MechaPlateGraphic p)p.TintEdge(pulse);
                    else if(skills[rec].Surface is StoryHudGraphic h)h.SetEdge(pulse);
                    if(skills[rec].AiBadge)skills[rec].AiBadge.TintEdge(pulse);
                }
                if(advisorStrip)advisorStrip.TintEdge(Color.Lerp(currentAdvice.isCloseDecision?Cyan:Amber,White,glow*.25f));
            }
        }

        void RefreshSkills()
        {
            int aiRec=(advisorShown && currentAdvice!=null)?currentAdvice.recommendedSkillIndex:-1;
            for(int i=0;i<skills.Length;i++)
            {
                var skill=skills[i];
                bool enough=battle.Burst>=battle.Cost(i);
                bool isAiRec=i==aiRec && enough;
                float opacity=enough?1:.47f;
                skill.Art.color=new Color(1,1,1,opacity);
                skill.Name.color=enough?White:Muted;
                Color edge=i==selectedSkill?skillColors[i]:(isAiRec?Amber:(i==3&&enough?skillColors[i]:Line));
                if(skill.Surface is MechaPlateGraphic plate)plate.TintEdge(edge);
                else if(skill.Surface is StoryHudGraphic hex)
                {
                    hex.SetEdge(edge);hex.color=enough?new Color(.27f,.15f,.045f):Ink;
                }
                if(skill.AiBadge)
                {
                    skill.AiBadge.gameObject.SetActive(isAiRec);
                    if(isAiRec && currentAdvice!=null)
                    {
                        int pct=Mathf.RoundToInt(Mathf.Clamp01(currentAdvice.skillProbabilities[i])*100f);
                        skill.AiBadgeText.text=LF(currentAdvice.isCloseDecision?"hud.ai_badge_close":"hud.ai_badge_strong",pct);
                        skill.AiBadgeText.color=currentAdvice.isCloseDecision?Cyan:Amber;
                    }
                }
            }
            bool full=battle.Burst>=battle.Cost(3);
            fullLabel.text=full?L("text.641534bf0454"):LF("text.0b5e291b7392",battle.Cost(3)-battle.Burst);
            fullLabel.color=full?Amber:Muted;
            if(selectedSkill<0)
            {
                previewText.text=battle.Target?LF("text.e724ba5796f9",LocalizeEnemyDisplay(battle.Target.displayName)):L("text.74dce1a854aa");
                inputHint.text=L("text.fbd3171130c7");
                return;
            }
            int cost=battle.Cost(selectedSkill);
            string direction=LF("hud.burst_delta",battle.Burst,battle.BurstAfterTurn(selectedSkill));
            if(cost>battle.Burst)
            {
                previewText.text=LF("text.5ff6d2b26b52",SkillTitle(selectedSkill),cost-battle.Burst);
                inputHint.text=L("text.aad386362a5e");
                return;
            }
            string forecast=DamageReadout(selectedSkill);
            previewText.text=$"{forecast}   |   {direction}";
            inputHint.text=LF("hud.tap_again",SkillTitle(selectedSkill));
        }

        string DamageReadout(int slot)
        {
            if(battle.IsBuff(slot))return L("text.273dec25807f");
            if(battle.IsArea(slot))
            {
                int total=0;
                foreach(var enemy in battle.Opponents)
                    if(enemy.IsAlive)total+=battle.EstimateHealthDamage(slot,enemy);
                return LF("hud.aoe_total",total);
            }
            string estimate=GundamGame.Loc.Format("battle.est_hp", battle.EstimateHealthDamage(slot,battle.Target));
            if(slot==3&&battle.Target&&battle.Target.ChallengeBoss&&!battle.Target.ChallengeBoss.ClashOnLethal&&battle.Target.Health<battle.Target.maxHealth*.5f)estimate=GundamGame.Loc.Get("battle.exec_ready");
            if(slot==3 && battle.Target && battle.Target.StoryBoss && battle.Target.Health<battle.Target.maxHealth*.5f &&
                battle.EstimateHealthDamage(slot,battle.Target)>=battle.Target.Health)estimate=GundamGame.Loc.Get("battle.finisher_ready");
            if(battle.IsSplashUltimate(slot))
            {
                int splash=0;
                foreach(var enemy in battle.Opponents)
                    if(enemy.IsAlive && enemy!=battle.Target)splash+=battle.EstimateHealthDamage(slot,enemy,true);
                estimate+=LF("hud.splash",splash);
            }
            return estimate;
        }

        readonly struct TimelineCard
        {
            public readonly MechaPlateGraphic Plate;
            public readonly TMP_Text Number, Name;
            public readonly Image Portrait;
            public readonly StoryHudGraphic Arrow;
            public TimelineCard(MechaPlateGraphic plate,TMP_Text number,Image portrait,TMP_Text name,StoryHudGraphic arrow)
            { Plate=plate;Number=number;Portrait=portrait;Name=name;Arrow=arrow; }
        }

        readonly struct SkillCard
        {
            public readonly Graphic Surface;
            public readonly Image Art;
            public readonly TMP_Text Name;
            public readonly MechaPlateGraphic AiBadge;
            public readonly TMP_Text AiBadgeText;
            public SkillCard(Graphic surface,Image art,TMP_Text name,MechaPlateGraphic aiBadge,TMP_Text aiBadgeText)
            { Surface=surface;Art=art;Name=name;AiBadge=aiBadge;AiBadgeText=aiBadgeText; }
        }
    }
}
