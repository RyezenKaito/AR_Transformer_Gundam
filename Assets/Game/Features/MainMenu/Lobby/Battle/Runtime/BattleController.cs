using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GundamGame.CombatDemo;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GundamLobby
{
    [DefaultExecutionOrder(220)]
    public class BattleController : MonoBehaviour
    {
        public HomeLobbyDashboard dashboard;
        public BattleModeCatalog catalog;
        public GameObject battleCanvas,stage,modelMount;
        public Transform mapPivot;
        public Camera previewCamera;
        public BattleModeCard[] cards;
        public BattleMapPin[] pins;
        public TMP_Text modeLabel,descriptionLabel,codeLabel,levelLabel,energyLabel,locationLabel,unitLabel,launchLabel,difficultyLabel;
        public Image unitPortrait;
        public Button normalButton,hardButton;
        public CanvasGroup toast;
        public TMP_Text toastLabel;
        [Header("Chapter and stage selection")]
        public LobbyStoryFlow campaignFlow;
        public GundamGame.Challenge.ChallengeSelectionUI challengeFlow;
        public int SelectedMode {get;private set;}
        public int SelectedLocation {get;private set;}
        public bool Advanced {get;private set;}
        public bool IsOpen=>battleCanvas&&battleCanvas.activeSelf;
        public GameObject PreviewModel=>previewModel;
        public int LaunchCount {get;private set;}
        public static event System.Action<BattleController> BattleOpened;
        public static event System.Action BattleClosed;
        public static event System.Action<BattleController,int> ModeUserSelected;
        public static event System.Action<BattleController,int> LocationUserSelected;
        GameObject previewModel;
        Vector3 savedCameraPosition;Quaternion savedCameraRotation;float savedFov,toastUntil,mapYaw;
        bool pivotWasActive,lobbyWasEnabled,resumeAfterStriker;
        int screenW,screenH;
        readonly Renderer[] beaconDiscs=new Renderer[4];
        readonly Renderer[] towerBeams=new Renderer[4];
        readonly Material[] beaconMats=new Material[4];
        readonly Material[] towerMats=new Material[4];
        bool towersInitialized;

        void Awake(){battleCanvas.SetActive(false);stage.SetActive(false);}
        public void Open()
        {
            if(IsOpen)return;
            dashboard.OpenLaboratory();
            savedCameraPosition=previewCamera.transform.position;savedCameraRotation=previewCamera.transform.rotation;savedFov=previewCamera.fieldOfView;
            pivotWasActive=dashboard.lobby.modelPivot.gameObject.activeSelf;lobbyWasEnabled=dashboard.lobby.enabled;
            dashboard.lobby.enabled=false;dashboard.lobby.modelPivot.gameObject.SetActive(false);dashboard.striker.lobbyCanvas.SetActive(false);
            stage.SetActive(true);battleCanvas.SetActive(true);SpawnPreview();
            previewCamera.transform.position=new Vector3(.6f,7.6f,-18.5f);previewCamera.transform.LookAt(new Vector3(.6f,2.8f,-.8f));previewCamera.fieldOfView=46;
            if(normalButton)normalButton.gameObject.SetActive(false);
            if(hardButton)hardButton.gameObject.SetActive(false);
            if(difficultyLabel)difficultyLabel.gameObject.SetActive(false);
            EnsureModeTowers();
            Fit();SelectMode(Mathf.Clamp(SelectedMode,0,Mathf.Max(0,catalog.modes.Length-1)));toast.alpha=0;toastUntil=0;
            BattleOpened?.Invoke(this);
        }
        void EnsureModeTowers()
        {
            if(towersInitialized||!mapPivot||!catalog||catalog.locationPoints==null)return;
            towersInitialized=true;
            var oldCombined=mapPivot.Find("Deployment Light Beams");
            Material holoTemplate=oldCombined&&oldCombined.TryGetComponent<Renderer>(out var oldR)?oldR.sharedMaterial:null;
            if(oldCombined)oldCombined.gameObject.SetActive(false);

            int count=Mathf.Min(4,catalog.locationPoints.Length);
            for(int i=0;i<count;i++)
            {
                var beacon=mapPivot.Find("Deployment beacon "+i);
                if(beacon)
                {
                    beacon.gameObject.SetActive(true);
                    beacon.localPosition=catalog.locationPoints[i]+Vector3.up*.07f;
                    var br=beacon.GetComponent<Renderer>();
                    if(br)
                    {
                        beaconDiscs[i]=br;
                        beaconMats[i]=new Material(br.sharedMaterial);
                        br.sharedMaterial=beaconMats[i];
                    }
                }

                var towerTf=mapPivot.Find("Mode Light Tower "+i);
                GameObject towerGo;
                if(towerTf)
                {
                    towerGo=towerTf.gameObject;
                    towerGo.SetActive(true);
                    towerGo.transform.localPosition=catalog.locationPoints[i];
                }
                else
                {
                    towerGo=new GameObject("Mode Light Tower "+i,typeof(MeshFilter),typeof(MeshRenderer));
                    towerGo.transform.SetParent(mapPivot,false);
                    towerGo.transform.localPosition=catalog.locationPoints[i];
                    towerGo.GetComponent<MeshFilter>().sharedMesh=BuildTowerMesh();
                    var mr=towerGo.GetComponent<MeshRenderer>();
                    mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows=false;
                    if(holoTemplate)mr.sharedMaterial=holoTemplate;
                }
                var tr=towerGo.GetComponent<Renderer>();
                if(tr&&tr.sharedMaterial)
                {
                    towerBeams[i]=tr;
                    towerMats[i]=new Material(tr.sharedMaterial);
                    tr.sharedMaterial=towerMats[i];
                }
            }
        }
        static Mesh BuildTowerMesh()
        {
            var verts=new System.Collections.Generic.List<Vector3>();
            var cols=new System.Collections.Generic.List<Color>();
            var tris=new System.Collections.Generic.List<int>();
            // Outer crossed hologram light tower (matches original BattleScreenBuilder style)
            for(int axis=0;axis<2;axis++)
            {
                int s=verts.Count;Vector3 side=axis==0?Vector3.right*.48f:Vector3.forward*.48f;
                verts.Add(-side);verts.Add(side);verts.Add(side+Vector3.up*2.55f);verts.Add(-side+Vector3.up*2.55f);
                cols.Add(new Color(.18f,.84f,1f,.42f));cols.Add(new Color(.18f,.84f,1f,.42f));cols.Add(new Color(.18f,.84f,1f,0f));cols.Add(new Color(.18f,.84f,1f,0f));
                tris.AddRange(new[]{s,s+1,s+2,s,s+2,s+3});
            }
            // Inner bright core pillar so the active tower really shines
            for(int axis=0;axis<2;axis++)
            {
                int s=verts.Count;Vector3 side=axis==0?Vector3.right*.17f:Vector3.forward*.17f;
                verts.Add(-side);verts.Add(side);verts.Add(side+Vector3.up*2.95f);verts.Add(-side+Vector3.up*2.95f);
                cols.Add(new Color(.55f,.96f,1f,.58f));cols.Add(new Color(.55f,.96f,1f,.58f));cols.Add(new Color(.40f,.92f,1f,0f));cols.Add(new Color(.40f,.92f,1f,0f));
                tris.AddRange(new[]{s,s+1,s+2,s,s+2,s+3});
            }
            var m=new Mesh{name="ModeHologramTower"};m.SetVertices(verts);m.SetColors(cols);m.SetTriangles(tris,0);m.RecalculateBounds();return m;
        }
        void UpdateModeTowerVisuals(float pulse)
        {
            for(int i=0;i<4;i++)
            {
                bool sel=i==SelectedMode;
                if(towerBeams[i]&&towerMats[i])
                {
                    towerBeams[i].transform.localScale=sel?new Vector3(1.18f,1.25f+pulse*.08f,1.18f):new Vector3(.85f,.70f,.85f);
                    Color tc=sel?new Color(.48f,1f,1f,1.45f+pulse*.35f):new Color(.08f,.44f,.64f,.24f);
                    towerMats[i].SetColor("_BaseColor",tc);
                }
                if(beaconDiscs[i]&&beaconMats[i])
                {
                    beaconDiscs[i].transform.localScale=sel?new Vector3(.66f,.055f,.66f):new Vector3(.48f,.035f,.48f);
                    Color bc=sel?new Color(.46f,.96f,1f,1f):new Color(.05f,.28f,.38f,1f);
                    Color em=sel?new Color(.35f,.92f,1f,1f)*(2.1f+pulse*.5f):new Color(.04f,.22f,.32f,1f)*.40f;
                    beaconMats[i].SetColor("_BaseColor",bc);
                    beaconMats[i].SetColor("_EmissionColor",em);
                }
            }
        }
        void SpawnPreview()
        {
            if(previewModel){previewModel.SetActive(false);Destroy(previewModel);}
            var unit=dashboard.ActiveUnit;var prefab=unit!=null?unit.prefab:dashboard.lobby.gundamPrefab;
            if(!prefab)return;
            previewModel=Instantiate(prefab,modelMount.transform);previewModel.name="Battle Gundam Preview";var skin=previewModel.AddComponent<GundamSkinBinding>();skin.dashboard=dashboard;previewModel.transform.localPosition=Vector3.zero;previewModel.transform.localRotation=Quaternion.identity;
            var renderers=previewModel.GetComponentsInChildren<Renderer>();if(renderers.Length>0){var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);previewModel.transform.localScale*=9f/Mathf.Max(.1f,bounds.size.y);}
            if(unit!=null){unitLabel.text=unit.displayName+"\nLV. "+PlayerProgress.UnitLevel(unit.id);unitPortrait.sprite=unit.CardPortrait;unitPortrait.preserveAspect=true;unitPortrait.enabled=unit.CardPortrait;}
        }
        public void SelectMode(int index)
        {
            if(catalog==null||catalog.modes==null||catalog.modes.Length==0)return;
            index=Mathf.Clamp(index,0,catalog.modes.Length-1);
            SelectedMode=index;SelectedLocation=index;Advanced=false;
            var mode=catalog.modes[index];
            modeLabel.text=mode.title;descriptionLabel.text=mode.description;codeLabel.text="TURN-BASED COMBAT  /  "+mode.code;
            if(levelLabel)levelLabel.text=mode.recommendedLevel.ToString();
            if(locationLabel)locationLabel.text=index switch{
                0=>"SOLO / CO-OP (MAX 4)",
                1=>"ONLINE VERSUS (MAX 4)",
                2=>"5 PLANETARY BOSSES",
                3=>"SOLO PRACTICE",
                _=>mode.title};
            energyLabel.text=index switch{
                0=>"STORY PROGRESS  ·  100% REWARDS",
                1=>"ONLINE ROOM  ·  INVITE UP TO 4",
                2=>"SELECT PLANET  ·  BOSS CHALLENGE",
                3=>"5/5 BURST  ·  FREE PRACTICE",
                _=>"UNRESTRICTED DEPLOYMENT"};
            var preparation=GameItems.Find(PlayerProgress.PreparedItem(dashboard.ActiveUnit.id));if(preparation!=null)energyLabel.text=GameItems.Summary(preparation)+(index>=3?" (FREE)":"");
            launchLabel.text="START";
            for(int i=0;i<cards.Length;i++)
            {
                bool active=i<catalog.modes.Length;
                if(cards[i]){cards[i].gameObject.SetActive(active);if(active)cards[i].Bind(catalog.modes[i],i==index);}
            }
            for(int i=0;i<pins.Length;i++)
            {
                bool active=i<catalog.modes.Length;
                if(!pins[i])continue;
                pins[i].gameObject.SetActive(active);
                if(active)
                {
                    if(pins[i].label)pins[i].label.text=catalog.modes[i].title;
                    pins[i].SetSelected(i==index);
                }
            }
            UpdateModeTowerVisuals(0f);
            ModeUserSelected?.Invoke(this,SelectedMode);
        }
        public void SelectLocation(int index){SelectMode(index);LocationUserSelected?.Invoke(this,SelectedLocation);}
        public void NormalDifficulty(){Advanced=false;}
        public void AdvancedDifficulty(){Advanced=false;}
        public void SetDifficulty(bool advanced){Advanced=false;}
        public void RotateMap(float degrees){if(IsOpen){mapYaw=Mathf.Clamp(mapYaw+degrees,-28,28);mapPivot.localRotation=Quaternion.Euler(0,mapYaw,0);}}
        public void Launch()
        {
            if(!IsOpen||(campaignFlow&&campaignFlow.IsOpen)||(challengeFlow&&challengeFlow.IsOpen)||OnlineSquadPanel.IsOpen)return;
            var unit=dashboard.ActiveUnit;
            if(unit==null||!PlayerSelectionData.Supports(unit.id))
            {
                Notify("Select a playable Gundam before deploying.");
                return;
            }
            if(!campaignFlow)
            {
                Notify("Chapter selection is unavailable.");
                return;
            }
            SortieSession.Mode=SelectedMode;SortieSession.Advanced=false;
            SortieSession.LocationIndex=SelectedMode;
            SortieSession.LocationName=catalog.modes!=null&&SelectedMode>=0&&SelectedMode<catalog.modes.Length?catalog.modes[SelectedMode].title:"CAMPAIGN";
            PlayerSelectionData.Equip(unit.id);
            LaunchCount++;
            if(SelectedMode==2)
            {
                if(challengeFlow)challengeFlow.Open();else Notify("Challenge selection is unavailable.");
                return;
            }
            if(SelectedMode==1)
            {
                OnlineSquadPanel.For(dashboard).Open("PVP ARENA", "PVP_ARENA", ()=>campaignFlow.DeployQuickSortie(1));
                return;
            }
            if(SelectedMode==3)campaignFlow.DeployQuickSortie(0);
            else campaignFlow.OpenChapters();
        }
        public void Notify(string message){toastLabel.text=message;toastUntil=Time.unscaledTime+3;}
        public void OpenStrikers(){if(!IsOpen)return;Close();resumeAfterStriker=true;dashboard.striker.Open();}
        public void Close()
        {
            if(!IsOpen)return;battleCanvas.SetActive(false);stage.SetActive(false);
            if(previewModel){previewModel.SetActive(false);Destroy(previewModel);previewModel=null;}
            previewCamera.transform.SetPositionAndRotation(savedCameraPosition,savedCameraRotation);previewCamera.fieldOfView=savedFov;
            dashboard.lobby.modelPivot.gameObject.SetActive(pivotWasActive);dashboard.lobby.enabled=lobbyWasEnabled;dashboard.striker.lobbyCanvas.SetActive(true);
            BattleClosed?.Invoke();
        }
        void Fit(){screenW=Screen.width;screenH=Screen.height;battleCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight=screenW/(float)Mathf.Max(1,screenH)>=16f/9f?1:0;}
        void Update()
        {
            if(LobbyServices.BlocksInput)return;
            if(campaignFlow&&campaignFlow.IsOpen)return;
            if(OnlineSquadPanel.BlocksInput)return;
            if(challengeFlow&&challengeFlow.IsOpen)return;
            if(resumeAfterStriker&&!dashboard.striker.IsOpen){resumeAfterStriker=false;Open();return;}
            if(!IsOpen)return;if(screenW!=Screen.width||screenH!=Screen.height)Fit();
            UpdateModeTowerVisuals(.5f+.5f*Mathf.Sin(Time.unscaledTime*3.6f));
            toast.alpha=Mathf.MoveTowards(toast.alpha,Time.unscaledTime<toastUntil?1:0,Time.unscaledDeltaTime*7);
#if ENABLE_INPUT_SYSTEM
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if(Input.GetKeyDown(KeyCode.Escape))Close();
#endif
        }
    }
}
