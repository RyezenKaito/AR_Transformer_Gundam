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
        int screenW, screenH, lastProgressVersion = -1;
        readonly TMP_Text[] walletLabels = new TMP_Text[2];
        bool headerSynced;

        void Awake()
        {
            SyncHeaderAndRightPanelWithHomeLobby();
            selectionCanvas.SetActive(false);
            previewMount.SetActive(false);
            SelectedIndex = EquippedIndex = Mathf.Clamp(defaultIndex, 0, catalog.units.Length - 1);
            homeBaseCameraPosition = lobbyCamera.transform.position;
            homeBaseCameraRotation = lobbyCamera.transform.rotation;
            homeBaseFov = lobbyCamera.fieldOfView;
        }

        void SyncHeaderAndRightPanelWithHomeLobby()
        {
            if (headerSynced || !selectionCanvas) return;
            headerSynced = true;
            var screen = selectionCanvas.transform.Find("Switch Break Striker Screen");
            if (!screen) return;

            // 1. Replace old hardcoded 4-resource display with Home Lobby's live CREDITS & CRYSTALS pills
            for (int i = 0; i < 4; i++)
            {
                var ic = screen.Find("Resource icon " + i);
                if (ic) ic.gameObject.SetActive(false);
                var am = screen.Find("Resource amount " + i);
                if (am) am.gameObject.SetActive(false);
            }

            TMP_FontAsset font = nameLabel ? nameLabel.font : Resources.FindObjectsOfTypeAll<TMP_FontAsset>()[0];
            var pillFill = new Color(.043f, .110f, .157f, 1f);
            var pillBorder = new Color(.149f, .259f, .314f, 1f);
            var socketFill = new Color(.067f, .173f, .224f, 1f);
            var nameColor = new Color(.510f, .631f, .694f, 1f);
            var amountColor = new Color(.882f, .937f, .961f, 1f);
            var plusColor = new Color(.404f, .561f, .639f, 1f);
            string[] keys = { "CREDITS", "CRYSTALS" };
            LobbyHeaderIcon.Symbol[] syms = { LobbyHeaderIcon.Symbol.Credits, LobbyHeaderIcon.Symbol.Crystal };
            Color[] tints = { new Color(.886f, .773f, .459f), new Color(.318f, .780f, .957f) };

            for (int i = 0; i < 2; i++)
            {
                string key = keys[i];
                float x = 1520f + i * 186f;
                var chip = ProgressionUi.Shape("Striker Pill " + key, screen, x, 8f, 174f, 44f, pillFill, pillBorder);
                chip.geometry = LobbyShape.Geometry.Panel;
                chip.cut = 6f;
                chip.thickness = 1f;
                chip.raycastTarget = true;
                var btn = chip.gameObject.AddComponent<Button>();
                btn.targetGraphic = chip;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { var d = FindFirstObjectByType<HomeLobbyDashboard>(); if (d) LobbyServices.For(d).Open(key); });
                var hover = chip.gameObject.AddComponent<LobbyHover>();
                hover.surface = chip; hover.normal = pillFill; hover.hover = new Color(.071f, .224f, .290f, 1f); hover.pressed = new Color(.094f, .325f, .416f, 1f);

                var socket = ProgressionUi.Shape("Socket", chip.transform, 8f, 8f, 28f, 28f, socketFill, Color.clear);
                socket.geometry = LobbyShape.Geometry.Panel; socket.cut = 4f;
                var symGo = ProgressionUi.Rect("Symbol", socket.transform, 3f, 3f, 22f, 22f);
                symGo.gameObject.AddComponent<CanvasRenderer>();
                var sym = symGo.gameObject.AddComponent<LobbyHeaderIcon>();
                sym.symbol = syms[i]; sym.color = tints[i]; sym.raycastTarget = false;

                var kLbl = ProgressionUi.Text("Key", key, chip.transform, font, 44f, 4f, 96f, 14f, 11f, nameColor);
                kLbl.enableAutoSizing = false;
                var valLbl = ProgressionUi.Text("Amount", "0", chip.transform, font, 44f, 17f, 102f, 22f, 18f, amountColor);
                valLbl.enableAutoSizing = true; valLbl.fontSizeMin = 13f; valLbl.fontSizeMax = 18f;
                walletLabels[i] = valLbl;
                var plus = ProgressionUi.Text("Plus", "+", chip.transform, font, 148f, 10f, 20f, 24f, 18f, plusColor);
                plus.alignment = TextAlignmentOptions.Center; plus.enableAutoSizing = false;
            }

            // 2. Match right-hand specification panel styling to Home Lobby card (opaque navy + cyan border, no hangar bleed)
            var specShade = screen.Find("Specification shade");
            if (specShade && specShade.TryGetComponent<LobbyShape>(out var shadeShape))
            {
                shadeShape.color = new Color(.022f, .062f, .094f, .96f);
                shadeShape.border = new Color(.129f, .275f, .329f, .92f);
                shadeShape.thickness = 1.2f;
                shadeShape.SetVerticesDirty();
            }
            var accent = ProgressionUi.Shape("Spec Top Accent", screen, 1480f, 60f, 440f, 3f, new Color(.125f, .785f, .965f, .85f), Color.clear);
            accent.geometry = LobbyShape.Geometry.Box;
        }

        void RefreshWalletPills()
        {
            if (walletLabels[0]) walletLabels[0].text = PlayerProgress.Credits.ToString("N0");
            if (walletLabels[1]) walletLabels[1].text = PlayerProgress.Crystals.ToString("N0");
        }

        void Start()
        {
            string stored = GundamGame.CombatDemo.PlayerSelectionData.EquippedId;
            int saved = System.Array.FindIndex(catalog.units, u => u.id == stored);
            if (saved >= 0) SelectedIndex = EquippedIndex = saved;
            ApplyToLobby(catalog.units[EquippedIndex]); FrameLobbyUnit(catalog.units[EquippedIndex]);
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
            Select(EquippedIndex);
            toast.alpha = 0;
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
            previewModel.transform.localPosition = Vector3.zero;
            previewModel.transform.localRotation = Quaternion.identity;
            nameLabel.text = unit.displayName;
            serialLabel.text = unit.code;
            roleLabel.text = unit.role + "  /  LV. " + PlayerProgress.UnitLevel(unit.id) + (string.IsNullOrEmpty(unit.gradeBadge) ? "" : "\n" + unit.gradeBadge);
            var scaled = EnglishLobbyStats.Numbers(unit);
            int livePower = scaled.Length >= 6 ? scaled[0] + scaled[1] * 4 + scaled[2] * 3 + scaled[3] * 2 + scaled[4] * 3 + scaled[5] : unit.power;
            powerLabel.text = livePower.ToString("N0");
            RefreshWalletPills();
            lastProgressVersion = PlayerProgress.Version;
            counterLabel.text = (index + 1).ToString("00") + " / " + catalog.units.Length.ToString("00");
            var values = EnglishLobbyStats.Specification(unit);
            string[] names={"MAX HP","ATTACK","DEFENSE","SPEED","BREAK DAMAGE","ARMOR","SKILL 1","SKILL 2","SKILL 3","FULL BURST","MAX BURST","SKILL COSTS","TURN END GAIN","ULTIMATE COST"};
            for(int i=0;i<statValues.Length;i++)
            {
                statValues[i].transform.parent.gameObject.SetActive(i<values.Length);
                if(i>=values.Length)continue;
                statValues[i].text=values[i];
                var label=statValues[i].transform.parent.Find("Label");
                if(label)label.GetComponent<TMP_Text>().text=names[i];
                statValues[i].enableAutoSizing=true;statValues[i].fontSizeMin=13;statValues[i].fontSizeMax=20;
            }
            statusLabel.text = index == EquippedIndex ? "ACTIVE GUNDAM" : "GUNDAM PREVIEW";
            confirmButton.interactable = index != EquippedIndex;
            var hover = confirmButton.GetComponent<LobbyHover>();
            hover.normal = index == EquippedIndex ? new Color(.063f, .165f, .216f) : new Color(.031f, .486f, .671f);
            hover.enabled = index != EquippedIndex;
            confirmButton.targetGraphic.color = hover.normal;
            confirmButton.GetComponentInChildren<TMP_Text>().text = !PlayerProgress.OwnsGundam(unit.id)?"PURCHASE  "+PlayerProgress.Rules.GundamPrice(unit.id).ToString("N0")+" CREDITS":index == EquippedIndex ? "EQUIPPED" : "EQUIP GUNDAM";
            for (int i = 0; i < cards.Length; i++) cards[i].Bind(catalog.units[i], i == index, i == EquippedIndex);
            FramePreview();
        }

        void FramePreview()
        {
            var renderers = previewModel.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            Vector3 target = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * .56f, bounds.center.z);
            float aspect = Mathf.Max(.8f, Screen.width / (float)Mathf.Max(1, Screen.height));
            float distance = Mathf.Max(bounds.size.y * 1.75f, bounds.size.x * 2.6f / aspect);
            lobbyCamera.transform.position = target + new Vector3(1.1f, -.5f, -distance);
            lobbyCamera.transform.LookAt(target);
            lobbyCamera.fieldOfView = 34;
        }

        public void RotatePreview(float degrees) { if (IsOpen) previewMount.transform.Rotate(0, degrees, 0, Space.Self); }
        public void ZoomPreview(float amount) { if (IsOpen) lobbyCamera.fieldOfView = Mathf.Clamp(lobbyCamera.fieldOfView + amount, 24, 48); }

        public void ConfirmSelection()
        {
            if (!IsOpen) return;
            var unit = catalog.units[SelectedIndex];
            if(!PlayerProgress.OwnsGundam(unit.id)&&!PlayerProgress.BuyGundam(unit.id,out var purchaseMessage)){toastLabel.text=purchaseMessage;toastUntil=Time.unscaledTime+3;return;}
            EquippedIndex = SelectedIndex;
            if (GundamGame.CombatDemo.PlayerSelectionData.Supports(unit.id))
                GundamGame.CombatDemo.PlayerSelectionData.Equip(unit.id);
            ApplyToLobby(unit);
            Close();
            FrameLobbyUnit(unit);
            lobby.ShowComingSoon();
            if (lobby.toastLabel) lobby.toastLabel.text = "EQUIPPED " + unit.displayName;
        }

        public bool EquipUnitById(string id)
        {
            if (!catalog || catalog.units == null || !PlayerProgress.OwnsGundam(id)) return false;
            int idx = System.Array.FindIndex(catalog.units, u => u.id == id);
            if (idx < 0) return false;
            SelectedIndex = EquippedIndex = idx;
            var unit = catalog.units[idx];
            if (GundamGame.CombatDemo.PlayerSelectionData.Supports(unit.id))
                GundamGame.CombatDemo.PlayerSelectionData.Equip(unit.id);
            ApplyToLobby(unit);
            FrameLobbyUnit(unit);
            return true;
        }

        void ApplyToLobby(StrikerDefinition unit)
        {
            lobby.ReplaceGundam(unit.prefab, unit.displayName, unit.role, unit.level);
            if (lobby.PreviewModel) GundamSkinBinding.EnsureUrpMaterials(lobby.PreviewModel);
            if (inventory) inventory.SetPreviewModel(unit.prefab);
        }

        void FrameLobbyUnit(StrikerDefinition unit)
        {
            var model = lobby.PreviewModel ? lobby.PreviewModel : unit.prefab;
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float ratio = Mathf.Clamp(bounds.size.y / 8.65f, .72f, 1.05f);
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
            if (lastProgressVersion != PlayerProgress.Version) Select(SelectedIndex);
            if (screenW != Screen.width || screenH != Screen.height) FitScreen();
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
