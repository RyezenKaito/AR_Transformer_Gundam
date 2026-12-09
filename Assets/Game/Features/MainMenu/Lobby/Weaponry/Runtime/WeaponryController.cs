using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GundamLobby
{
    [DefaultExecutionOrder(210)]
    public class WeaponryController : MonoBehaviour
    {
        public WeaponryCatalog catalog;
        public HomeLobbyDashboard dashboard;
        public GameObject weaponryCanvas, homeCanvas, previewMount;
        public HomeLobbyController lobby;
        public StrikerSelectionController striker;
        public InventoryPanel inventory;
        public Camera previewCamera;
        public WeaponrySkillCard[] cards;
        public TMP_Text unitLabel, serialLabel, roleLabel, categoryLabel, titleLabel, descriptionLabel, badgeLabel;
        public TMP_Text[] statNameLabels, statValueLabels;
        public WeaponryGlyph detailGlyph, demoGlyph;
        public LobbyShape activeTab, passiveTab;
        public CanvasGroup toast, demoBeam;
        public TMP_Text toastLabel;
        public int SelectedSkill { get; private set; }
        public bool IsOpen => weaponryCanvas && weaponryCanvas.activeSelf;
        public GameObject PreviewModel => previewModel;
        public WeaponryLoadout Loadout {get;private set;}
        public bool IsPartFocused => focusedSlot.HasValue;
        GameObject previewModel;
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov, toastUntil, demoUntil;
        Vector3 overviewPosition, overviewTarget, cameraLookCurrent;
        float overviewFov = 34f, targetFov = 34f, modelHeight = 8.6f, targetYaw = -12f;
        EquipmentSlot? focusedSlot;
        bool autoYawActive;
        bool pivotWasActive, lobbyWasEnabled;
        int width, height;

        void Awake() { weaponryCanvas.SetActive(false); previewMount.SetActive(false); }
        public void Open()
        {
            if (IsOpen) return;
            if (striker && striker.IsOpen) striker.Close();
            if (inventory && inventory.IsOpen) inventory.Close();
            if (!lobby.gundamPrefab || catalog.skills.Length == 0) return;
            savedPosition = previewCamera.transform.position;
            savedRotation = previewCamera.transform.rotation; savedFov = previewCamera.fieldOfView;
            pivotWasActive = lobby.modelPivot.gameObject.activeSelf; lobbyWasEnabled = lobby.enabled;
            lobby.enabled = false; lobby.modelPivot.gameObject.SetActive(false); homeCanvas.SetActive(false);
            previewMount.transform.SetPositionAndRotation(lobby.modelPivot.position, Quaternion.Euler(0, -12, 0));
            previewMount.SetActive(true);
            previewModel = Instantiate(lobby.gundamPrefab, previewMount.transform);
            previewModel.name = "Weaponry Preview / " + lobby.gundamName;
            previewModel.transform.localPosition = Vector3.zero;
            previewModel.transform.localRotation = Quaternion.identity;
            weaponryCanvas.SetActive(true);
            var unit = dashboard.ActiveUnit;
            unitLabel.text = unit != null ? unit.displayName : lobby.gundamName;
            serialLabel.text = unit != null ? unit.code : "MOBILE SUIT";
            if (roleLabel)
            {
                var vf = AuthSession.FindVietnameseFont(roleLabel.font);
                if (vf && roleLabel.font != vf) roleLabel.font = vf;
                int unitLv = unit != null ? PlayerProgress.UnitLevel(unit.id) : lobby.level;
                roleLabel.text = VietnameseLocalizer.Translate(unit != null ? unit.role : lobby.role) + "  /  CẤP " + unitLv;
            }
            toast.alpha = 0; demoBeam.alpha = 0; demoUntil = toastUntil = 0;
            Fit(); FramePreview(); SelectSkill(0);
            var skin=previewModel.AddComponent<GundamSkinBinding>();skin.dashboard=dashboard;
            Loadout=GetComponent<WeaponryLoadout>();if(!Loadout)Loadout=gameObject.AddComponent<WeaponryLoadout>();Loadout.owner=this;Loadout.Opened();
        }
        void FramePreview()
        {
            var renderers = previewModel.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            modelHeight = Mathf.Max(.5f, bounds.size.y);
            overviewTarget = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * .52f, bounds.center.z);
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            float distance = Mathf.Max(bounds.size.y * 2.1f, bounds.size.x * 1.65f / Mathf.Max(.8f, aspect));
            overviewPosition = overviewTarget + new Vector3(.55f, -.4f, -distance);
            overviewFov = targetFov = 34f;
            focusedSlot = null;
            autoYawActive = false;
            targetYaw = -12f;
            cameraLookCurrent = overviewTarget;
            previewCamera.transform.position = overviewPosition;
            previewCamera.transform.LookAt(cameraLookCurrent);
            previewCamera.fieldOfView = overviewFov;
        }
        public void FocusPart(EquipmentSlot slot)
        {
            focusedSlot = slot;
            autoYawActive = true;
            targetYaw = slot switch
            {
                EquipmentSlot.Head => -10f,
                EquipmentSlot.Core => -12f,
                EquipmentSlot.LeftArm => 22f,
                EquipmentSlot.RightArm => -28f,
                EquipmentSlot.LeftLeg => 16f,
                EquipmentSlot.RightLeg => -22f,
                EquipmentSlot.Backpack => 168f,
                _ => -12f
            };
            targetFov = slot switch
            {
                EquipmentSlot.Head => 25f,
                EquipmentSlot.Core => 28f,
                EquipmentSlot.LeftArm or EquipmentSlot.RightArm => 28f,
                EquipmentSlot.LeftLeg or EquipmentSlot.RightLeg => 29f,
                EquipmentSlot.Backpack => 29f,
                _ => 28f
            };
        }
        public void ResetCameraToOverview()
        {
            focusedSlot = null;
            targetFov = overviewFov;
            targetYaw = -12f;
            autoYawActive = true;
        }
        public void SelectSkill(int index)
        {
            if (index < 0 || index >= catalog.skills.Length) return;
            if(Loadout){Loadout.SetMode(true);return;}
            SelectedSkill = index; var skill = catalog.skills[index];
            categoryLabel.text = VietnameseLocalizer.Translate(skill.category) + "  /  CẤP 01";
            titleLabel.text = VietnameseLocalizer.Translate(skill.title); descriptionLabel.text = VietnameseLocalizer.Translate(skill.description); badgeLabel.text = VietnameseLocalizer.Translate(skill.badge);
            var unit = dashboard.ActiveUnit;
            if (unit != null && unit.damageType == "MELEE" && index == 0)
            { titleLabel.text = "TẤN CÔNG CƠ BẢN"; descriptionLabel.text = "Đánh cận chiến 1 kẻ địch gây 100% sát thương ATK. Hồi 1 điểm kỹ năng đội."; }
            for (int i = 0; i < statNameLabels.Length; i++)
            {
                statNameLabels[i].text = i < skill.statNames.Length ? VietnameseLocalizer.Translate(skill.statNames[i]) : "";
                statValueLabels[i].text = i < skill.statValues.Length ? skill.statValues[i] : "";
            }
            detailGlyph.kind = demoGlyph.kind = skill.glyph;
            detailGlyph.SetVerticesDirty(); demoGlyph.SetVerticesDirty();
            for (int i = 0; i < cards.Length; i++) cards[i].Bind(catalog.skills[i], i == index);
            var profile=unit!=null?GundamGame.CombatDemo.PlayerSelectionData.Load(unit.id):null;
            if(profile&&index<4&&index<profile.skills.Length)
            {
             var real=profile.skills[index];titleLabel.text=real.displayName;categoryLabel.text=new[]{"TẤN CÔNG CƠ BẢN","KỸ NĂNG I","KỸ NĂNG II","TOÀN LỰC BURST"}[index]+" / "+real.burstCost+" BURST";
             descriptionLabel.text="Hồ sơ chiến đấu: "+real.displayName+".\nHệ số sát thương: "+(real.damageMultiplier*100).ToString("0")+"% ATK. Phá giáp: "+real.armorMultiplier.ToString("0.0")+"x.\nTiêu hao Burst: "+real.burstCost+". Có thể thử nghiệm trong Tập Luyện.";
             if(statNameLabels.Length>0){statNameLabels[0].text="ATK HIỆN TẠI";statValueLabels[0].text=PlayerProgress.Scaled(unit.id,unit.attack,"attack").ToString();}
             for(int i=1;i<statNameLabels.Length;i++){statNameLabels[i].text="";statValueLabels[i].text="";}
            }
            else if(unit!=null&&index==4){var module=GameItems.Find(PlayerProgress.Module(unit.id));titleLabel.text=module!=null?module.name:"CHƯA GẮN MÔ-ĐUN";descriptionLabel.text=module!=null?module.description:"Mở Kho Đồ để trang bị Mạch Tấn Công, Giáp Phòng Hộ hoặc Động Cơ Đẩy. Chọn bộ phận 3D để lắp ráp.";categoryLabel.text="TRANG BỊ / TÁI SỬ DỤNG";}
            for(int i=0;i<cards.Length;i++){if(i<4&&profile&&i<profile.skills.Length){cards[i].titleLabel.text=profile.skills[i].displayName;cards[i].categoryLabel.text=new[]{"CƠ BẢN","KỸ NĂNG I","KỸ NĂNG II","TOÀN LỰC"}[i];}else if(i==4){cards[i].titleLabel.text="TRANG BỊ";cards[i].categoryLabel.text="MÔ-ĐUN";}}
            SetTab(activeTab, index < 4); SetTab(passiveTab, index >= 4);
        }
        void SetTab(LobbyShape tab, bool selected)
        {
            tab.color = selected ? new Color(.03f,.34f,.46f) : new Color(.025f,.075f,.10f);
            tab.border = selected ? new Color(.125f,.785f,.965f) : Color.clear; tab.SetVerticesDirty();
        }
        public void ShowActive() { ShowPassive(); }
        public void ShowPassive() { if(Loadout)Loadout.SetMode(true); }
        public void PlayDemonstration()
        {
            if (!IsOpen) return;
            dashboard.Battle();dashboard.battlePanel.SelectMode(3);dashboard.battlePanel.Launch();
        }

        public void Notify(string message) { toastLabel.text=message;toastUntil=Time.unscaledTime+2.8f; }
        public void RotatePreview(float degrees) { if (IsOpen&&!LobbyServices.BlocksInput) { autoYawActive = false; previewMount.transform.Rotate(0,degrees,0,Space.Self); } }
        public void ZoomPreview(float amount) { if (IsOpen&&!LobbyServices.BlocksInput) targetFov = Mathf.Clamp(targetFov + amount, 16, 48); }
        public void Close()
        {
            if (!IsOpen) return;
            focusedSlot = null;
            autoYawActive = false;
            weaponryCanvas.SetActive(false); previewMount.SetActive(false);
            if (previewModel) { previewModel.SetActive(false); Destroy(previewModel); previewModel = null; }
            previewCamera.transform.SetPositionAndRotation(savedPosition,savedRotation); previewCamera.fieldOfView = savedFov;
            lobby.modelPivot.gameObject.SetActive(pivotWasActive); lobby.enabled = lobbyWasEnabled;
            homeCanvas.SetActive(true);
            WeaponryLoadout.NotifyClosed();
        }
        public void OpenInventory() { Close(); inventory.Open(); }
        public void OpenStrikers() { Close(); striker.Open(); }
        void Fit()
        {
            width=Screen.width; height=Screen.height;
            weaponryCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight=width/(float)Mathf.Max(1,height)>=16f/9f?1:0;
        }
        void Update()
        {
            if (!IsOpen) return;
            if (width!=Screen.width || height!=Screen.height) Fit();
            toast.alpha=Mathf.MoveTowards(toast.alpha,Time.unscaledTime<toastUntil?1:0,Time.unscaledDeltaTime*7);
            demoBeam.alpha=Time.unscaledTime<demoUntil ? Mathf.Abs(Mathf.Sin((demoUntil-Time.unscaledTime)*12))*.9f : .22f;
            UpdateCameraFocus();
#if ENABLE_INPUT_SYSTEM
            if (!LobbyServices.BlocksInput && Keyboard.current!=null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
                else if (Keyboard.current.rKey.wasPressedThisFrame && IsPartFocused) ResetCameraToOverview();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
#endif
        }
        void UpdateCameraFocus()
        {
            if (!previewCamera || !previewModel) return;
            float t = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 7.5f);
            if (autoYawActive && previewMount)
            {
                Quaternion goalRot = Quaternion.Euler(0, targetYaw, 0);
                previewMount.transform.localRotation = Quaternion.Slerp(previewMount.transform.localRotation, goalRot, t);
                if (Quaternion.Angle(previewMount.transform.localRotation, goalRot) < .2f) autoYawActive = false;
            }

            Vector3 goalLook = overviewTarget;
            Vector3 goalPos = overviewPosition;
            if (focusedSlot.HasValue && Loadout && Loadout.Rig)
            {
                int idx = (int)focusedSlot.Value;
                if (idx >= 0 && idx < Loadout.Rig.anchors.Length && Loadout.Rig.anchors[idx])
                {
                    Vector3 partWorld = Loadout.Rig.targets[idx] ? Loadout.Rig.targets[idx].bounds.center : Loadout.Rig.anchors[idx].position;
                    float distFactor = focusedSlot.Value switch
                    {
                        EquipmentSlot.Head => .46f,
                        EquipmentSlot.Core => .66f,
                        EquipmentSlot.LeftArm or EquipmentSlot.RightArm => .62f,
                        EquipmentSlot.LeftLeg or EquipmentSlot.RightLeg => .76f,
                        EquipmentSlot.Backpack => .72f,
                        _ => .65f
                    };
                    float yOffset = focusedSlot.Value switch
                    {
                        EquipmentSlot.Head => .025f * modelHeight,
                        EquipmentSlot.LeftLeg or EquipmentSlot.RightLeg => -.015f * modelHeight,
                        _ => 0f
                    };
                    goalLook = partWorld;
                    goalPos = partWorld + new Vector3(.04f * modelHeight, yOffset, -modelHeight * distFactor);
                }
            }

            previewCamera.transform.position = Vector3.Lerp(previewCamera.transform.position, goalPos, t);
            cameraLookCurrent = Vector3.Lerp(cameraLookCurrent, goalLook, t);
            previewCamera.transform.LookAt(cameraLookCurrent);
            previewCamera.fieldOfView = Mathf.Lerp(previewCamera.fieldOfView, targetFov, t);
        }
    }
}
