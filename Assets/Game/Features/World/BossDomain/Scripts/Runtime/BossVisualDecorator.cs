using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GundamGame.BossDomain
{
    /// <summary>
    /// Transforms the single Map 6 Final Boss into a towering 1.58x Obsidian/Crimson/Gold Mecha Overlord
    /// with emissive reactor accents, rotating overdrive halo, and enraged aura below 50% HP.
    /// Reuses the proven RX-78-2 rig so all combat animations remain 100% intact.
    /// </summary>
    public sealed class BossVisualDecorator : MonoBehaviour
    {
        Transform haloRing;
        Transform outerHaloRing;
        Transform groundRing;
        Light auraLight;
        readonly List<Material> ownedMaterials = new();
        bool enraged;
        float pulseTime;

        public static BossVisualDecorator Apply(GameObject bossRoot, float scale = 1.58f, bool recolorMaterials = true)
        {
            if (!bossRoot) return null;
            var dec = bossRoot.GetComponent<BossVisualDecorator>();
            if (!dec) dec = bossRoot.AddComponent<BossVisualDecorator>();
            dec.BuildVisuals(scale, recolorMaterials);
            return dec;
        }

        void BuildVisuals(float scale, bool recolorMaterials)
        {
            transform.localScale = Vector3.one * Mathf.Clamp(scale, 1.0f, 2.0f);

            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");

            // Recolor clones of generic RX-78-2 materials into Obsidian/Crimson/Gold Overlord palette;
            // preserve authentic PBR materials on custom authored boss models (e.g. Sky Defender).
            if (recolorMaterials && urpLit)
            {
                var renderers = GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var rend = renderers[i];
                    if (!rend || rend is ParticleSystemRenderer) continue;
                    var srcMats = rend.sharedMaterials;
                    var dstMats = new Material[srcMats.Length];
                    for (int m = 0; m < srcMats.Length; m++)
                    {
                        var orig = srcMats[m];
                        if (!orig) { dstMats[m] = null; continue; }
                        var mat = new Material(orig);
                        if (mat.shader == null || !mat.shader.name.Contains("Universal Render Pipeline"))
                            mat.shader = urpLit;

                        Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                        float lum = baseCol.r * 0.3f + baseCol.g * 0.59f + baseCol.b * 0.11f;
                        string n = orig.name.ToLowerInvariant();

                        if (n.Contains("eye") || n.Contains("visor") || n.Contains("camera") || n.Contains("beam") || n.Contains("saber") || n.Contains("emiss"))
                        {
                            mat.SetColor("_BaseColor", new Color(1.0f, 0.22f, 0.18f, 1f));
                            mat.EnableKeyword("_EMISSION");
                            mat.SetColor("_EmissionColor", new Color(2.4f, 0.35f, 0.25f));
                        }
                        else if (baseCol.r > baseCol.b + 0.18f || n.Contains("red"))
                        {
                            mat.SetColor("_BaseColor", new Color(0.76f, 0.10f, 0.16f, 1f));
                            mat.SetFloat("_Metallic", 0.55f);
                            mat.SetFloat("_Smoothness", 0.65f);
                            mat.EnableKeyword("_EMISSION");
                            mat.SetColor("_EmissionColor", new Color(0.55f, 0.05f, 0.08f));
                        }
                        else if (baseCol.r > 0.6f && baseCol.g > 0.5f && baseCol.b < 0.35f || n.Contains("yellow") || n.Contains("gold"))
                        {
                            mat.SetColor("_BaseColor", new Color(0.95f, 0.72f, 0.18f, 1f));
                            mat.SetFloat("_Metallic", 0.85f);
                            mat.SetFloat("_Smoothness", 0.78f);
                            mat.EnableKeyword("_EMISSION");
                            mat.SetColor("_EmissionColor", new Color(0.75f, 0.45f, 0.05f));
                        }
                        else if (lum > 0.62f)
                        {
                            // White main armor -> Sleek Dark Titanium Obsidian
                            mat.SetColor("_BaseColor", new Color(0.14f, 0.16f, 0.21f, 1f));
                            mat.SetFloat("_Metallic", 0.65f);
                            mat.SetFloat("_Smoothness", 0.58f);
                        }
                        else
                        {
                            // Blue/dark frames -> Deep Gunmetal with crimson accent
                            mat.SetColor("_BaseColor", new Color(0.24f, 0.08f, 0.12f, 1f));
                            mat.SetFloat("_Metallic", 0.72f);
                            mat.SetFloat("_Smoothness", 0.52f);
                        }

                        ownedMaterials.Add(mat);
                        dstMats[m] = mat;
                    }
                    rend.sharedMaterials = dstMats;
                }
            }

            // Build Boss Overdrive Halo behind the torso
            var fxRoot = new GameObject("BossOverdriveFX").transform;
            fxRoot.SetParent(transform, false);
            fxRoot.localPosition = Vector3.zero;

            var haloMat = new Material(urpUnlit ? urpUnlit : Shader.Find("Sprites/Default"));
            haloMat.SetColor("_BaseColor", new Color(1f, 0.25f, 0.22f, 0.92f));
            ownedMaterials.Add(haloMat);

            var goldMat = new Material(urpUnlit ? urpUnlit : Shader.Find("Sprites/Default"));
            goldMat.SetColor("_BaseColor", new Color(1f, 0.78f, 0.24f, 0.88f));
            ownedMaterials.Add(goldMat);

            float torsoY = recolorMaterials ? 1.38f : 1.72f;
            float backZ = recolorMaterials ? -0.35f : -0.62f;
            float ringScale = recolorMaterials ? 1.0f : 1.22f;
            haloRing = CreateRingObject("BossHaloInner", fxRoot, new Vector3(0f, torsoY, backZ), Quaternion.Euler(90f, 0f, 0f), 0.82f * ringScale, 0.045f, haloMat);
            outerHaloRing = CreateRingObject("BossHaloOuter", fxRoot, new Vector3(0f, torsoY, backZ - 0.04f), Quaternion.Euler(90f, 0f, 0f), 1.08f * ringScale, 0.025f, goldMat);
            groundRing = CreateRingObject("BossGroundRing", fxRoot, new Vector3(0f, 0.04f, 0f), Quaternion.identity, 1.15f * ringScale, 0.06f, haloMat);

            var lightGo = new GameObject("BossAuraLight");
            lightGo.transform.SetParent(fxRoot, false);
            lightGo.transform.localPosition = new Vector3(0f, torsoY, 0.25f);
            auraLight = lightGo.AddComponent<Light>();
            auraLight.type = LightType.Point;
            auraLight.color = new Color(1f, 0.22f, 0.18f);
            auraLight.range = 7.5f;
            auraLight.intensity = 4.0f;
        }

        public void SetEnraged(bool value)
        {
            enraged = value;
            if (auraLight)
            {
                auraLight.color = enraged ? new Color(1f, 0.12f, 0.24f) : new Color(1f, 0.28f, 0.18f);
                auraLight.intensity = enraged ? 8.5f : 4.0f;
                auraLight.range = enraged ? 10.5f : 7.5f;
            }
        }

        void Update()
        {
            pulseTime += Time.unscaledDeltaTime * (enraged ? 4.2f : 2.0f);
            float spin = enraged ? 115f : 46f;
            if (haloRing) haloRing.Rotate(0f, spin * Time.unscaledDeltaTime, 0f, Space.Self);
            if (outerHaloRing) outerHaloRing.Rotate(0f, -spin * 0.65f * Time.unscaledDeltaTime, 0f, Space.Self);
            if (groundRing)
            {
                float s = 1f + Mathf.Sin(pulseTime) * (enraged ? 0.08f : 0.03f);
                groundRing.localScale = new Vector3(s, 1f, s);
                groundRing.Rotate(0f, 22f * Time.unscaledDeltaTime, 0f, Space.Self);
            }
            if (auraLight)
                auraLight.intensity = (enraged ? 7.5f : 3.8f) + Mathf.Sin(pulseTime * 1.4f) * (enraged ? 2.2f : 0.7f);
        }

        static Transform CreateRingObject(string name, Transform parent, Vector3 pos, Quaternion rot, float radius, float width, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;

            const int segs = 48;
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            float rIn = Mathf.Max(0.05f, radius - width * 0.5f);
            float rOut = radius + width * 0.5f;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * rIn, 0f, s * rIn);
                verts[i * 2 + 1] = new Vector3(c * rOut, 0f, s * rOut);

                int next = (i + 1) % segs;
                int t = i * 6;
                tris[t] = i * 2;
                tris[t + 1] = next * 2;
                tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2 + 1;
                tris[t + 4] = next * 2;
                tris[t + 5] = next * 2 + 1;
            }
            var mesh = new UnityEngine.Mesh { name = name };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.GetComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return go.transform;
        }

        void OnDestroy()
        {
            for (int i = 0; i < ownedMaterials.Count; i++)
                if (ownedMaterials[i]) Destroy(ownedMaterials[i]);
            ownedMaterials.Clear();
        }
    }
}
