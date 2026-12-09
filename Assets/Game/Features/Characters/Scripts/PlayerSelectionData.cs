using System;
using UnityEngine;

namespace GundamGame.CombatDemo
{
    public static class PlayerSelectionData
    {
        public const string LegacyPreferenceKey = "GundamLobby.ActiveStriker";
        public static string PreferenceKey => LegacyPreferenceKey+"."+ActiveAccountId;
        public static string ActiveAccountId => string.IsNullOrEmpty(GundamLobby.CloudSyncClient.CurrentSessionId)?"device":GundamLobby.CloudSyncClient.CurrentSessionId;
        public const string DefaultId = "Extreme";
        public const string UnicornId = "Unicorn";
        public const string RougeId = "StrikeRouge";
        public const string ExtremeId = "Extreme";

        static string sessionEquippedId;
        static bool? secondaryProcessCache;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void DetectInstanceOnBoot()
        {
            _ = IsSecondaryProcess();
        }

        static bool IsSecondaryProcess()
        {
            if (secondaryProcessCache.HasValue) return secondaryProcessCache.Value;
            bool secondary = false;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                var cur = System.Diagnostics.Process.GetCurrentProcess();
                secondary = System.Diagnostics.Process.GetProcessesByName(cur.ProcessName).Length > 1;
            }
            catch { }
#endif
            secondaryProcessCache = secondary;
            return secondary;
        }

        public static bool Supports(string id) => id == UnicornId || id == RougeId || id == ExtremeId;
        public static string EquippedId
        {
            get
            {
                if (!string.IsNullOrEmpty(sessionEquippedId))
                    return Supports(sessionEquippedId) ? sessionEquippedId : DefaultId;

                string id = PlayerPrefs.GetString(PreferenceKey, DefaultId);
                sessionEquippedId = Supports(id) ? id : DefaultId;
                return sessionEquippedId;
            }
        }

        public static string ResourcePath(string id) => $"CombatProfiles/{(Supports(id) ? id : DefaultId)}/Profile";
        public static CharacterCombatProfile Load(string id) => Resources.Load<CharacterCombatProfile>(ResourcePath(id));

        public static void Equip(string id)
        {
            if (!Supports(id)) throw new ArgumentException("This Gundam has no playable combat profile.", nameof(id));
            sessionEquippedId = id;
            if (!IsSecondaryProcess())
            {
                PlayerPrefs.SetString(PreferenceKey, id);
                PlayerPrefs.Save();
            }
        }
    }
}
