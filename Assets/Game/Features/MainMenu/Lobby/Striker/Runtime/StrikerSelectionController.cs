using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GundamLobby
{
    [DefaultExecutionOrder(100)]
    public class StrikerSelectionController : MonoBehaviour
    {
        public const string PreferenceKey = "GundamLobby.ActiveStriker";
        [Header("Editable roster and presentation")]
        public StrikerCatalog catalog;
        public int defaultIndex = 1;
        public StrikerRosterCard[] cards;
        public GameObject selectionCanvas, lobbyCanvas, previewMount;
        public HomeLobbyController lobby;
        public InventoryPanel inventory;
        public Camera lobbyCamera;
        public Button confirmButton;
        public TMP_Text nameLabel, serialLabel, roleLabel, powerLabel, statusLabel, counterLabel;
        public TMP_Text[] statValues;
        public CanvasGroup toast;
        public TMP_Text toastLabel;
        public int SelectedIndex { get; private set; }
        public int EquippedIndex { get; private set; }
        public bool IsOpen => selectionCanvas && selectionCanvas.activeSelf;
        public GameObject PreviewModel => previewModel;
        GameObject previewModel;
        Vector3 cameraPosition;
        Quaternion cameraRotation;
        Vector3 homeBaseCameraPosition;
        Quaternion homeBaseCameraRotation;
        float homeBaseFov;
        float cameraFov, toastUntil;
        bool pivotWasActive, lobbyWasEnabled;
        int screenW, screenH;
        int walletVersion = -1;
        TMP_Text creditsHeaderText, crystalsHeaderText;
        Button strikerCloseXButton;
        Coroutine deferredFrameCoroutine;

        sealed class PreviewNormalizationMarker : MonoBehaviour
        {
            public Vector3 baseLocalScale;
            public bool captured;
        }

        public static Bounds NormalizePedestalModel(GameObject model, Transform mount, string unitId = "")
        {
            if (!model) return default;
            var marker = model.GetComponent<PreviewNormalizationMarker>();
            if (!marker)
            {
                marker = model.AddComponent<PreviewNormalizationMarker>();
                marker.baseLocalScale = model.transform.localScale;
                marker.captured = true;
            }
            model.transform.localScale = marker.baseLocalScale;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            var renderers = model.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0) return default;
            foreach (var r in renderers)
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            float rawHeight = Mathf.Max(0.1f, bounds.size.y);
            bool isExtreme = (!string.IsNullOrEmpty(unitId) && unitId.IndexOf("Extreme", System.StringComparison.OrdinalIgnoreCase) >= 0)
                || model.name.IndexOf("Extreme", System.StringComparison.OrdinalIgnoreCase) >= 0;
            // Match Extreme Gundam (whose tall wings & child offset inflate visual bulk) proportionally to Unicorn on the pedestal.
            float targetHeight = isExtreme ? 7.35f : Mathf.Clamp(rawHeight, 7.6f, 8.35f);
            float scaleFactor = targetHeight / rawHeight;
            model.transform.localScale = marker.baseLocalScale * scaleFactor;

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            Vector3 pivotWorld = mount ? mount.position : model.transform.position;
            // Gundam Preview Pivot & Striker Preview Mount sit at y=0.79 above the Hangar pedestal floor (y≈0).
            float pedestalFloorY = pivotWorld.y > 0.4f ? 0.02f : pivotWorld.y;
            model.transform.position += new Vector3(
                pivotWorld.x - bounds.center.x,
                pedestalFloorY - bounds.min.y,
                pivotWorld.z - bounds.center.z);

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        void Awake()
        {
            selectionCanvas.SetActive(false);
            previewMount.SetActive(false);
            SelectedIndex = EquippedIndex = Mathf.Clamp(defaultIndex, 0, catalog.units.Length - 1);
            homeBaseCameraPosition = lobbyCamera.transform.position;
            homeBaseCameraRotation = lobbyCamera.transform.rotation;
            homeBaseFov = lobbyCamera.fieldOfView;
        }

        void OnEnable()
        {
            AuthSession.Authenticated += SyncFromAccount;
        }

        void OnDisable()
        {
            AuthSession.Authenticated -= SyncFromAccount;
        }

        void Start()
        {
            SyncFromAccount();
        }

        public void SyncFromAccount()
        {
            if (!catalog || catalog.units == null || catalog.units.Length == 0) return;
            string desired = AuthSession.IsAuthenticated ? PlayerProgress.ActiveGundam : PlayerPrefs.GetString(PreferenceKey, "Unicorn");
            int saved = System.Array.FindIndex(catalog.units, u => u.id == desired);
            if (saved < 0) saved = System.Array.FindIndex(catalog.units, u => u.id == "Unicorn");
            if (saved < 0) saved = Mathf.Clamp(defaultIndex, 0, catalog.units.Length - 1);
            SelectedIndex = EquippedIndex = saved;
            ApplyToLobby(catalog.units[EquippedIndex]);
            FrameLobbyUnit(catalog.units[EquippedIndex]);
        }

        public void Open()
        {
            if (IsOpen) return;
            if (inventory && inventory.IsOpen) inventory.Close();
            cameraPosition = lobbyCamera.transform.position;
            cameraRotation = lobbyCamera.transform.rotation;
            cameraFov = lobbyCamera.fieldOfView;
            lobbyWasEnabled = lobby.enabled;
            pivotWasActive = lobby.modelPivot.gameObject.activeSelf;
            lobby.enabled = false;
            lobby.modelPivot.gameObject.SetActive(false);
            lobbyCanvas.SetActive(false);
            selectionCanvas.SetActive(true);
            previewMount.SetActive(true);
            FitScreen();
            EnsureHeaderWalletAndClose();
            RefreshHeaderCurrencies(force: true);
            Select(EquippedIndex);
            toast.alpha = 0;
        }

        void EnsureHeaderWalletAndClose()
        {
            if (!selectionCanvas) return;
            var root = selectionCanvas.transform.childCount > 0 ? selectionCanvas.transform.GetChild(0) : selectionCanvas.transform;
            // Hide all legacy static hexagon icons/amounts (indices 0..3) and replace with Lobby-matched CREDITS / CRYSTALS pills.
            for (int i = 0; i < 4; i++)
            {
                var legacyIcon = root.Find("Resource icon " + i); if (legacyIcon) legacyIcon.gameObject.SetActive(false);
                var legacyAmt = root.Find("Resource amount " + i); if (legacyAmt) legacyAmt.gameObject.SetActive(false);
            }

            var font = AuthSession.FindVietnameseFont(nameLabel ? nameLabel.font : null);
            if (!creditsHeaderText && font)
            {
                var pillFill = new Color(.043f, .110f, .157f, 1f);
                var pillBorder = new Color(.149f, .259f, .314f, 1f);
                var socketFill = new Color(.067f, .173f, .224f, 1f);
                var nameColor = new Color(.510f, .631f, .694f, 1f);
                var amountColor = new Color(.882f, .937f, .961f, 1f);
                var plusColor = new Color(.404f, .561f, .639f, 1f);

                string[] keys = { "CREDITS", "CRYSTALS" };
                LobbyHeaderIcon.Symbol[] symbols = { LobbyHeaderIcon.Symbol.Credits, LobbyHeaderIcon.Symbol.Crystal };
                Color[] tints = { new Color(.886f, .773f, .459f, 1f), new Color(.318f, .780f, .957f, 1f) };
                float[] xs = { 1482f, 1668f };
                float pillW = 174f, pillH = 48f, pillY = 6f;

                for (int i = 0; i < 2; i++)
                {
                    string serviceKey = keys[i];
                    var pill = ProgressionUi.Shape("Resource Card " + serviceKey, root, xs[i], pillY, pillW, pillH, pillFill, pillBorder);
                    pill.geometry = LobbyShape.Geometry.Panel;
                    pill.cut = 6f;
                    pill.thickness = 1f;
                    pill.raycastTarget = true;

                    var btn = pill.gameObject.AddComponent<Button>();
                    btn.targetGraphic = pill;
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(() =>
                    {
                        var dash = FindFirstObjectByType<HomeLobbyDashboard>();
                        if (dash) LobbyServices.For(dash).Open(serviceKey);
                    });
                    var hover = pill.gameObject.AddComponent<LobbyHover>();
                    hover.surface = pill;
                    hover.normal = pillFill;
                    hover.hover = new Color(.071f, .224f, .290f, 1f);
                    hover.pressed = new Color(.094f, .325f, .416f, 1f);
                    hover.duration = .18f;

                    var socket = ProgressionUi.Shape("Icon socket", pill.transform, 8f, 9f, 30f, 30f, socketFill, Color.clear);
                    socket.geometry = LobbyShape.Geometry.Panel;
                    socket.cut = 4f;

                    var symRt = ProgressionUi.Rect("Currency symbol", pill.transform, 11f, 12f, 24f, 24f);
                    symRt.gameObject.AddComponent<CanvasRenderer>();
                    var sym = symRt.gameObject.AddComponent<LobbyHeaderIcon>();
                    sym.symbol = symbols[i];
                    sym.color = tints[i];
                    sym.raycastTarget = false;

                    var lblName = ProgressionUi.Text("Resource name", serviceKey, pill.transform, font, 46f, 4f, 102f, 16f, 12, nameColor);
                    lblName.enableAutoSizing = false;
                    lblName.textWrappingMode = TextWrappingModes.NoWrap;

                    var lblAmt = ProgressionUi.Text("Resource amount", "0", pill.transform, font, 45f, 20f, 120f, 25f, 21, amountColor);
                    lblAmt.enableAutoSizing = true;
                    lblAmt.fontSizeMin = 14f;
                    lblAmt.fontSizeMax = 21f;
                    lblAmt.textWrappingMode = TextWrappingModes.NoWrap;
                    lblAmt.overflowMode = TextOverflowModes.Overflow;

                    var plusRt = ProgressionUi.Rect("Add resource", pill.transform, pillW - 20f, 7f, 11f, 11f);
                    plusRt.gameObject.AddComponent<CanvasRenderer>();
                    var plus = plusRt.gameObject.AddComponent<LobbyHeaderIcon>();
                    plus.symbol = LobbyHeaderIcon.Symbol.Plus;
                    plus.color = plusColor;
                    plus.raycastTarget = false;

                    if (i == 0) creditsHeaderText = lblAmt;
                    else crystalsHeaderText = lblAmt;
                }
            }

            if (!strikerCloseXButton && font)
            {
                strikerCloseXButton = ProgressionUi.Button("Striker Close X", "X", root, font, 1854f, 8f, 44f, 44f, Close, false);
                strikerCloseXButton.transform.SetAsLastSibling();
                var xShape = strikerCloseXButton.GetComponent<LobbyShape>();
                if (xShape)
                {
                    xShape.color = new Color(.24f, .06f, .09f, .96f);
                    xShape.border = new Color(.95f, .42f, .44f, .95f);
                    xShape.cut = 8f;
                    xShape.thickness = 1.6f;
                    xShape.SetVerticesDirty();
                }
                var xHover = strikerCloseXButton.GetComponent<LobbyHover>();
                if (xHover)
                {
                    xHover.normal = new Color(.24f, .06f, .09f, .96f);
                    xHover.hover = new Color(.42f, .11f, .15f, 1f);
                    xHover.pressed = new Color(.56f, .14f, .18f, 1f);
                }
                var xLbl = strikerCloseXButton.GetComponentInChildren<TMP_Text>();
                if (xLbl)
                {
                    xLbl.enableAutoSizing = false;
                    xLbl.fontSize = 21f;
                    xLbl.fontStyle = FontStyles.Bold;
                    xLbl.color = Color.white;
                }
            }
        }

        void RefreshHeaderCurrencies(bool force = false)
        {
            if (!force && walletVersion == PlayerProgress.Version) return;
            walletVersion = PlayerProgress.Version;
            if (creditsHeaderText) creditsHeaderText.text = PlayerProgress.Credits.ToString("N0");
            if (crystalsHeaderText) crystalsHeaderText.text = PlayerProgress.Crystals.ToString("N0");
        }

        public void Select(int index)
        {
            if (index < 0 || index >= catalog.units.Length) return;
            SelectedIndex = index;
            StrikerDefinition unit = catalog.units[index];
            if (previewModel) { previewModel.SetActive(false); Destroy(previewModel); }
            previewMount.transform.position = lobby.modelPivot.position;
            previewMount.transform.rotation = Quaternion.Euler(0, -12, 0);
            previewModel = Instantiate(unit.prefab, previewMount.transform);
            previewModel.name = "Striker Preview / " + unit.id;var skin=previewModel.AddComponent<GundamSkinBinding>();skin.unitId=unit.id;
            NormalizePedestalModel(previewModel, previewMount.transform, unit.id);
            nameLabel.text = unit.displayName;
            serialLabel.text = unit.code;
            roleLabel.text = VietnameseLocalizer.Translate(unit.role) + "  /  CẤP " + PlayerProgress.UnitLevel(unit.id);
            powerLabel.text = unit.power.ToString("N0");
            counterLabel.text = (index + 1).ToString("00") + " / " + catalog.units.Length.ToString("00");
            bool vi = VietnameseLocalizer.IsVietnamese;
            var values = EnglishLobbyStats.Specification(unit);
            string[] names = vi
                ? new[] { "HP TỐI ĐA", "TẤN CÔNG", "PHÒNG THỦ", "TỐC ĐỘ", "PHÁ GIÁP", "GIÁP", "KỸ NĂNG 1", "KỸ NĂNG 2", "KỸ NĂNG 3", "TUYỆT CHIÊU", "BURST TỐI ĐA", "TIÊU HAO CHIÊU", "HỒI MỖI LƯỢT", "GIÁ TUYỆT CHIÊU" }
                : new[] { "MAX HP", "ATTACK", "DEFENSE", "SPEED", "BREAK", "ARMOR", "SKILL 1", "SKILL 2", "SKILL 3", "ULTIMATE", "MAX BURST", "SKILL COST", "TURN GAIN", "ULTIMATE COST" };
            var viFont = AuthSession.FindVietnameseFont(nameLabel ? nameLabel.font : null);
            for (int i = 0; i < statValues.Length; i++)
            {
                statValues[i].transform.parent.gameObject.SetActive(i < values.Length);
                if (i >= values.Length) continue;
                string renderedVal = values[i];
                if (vi)
                {
                    renderedVal = renderedVal
                        .Replace("Psycho-Frame Awakening", "KHUNG TÂM LINH THỨC TỈNH")
                        .Replace("PSYCHO-FRAME Awakening", "KHUNG TÂM LINH THỨC TỈNH")
                        .Replace("PSYCHO-FRAME AWAKENING", "KHUNG TÂM LINH THỨC TỈNH")
                        .Replace("Awakening", "THỨC TỈNH")
                        .Replace("AWAKENING", "THỨC TỈNH")
                        .Replace("FULL BURST", "TUYỆT CHIÊU")
                        .Replace("START 2", "KHỞI ĐẦU 2")
                        .Replace("/ TURN", "/ LƯỢT");
                }
                statValues[i].text = renderedVal;
                if (viFont && statValues[i].font != viFont) statValues[i].font = viFont;

                // Prevent left-label / right-value overlap by assigning clean per-group column widths (total row = 362px).
                float labelW = i < 6 ? 190f : (i < 10 ? 104f : 150f);
                float valueX = labelW + 6f;
                float valueW = Mathf.Max(120f, 362f - valueX);

                var labelTr = statValues[i].transform.parent.Find("Label");
                if (labelTr)
                {
                    var labelTxt = labelTr.GetComponent<TMP_Text>();
                    if (labelTxt)
                    {
                        if (viFont && labelTxt.font != viFont) labelTxt.font = viFont;
                        labelTxt.text = names[i];
                        labelTxt.rectTransform.anchoredPosition = new Vector2(0f, 0f);
                        labelTxt.rectTransform.sizeDelta = new Vector2(labelW, 28f);
                        labelTxt.enableAutoSizing = true;
                        labelTxt.fontSizeMin = 12.5f;
                        labelTxt.fontSizeMax = i < 6 ? 19f : 17f;
                        labelTxt.textWrappingMode = TextWrappingModes.NoWrap;
                        labelTxt.overflowMode = TextOverflowModes.Ellipsis;
                    }
                }

                statValues[i].rectTransform.anchoredPosition = new Vector2(valueX, 0f);
                statValues[i].rectTransform.sizeDelta = new Vector2(valueW, 28f);
                statValues[i].alignment = TextAlignmentOptions.MidlineRight;
                statValues[i].enableAutoSizing = true;
                statValues[i].fontSizeMin = 11.5f;
                statValues[i].fontSizeMax = i < 6 ? 21f : (i < 10 ? 17.5f : 18.5f);
                statValues[i].textWrappingMode = TextWrappingModes.NoWrap;
                statValues[i].overflowMode = TextOverflowModes.Ellipsis;
            }
            bool owned = PlayerProgress.OwnsGundam(unit.id);
            int unitPrice = GundamGame.Administration.AdminAuthorizationService.FreePurchase ? 0 : PlayerProgress.Rules.GundamPrice(unit.id);
            bool canAfford = PlayerProgress.Credits >= unitPrice;
            bool canConfirm = owned ? (index != EquippedIndex) : canAfford;

            statusLabel.text = index == EquippedIndex
                ? (vi ? "GUNDAM ĐANG DÙNG" : "ACTIVE STRIKER")
                : (owned ? (vi ? "ĐÃ MUA  ·  SẴN SÀNG TRANG BỊ" : "OWNED  ·  READY TO EQUIP")
                         : (vi ? "CHƯA MỞ KHÓA  ·  " + unitPrice.ToString("N0") + " CREDITS" : "LOCKED  ·  " + unitPrice.ToString("N0") + " CREDITS"));
            confirmButton.interactable = canConfirm;
            var hover = confirmButton.GetComponent<LobbyHover>();
            var btnShape = confirmButton.GetComponent<LobbyShape>();
            Color btnColor = !owned
                ? (canAfford ? new Color(.031f, .486f, .671f) : new Color(.12f, .16f, .20f, .88f))
                : (index == EquippedIndex ? new Color(.06f, .22f, .18f, .92f) : new Color(.031f, .486f, .671f));
            if (hover)
            {
                hover.normal = btnColor;
                hover.enabled = canConfirm;
            }
            if (btnShape)
            {
                btnShape.color = btnColor;
                btnShape.border = canConfirm ? ProgressionUi.Cyan : (owned ? new Color(.35f, .95f, .66f, .85f) : new Color(.35f, .42f, .48f, .6f));
                btnShape.SetVerticesDirty();
            }
            if (confirmButton.targetGraphic) confirmButton.targetGraphic.color = btnColor;
            var confirmTxt = confirmButton.GetComponentInChildren<TMP_Text>();
            if (confirmTxt)
            {
                if (viFont && confirmTxt.font != viFont) confirmTxt.font = viFont;
                confirmTxt.text = !owned
                    ? (canAfford ? (vi ? "MUA  " + unitPrice.ToString("N0") + " CREDITS" : "BUY  " + unitPrice.ToString("N0") + " CREDITS")
                                 : (vi ? "KHÔNG ĐỦ CREDITS (" + unitPrice.ToString("N0") + ")" : "INSUFFICIENT CREDITS (" + unitPrice.ToString("N0") + ")"))
                    : (index == EquippedIndex ? (vi ? "ĐANG TRANG BỊ" : "EQUIPPED") : (vi ? "CHỌN GUNDAM NÀY" : "SELECT GUNDAM"));
                confirmTxt.color = canConfirm ? Color.white : (owned ? new Color(.45f, .96f, .72f) : new Color(.62f, .70f, .76f));
                confirmTxt.enableAutoSizing = true;
                confirmTxt.fontSizeMin = 14f;
                confirmTxt.fontSizeMax = 21f;
                confirmTxt.textWrappingMode = TextWrappingModes.NoWrap;
            }
            for (int i = 0; i < cards.Length; i++) cards[i].Bind(catalog.units[i], i == index, i == EquippedIndex);
            FramePreview(unit.id);
            if (deferredFrameCoroutine != null) StopCoroutine(deferredFrameCoroutine);
            deferredFrameCoroutine = StartCoroutine(DeferredFramePreviewRoutine(unit.id));
        }

        System.Collections.IEnumerator DeferredFramePreviewRoutine(string unitId)
        {
            yield return null;
            if (!IsOpen || !previewModel) yield break;
            NormalizePedestalModel(previewModel, previewMount ? previewMount.transform : null, unitId);
            FramePreview(unitId);
            deferredFrameCoroutine = null;
        }

        void FramePreview(string unitId = "")
        {
            if (!previewModel || !lobbyCamera) return;
            var renderers = previewModel.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            foreach (var r in renderers)
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            Vector3 target = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * .52f, bounds.center.z);
            float aspect = Mathf.Max(.8f, Screen.width / (float)Mathf.Max(1, Screen.height));
            float distance = Mathf.Max(bounds.size.y * 2.45f, bounds.size.x * 2.35f / aspect, 21.5f);
            lobbyCamera.transform.position = target + new Vector3(.95f, -.35f, -distance);
            lobbyCamera.transform.LookAt(target);
            lobbyCamera.fieldOfView = 34;
        }

        public void RotatePreview(float degrees) { if (IsOpen) previewMount.transform.Rotate(0, degrees, 0, Space.Self); }
        public void ZoomPreview(float amount) { if (IsOpen) lobbyCamera.fieldOfView = Mathf.Clamp(lobbyCamera.fieldOfView + amount, 24, 48); }

        public void ConfirmSelection()
        {
            if (!IsOpen) return;
            var unit = catalog.units[SelectedIndex];
            if(!PlayerProgress.OwnsGundam(unit.id)&&!PlayerProgress.BuyGundam(unit.id,out var purchaseMessage))
            {
                int price = GundamGame.Administration.AdminAuthorizationService.FreePurchase ? 0 : PlayerProgress.Rules.GundamPrice(unit.id);
                if (PlayerProgress.Credits < price)
                    purchaseMessage = $"Không đủ Credits! Cần {price:N0} CREDITS (hiện có {PlayerProgress.Credits:N0})";
                toastLabel.text=purchaseMessage;toastUntil=Time.unscaledTime+3.5f;return;
            }
            RefreshHeaderCurrencies(force: true);
            EquippedIndex = SelectedIndex;
            PlayerProgress.SetActiveGundam(unit.id);
            PlayerPrefs.SetString(PreferenceKey, unit.id);
            PlayerPrefs.Save();
            ApplyToLobby(unit);
            Close();
            FrameLobbyUnit(unit);
            lobby.ShowComingSoon();
            if (lobby.toastLabel) lobby.toastLabel.text = "ĐÃ CHỌN " + unit.displayName;
        }

        public bool EquipUnitById(string id)
        {
            if (!catalog || catalog.units == null || !PlayerProgress.OwnsGundam(id)) return false;
            int idx = System.Array.FindIndex(catalog.units, u => u.id == id);
            if (idx < 0) return false;
            SelectedIndex = EquippedIndex = idx;
            var unit = catalog.units[idx];
            PlayerProgress.SetActiveGundam(unit.id);
            PlayerPrefs.SetString(PreferenceKey, unit.id);
            PlayerPrefs.Save();
            ApplyToLobby(unit);
            FrameLobbyUnit(unit);
            return true;
        }

        void ApplyToLobby(StrikerDefinition unit)
        {
            lobby.ReplaceGundam(unit.prefab, unit.displayName, unit.role, PlayerProgress.UnitLevel(unit.id));
            if (inventory) inventory.SetPreviewModel(unit.prefab);
        }

        void FrameLobbyUnit(StrikerDefinition unit)
        {
            var model = lobby.PreviewModel ? lobby.PreviewModel : unit.prefab;
            if (!model) return;
            Bounds bounds = NormalizePedestalModel(model, lobby.modelPivot, unit != null ? unit.id : "");
            if (bounds.size.y <= 0.01f)
            {
                var renderers = model.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) return;
                bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            }
            float ratio = Mathf.Clamp(bounds.size.y / 8.35f, .86f, 1.05f);
            Vector3 ground = lobby.modelPivot.position;
            lobbyCamera.transform.SetPositionAndRotation(ground + (homeBaseCameraPosition - ground) * ratio, homeBaseCameraRotation);
            lobbyCamera.fieldOfView = homeBaseFov;
        }

        public void Close()
        {
            if (!IsOpen) return;
            selectionCanvas.SetActive(false);
            previewMount.SetActive(false);
            if (previewModel) { previewModel.SetActive(false); Destroy(previewModel); previewModel = null; }
            lobbyCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            lobbyCamera.fieldOfView = cameraFov;
            lobby.modelPivot.gameObject.SetActive(pivotWasActive);
            lobbyCanvas.SetActive(true);
            lobby.enabled = lobbyWasEnabled;
        }

        public void Notify() { LobbyServices.For(FindFirstObjectByType<HomeLobbyDashboard>()).Open("ITEM GUIDE"); }
        void FitScreen()
        {
            screenW = Screen.width; screenH = Screen.height;
            selectionCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight = screenW / (float)Mathf.Max(1, screenH) >= 16f / 9f ? 1 : 0;
        }
        void Update()
        {
            if (!IsOpen || LobbyServices.BlocksInput) return;
            if (screenW != Screen.width || screenH != Screen.height) FitScreen();
            RefreshHeaderCurrencies();
            toast.alpha = Mathf.MoveTowards(toast.alpha, Time.unscaledTime < toastUntil ? 1 : 0, Time.unscaledDeltaTime * 7);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
            else if (Keyboard.current.enterKey.wasPressedThisFrame) ConfirmSelection();
            else if (Keyboard.current.downArrowKey.wasPressedThisFrame) Select((SelectedIndex + 1) % catalog.units.Length);
            else if (Keyboard.current.upArrowKey.wasPressedThisFrame) Select((SelectedIndex + catalog.units.Length - 1) % catalog.units.Length);
#endif
        }
    }
}
