using System.Collections;
using System.Collections.Generic;
using GundamLobby;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace GundamGame.AR
{
    public sealed class ARHangarShowcase : MonoBehaviour
    {
        static ARHangarShowcase instance;
        public static bool IsOpen=>instance;
        readonly List<Behaviour> disabled=new();
        readonly List<Material> materials=new();
        HomeLobbyDashboard dashboard;GameObject stage,actor;TMP_Text status;ARPlacement placement;bool ownsLoader;
        public bool VirtualMode{get;private set;}
        public static void AttachMobileEntry(HomeLobbyDashboard owner)
        {
            if(!Application.isMobilePlatform||!owner.scaler)return;
            ProgressionUi.Button("AR Showcase", "AR // HANGAR",owner.scaler.transform,LocFontResolver.Resolve(),810,990,300,55,()=>Open(owner));
        }
        public static void Open(HomeLobbyDashboard owner,bool forceVirtual=false)
        {
            if(instance||!owner||owner.ActiveUnit==null||!owner.ActiveUnit.prefab)return;
            var root=new GameObject("AR Hangar",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            instance=root.AddComponent<ARHangarShowcase>();instance.dashboard=owner;
            foreach(var camera in FindObjectsByType<Camera>(FindObjectsInactive.Exclude))if(camera.enabled){instance.disabled.Add(camera);camera.enabled=false;}
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))if(canvas.gameObject!=root&&canvas.enabled){instance.disabled.Add(canvas);canvas.enabled=false;}
            foreach(var raycaster in FindObjectsByType<GraphicRaycaster>(FindObjectsInactive.Exclude))if(raycaster.gameObject!=root&&raycaster.enabled){instance.disabled.Add(raycaster);raycaster.enabled=false;}
            var c=root.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=1800;UiCanvasScalerHelper.Fit16x9(root.GetComponent<CanvasScaler>());
            var safe=ProgressionUi.Rect("Safe Area",root.transform,0,0,1920,1080);safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;
            var area=Screen.safeArea;safe.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);
            var uiFont=LocFontResolver.Resolve();
            ProgressionUi.Button("Back",Loc.Get("nav.back"),safe,uiFont,35,30,250,60,Close);
            instance.status=ProgressionUi.Text("Status",Loc.Get("ar.checking"),safe,uiFont,320,35,1470,65,25,ProgressionUi.Cyan);
            ProgressionUi.Button("Rotate","↻ 90°",safe,uiFont,35,965,250,65,()=>{var target=instance.placement?instance.placement.SpawnedObject:instance.actor;if(target)target.transform.Rotate(0,90,0,Space.World);});
            instance.StartCoroutine(instance.Initialize(forceVirtual));
        }
        IEnumerator Initialize(bool virtualOnly)
        {
            if(virtualOnly||!Application.isMobilePlatform){BuildVirtual();yield break;}
#if UNITY_ANDROID
            if(!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                bool answered=false,granted=false;var cb=new UnityEngine.Android.PermissionCallbacks();
                cb.PermissionGranted+=_=>{answered=true;granted=true;};cb.PermissionDenied+=_=>answered=true;cb.PermissionDeniedAndDontAskAgain+=_=>answered=true;
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera,cb);
                float deadline=Time.realtimeSinceStartup+45;while(!answered&&Time.realtimeSinceStartup<deadline)yield return null;
                if(!granted){BuildVirtual();yield break;}
            }
