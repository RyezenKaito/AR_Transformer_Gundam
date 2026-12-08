using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

namespace GundamLobby
{
    public static class AuthSession
    {
        const string PrefToken = "Gundam.Auth.Token";
        const string PrefPlayerId = "Gundam.Auth.PlayerId";
        const string PrefUsername = "Gundam.Auth.Username";
        const string PrefCommander = "Gundam.Auth.CommanderName";
        const string PrefOffline = "Gundam.Auth.IsOffline";
        const string PrefRemember = "Gundam.Auth.Remember";
        const string PrefServerIndex = "Gundam.Auth.ServerIndex";
        const string PrefRecentUsers = "Gundam.Auth.RecentUsers";

        public readonly struct ServerEntry
        {
            public readonly string Code;
            public readonly string Label;
            public readonly bool ForceOffline;
            public ServerEntry(string code, string label, bool forceOffline)
            {
                Code = code;
                Label = label;
                ForceOffline = forceOffline;
            }
        }

        public static readonly ServerEntry[] Servers =
        {
            new ServerEntry("S1", "S1 - Vành Đai Quỹ Đạo (OPEN)", false),
            new ServerEntry("S2", "S2 - Đại Lộ Thành Phố (MỚI)", false),
            new ServerEntry("S3", "S3 - Căn Cứ Cục Bộ (OFFLINE)", true)
        };

