using UnityEngine;
using UnityEngine.UI;

namespace GundamLobby
{
    // Makes the lobby footer "NHIỆM VỤ" button glow and pulse while a mission reward
    // is finished but not yet claimed, so players notice rewards waiting for them.
    [DisallowMultipleComponent]
    public sealed class MissionRewardGlow : MonoBehaviour
    {
        public const int MissionCount = 4;
        static readonly Color Glow = new(1f, .78f, .30f, 1f);

        LobbyShape shape, halo, dot;
        Color restingBorder;
        float restingThickness;
        int version = -1;
        bool pending;

        public static bool HasClaimableMission()
        {
            if (!AuthSession.IsAuthenticated) return false;
            for (int i = 0; i < MissionCount; i++)
                if (PlayerProgress.MissionProgress(i) > 0 && !PlayerProgress.Claimed("mission-" + i)) return true;
            return false;
        }

        // Finds the footer Missions button of the home lobby and attaches the glow once.
        public static void Attach(HomeLobbyDashboard dashboard)
        {
            if (!dashboard) return;
            foreach (var button in dashboard.GetComponentsInChildren<Button>(true))
            {
                if (button.name != "Quests") continue;
                if (!button.GetComponent<MissionRewardGlow>()) button.gameObject.AddComponent<MissionRewardGlow>();
            }
        }

        void Awake()
        {
            shape = GetComponent<LobbyShape>();
            if (shape) { restingBorder = shape.border; restingThickness = shape.thickness; }
            var rect = (RectTransform)transform;

            halo = new GameObject("Reward glow", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<LobbyShape>();
            var haloRect = halo.rectTransform;
            haloRect.SetParent(rect.parent, false);
            haloRect.SetSiblingIndex(rect.GetSiblingIndex());
            haloRect.anchorMin = rect.anchorMin; haloRect.anchorMax = rect.anchorMax; haloRect.pivot = rect.pivot;
            haloRect.anchoredPosition = rect.anchoredPosition;
            haloRect.sizeDelta = rect.sizeDelta + new Vector2(12, 12);
            haloRect.anchoredPosition += new Vector2((rect.pivot.x - .5f) * 12, (rect.pivot.y - .5f) * 12);
            halo.cut = shape ? shape.cut + 4 : 14; halo.thickness = 2f;
            halo.color = new Color(Glow.r, Glow.g, Glow.b, 0); halo.border = new Color(Glow.r, Glow.g, Glow.b, 0);
            halo.raycastTarget = false;

            dot = new GameObject("Reward dot", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<LobbyShape>();
            var dotRect = dot.rectTransform;
            dotRect.SetParent(rect, false);
            dotRect.anchorMin = dotRect.anchorMax = new Vector2(1, 1);
            dotRect.pivot = new Vector2(.5f, .5f);
            dotRect.anchoredPosition = new Vector2(-8, -6);
            dotRect.sizeDelta = new Vector2(12, 12);
            dot.geometry = LobbyShape.Geometry.Circle;
            dot.color = Glow; dot.border = Color.clear; dot.raycastTarget = false;
            Apply(false);
        }

        void OnDestroy() { if (halo) Destroy(halo.gameObject); }
        void OnDisable() { if (halo) halo.gameObject.SetActive(false); }
        void OnEnable() { if (halo) halo.gameObject.SetActive(true); version = -1; }

        void Update()
        {
            if (version != PlayerProgress.Version)
            {
                version = PlayerProgress.Version;
                bool next = HasClaimableMission();
                if (next != pending) Apply(next);
            }
            if (!pending) return;
            float wave = .5f + .5f * Mathf.Sin(Time.unscaledTime * 4.2f);
            halo.color = new Color(Glow.r, Glow.g, Glow.b, .10f + .22f * wave);
            halo.border = new Color(Glow.r, Glow.g, Glow.b, .35f + .55f * wave);
            halo.SetVerticesDirty();
            if (shape) { shape.border = Color.Lerp(restingBorder, Glow, .55f + .45f * wave); shape.SetVerticesDirty(); }
            dot.rectTransform.localScale = Vector3.one * (.85f + .3f * wave);
        }

        void Apply(bool on)
        {
            pending = on;
            if (halo) { halo.enabled = on; if (!on) { halo.color = Color.clear; halo.border = Color.clear; } }
            if (dot) dot.gameObject.SetActive(on);
            if (shape && !on) { shape.border = restingBorder; shape.thickness = restingThickness; shape.SetVerticesDirty(); }
            if (shape && on) { shape.thickness = Mathf.Max(restingThickness, 1.6f); }
        }
    }
}