#endif
            var manager=XRGeneralSettings.Instance?XRGeneralSettings.Instance.Manager:null;
            if(!manager){BuildVirtual();yield break;}
            if(!manager.activeLoader){yield return manager.InitializeLoader();ownsLoader=manager.activeLoader;}
            if(!manager.activeLoader){BuildVirtual();yield break;}manager.StartSubsystems();
            yield return ARSession.CheckAvailability();
            if(ARSession.state==ARSessionState.NeedsInstall)yield return ARSession.Install();
            if(ARSession.state==ARSessionState.Unsupported||ARSession.state==ARSessionState.NeedsInstall){BuildVirtual();yield break;}
            BuildTracked();
        }
        void BuildTracked()
        {
            stage=new GameObject("AR Stage");var session=new GameObject("AR Session",typeof(ARSession),typeof(ARInputManager));session.transform.SetParent(stage.transform);
            var originObject=new GameObject("XR Origin");originObject.SetActive(false);originObject.transform.SetParent(stage.transform);
            var origin=originObject.AddComponent<XROrigin>();var offset=new GameObject("Camera Offset");offset.transform.SetParent(origin.transform,false);
            var cameraObject=new GameObject("AR Camera",typeof(Camera),typeof(AudioListener),typeof(ARCameraManager),typeof(ARCameraBackground));cameraObject.transform.SetParent(offset.transform,false);
            var camera=cameraObject.GetComponent<Camera>();camera.nearClipPlane=.01f;camera.farClipPlane=50;
            origin.Camera=camera;origin.CameraFloorOffsetObject=offset;
            var pose=cameraObject.AddComponent<TrackedPoseDriver>();pose.positionInput=new InputActionProperty(new InputAction("AR Position",binding:"<XRHMD>/centerEyePosition"));pose.rotationInput=new InputActionProperty(new InputAction("AR Rotation",binding:"<XRHMD>/centerEyeRotation"));pose.trackingStateInput=new InputActionProperty(new InputAction("AR Tracking",binding:"<XRHMD>/trackingState"));
            var planes=originObject.AddComponent<ARPlaneManager>();planes.requestedDetectionMode=PlaneDetectionMode.Horizontal;
            planes.trackablesChanged.AddListener(args=>{foreach(var plane in args.added){var renderer=plane.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=Surface(new Color(0,.7f,.8f,.16f));plane.gameObject.AddComponent<ARPlaneMeshVisualizer>();}});
            originObject.AddComponent<ARRaycastManager>();placement=originObject.AddComponent<ARPlacement>();placement.gundamPrefab=dashboard.ActiveUnit.prefab;placement.Placed+=()=>status.text=Loc.Get("ar.placed");
            originObject.SetActive(true);status.text=Loc.Get("ar.scan");
        }
        Material Surface(Color color)
        {
            var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.color=color;
            if(color.a<1){material.SetFloat("_Surface",1);material.SetFloat("_SrcBlend",5);material.SetFloat("_DstBlend",10);material.SetFloat("_ZWrite",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;}
            materials.Add(material);return material;
        }
        void BuildVirtual()
        {
            VirtualMode=true;stage=new GameObject("Virtual Hangar");stage.transform.position=new Vector3(0,2000,0);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.SetParent(stage.transform,false);floor.transform.localScale=new Vector3(4,.05f,4);floor.GetComponent<Renderer>().sharedMaterial=Surface(new Color(.025f,.06f,.09f));
            actor=new GameObject("Showcase Anchor");var model=Instantiate(dashboard.ActiveUnit.prefab,actor.transform);ARPlacement.NormalizeModel(model,1.4f);actor.transform.position=stage.transform.position+Vector3.up*.03f;
            var cameraObject=new GameObject("Virtual Camera",typeof(Camera),typeof(AudioListener));cameraObject.transform.SetParent(stage.transform,false);cameraObject.transform.localPosition=new Vector3(2,1.6f,-2.8f);cameraObject.transform.LookAt(stage.transform.position+Vector3.up*.75f);
            var camera=cameraObject.GetComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.005f,.01f,.025f);camera.nearClipPlane=.05f;camera.farClipPlane=15;
            var light=new GameObject("Showcase Light",typeof(Light));light.transform.SetParent(stage.transform,false);light.transform.rotation=Quaternion.Euler(40,-35,0);light.GetComponent<Light>().type=LightType.Directional;light.GetComponent<Light>().intensity=2;
            status.text=Loc.Get("ar.virtual");
        }
        public static void Close(){if(instance)Destroy(instance.gameObject);}
        void OnDestroy()
        {
            foreach(var component in disabled)if(component)component.enabled=true;
            if(placement&&placement.SpawnedObject)Destroy(placement.SpawnedObject);if(actor)Destroy(actor);if(stage)Destroy(stage);
            if(ownsLoader&&XRGeneralSettings.Instance&&XRGeneralSettings.Instance.Manager){XRGeneralSettings.Instance.Manager.StopSubsystems();XRGeneralSettings.Instance.Manager.DeinitializeLoader();}
            foreach(var material in materials)if(material)Destroy(material);if(instance==this)instance=null;
        }
    }
}