        public static int SelectedServerIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(PrefServerIndex, 0), 0, Servers.Length - 1);
            set
            {
                PlayerPrefs.SetInt(PrefServerIndex, Mathf.Clamp(value, 0, Servers.Length - 1));
                PlayerPrefs.Save();
            }
        }

        public static bool IsSelectedServerOffline => Servers[SelectedServerIndex].ForceOffline;

        public static bool CanResumeRememberedUser(string username)
        {
            if (!HasRememberedSession || string.IsNullOrWhiteSpace(username)) return false;
            return string.Equals(username.Trim(), RememberedUsername, StringComparison.OrdinalIgnoreCase);
        }

        public static List<string> GetSavedUsernames()
        {
            var result = new List<string>();
            void TryAdd(string name)
            {
                string clean = (name ?? "").Trim();
                if (string.IsNullOrEmpty(clean) || string.Equals(clean, "Guest", StringComparison.OrdinalIgnoreCase)) return;
                if (!result.Exists(x => string.Equals(x, clean, StringComparison.OrdinalIgnoreCase)))
                    result.Add(clean);
            }

            TryAdd(RememberedUsername);
            string raw = PlayerPrefs.GetString(PrefRecentUsers, "");
            if (!string.IsNullOrEmpty(raw))
            {
                var parts = raw.Split('|');
                for (int i = 0; i < parts.Length; i++) TryAdd(parts[i]);
            }

            var vault = LoadVault();
            if (vault != null && vault.accounts != null)
            {
                for (int i = vault.accounts.Count - 1; i >= 0; i--)
                    TryAdd(vault.accounts[i].username);
            }
            return result;
        }

        static void RecordRecentUsername(string username)
        {
            string clean = (username ?? "").Trim();
            if (string.IsNullOrEmpty(clean) || string.Equals(clean, "Guest", StringComparison.OrdinalIgnoreCase)) return;
            var list = new List<string> { clean };
            string raw = PlayerPrefs.GetString(PrefRecentUsers, "");
            if (!string.IsNullOrEmpty(raw))
            {
                var parts = raw.Split('|');
                for (int i = 0; i < parts.Length && list.Count < 6; i++)
                {
                    string p = (parts[i] ?? "").Trim();
                    if (!string.IsNullOrEmpty(p) && !list.Exists(x => string.Equals(x, p, StringComparison.OrdinalIgnoreCase)))
                        list.Add(p);
                }
            }
            PlayerPrefs.SetString(PrefRecentUsers, string.Join("|", list));
        }

        static readonly Regex UsernameRegex = new Regex("^[a-zA-Z0-9_.]{3,24}$", RegexOptions.Compiled);

        public static bool IsAuthenticated { get; private set; }
        public static string PlayerId { get; private set; } = "";
        public static string Username { get; private set; } = "";
        public static string CommanderName { get; private set; } = "";
        public static string AuthToken { get; private set; } = "";
        public static bool IsGuest { get; private set; }
        public static bool IsOfflineAccount { get; private set; }
        public static bool NeedsOnboardingChoice { get; private set; }

        public static event Action Authenticated;
        public static event Action LoggedOut;

        static TMP_FontAsset cachedVietnameseFont;
        static bool cliChecked;
        static string cliPlayerId;

        [Serializable]
        public sealed class LocalAccount
        {
            public string username;
            public string usernameLower;
            public string playerId;
            public string commanderName;
            public string salt;
            public string passwordHash;
            public int tutorialStatus;
            public string token;
        }

        [Serializable]
        sealed class LocalVault
        {
            public List<LocalAccount> accounts = new List<LocalAccount>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            IsAuthenticated = false;
            PlayerId = "";
            Username = "";
            CommanderName = "";
            AuthToken = "";
            IsGuest = false;
            IsOfflineAccount = false;
            NeedsOnboardingChoice = false;
            Authenticated = null;
            LoggedOut = null;
            cachedVietnameseFont = null;
            cliChecked = false;
            cliPlayerId = null;
        }

        public static string CliPlayerOverride
        {
            get
            {
                if (cliChecked) return cliPlayerId;
                cliChecked = true;
                try
                {
                    var args = Environment.GetCommandLineArgs();
                    for (int i = 0; i < args.Length - 1; i++)
                    {
                        if (string.Equals(args[i], "-player", StringComparison.OrdinalIgnoreCase) &&
                            !string.IsNullOrWhiteSpace(args[i + 1]))
                        {
                            string id = args[i + 1].Trim();
                            if (id.Length > 32) id = id.Substring(0, 32);
                            cliPlayerId = id;
                            break;
                        }
                    }
                }
                catch { }
                return cliPlayerId;
            }
        }

        public static bool HasCliPlayerOverride => !string.IsNullOrEmpty(CliPlayerOverride);

        public static bool TryAuthenticateFromCli()
        {
            if (IsAuthenticated) return true;
            if (!HasCliPlayerOverride) return false;
            string pid = CliPlayerOverride;
            ApplyLoginSuccess(
                playerId: pid,
                username: pid,
                commanderName: pid,
                token: "",
                cloudSaveJson: null,
                tutorialStatusFromServer: 3,
                isNewAccount: false,
                isGuest: false,
                isOffline: false,
                rememberMe: false);
            return true;
        }

        public static bool HasRememberedSession
        {
            get
            {
                if (CloudSyncClient.IsSecondaryInstance) return false;
                if (PlayerPrefs.GetInt(PrefRemember, 1) == 0) return false;
                return !string.IsNullOrEmpty(PlayerPrefs.GetString(PrefToken, "")) &&
                       !string.IsNullOrEmpty(PlayerPrefs.GetString(PrefPlayerId, ""));
            }
        }

        public static string RememberedToken => CloudSyncClient.IsSecondaryInstance ? "" : PlayerPrefs.GetString(PrefToken, "");
        public static string RememberedUsername => CloudSyncClient.IsSecondaryInstance ? "" : PlayerPrefs.GetString(PrefUsername, "");
        public static string RememberedPlayerId => CloudSyncClient.IsSecondaryInstance ? "" : PlayerPrefs.GetString(PrefPlayerId, "");
        public static string RememberedCommander => CloudSyncClient.IsSecondaryInstance ? "" : PlayerPrefs.GetString(PrefCommander, "");
        public static bool RememberedIsOffline => !CloudSyncClient.IsSecondaryInstance && PlayerPrefs.GetInt(PrefOffline, 0) == 1;

        public static void ClearRememberedSession()
        {
            if (CloudSyncClient.IsSecondaryInstance) return;
            PlayerPrefs.DeleteKey(PrefToken);
            PlayerPrefs.DeleteKey(PrefPlayerId);
            PlayerPrefs.DeleteKey(PrefCommander);
            PlayerPrefs.DeleteKey(PrefOffline);
            PlayerPrefs.Save();
        }

        public static bool ValidateUsername(string username, out string error)
        {
            string u = (username ?? "").Trim();
            if (u.Length < 3 || u.Length > 24)
            {
                error = "Tên đăng nhập phải từ 3 đến 24 ký tự.";
                return false;
            }
            if (!UsernameRegex.IsMatch(u))
            {
                error = "Tên đăng nhập chỉ dùng chữ không dấu, số, dấu gạch dưới (_) hoặc dấu chấm (.).";
                return false;
            }
            error = "";
            return true;
        }

        public static bool ValidatePassword(string password, out string error)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 4)
            {
                error = "Mật khẩu phải có ít nhất 4 ký tự.";
                return false;
            }
            if (password.Length > 64)
            {
                error = "Mật khẩu tối đa 64 ký tự.";
                return false;
            }
            error = "";
            return true;
        }

        public static void ApplyLoginSuccess(
            string playerId,
            string username,
            string commanderName,
            string token,
            string cloudSaveJson,
            int tutorialStatusFromServer,
            bool isNewAccount,
            bool isGuest,
            bool isOffline,
            bool rememberMe)
        {
            string cleanPid = string.IsNullOrWhiteSpace(playerId)
                ? ("pilot_" + UnityEngine.Random.Range(1000, 9999))
                : playerId.Trim();
            if (cleanPid.Length > 32) cleanPid = cleanPid.Substring(0, 32);

            string cleanUser = string.IsNullOrWhiteSpace(username) ? cleanPid : username.Trim();
            string cleanCmd = string.IsNullOrWhiteSpace(commanderName) ? cleanUser : commanderName.Trim();
            if (cleanCmd.Length > 20) cleanCmd = cleanCmd.Substring(0, 20);

            PlayerId = cleanPid;
            Username = cleanUser;
            CommanderName = cleanCmd;
            AuthToken = token ?? "";
            IsGuest = isGuest;
            IsOfflineAccount = isOffline;
            IsAuthenticated = true;

            if (!CloudSyncClient.IsSecondaryInstance)
            {
                PlayerPrefs.SetString(PrefUsername, cleanUser);
                if (!isGuest) RecordRecentUsername(cleanUser);
                PlayerPrefs.SetInt(PrefRemember, rememberMe ? 1 : 0);
                if (rememberMe && !isGuest && !string.IsNullOrEmpty(AuthToken))
                {
                    PlayerPrefs.SetString(PrefToken, AuthToken);
                    PlayerPrefs.SetString(PrefPlayerId, cleanPid);
                    PlayerPrefs.SetString(PrefCommander, cleanCmd);
                    PlayerPrefs.SetInt(PrefOffline, isOffline ? 1 : 0);
                }
                else
                {
                    PlayerPrefs.DeleteKey(PrefToken);
                    PlayerPrefs.DeleteKey(PrefPlayerId);
                }
                PlayerPrefs.Save();
            }

            CloudSyncClient.SetAuthenticatedIdentity(cleanPid, AuthToken, reconnectCloud: !isOffline && !isGuest);
            PlayerProgress.SwitchAccount(cleanPid, cleanCmd, cloudSaveJson, isNewAccount);

            if (tutorialStatusFromServer > 0 && PlayerProgress.TutorialStatus == 0)
            {
                PlayerProgress.SetTutorialStatus(tutorialStatusFromServer);
            }

            NeedsOnboardingChoice = isNewAccount || PlayerProgress.TutorialStatus == 0;
            Authenticated?.Invoke();
        }

        public static void ClearOnboardingChoiceFlag()
        {
            NeedsOnboardingChoice = false;
        }

        public static void Logout(HomeLobbyDashboard dashboard)
        {
            IsAuthenticated = false;
            PlayerId = "";
            Username = "";
            CommanderName = "";
            AuthToken = "";
            IsGuest = false;
            IsOfflineAccount = false;
            NeedsOnboardingChoice = false;

            ClearRememberedSession();
            CloudSyncClient.DisconnectForLogout();
            TutorialSpotlightUi.HideImmediate();
            TutorialDirector.ResetSessionUi();

            if (dashboard)
            {
                dashboard.OpenLaboratory();
            }

            LoggedOut?.Invoke();
            AuthOverlayUi.ShowForLogin();
        }

        public static int ParseTutorialStatus(string raw, int fallback = 0)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            string s = raw.Trim().ToLowerInvariant();
            if (s == "pending" || s == "0") return 0;
            if (s == "active" || s == "1") return 1;
            if (s == "completed" || s == "2") return 2;
            if (s == "skipped" || s == "3") return 3;
            return fallback;
        }

        public static string TutorialStatusToApiString(int status)
        {
            return status switch
            {
                1 => "active",
                2 => "completed",
                3 => "skipped",
                _ => "pending"
            };
        }

        public static void SyncTutorialStatusToServer(MonoBehaviour runner, int status)
        {
            int clamped = Mathf.Clamp(status, 0, 3);
            if (!string.IsNullOrEmpty(PlayerId))
            {
                UpdateLocalTutorialStatus(PlayerId, clamped);
            }
            if (IsOfflineAccount || IsGuest || string.IsNullOrEmpty(AuthToken) || runner == null) return;
            runner.StartCoroutine(PostTutorialStatusRoutine(AuthToken, clamped, PlayerProgress.TutorialFlags));
        }

        static IEnumerator PostTutorialStatusRoutine(string token, int status, string[] flags)
        {
            string url = CloudSyncClient.BaseUrl + "/api/auth/tutorial";
            var sb = new StringBuilder();
            sb.Append("{\"tutorialStatus\":\"").Append(TutorialStatusToApiString(status)).Append("\",\"tutorialFlags\":[");
            if (flags != null)
            {
                for (int i = 0; i < flags.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append('"').Append((flags[i] ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"")).Append('"');
                }
            }
            sb.Append("]}");
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(sb.ToString()));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Authorization", "Bearer " + token);
                req.timeout = 8;
                yield return req.SendWebRequest();
            }
        }

        // ─── Local Fallback Account Vault (Offline / Render fallback) ───

        static string VaultPath => Path.Combine(Application.persistentDataPath, "gundam_accounts.json");

        static LocalVault LoadVault()
        {
            try
            {
                if (File.Exists(VaultPath))
                {
                    string json = File.ReadAllText(VaultPath, Encoding.UTF8);
                    var v = JsonUtility.FromJson<LocalVault>(json);
                    if (v != null && v.accounts != null) return v;
                }
            }
            catch { }
            return new LocalVault();
        }

        static void SaveVault(LocalVault vault)
        {
            try
            {
                string json = JsonUtility.ToJson(vault, true);
                File.WriteAllText(VaultPath, json, Encoding.UTF8);
            }
            catch { }
        }

        static string GenerateSaltHex()
        {
            byte[] bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            var sb = new StringBuilder(32);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        static string HashPassword(string salt, string password)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes((salt ?? "") + ":" + (password ?? "")));
                var sb = new StringBuilder(64);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public static bool TryLocalRegister(string username, string commanderName, string password, out LocalAccount account, out string error)
        {
            account = null;
            if (!ValidateUsername(username, out error)) return false;
            if (!ValidatePassword(password, out error)) return false;

            string cleanUser = username.Trim();
            string lower = cleanUser.ToLowerInvariant();
            string cleanCmd = string.IsNullOrWhiteSpace(commanderName) ? cleanUser : commanderName.Trim();
            if (cleanCmd.Length > 20) cleanCmd = cleanCmd.Substring(0, 20);

            var vault = LoadVault();
            if (vault.accounts.Exists(a => string.Equals(a.usernameLower, lower, StringComparison.Ordinal)))
            {
                error = "Tên đăng nhập này đã tồn tại trên máy. Hãy chọn tên khác hoặc chuyển sang Đăng nhập.";
                return false;
            }

            string salt = GenerateSaltHex();
            string pid = "acc_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            account = new LocalAccount
            {
                username = cleanUser,
                usernameLower = lower,
                playerId = pid,
                commanderName = cleanCmd,
                salt = salt,
                passwordHash = HashPassword(salt, password),
                tutorialStatus = 0,
                token = "local_" + Guid.NewGuid().ToString("N")
            };
            vault.accounts.Add(account);
            SaveVault(vault);
            error = "";
            return true;
        }

        public static bool TryLocalLogin(string username, string password, out LocalAccount account, out string error)
        {
            account = null;
            string lower = (username ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(lower) || string.IsNullOrEmpty(password))
            {
                error = "Vui lòng nhập đầy đủ Tên đăng nhập và Mật khẩu.";
                return false;
            }

            var vault = LoadVault();
            var found = vault.accounts.Find(a => string.Equals(a.usernameLower, lower, StringComparison.Ordinal));
            if (found == null)
            {
                error = "Tài khoản không tồn tại. Hãy nhấn tab ĐĂNG KÝ để tạo tài khoản mới.";
                return false;
            }

            string computed = HashPassword(found.salt, password);
            if (!string.Equals(computed, found.passwordHash, StringComparison.Ordinal))
            {
                error = "Mật khẩu không chính xác. Vui lòng kiểm tra lại.";
                return false;
            }

            if (string.IsNullOrEmpty(found.token))
            {
                found.token = "local_" + Guid.NewGuid().ToString("N");
                SaveVault(vault);
            }

            account = found;
            error = "";
            return true;
        }

        public static bool TryLocalResumeByToken(string token, out LocalAccount account)
        {
            account = null;
            if (string.IsNullOrEmpty(token)) return false;
            var vault = LoadVault();
            var found = vault.accounts.Find(a => string.Equals(a.token, token, StringComparison.Ordinal));
            if (found == null) return false;
            account = found;
            return true;
        }

        public static void UpdateLocalTutorialStatus(string playerId, int status)
        {
            if (string.IsNullOrEmpty(playerId)) return;
            var vault = LoadVault();
            var found = vault.accounts.Find(a => string.Equals(a.playerId, playerId, StringComparison.Ordinal));
            if (found == null) return;
            found.tutorialStatus = Mathf.Clamp(status, 0, 3);
            SaveVault(vault);
        }

        // ─── Shared Vietnamese TMP Font Helper ───

        public static TMP_FontAsset FindVietnameseFont(TMP_FontAsset fallback = null)
        {
            if (cachedVietnameseFont != null) return cachedVietnameseFont;

            var loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (loaded != null)
            {
                for (int i = 0; i < loaded.Length; i++)
                {
                    var f = loaded[i];
                    if (f != null && f.name.IndexOf("Vietnamese", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        cachedVietnameseFont = f;
                        return cachedVietnameseFont;
                    }
                }
            }

            var assets = GundamGame.Story.StoryArenaSession.Assets;
            if (assets != null && assets.bodyFont != null)
            {
                cachedVietnameseFont = assets.bodyFont;
                return cachedVietnameseFont;
            }

            if (fallback != null) return fallback;

            var dash = UnityEngine.Object.FindAnyObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (dash != null && dash.unitLabel != null && dash.unitLabel.font != null)
                return dash.unitLabel.font;

            return TMP_Settings.defaultFontAsset;
        }
    }
}
