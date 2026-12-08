#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GundamLobby.EditorTools
{
    /// <summary>
    /// Ensures the Unity Editor Game View zoom scale defaults cleanly to 1x
    /// when opening the project or entering Play Mode.
    /// </summary>
    [InitializeOnLoad]
    public static class GameViewScaleDefault
    {
        static GameViewScaleDefault()
        {
            EditorApplication.delayCall += ApplyDefaultScaleOne;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += ApplyDefaultScaleOne;
            }
        }

        [MenuItem("Tools/Gundam UI/Reset Game View Scale to 1x")]
        public static void ApplyDefaultScaleOne()
        {
            try
            {
                var gvType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                if (gvType == null) return;

                var windows = Resources.FindObjectsOfTypeAll(gvType);
                if (windows == null || windows.Length == 0) return;

                var zoomField = gvType.GetField("m_ZoomArea", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                var snapMethod = gvType.GetMethod("SnapZoom", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                var scaleField = gvType.GetField("m_Scale", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                foreach (var win in windows)
                {
                    if (!win) continue;

                    // Unity 6 GameView stores zoom inside ZoomableArea m_ZoomArea
                    if (zoomField != null)
                    {
                        object zoomArea = zoomField.GetValue(win);
                        if (zoomArea != null)
                        {
                            var zType = zoomArea.GetType();
                            var zScaleField = zType.GetField("m_Scale", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                            var zMinField = zType.GetField("m_ScaleMin", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                            if (zMinField != null && zMinField.FieldType == typeof(Vector2))
                            {
                                var minV = (Vector2)zMinField.GetValue(zoomArea);
                                if (minV.x > 1f || minV.y > 1f)
                                    zMinField.SetValue(zoomArea, new Vector2(Mathf.Min(1f, minV.x), Mathf.Min(1f, minV.y)));
                            }
                            if (zScaleField != null && zScaleField.FieldType == typeof(Vector2))
                            {
                                zScaleField.SetValue(zoomArea, Vector2.one);
                            }
                        }
                    }

                    if (snapMethod != null)
                    {
                        var parms = snapMethod.GetParameters();
                        if (parms.Length == 1 && parms[0].ParameterType == typeof(float))
                            snapMethod.Invoke(win, new object[] { 1f });
                    }
                    else if (scaleField != null && scaleField.FieldType == typeof(float))
                    {
                        scaleField.SetValue(win, 1f);
                    }

                    if (win is EditorWindow ew) ew.Repaint();
                }
            }
            catch
            {
                // Safely ignore across differing Unity minor versions
            }
        }
    }
}
#endif
