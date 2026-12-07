using System.Collections.Generic;
using System.IO;
using GundamGame.BossDomain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace GundamGame.BossDomain.Editor
{
    public static class FactoryDomainBuilder
    {
        const string SourceWarehouseScene = "Assets/Environments/Warehouse/Scenes/Warehouse_Battle.unity";
        const string OutputScenePath = "Assets/BossDomain/Scenes/FactoryAuditionDomain.unity";
        const string MaterialsFolder = "Assets/BossDomain/Materials";
        const string ConfigAssetPath = "Assets/BossDomain/Resources/BossDomainConfig.asset";

        [MenuItem("Tools/Gundam Boss/Build Warehouse Sector 09 Audition Domain (URP)")]
        public static string BuildFactoryDomainScene()
        {
            if (EditorApplication.isPlaying)
                return "ERROR: Stop Play Mode first.";

            Directory.CreateDirectory("Assets/BossDomain/Scenes");
            Directory.CreateDirectory(MaterialsFolder);
            Directory.CreateDirectory("Assets/BossDomain/Resources");

            // Ensure BossDomainConfig exists in Resources
            var cfg = AssetDatabase.LoadAssetAtPath<BossDomainConfig>(ConfigAssetPath);
            if (!cfg)
            {
                cfg = ScriptableObject.CreateInstance<BossDomainConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
                EditorUtility.SetDirty(cfg);
            }

            var prevScenePath = SceneManager.GetActiveScene().path;
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (!urpLit) return "ERROR: URP Lit shader not found.";

            // Create clean new FactoryAuditionDomain scene backed by Warehouse · Sector 09
            var domainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.19f, 0.28f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.13f, 0.19f);
            RenderSettings.ambientGroundColor = new Color(0.05f, 0.06f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.09f);
            RenderSettings.fogDensity = 0.009f;

            var domainRoot = new GameObject("FactoryDomainRoot");

            // Load Warehouse_Battle Additive, clone ONLY Warehouse_Sector09 architecture & lighting cleanly, then close untouched!
            var srcScene = EditorSceneManager.OpenScene(SourceWarehouseScene, OpenSceneMode.Additive);
            int convertedMaterials = 0;
            var matCache = new Dictionary<Material, Material>();
            GameObject warehouseSource = null;

            foreach (var srcRoot in srcScene.GetRootGameObjects())
            {
                if (srcRoot.name == "Warehouse_Sector09")
                {
                    warehouseSource = srcRoot;
                    break;
                }
                var found = srcRoot.transform.Find("Warehouse_Sector09");
                if (found)
                {
                    warehouseSource = found.gameObject;
                    break;
                }
            }

            if (!warehouseSource)
            {
                EditorSceneManager.CloseScene(srcScene, true);
                return "ERROR: Could not find Warehouse_Sector09 inside " + SourceWarehouseScene;
            }

            var clone = Object.Instantiate(warehouseSource, domainRoot.transform, false);
            clone.name = "Warehouse_Sector09";
            clone.transform.localPosition = Vector3.zero;
            clone.transform.localRotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;
            clone.SetActive(true);

            // Remove review cameras & any audio listeners / missing scripts inside the cloned warehouse
            var reviewCams = clone.transform.Find("09_ReviewCameras");
            if (reviewCams) Object.DestroyImmediate(reviewCams.gameObject);
            foreach (var camComp in clone.GetComponentsInChildren<Camera>(true))
                Object.DestroyImmediate(camComp.gameObject);
            foreach (var listener in clone.GetComponentsInChildren<AudioListener>(true))
                Object.DestroyImmediate(listener);
            foreach (var tr in clone.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);

            // Tune Warehouse Sector 09 lights into sleek dramatic Sci-Fi concert warehouse mood so neon rings & spotlights pop
            foreach (var light in clone.GetComponentsInChildren<Light>(true))
            {
                if (light.type == LightType.Directional)
                {
                    light.color = new Color(0.55f, 0.72f, 0.96f);
                    light.intensity = 0.55f;
                    light.shadows = LightShadows.Soft;
                }
                else
                {
                    light.intensity *= 0.48f;
                }
            }

            // Convert any non-URP materials (if any exist) to URP Lit copies
            foreach (var rend in clone.GetComponentsInChildren<Renderer>(true))
            {
                var mats = rend.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    var orig = mats[m];
                    if (!orig) continue;
                    if (orig.shader && (orig.shader.name.Contains("Universal Render Pipeline") || orig.shader.name.Contains("Gundam")))
                        continue;

                    if (!matCache.TryGetValue(orig, out var urpMat))
                    {
                        urpMat = CreateOrLoadUrpCopy(orig, urpLit);
                        matCache[orig] = urpMat;
                        convertedMaterials++;
                    }
                    mats[m] = urpMat;
                    changed = true;
                }
                if (changed) rend.sharedMaterials = mats;
            }

            EditorSceneManager.CloseScene(srcScene, true);

            // Build Audition Stage Anchor right in the wide obstacle-free center of Warehouse · Sector 09 (07_ClearCombatZone)
            var stageAnchor = new GameObject("AuditionStageAnchor");
            stageAnchor.transform.SetParent(domainRoot.transform, false);
            stageAnchor.transform.localPosition = Vector3.zero;

            // PlayerSpot & BossSpot facing each other across the illuminated Warehouse · Sector 09 stage
            var playerSpot = new GameObject("PlayerSpot").transform;
            playerSpot.SetParent(stageAnchor.transform, false);
            playerSpot.localPosition = new Vector3(0f, 0f, -3.4f);
            playerSpot.localRotation = Quaternion.Euler(0f, 0f, 0f);

            var bossSpot = new GameObject("BossSpot").transform;
            bossSpot.SetParent(stageAnchor.transform, false);
            bossSpot.localPosition = new Vector3(0f, 0f, 3.4f);
            bossSpot.localRotation = Quaternion.Euler(0f, 180f, 0f);

            // Glowing Neon Audition Stage Floor Rings (Cyan + Crimson concentric rings)
            var cyanMat = CreateOrLoadSolidMat("AuditionStageCyan", urpUnlit ? urpUnlit : urpLit, new Color(0.16f, 0.88f, 1f, 0.92f));
            var crimsonMat = CreateOrLoadSolidMat("AuditionStageCrimson", urpUnlit ? urpUnlit : urpLit, new Color(1f, 0.22f, 0.34f, 0.92f));
            var darkFloorMat = CreateOrLoadSolidMat("AuditionStagePlate", urpLit, new Color(0.05f, 0.07f, 0.11f, 1f), metallic: 0.78f, smoothness: 0.72f);

            var floorPlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floorPlate.name = "NeonStageFloor";
            floorPlate.transform.SetParent(stageAnchor.transform, false);
            floorPlate.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            floorPlate.transform.localScale = new Vector3(10.8f, 0.02f, 10.8f);
            Object.DestroyImmediate(floorPlate.GetComponent<Collider>());
            floorPlate.GetComponent<Renderer>().sharedMaterial = darkFloorMat;

            CreateStageRing("OuterBeatRing", stageAnchor.transform, 5.25f, 0.14f, 0.05f, cyanMat);
            CreateStageRing("InnerBossRing", stageAnchor.transform, 3.45f, 0.09f, 0.055f, crimsonMat);
            CreateStageRing("PlayerRing", playerSpot, 1.35f, 0.08f, 0.06f, cyanMat);
            CreateStageRing("BossRing", bossSpot, 1.95f, 0.10f, 0.06f, crimsonMat);

            // 4 Dramatic Concert/Audition Spotlights + Stage Center Glow
            AddStageLight("SpotPlayerCyanL", stageAnchor.transform, new Vector3(-4.4f, 7.6f, -5.2f), playerSpot.position + Vector3.up * 1.2f, new Color(0.24f, 0.88f, 1f), 42f, 50f, LightType.Spot);
            AddStageLight("SpotPlayerCyanR", stageAnchor.transform, new Vector3(4.4f, 7.6f, -5.2f), playerSpot.position + Vector3.up * 1.2f, new Color(0.32f, 0.76f, 1f), 36f, 52f, LightType.Spot);
            AddStageLight("SpotBossCrimsonL", stageAnchor.transform, new Vector3(-4.8f, 8.2f, 5.4f), bossSpot.position + Vector3.up * 2.0f, new Color(1f, 0.24f, 0.30f), 50f, 54f, LightType.Spot);
            AddStageLight("SpotBossGoldR", stageAnchor.transform, new Vector3(4.8f, 8.2f, 5.4f), bossSpot.position + Vector3.up * 2.0f, new Color(1f, 0.74f, 0.24f), 44f, 54f, LightType.Spot);
            AddStageLight("StageCenterGlow", stageAnchor.transform, new Vector3(0f, 5.0f, 0f), stageAnchor.transform.position, new Color(0.40f, 0.65f, 0.95f), 12f, 60f, LightType.Point);

            // Cinematic Over-the-Shoulder DomainCamera framing Player, towering Boss, neon rings & Warehouse Sector 09 catwalks
            var camGo = new GameObject("DomainCamera", typeof(Camera), typeof(UniversalAdditionalCameraData));
            camGo.transform.SetParent(stageAnchor.transform, false);
            camGo.transform.localPosition = new Vector3(3.6f, 3.05f, -8.3f);
            camGo.transform.LookAt(stageAnchor.transform.TransformPoint(new Vector3(0f, 1.95f, 1.0f)));
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 48f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 250f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.04f, 0.08f, 1f);
            cam.enabled = false;
            var urpCam = camGo.GetComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            // Verify ZERO pink shaders across the entire domain scene
            int pinkCount = 0;
            foreach (var r in domainRoot.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || !m.shader || m.shader.name == "Hidden/InternalErrorShader" ||
                        (!m.shader.name.Contains("Universal Render Pipeline") && !m.shader.name.Contains("Gundam")))
                        pinkCount++;
                }
            }

            EditorSceneManager.SaveScene(domainScene, OutputScenePath);
            AddSceneToBuildSettings(OutputScenePath);
            AssetDatabase.SaveAssets();

            // Reopen previous scene (HomeLobby.unity) cleanly
            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);

            return $"OK: Built {OutputScenePath} using Warehouse · Sector 09 | Converted {convertedMaterials} extra materials to URP | Pink shaders: {pinkCount} | Registered in Build Settings.";
        }

        static Material CreateOrLoadUrpCopy(Material orig, Shader urpLit)
        {
            string safeName = string.Join("_", orig.name.Split(Path.GetInvalidFileNameChars()));
            string path = $"{MaterialsFolder}/URP_{safeName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;

            var m = new Material(urpLit) { name = "URP_" + safeName };
            if (orig.HasProperty("_MainTex") && orig.GetTexture("_MainTex"))
                m.SetTexture("_BaseMap", orig.GetTexture("_MainTex"));
            if (orig.HasProperty("_Color"))
                m.SetColor("_BaseColor", orig.GetColor("_Color"));
            if (orig.HasProperty("_BumpMap") && orig.GetTexture("_BumpMap"))
            {
                m.SetTexture("_BumpMap", orig.GetTexture("_BumpMap"));
                m.EnableKeyword("_NORMALMAP");
            }
            if (orig.HasProperty("_MetallicGlossMap") && orig.GetTexture("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap", orig.GetTexture("_MetallicGlossMap"));
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (orig.HasProperty("_Metallic"))
                m.SetFloat("_Metallic", orig.GetFloat("_Metallic"));
            if (orig.HasProperty("_Glossiness"))
                m.SetFloat("_Smoothness", orig.GetFloat("_Glossiness"));
            if (orig.HasProperty("_EmissionMap") && orig.GetTexture("_EmissionMap"))
            {
                m.SetTexture("_EmissionMap", orig.GetTexture("_EmissionMap"));
                m.EnableKeyword("_EMISSION");
            }
            if (orig.HasProperty("_EmissionColor"))
            {
                var ec = orig.GetColor("_EmissionColor");
                if (ec.maxColorComponent > 0.01f)
                {
                    m.SetColor("_EmissionColor", ec);
                    m.EnableKeyword("_EMISSION");
                }
            }
            // Cutout / Transparent handling
            if (orig.HasProperty("_Mode"))
            {
                float mode = orig.GetFloat("_Mode");
                if (mode >= 1.5f && mode < 2.5f)
                {
                    m.SetFloat("_AlphaClip", 1f);
                    m.EnableKeyword("_ALPHATEST_ON");
                }
                else if (mode >= 2.5f)
                {
                    m.SetFloat("_Surface", 1f);
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
            }

            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Material CreateOrLoadSolidMat(string name, Shader shader, Color color, float metallic = 0f, float smoothness = 0.4f)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var m = new Material(shader) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void CreateStageRing(string name, Transform parent, float radius, float width, float y, Material mat)
        {
            const int segs = 64;
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            float rIn = radius - width * 0.5f;
            float rOut = radius + width * 0.5f;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * rIn, 0f, s * rIn);
                verts[i * 2 + 1] = new Vector3(c * rOut, 0f, s * rOut);
                int next = (i + 1) % segs;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = next * 2; tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2 + 1; tris[t + 4] = next * 2; tris[t + 5] = next * 2 + 1;
            }
            string meshPath = $"{MaterialsFolder}/{name}_Mesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath);
            if (!mesh)
            {
                mesh = new UnityEngine.Mesh { name = name };
                mesh.vertices = verts;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.GetComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void AddStageLight(string name, Transform parent, Vector3 localPos, Vector3 lookTargetWorld, Color color, float intensity, float spotAngle, LightType type)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (type == LightType.Spot) go.transform.LookAt(lookTargetWorld);
            var l = go.GetComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = 22f;
            l.spotAngle = spotAngle;
            l.shadows = LightShadows.None;
        }

        static void AddSceneToBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list)
                if (s.path == scenePath) { s.enabled = true; EditorBuildSettings.scenes = list.ToArray(); return; }
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
