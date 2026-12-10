using System;
using GundamGame;
using GundamGame.CombatDemo;
using GundamGame.Story;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GundamLobby
{
    // Dedicated stage-select page for Challenge mode (CH-1 .. CH-6 gauntlet),
    // so it no longer reuses the Story chapter map behind a drawer.
    internal sealed partial class CampaignHud
    {
        static readonly Color Ember = new(1f, .55f, .26f);
        static readonly Color EmberDeep = new(.16f, .055f, .03f, .96f);
        static readonly Color Crimson = new(1f, .34f, .30f);

        RectTransform challengePage, challengeSafeArea;
        ChallengeTier[] challengeTiers = Array.Empty<ChallengeTier>();
        Image challengePreview, challengePortrait;
        AspectRatioFitter challengePortraitAspect;
        TMP_Text challengeProgress, challengeTag, challengeBoss, challengeBrief, challengeGundam, challengeReward, challengeMessage;
        TMP_Text[] statValues = new TMP_Text[4];
        RectTransform[] statFills = new RectTransform[4];
        Button challengeDeploy, challengeInvite;
        TMP_Text challengeInviteText;
        StoryStage[] challengeStages = Array.Empty<StoryStage>();

        // Non-admin pilots climb the gauntlet in order: CH-1 Dễ -> ... -> CH-6 Trùm cuối.
        // A tier opens only after the previous tier has been cleared.
        internal static bool ChallengeTierUnlocked(StoryStage[] stages, int tier)
        {
            if (tier <= 0 || GundamGame.Administration.AdminAuthorizationService.IsAdmin) return true;
            int prev = StoryCampaignCatalog.Chapters[StoryCampaignCatalog.ChallengeChapterIndex].firstStageIndex + tier - 1;
            return stages != null && prev >= 0 && prev < stages.Length && stages[prev] && stages[prev].Cleared;
        }

        internal static string ChallengeLockedMessage(int tier)
        {
            int prev = StoryCampaignCatalog.Chapters[StoryCampaignCatalog.ChallengeChapterIndex].firstStageIndex + tier - 1;
            string prevId = prev >= 0 && prev < StoryCampaignCatalog.Stages.Length ? StoryCampaignCatalog.Stages[prev].stageId : "CH-" + tier;
            return Loc.Format("challenge.lockedHint", prevId, Loc.Get("challenge.diff" + Mathf.Clamp(tier, 1, 6)));
        }

        void BuildChallengePage(RectTransform root, Sprite backdrop, StoryStage[] stages, Action back, Action<int> selectStage, Action deployStage)
        {
            ImageBox("Challenge base", root, 0, 0, 1, 1, Midnight);
            if (backdrop) Banner("Challenge space", root, backdrop, 0, 0, 1, 1).color = new Color(.85f, .70f, .62f);
            Gradient(Area("Heat haze", root, 0, 0, 1, .55f), new Color(.30f, .08f, .02f, 0), new Color(.30f, .08f, .02f, .38f));
            Gradient(Area("Challenge vignette", root, 0, 0, 1, 1), new Color(.007f, .012f, .030f, .55f), new Color(.007f, .012f, .030f, .20f));
            challengeSafeArea = Area("Challenge safe area", root, 0, 0, 1, 1);
            var frame = Area("Challenge framing", challengeSafeArea, 0, 0, 1, 1);
            var aspect = frame.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 16f / 9f;

            // Header bar
            var bar = Panel(Area("Challenge header", frame, 0, .926f, 1, 1), new Color(.03f, .035f, .05f), new Color(.45f, .22f, .12f), 0);
            var backButton = MakeButton(Loc.Get("challenge.back"), bar, .015f, .12f, .147f, .88f, back, 24, false);
            backButton.name = "Challenge Back";
            var headTitle = ChapterHeading(Loc.Get("challenge.header"), bar, .168f, .12f, .70f, .88f, 30, White);
            headTitle.characterSpacing = 2;
            challengeProgress = ChapterHeading("", bar, .70f, .12f, .936f, .88f, 24, Ember, TextAlignmentOptions.MidlineRight);
            MakeCloseXButton(bar, .948f, .14f, .986f, .86f, back);

            // Left: title + gauntlet ladder
            var left = Area("Gauntlet column", frame, .030f, .035f, .435f, .905f);
            ChapterHeading(Loc.Get("challenge.title"), left, 0, .88f, 1, .985f, 52, White).characterSpacing = 3;
            Label(Loc.Get("challenge.subtitle"), left, .004f, .835f, 1, .885f, 23, Soft);
            ImageBox("Title accent", left, 0, .822f, .16f, .827f, Ember);

            int count = Mathf.Min(StoryCampaignCatalog.MapsCount, StoryCampaignCatalog.Chapters[StoryCampaignCatalog.ChallengeChapterIndex].stageCount);
            challengeTiers = new ChallengeTier[count];
            float rowH = .118f, gap = .012f, bottom = .0f;
            ImageBox("Ladder spine", left, .058f, bottom + rowH * .5f, .062f, bottom + (count - 1) * (rowH + gap) + rowH * .5f, new Color(1, .55f, .26f, .45f));
            for (int i = 0; i < count; i++)
            {
                int tier = i;
                // Tier 1 (CH-1) at the top down to final boss (CH-6) at the bottom.
                float y0 = bottom + (count - 1 - i) * (rowH + gap);
                challengeTiers[i] = BuildTier(left, y0, y0 + rowH, i, () => selectStage(tier));
            }

            // Right: boss dossier
            var dossier = Panel(Area("Boss dossier", frame, .465f, .035f, .972f, .905f), MissionGlass, new Color(.55f, .28f, .16f), 27);
            ImageBox("Dossier accent", dossier, .035f, .991f, .26f, .995f, Ember);
            challengePreview = Banner("Arena preview", dossier, null, .030f, .60f, .970f, .965f);
            Gradient(Area("Arena shade", dossier, .030f, .60f, .970f, .80f), Color.clear, new Color(.012f, .02f, .04f, .98f));
            var tagPlate = Panel(Area("Tier tag", dossier, .055f, .885f, .46f, .945f), new Color(.08f, .03f, .02f, .92f), Ember, 7);
            challengeTag = ChapterHeading("", tagPlate, .05f, 0, .95f, 1, 21, Ember, TextAlignmentOptions.Center);

            var portraitFrame = Panel(Area("Boss portrait", dossier, .055f, .405f, .235f, .585f), Midnight, Ember, 10);
            challengePortrait = Banner("Boss portrait art", portraitFrame, null, .05f, .05f, .95f, .95f);
            challengePortraitAspect = challengePortrait.GetComponent<AspectRatioFitter>();
            challengeBoss = ChapterHeading("", dossier, .055f, .605f, .945f, .69f, 46, White);
            ChapterHeading(Loc.Get("challenge.intel"), dossier, .26f, .545f, .945f, .585f, 20, Ember);
            string[] keys = { "challenge.stat.level", "challenge.stat.hp", "challenge.stat.armor", "challenge.stat.attack" };
            Color[] tints = { Amber, ClearedGreen, Cyan, Crimson };
            for (int s = 0; s < 4; s++)
            {
                float top = .535f - s * .034f;
                Label(Loc.Get(keys[s]), dossier, .26f, top - .030f, .40f, top, 20, Soft);
                var track = ImageBox("Stat track", dossier, .40f, top - .020f, .80f, top - .010f, new Color(.12f, .16f, .20f));
                statFills[s] = ImageBox("Stat fill", track.transform, 0, 0, 0, 1, tints[s]).rectTransform;
                statValues[s] = Label("", dossier, .81f, top - .030f, .945f, top, 21, White, TextAlignmentOptions.MidlineRight);
            }
            challengeBrief = Label("", dossier, .055f, .275f, .945f, .395f, 22, White);
            challengeBrief.textWrappingMode = TextWrappingModes.Normal;
            challengeBrief.alignment = TextAlignmentOptions.TopLeft;
            ImageBox("Dossier divider", dossier, .055f, .262f, .945f, .264f, Line);
            challengeGundam = Label("", dossier, .055f, .205f, .945f, .255f, 22, Soft);
            var reward = Panel(Area("Challenge reward", dossier, .055f, .135f, .945f, .198f), new Color(.07f, .045f, .03f, .95f), new Color(.55f, .30f, .14f), 7);
            challengeReward = ChapterHeading("", reward, .03f, .08f, .97f, .92f, 20, Amber);
            challengeMessage = Label("", dossier, .055f, .118f, .945f, .135f, 17, Crimson);

            challengeInvite = MakeButton(Loc.Get("challenge.invite"), dossier, .055f, .030f, .475f, .105f, OpenOnlineInvite, 22, false);
            challengeInviteText = challengeInvite.GetComponentInChildren<TMP_Text>();
            challengeDeploy = MakeButton(Loc.Get("challenge.deploy"), dossier, .500f, .030f, .945f, .105f, deployStage, 30, true);
            var deployShape = (LobbyShape)challengeDeploy.targetGraphic;
            deployShape.color = new Color(.55f, .22f, .08f);
            deployShape.border = Amber;
            deployShape.gradient = deployShape.gradientVertical = true;
            deployShape.gradientEnd = new Color(.32f, .10f, .04f);
            deployShape.SetVerticesDirty();
        }

        ChallengeTier BuildTier(Transform parent, float y0, float y1, int index, Action onClick)
        {
            bool final = index == StoryCampaignCatalog.MapsCount - 1;
            var button = MakeButton("", parent, .0f, y0, 1f, y1, onClick, 22, false);
            button.name = "Challenge Tier " + (index + 1);
            var row = button.transform;
            var badge = Panel(Area("Tier badge", row, .015f, .10f, .135f, .90f), Midnight, final ? Crimson : Ember, 0);
            var badgeShape = badge.GetComponent<LobbyShape>();
            badgeShape.geometry = LobbyShape.Geometry.Hexagon;
            badgeShape.thickness = 2;
            var number = ChapterHeading((index + 1).ToString(), badge, 0, 0, 1, 1, 34, final ? Crimson : Ember, TextAlignmentOptions.Center);
            var tierLabel = ChapterHeading("", row, .165f, .55f, .72f, .92f, 19, final ? Crimson : Ember);
            var boss = ChapterHeading("", row, .165f, .10f, .78f, .58f, 30, White);
            var status = ChapterHeading("", row, .72f, .55f, .975f, .92f, 18, Cyan, TextAlignmentOptions.MidlineRight);
            var level = ChapterHeading("", row, .78f, .10f, .975f, .55f, 22, Soft, TextAlignmentOptions.MidlineRight);
            return new ChallengeTier(button, badgeShape, number, tierLabel, boss, status, level, final);
        }

        static string BossName(StoryStage stage)
        {
            var enemy = stage && stage.opponents != null && stage.opponents.Length > 0 ? stage.opponents[0] : null;
            var prefab = enemy ? enemy.prefab : null;
            if (prefab && prefab.TryGetComponent<GundamGame.Challenge.ChallengeBossController>(out var boss) && boss.definition)
                return boss.definition.displayName;
            var fighter = prefab ? prefab.GetComponent<DemoFighter>() : null;
            if (stage && stage.opponents != null && stage.opponents.Length > 1 && fighter)
                return stage.opponents.Length + "× " + fighter.displayName;
            return fighter ? fighter.displayName : enemy ? enemy.name : "???";
        }

        public int BindChallenge(StoryStage[] stages)
        {
            var chapter = StoryCampaignCatalog.Chapters[StoryCampaignCatalog.ChallengeChapterIndex];
            challengeStages = stages ?? Array.Empty<StoryStage>();
            int cleared = 0, firstOpen = -1;
            for (int i = 0; i < challengeTiers.Length; i++)
            {
                int idx = chapter.firstStageIndex + i;
                var stage = idx < stages.Length ? stages[idx] : null;
                var plan = idx < StoryCampaignCatalog.Stages.Length ? StoryCampaignCatalog.Stages[idx] : null;
                bool valid = stage && plan != null;
                challengeTiers[i].Button.gameObject.SetActive(valid);
                if (!valid) continue;
                var encounter = GundamGame.Challenge.ChallengeEncounterCatalog.Find(stage.stageId);
                challengeTiers[i].Bind(plan, i, BossName(stage), encounter != null ? encounter.level : plan.globalLevel, stage.Cleared, !ChallengeTierUnlocked(stages, i));
                if (stage.Cleared) cleared++;
                else if (firstOpen < 0) firstOpen = i;
            }
            challengeProgress.text = Loc.Format("challenge.progress", cleared, challengeTiers.Length);
            return firstOpen < 0 ? 0 : firstOpen;
        }

        public void ShowChallenge(StoryStage stage, int index, CharacterCombatProfile profile)
        {
            if (!stage) return;
            currentStageId = stage.stageId;
            RefreshInviteLabel();
            if (challengeInviteText && inviteText) challengeInviteText.text = inviteText.text;
            var plan = Array.Find(StoryCampaignCatalog.Stages, p => p.stageId == stage.stageId);
            var encounter = GundamGame.Challenge.ChallengeEncounterCatalog.Find(stage.stageId);
            bool final = plan != null && plan.isFinalDomainBoss;
            challengeTag.text = Loc.Format("challenge.tier", index + 1, challengeTiers.Length, Loc.Get("challenge.diff" + Mathf.Clamp(index + 1, 1, 6)));
            challengeTag.color = final ? Crimson : Ember;
            challengeBoss.text = BossName(stage).ToUpperInvariant();
            challengePreview.sprite = stage.thumbnail;
            var enemy = stage.opponents != null && stage.opponents.Length > 0 ? stage.opponents[0] : null;
            challengePortrait.sprite = enemy ? enemy.portrait : null;
            challengePortrait.enabled = challengePortrait.sprite;
            if (challengePortrait.sprite)
                challengePortraitAspect.aspectRatio = challengePortrait.sprite.rect.width / challengePortrait.sprite.rect.height;

            // Normalise stat bars against the strongest Challenge boss.
            int maxHp = 1, maxArmor = 1, maxAtk = 1;
            foreach (var p in StoryCampaignCatalog.Stages)
            {
                if (!p.stageId.StartsWith("CH-")) continue;
                var e = GundamGame.Challenge.ChallengeEncounterCatalog.Find(p.stageId);
                if (e == null) continue;
                maxHp = Mathf.Max(maxHp, e.hp); maxArmor = Mathf.Max(maxArmor, e.armor); maxAtk = Mathf.Max(maxAtk, e.attack);
            }
            int lv = encounter != null ? encounter.level : plan != null ? plan.globalLevel : 1;
            SetStat(0, lv.ToString(), lv / 30f);
            SetStat(1, encounter != null ? encounter.hp.ToString("N0") : "—", encounter != null ? encounter.hp / (float)maxHp : 0);
            SetStat(2, encounter != null ? encounter.armor.ToString("N0") : "—", encounter != null ? encounter.armor / (float)maxArmor : 0);
            SetStat(3, encounter != null ? encounter.attack.ToString("N0") : "—", encounter != null ? encounter.attack / (float)maxAtk : 0);

            challengeBrief.text = stage.briefing;
            var id = PlayerSelectionData.EquippedId;
            challengeGundam.text = profile
                ? Loc.Format("challenge.gundam", profile.displayName.ToUpperInvariant(), PlayerProgress.Scaled(id, profile.maxHealth, "hp"), PlayerProgress.Scaled(id, profile.attack, "attack"))
                : Loc.Get("challenge.noGundam");
            challengeReward.text = SortieSession.Practice
                ? Loc.Get("challenge.noReward")
                : Loc.Format("challenge.reward", SortieSession.Reward(stage.creditReward).ToString("N0"), SortieSession.Reward(stage.fCoreReward));
            bool locked = !ChallengeTierUnlocked(challengeStages, index);
            challengeMessage.text = locked ? ChallengeLockedMessage(index) : "";
            challengeDeploy.interactable = profile != null && !locked;
            if (challengeInvite) challengeInvite.interactable = !locked;
            for (int i = 0; i < challengeTiers.Length; i++) challengeTiers[i].SetSelected(i == index);
        }

        void SetStat(int slot, string value, float ratio)
        {
            statValues[slot].text = value;
            statFills[slot].anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);
        }

        void ShowChallengeError(string message)
        {
            if (challengeMessage) challengeMessage.text = message;
        }

        sealed class ChallengeTier
        {
            public Button Button { get; }
            readonly LobbyShape badge;
            readonly TMP_Text number, tier, boss, status, level;
            readonly bool final;
            bool cleared, locked;

            public ChallengeTier(Button button, LobbyShape badge, TMP_Text number, TMP_Text tier, TMP_Text boss, TMP_Text status, TMP_Text level, bool final)
            {
                Button = button; this.badge = badge; this.number = number; this.tier = tier; this.boss = boss; this.status = status; this.level = level; this.final = final;
            }

            public void Bind(StoryStagePlan plan, int index, string bossName, int lv, bool isCleared, bool isLocked)
            {
                cleared = isCleared;
                locked = isLocked && !isCleared;
                tier.text = Loc.Format("challenge.tierRow", plan.stageId, Loc.Get("challenge.diff" + (index + 1)));
                boss.text = bossName.ToUpperInvariant();
                level.text = "LV. " + lv;
                status.text = Loc.Get(isCleared ? "challenge.cleared" : locked ? "challenge.locked" : final ? "challenge.finalBoss" : "challenge.ready");
            }

            public void SetSelected(bool selected)
            {
                var surface = (LobbyShape)Button.targetGraphic;
                Color accent = final ? Crimson : Ember;
                surface.color = selected ? new Color(.20f, .085f, .04f, .98f) : new Color(.025f, .04f, .07f, .94f);
                surface.border = selected ? accent : new Color(.30f, .20f, .16f);
                surface.SetVerticesDirty();
                badge.color = selected ? accent : Midnight;
                badge.SetVerticesDirty();
                number.color = selected ? SelectedStageInk : accent;
                boss.color = locked ? new Color(.50f, .55f, .60f) : selected ? White : new Color(.85f, .90f, .95f);
                status.color = cleared ? ClearedGreen : locked ? new Color(.55f, .58f, .62f) : final ? Crimson : Cyan;
                if (locked && !selected) { badge.color = new Color(.06f, .07f, .09f); badge.SetVerticesDirty(); number.color = new Color(.45f, .48f, .52f); }
            }
        }
    }
}
