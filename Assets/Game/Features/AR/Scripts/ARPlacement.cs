using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class ARPlacement : MonoBehaviour
{
    public GameObject gundamPrefab;
    public float modelHeight=.35f;
    public GameObject SpawnedObject=>spawnedObject;
    public event System.Action Placed;
    private GameObject spawnedObject;
    private ARRaycastManager raycastManager;
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();

    void Start() { raycastManager = GetComponent<ARRaycastManager>(); }

    void Update()
    {
        bool pressed=Touchscreen.current!=null&&Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        Vector2 point=pressed?Touchscreen.current.primaryTouch.position.ReadValue():Vector2.zero;
        if(!pressed&&Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame){pressed=true;point=Mouse.current.position.ReadValue();}
        if (pressed&&gundamPrefab&&!(EventSystem.current&&EventSystem.current.IsPointerOverGameObject()))
        {
            if (raycastManager&&raycastManager.Raycast(point, hits, TrackableType.PlaneWithinPolygon))
            {
                var hitPose = hits[0].pose;
                if (spawnedObject == null)
                {
                    spawnedObject = new GameObject("AR Gundam Anchor");
                    var model=Instantiate(gundamPrefab,spawnedObject.transform);
                    NormalizeModel(model,modelHeight);
                    spawnedObject.transform.SetPositionAndRotation(hitPose.position,hitPose.rotation);
                    Placed?.Invoke();
                }
                else
                    spawnedObject.transform.position = hitPose.position;
            }
        }
    }
    public static void NormalizeModel(GameObject model,float height)
    {
        var renderers=model.GetComponentsInChildren<Renderer>();if(renderers.Length==0)return;
        var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        // Keep the prefab's authored hierarchy intact while giving placement a foot-level pivot.
        float scale=height/Mathf.Max(.001f,bounds.size.y);model.transform.localScale*=scale;
        bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
    }
}
