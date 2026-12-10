using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GundamLobby
{
    public sealed class CloudSyncClient : MonoBehaviour
    {
        public const string UrlPrefKey = "Gundam.Cloud.BaseUrl";
        public const string PlayerIdPrefKey = "Gundam.Cloud.PlayerId";
        public const string DefaultBaseUrl = "https://gundam-cloud-api.onrender.com";
        public const string DefaultPlayerId = "commander_01";

        public static CloudSyncClient Instance { get; private set; }
        public static event Action StateChanged;
        public static event Action<string, string> RoomEventReceived;

        public static string BaseUrl
        {
            get
            {
                string saved = PlayerPrefs.GetString(UrlPrefKey, DefaultBaseUrl);
                if (string.IsNullOrWhiteSpace(saved))
                {
                    PlayerPrefs.SetString(UrlPrefKey, DefaultBaseUrl);
                    PlayerPrefs.Save();
                    return DefaultBaseUrl;
                }
                return NormalizeUrl(saved);
            }
            private set
            {
                PlayerPrefs.SetString(UrlPrefKey, NormalizeUrl(value));
                PlayerPrefs.Save();
            }
        }

        static string sessionPlayerId;
        static bool? secondaryInstanceCache;

        public static string CurrentSessionId => sessionPlayerId ?? "";
        public static bool HasExplicitAccount { get; private set; }
        public static string AuthToken { get; private set; } = "";

        public static bool IsSecondaryInstance
        {
            get
            {
                if (secondaryInstanceCache.HasValue) return secondaryInstanceCache.Value;
                bool secondary = false;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                try
                {
                    var cur = System.Diagnostics.Process.GetCurrentProcess();
                    secondary = System.Diagnostics.Process.GetProcessesByName(cur.ProcessName).Length > 1;
                }
                catch { }
#endif
                secondaryInstanceCache = secondary;
                return secondary;
            }
        }

        public static string PlayerId
        {
            get
            {
                if (!string.IsNullOrEmpty(sessionPlayerId)) return sessionPlayerId;

                // Optional CLI override: -player <id>
                try
                {
                    var args = Environment.GetCommandLineArgs();
                    for (int i = 0; i < args.Length - 1; i++)
                    {
                        if (string.Equals(args[i], "-player", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(args[i + 1]))
                        {
                            sessionPlayerId = args[i + 1].Trim();
                            if (sessionPlayerId.Length > 32) sessionPlayerId = sessionPlayerId.Substring(0, 32);
                            return sessionPlayerId;
                        }
                    }
                }
                catch { }

                if (IsSecondaryInstance)
                {
                    int tag = 1000;
                    try { tag = (Mathf.Abs(System.Diagnostics.Process.GetCurrentProcess().Id) % 9000) + 1000; }
                    catch { tag = UnityEngine.Random.Range(1000, 9999); }
                    sessionPlayerId = "pilot_" + tag;
                    return sessionPlayerId;
                }

                string id = (PlayerPrefs.GetString(PlayerIdPrefKey, "") ?? "").Trim();
                if (string.IsNullOrEmpty(id))
                {
                    id = "pilot_" + UnityEngine.Random.Range(1000, 9999);
                    PlayerPrefs.SetString(PlayerIdPrefKey, id);
                    PlayerPrefs.Save();
                }
                sessionPlayerId = id;
                return sessionPlayerId;
            }
            private set
            {
                string clean = (value ?? "").Trim();
                if (string.IsNullOrEmpty(clean)) clean = "pilot_" + UnityEngine.Random.Range(1000, 9999);
                if (clean.Length > 32) clean = clean.Substring(0, 32);
                sessionPlayerId = clean;
                if (!IsSecondaryInstance)
                {
                    PlayerPrefs.SetString(PlayerIdPrefKey, clean);
                    PlayerPrefs.Save();
                }
            }
        }

        public static bool IsOnline { get; private set; }
        public static bool IsWebSocketLive { get; private set; }
        public static void AcceptAdminSnapshot(string json,int version)
        {
            GundamGame.Administration.AdminAuthorizationService.Demand();
            if(PlayerProgress.ImportFromCloud(json)){ServerVersion=version;PlayerPrefs.SetInt(VersionKey,version);PlayerPrefs.SetInt("Gundam.Cloud.Pending."+CurrentSessionId,0);if(Instance){Instance.syncConflict=false;Instance.uploadQueued=false;}PlayerPrefs.Save();}
        }
        public static int ServerVersion { get; private set; }
        static string statusTextValue = "@text.6121bb38f5ea";
        static string lastSyncLabelValue = "@text.0bc8c6da56c9";
        public static string StatusText { get => GundamGame.Loc.Text(statusTextValue); private set => statusTextValue = value; }
        public static string LastSyncLabel { get => GundamGame.Loc.Text(lastSyncLabelValue); private set => lastSyncLabelValue = value; }
        public static string LiveEventTitle { get; private set; } = "";
        public static float CreditRewardMultiplier { get; private set; } = 1f;

        readonly ConcurrentQueue<string> incomingWs = new ConcurrentQueue<string>();
        CancellationTokenSource wsCts;
        bool uploadQueued;
        float uploadAt;
        string queuedSummary = "Synced profile from Unity";
        bool uploading;
        bool initialSyncDone;
        static string PendingKey => "Gundam.Cloud.Pending." + CurrentSessionId;
        static string VersionKey => "Gundam.Cloud.Version." + CurrentSessionId;
        bool syncConflict;
        static void Authorize(UnityWebRequest request)
        { if(!string.IsNullOrEmpty(AuthToken))request.SetRequestHeader("Authorization","Bearer "+AuthToken); }

        // Lightweight top-center floating toast for real-time Cloud Drops & Live Config
        CanvasGroup toastGroup;
        TMP_Text toastTitle, toastBody;
        float toastUntil;
        TMP_Text dockStatusLabel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var existing = FindFirstObjectByType<CloudSyncClient>();
            if (existing != null)
            {
                Instance = existing;
                return;
            }
            var go = new GameObject("Cloud Sync Client");
            Instance = go.AddComponent<CloudSyncClient>();
            DontDestroyOnLoad(go);
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable()
        {
            PlayerProgress.Saved += OnLocalProgressSaved;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable()
        {
            PlayerProgress.Saved -= OnLocalProgressSaved;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void Start()
        {
            CacheDockLabel();
            if (AuthSession.IsAuthenticated || AuthSession.TryAuthenticateFromCli())
            {
                StartCoroutine(InitialSyncRoutine());
                StartWebSocketLoop();
            }
            else
            {
                SetStatus(false, GundamGame.Loc.Get("legacy.label326"));
            }
        }

        void OnDestroy()
        {
            StopWebSocketLoop();
            if (Instance == this) Instance = null;
        }

        void OnApplicationQuit()
        {
            StopWebSocketLoop();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            dockStatusLabel = null;
            CacheDockLabel();
            ApplyLiveConfigToLobby();
            UpdateDockBadge();
        }

        public static void Configure(string url, string playerId)
        {
            BaseUrl = url;
            PlayerId = playerId;
            if (Instance != null)
            {
                Instance.ReconnectAndSync();
            }
        }

        public static void SetAuthenticatedIdentity(string playerId, string token, bool reconnectCloud = true)
        {
            string clean = (playerId ?? "").Trim();
            if (string.IsNullOrEmpty(clean)) clean = "pilot_" + UnityEngine.Random.Range(1000, 9999);
            if (clean.Length > 32) clean = clean.Substring(0, 32);
            sessionPlayerId = clean;
            HasExplicitAccount = true;
            AuthToken = token ?? "";
            ServerVersion = PlayerPrefs.GetInt(VersionKey,0);
            if (!IsSecondaryInstance)
            {
                PlayerPrefs.SetString(PlayerIdPrefKey, clean);
                PlayerPrefs.Save();
            }
            if (Instance != null)
            {
                Instance.syncConflict=false;
                while(Instance.incomingWs.TryDequeue(out _)){}
                if (reconnectCloud)
                {
                    Instance.ReconnectAndSync();
                }
                else
                {
                    Instance.StopWebSocketLoop();
                    IsWebSocketLive = false;
                    Instance.initialSyncDone = false;
                    Instance.uploadQueued = false;
                    Instance.SetStatus(false, GundamGame.Loc.Get("text.17c18a8c5b2f"));
                }
            }
        }

        public static void DisconnectForLogout()
        {
            PlayerProgress.ClearSession();
            ServerVersion = 0;
            HasExplicitAccount = false;
            AuthToken = "";
            sessionPlayerId = null;
            IsWebSocketLive = false;
            if (Instance != null)
            {
                Instance.syncConflict=false;
                while(Instance.incomingWs.TryDequeue(out _)){}
                Instance.StopAllCoroutines();
                Instance.StopWebSocketLoop();
                Instance.initialSyncDone = false;
                Instance.uploadQueued = false;
                Instance.uploading = false;
                Instance.SetStatus(false, GundamGame.Loc.Get("text.a84a4eb2b2b5"));
            }
        }

        public static void PullFromCloud()
        {
            if (Instance != null) Instance.StartCoroutine(Instance.InitialSyncRoutine());
        }

        public static void PushToCloud(string summary = "Manual cloud upload from Unity")
        {
            if (Instance != null) Instance.StartCoroutine(Instance.UploadRoutine(PlayerProgress.ExportJson(), summary));
        }
        public static bool HasConflict=>Instance&&Instance.syncConflict;
        public static void ResolveConflict(bool keepLocal)
        {if(Instance)Instance.StartCoroutine(Instance.ResolveConflictRoutine(keepLocal));}
        IEnumerator ResolveConflictRoutine(bool keepLocal)
        {
            if(string.IsNullOrEmpty(AuthToken))yield break;
            string account=CurrentSessionId;
            using(var req=UnityWebRequest.Get(BaseUrl+"/api/player/"+UnityWebRequest.EscapeURL(account)))
            {
                Authorize(req);req.timeout=15;yield return req.SendWebRequest();
                if(req.result!=UnityWebRequest.Result.Success||account!=CurrentSessionId)yield break;
                string json=req.downloadHandler.text;
                string backup=System.IO.Path.Combine(Application.persistentDataPath,"before-conflict-resolution-"+account+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss")+".json");
                System.IO.File.WriteAllText(backup,PlayerProgress.ExportJson());
                ServerVersion=JsonExtractInt(json,"version",0);PlayerPrefs.SetInt(VersionKey,ServerVersion);syncConflict=false;
                if(keepLocal)yield return UploadRoutine(PlayerProgress.ExportJson(),"Explicitly kept local save after conflict");
                else
                {
                    string remote=JsonExtractObject(json,"saveData");
                    if(!string.IsNullOrEmpty(remote))PlayerProgress.ImportFromCloud(remote);
                    PlayerPrefs.SetInt("Gundam.Cloud.Pending."+CurrentSessionId,0);PlayerPrefs.Save();
                    var selector=FindFirstObjectByType<StrikerSelectionController>();if(selector)selector.SyncFromAccount();
                }
            }
        }

        public static void ReportVictory(string stageId, int credits, int fCores, string claimId)
        {
            if (Instance == null || string.IsNullOrEmpty(claimId)) return;
            Instance.uploadQueued = false;
            Instance.StartCoroutine(Instance.ReportVictoryRoutine(stageId, credits, fCores, claimId));
        }

        public void ReconnectAndSync()
        {
            StopWebSocketLoop();
            IsWebSocketLive = false;
            initialSyncDone = false;
            SetStatus(false, GundamGame.Loc.Get("text.1cbb497ef16d"));
            StartCoroutine(InitialSyncRoutine());
            StartWebSocketLoop();
        }

        void OnLocalProgressSaved(string json, string summary)
        {
            if(!HasExplicitAccount||AuthSession.IsOfflineAccount||AuthSession.IsGuest)return;
            if (!initialSyncDone) return;
            PlayerPrefs.SetInt(PendingKey,1);
            PlayerPrefs.Save();
            queuedSummary = string.IsNullOrWhiteSpace(summary) ? "Synced profile from Unity" : summary;
            uploadQueued = true;
            uploadAt = Time.unscaledTime + .25f;
        }

        void Update()
        {
            while (incomingWs.TryDequeue(out string msg))
            {
                HandleWebSocketMessage(msg);
            }

            if (uploadQueued && !syncConflict && !uploading && Time.unscaledTime >= uploadAt)
            {
                uploadQueued = false;
                StartCoroutine(UploadRoutine(PlayerProgress.ExportJson(), queuedSummary));
            }

            if (toastGroup)
            {
                float target = Time.unscaledTime < toastUntil ? 1f : 0f;
                toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, target, Time.unscaledDeltaTime * 5f);
            }
        }

        IEnumerator InitialSyncRoutine()
        {
            if(string.IsNullOrEmpty(AuthToken))yield break;
            string account = CurrentSessionId;
            SetStatus(false, GundamGame.Loc.Get("text.e497df2cff43"));

            // 1. Check /health
            using (var req = UnityWebRequest.Get(BaseUrl + "/health"))
            {
                req.timeout = 45;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    initialSyncDone = true;
                    SetStatus(false, GundamGame.Loc.Get("text.eaeb4460853a"));
                    yield break;
                }
            }

            // 2. Fetch Live Remote Config
            using (var cfgReq = UnityWebRequest.Get(BaseUrl + "/api/config"))
            {
                cfgReq.timeout = 6;
                yield return cfgReq.SendWebRequest();
                if (cfgReq.result == UnityWebRequest.Result.Success)
                {
                    string cfgObj = JsonExtractObject(cfgReq.downloadHandler.text, "config");
                    if (!string.IsNullOrEmpty(cfgObj)) ApplyConfigJson(cfgObj, false);
                }
            }

            // 3. Load player profile from Cloud DB (or register local profile if first time)
            string playerUrl = BaseUrl + "/api/player/" + UnityWebRequest.EscapeURL(PlayerId);
            using (var req = UnityWebRequest.Get(playerUrl))
            {
                Authorize(req);
                req.timeout = 8;
                yield return req.SendWebRequest();
                if(account!=CurrentSessionId)yield break;
                if (req.result != UnityWebRequest.Result.Success)
                {
                    if (CheckSessionReplaced(req)) yield break;
                    initialSyncDone = true;
                    SetStatus(false, GundamGame.Loc.Get("text.6fd217e0f4b4"));
                    yield break;
                }

                string body = req.downloadHandler.text;
                bool exists = JsonExtractBool(body, "exists");
                if (exists)
                {
                    int remoteVersion=JsonExtractInt(body,"version",0);
                    if(PlayerPrefs.GetInt(PendingKey,0)>0&&ServerVersion>0)
                    {
                        initialSyncDone=true;
                        if(remoteVersion!=ServerVersion)
                        {
                            syncConflict=true;
                            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath,"cloud-conflict-"+account+".json"),body);
                            SetStatus(false,GundamGame.Loc.Get("cloud.conflict"));
                            yield break;
                        }
                        yield return UploadRoutine(PlayerProgress.ExportJson(),"Offline progress recovered");
                        yield break;
                    }
                    PlayerPrefs.SetInt(PendingKey,0);
                    string saveObj = JsonExtractObject(body, "saveData");
                    if (!string.IsNullOrEmpty(saveObj))
                    {
                        PlayerProgress.ImportFromCloud(saveObj);
                    }
                    ServerVersion = JsonExtractInt(body, "version", ServerVersion);
                    PlayerPrefs.SetInt(VersionKey,ServerVersion);
                    LastSyncLabel = DateTime.Now.ToString("HH:mm:ss");
                    initialSyncDone = true;
                    SetStatus(true, GundamGame.Loc.Format("text.e63d4f8145e3", ServerVersion));
                }
                else
                {
                    initialSyncDone = true;
                    yield return UploadRoutine(PlayerProgress.ExportJson(), "Initial profile registered from Unity");
                }
            }
        }

        IEnumerator UploadRoutine(string saveJson, string summary)
        {
            if(string.IsNullOrEmpty(AuthToken)||syncConflict)yield break;
            string account=CurrentSessionId;
            uploading = true;
            string url = BaseUrl + "/api/player/" + UnityWebRequest.EscapeURL(PlayerId);
            string payload = "{\"expectedVersion\":"+ServerVersion+",\"saveData\":" + saveJson + ",\"summary\":\"" + EscapeJson(summary) + "\"}";
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPUT))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                Authorize(req);
                req.timeout = 8;
                yield return req.SendWebRequest();
                if(account!=CurrentSessionId){uploading=false;yield break;}
                if (req.result == UnityWebRequest.Result.Success)
                {
                    ServerVersion = JsonExtractInt(req.downloadHandler.text, "version", ServerVersion + 1);
                    PlayerPrefs.SetInt(VersionKey,ServerVersion);
                    // A second local edit while this request ran remains pending.
                    if(saveJson==PlayerProgress.ExportJson())PlayerPrefs.SetInt("Gundam.Cloud.Pending."+CurrentSessionId,0);
                    PlayerPrefs.Save();
                    LastSyncLabel = DateTime.Now.ToString("HH:mm:ss");
                    SetStatus(true, GundamGame.Loc.Format("text.e63d4f8145e3", ServerVersion));
                }
                else
                {
                    if(CheckSessionReplaced(req)){uploading=false;yield break;}
                    if(req.responseCode==409){syncConflict=true;SetStatus(false,GundamGame.Loc.Get("cloud.conflict"));}
                    else {uploadQueued=true;uploadAt=Time.unscaledTime+15;}
                    SetStatus(false, GundamGame.Loc.Get("text.d705fe8b5053"));
                }
            }
            uploading = false;
        }

        IEnumerator ReportVictoryRoutine(string stageId, int credits, int fCores, string claimId)
        {
            // Victory has already been applied locally. Upload one versioned snapshot;
            // do not award it a second time through the additive server endpoint.
            yield return UploadRoutine(PlayerProgress.ExportJson(),"Victory "+stageId);
            yield break;
        }

        void StartWebSocketLoop()
        {
            StopWebSocketLoop();
            if(string.IsNullOrEmpty(AuthToken))return;
            wsCts = new CancellationTokenSource();
            var token = wsCts.Token;
            string wsUrl = BuildWebSocketUrl(BaseUrl, PlayerId);
            _ = Task.Run(() => WebSocketLoopAsync(wsUrl, token), token);
        }

        void StopWebSocketLoop()
        {
            if (wsCts == null) return;
            try { wsCts.Cancel(); } catch { }
            try { wsCts.Dispose(); } catch { }
            wsCts = null;
        }

        async Task WebSocketLoopAsync(string wsUrl, CancellationToken token)
        {
            var buffer = new byte[16384];
            while (!token.IsCancellationRequested)
            {
                using (var ws = new ClientWebSocket())
                {
                    try
                    {
                        if(!string.IsNullOrEmpty(AuthToken))ws.Options.SetRequestHeader("Authorization","Bearer "+AuthToken);
                        await ws.ConnectAsync(new Uri(wsUrl), token);
                        incomingWs.Enqueue("{\"event\":\"__ws_open\"}");

                        var sb = new StringBuilder();
                        while (ws.State == WebSocketState.Open && !token.IsCancellationRequested)
                        {
                            var res = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                            if (res.MessageType == WebSocketMessageType.Close)
                            {
                                if ((int?)ws.CloseStatus == 4001)
                                    incomingWs.Enqueue("{\"event\":\"session_replaced\"}");
                                break;
                            }
                            sb.Append(Encoding.UTF8.GetString(buffer, 0, res.Count));
                            if (res.EndOfMessage)
                            {
                                incomingWs.Enqueue(sb.ToString());
                                sb.Length = 0;
                            }
                        }
                    }
                    catch
                    {
                        // Reconnect silently on transient network/container restarts
                    }
                }

                incomingWs.Enqueue("{\"event\":\"__ws_closed\"}");
                try { await Task.Delay(4500, token); } catch { break; }
            }
        }

        // Server enforces one device per account: a newer login invalidates this
        // token (HTTP 401 AUTH_SESSION_REPLACED / WebSocket close 4001).
        public static bool CheckSessionReplaced(UnityWebRequest req)
        {
            if(req==null||req.responseCode!=401)return false;
            string body=req.downloadHandler!=null?req.downloadHandler.text:"";
            if(string.IsNullOrEmpty(body)||!body.Contains("AUTH_SESSION_REPLACED"))return false;
            AuthSession.HandleSessionReplaced();
            return true;
        }

        void HandleWebSocketMessage(string raw)
        {
            string owner=JsonExtractString(raw,"playerId");
            if(!string.IsNullOrEmpty(owner)&&owner!=CurrentSessionId)return;
            string evt = JsonExtractString(raw, "event");
            if (evt == "session_replaced")
            {
                AuthSession.HandleSessionReplaced();
                return;
            }
            if((evt=="player_updated"||evt=="cloud_gift")&&PlayerPrefs.GetInt(PendingKey,0)>0)
            {syncConflict=true;SetStatus(false,GundamGame.Loc.Get("cloud.conflict"));return;}
            if (evt == "__ws_open")
            {
                IsWebSocketLive = true;
                IsOnline = true;
                UpdateDockBadge();
                StateChanged?.Invoke();
                return;
            }
            if (evt == "__ws_closed")
            {
                IsWebSocketLive = false;
                UpdateDockBadge();
                StateChanged?.Invoke();
                return;
            }
            if (evt == "room_updated" || evt == "room_launched" || evt == "battle_sync")
            {
                RoomEventReceived?.Invoke(evt, raw);
                if (evt == "room_launched")
                    ShowCloudToast(GundamGame.Loc.Get("text.11ebeb9c7e6e"), GundamGame.Loc.Get("text.d2220d64a1bd"));
                return;
            }
            if (evt == "cloud_gift")
            {
                string saveObj = JsonExtractObject(raw, "saveData");
                if (!string.IsNullOrEmpty(saveObj))
                    PlayerProgress.ImportFromCloud(saveObj);
                ServerVersion = JsonExtractInt(raw, "version", ServerVersion);
                LastSyncLabel = DateTime.Now.ToString("HH:mm:ss");
                string note = JsonExtractString(raw, "note");
                string detail = JsonExtractString(raw, "detail");
                SetStatus(true, GundamGame.Loc.Format("text.e63d4f8145e3", ServerVersion));
                ShowCloudToast(string.IsNullOrEmpty(note) ? GundamGame.Loc.Get("text.2755873eb0b1") : note.ToUpperInvariant(), detail);
                return;
            }
            if (evt == "player_updated")
            {
                string saveObj = JsonExtractObject(raw, "saveData");
                if (!string.IsNullOrEmpty(saveObj))
                    PlayerProgress.ImportFromCloud(saveObj);
                ServerVersion = JsonExtractInt(raw, "version", ServerVersion);
                LastSyncLabel = DateTime.Now.ToString("HH:mm:ss");
                SetStatus(true, GundamGame.Loc.Format("text.e63d4f8145e3", ServerVersion));
                return;
            }
            if (evt == "config_updated")
            {
                string cfgObj = JsonExtractObject(raw, "config");
                if (!string.IsNullOrEmpty(cfgObj)) ApplyConfigJson(cfgObj, true);
            }
        }

        void ApplyConfigJson(string cfgObj, bool notify)
        {
            string title = JsonExtractString(cfgObj, "eventTitle");
            string banner = JsonExtractString(cfgObj, "eventBanner");
            float mult = JsonExtractFloat(cfgObj, "creditRewardMultiplier", 1f);
            if (!string.IsNullOrWhiteSpace(title)) LiveEventTitle = title;
            CreditRewardMultiplier = Mathf.Clamp(mult, .5f, 5f);
            ApplyLiveConfigToLobby();
            StateChanged?.Invoke();
            if (notify)
            {
                string detail = string.IsNullOrEmpty(banner)
                    ? GundamGame.Loc.Format("text.1ce058074446", GundamGame.Loc.Text(LiveEventTitle), CreditRewardMultiplier)
                    : $"{GundamGame.Loc.Text(LiveEventTitle)}  ·  {banner}";
                ShowCloudToast(GundamGame.Loc.Get("text.0e1d25121d25"), detail);
            }
        }

        void ApplyLiveConfigToLobby()
        {
            if (string.IsNullOrEmpty(LiveEventTitle)) return;
            var dash = FindFirstObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (dash)
            {
                string translated = GundamGame.Loc.Text(LiveEventTitle);
                dash.eventTitle = translated;
                if (dash.eventTitleLabel) dash.eventTitleLabel.text = translated;
            }
        }

        void SetStatus(bool online, string text)
        {
            IsOnline = online;
            StatusText = text;
            UpdateDockBadge();
            StateChanged?.Invoke();
        }

        void CacheDockLabel()
        {
            if (dockStatusLabel) return;
            var dash = FindFirstObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            if (!dash || !dash.unitLabel) return;
            var layout = dash.unitLabel.transform.parent ? dash.unitLabel.transform.parent.parent : null;
            if (!layout) return;
            var dock = layout.Find("Dock status");
            if (dock) dockStatusLabel = dock.GetComponent<TMP_Text>();
        }

        void UpdateDockBadge()
        {
            CacheDockLabel();
            if (!dockStatusLabel) return;
            var vf = AuthSession.FindVietnameseFont(dockStatusLabel.font);
            if (vf && dockStatusLabel.font != vf) dockStatusLabel.font = vf;
            if (IsOnline && IsWebSocketLive)
            {
                dockStatusLabel.text = GundamGame.Loc.Format("text.dbd5f0d79426", ServerVersion);
                dockStatusLabel.color = new Color(.24f, .90f, .62f, 1f);
            }
            else if (IsOnline)
            {
                dockStatusLabel.text = GundamGame.Loc.Format("text.9ac0b2ac0b30", ServerVersion);
                dockStatusLabel.color = ProgressionUi.Cyan;
            }
            else
            {
                dockStatusLabel.text = GundamGame.Loc.Get("legacy.label325");
                dockStatusLabel.color = ProgressionUi.Muted;
            }
        }

        void ShowCloudToast(string heading, string detail)
        {
            EnsureToastUi();
            if (!toastGroup) return;
            toastTitle.text = heading;
            toastBody.text = detail ?? "";
            toastUntil = Time.unscaledTime + 4.5f;
        }

        void EnsureToastUi()
        {
            if (toastGroup) return;
            var dash = FindFirstObjectByType<HomeLobbyDashboard>(FindObjectsInactive.Include);
            var font = AuthSession.FindVietnameseFont(dash && dash.unitLabel ? dash.unitLabel.font : null);
            if (!font) return;

            var canvasGo = new GameObject("Cloud Toast Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 320;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            var card = ProgressionUi.Shape("Cloud Toast Card", canvasGo.transform, 640, 106, 640, 82,
                new Color(.02f, .08f, .13f, .96f), ProgressionUi.Cyan);
            card.geometry = LobbyShape.Geometry.Panel;
            card.cut = 12f;
            card.thickness = 1.5f;
            var accent = ProgressionUi.Shape("Accent", card.transform, 0, 0, 6, 82, new Color(.24f, .90f, .62f, 1f), Color.clear);
            accent.geometry = LobbyShape.Geometry.Box;

            toastTitle = ProgressionUi.Text("Title", "", card.transform, font, 22, 12, 600, 28, 20, ProgressionUi.Cyan);
            toastTitle.enableAutoSizing = false;
            toastBody = ProgressionUi.Text("Body", "", card.transform, font, 22, 42, 600, 28, 19, Color.white);
            toastBody.enableAutoSizing = false;

            toastGroup = card.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;
        }

        static string NormalizeUrl(string url)
        {
            string s = (url ?? "").Trim();
            if (string.IsNullOrEmpty(s)) s = DefaultBaseUrl;
            if (!s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                s = "http://" + s;
            return s.TrimEnd('/');
        }

        static string BuildWebSocketUrl(string baseUrl, string playerId)
        {
            string wsBase = baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? "wss://" + baseUrl.Substring(8)
                : baseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    ? "ws://" + baseUrl.Substring(7)
                    : "ws://" + baseUrl;
            return wsBase + "/ws/" + Uri.EscapeDataString(playerId);
        }

        static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
        }

        // Minimal, allocation-light JSON property extractors (IL2CPP-safe, no external package needed)
        static int FindValueStart(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return -1;
            string token = "\"" + key + "\"";
            int idx = 0;
            while ((idx = json.IndexOf(token, idx, StringComparison.Ordinal)) >= 0)
            {
                int i = idx + token.Length;
                while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
                if (i < json.Length && json[i] == ':')
                {
                    i++;
                    while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
                    return i;
                }
                idx += token.Length;
            }
            return -1;
        }

        static string JsonExtractObject(string json, string key)
        {
            int start = FindValueStart(json, key);
            if (start < 0 || start >= json.Length || json[start] != '{') return null;
            int depth = 0;
            bool inString = false;
            for (int i = start; i < json.Length; i++)
            {
                char c = json[i];
                if (inString)
                {
                    if (c == '\\') { i++; continue; }
                    if (c == '"') inString = false;
                    continue;
                }
                if (c == '"') inString = true;
                else if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0) return json.Substring(start, i - start + 1);
                }
            }
            return null;
        }

        static string JsonExtractString(string json, string key)
        {
            int start = FindValueStart(json, key);
            if (start < 0 || start >= json.Length || json[start] != '"') return "";
            var sb = new StringBuilder();
            for (int i = start + 1; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '\\' && i + 1 < json.Length)
                {
                    char next = json[++i];
                    sb.Append(next == 'n' ? '\n' : next == 't' ? '\t' : next);
                    continue;
                }
                if (c == '"') break;
                sb.Append(c);
            }
            return sb.ToString();
        }

        static bool JsonExtractBool(string json, string key)
        {
            int start = FindValueStart(json, key);
            return start >= 0 && start + 4 <= json.Length && json.Substring(start, 4) == "true";
        }

        static int JsonExtractInt(string json, string key, int fallback)
        {
            int start = FindValueStart(json, key);
            if (start < 0) return fallback;
            int end = start;
            while (end < json.Length && (char.IsDigit(json[end]) || (end == start && json[end] == '-'))) end++;
            return int.TryParse(json.Substring(start, end - start), out int v) ? v : fallback;
        }

        static float JsonExtractFloat(string json, string key, float fallback)
        {
            int start = FindValueStart(json, key);
            if (start < 0) return fallback;
            int end = start;
            while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '.' || (end == start && json[end] == '-'))) end++;
            return float.TryParse(json.Substring(start, end - start), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
        }
    }
}
