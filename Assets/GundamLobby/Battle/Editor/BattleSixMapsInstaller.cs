using System.Collections.Generic;
using GundamLobby;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GundamLobby.Editor
{
    public static class BattleSixMapsInstaller
    {
        static float Height(float x, float z)
        {
            float edge = Mathf.Clamp01((1f - Mathf.Max(Mathf.Abs(x) / 10f, Mathf.Abs(z) / 6f)) * 3f);
            float a = Mathf.Exp(-((x + 3f) * (x + 3f) + (z - 1f) * (z - 1f)) / 12f) * 1.15f;
            float b = Mathf.Exp(-((x - 4f) * (x - 4f) + (z + 1f) * (z + 1f)) / 7f) * 0.85f;
            return edge * (0.12f + Mathf.PerlinNoise(x * 0.34f + 11f, z * 0.34f + 7f) * 0.55f + a + b);
        }

        static UnityEngine.Mesh CreateOrUpdateOrbitalRingMesh(string assetPath, string name, float radius, Color color)
        {
            const int seg = 96;
            var verts = new Vector3[seg];
            var cols = new Color[seg];
            var idx = new int[seg * 2];
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                verts[i] = new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius);
                cols[i] = color;
                idx[i * 2] = i;
                idx[i * 2 + 1] = (i + 1) % seg;
            }
            var mesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(assetPath);
            if (!mesh)
            {
                mesh = new UnityEngine.Mesh { name = name };
                mesh.vertices = verts;
                mesh.colors = cols;
                mesh.SetIndices(idx, MeshTopology.Lines, 0);
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            else
            {
                mesh.Clear();
                mesh.name = name;
                mesh.vertices = verts;
                mesh.colors = cols;
                mesh.SetIndices(idx, MeshTopology.Lines, 0);
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        [MenuItem("Tools/Gundam Lobby/Apply 6 Maps + Floating Orbital + Training")]
        public static string Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/GundamLobby/Scenes/HomeLobby.unity")
                scene = EditorSceneManager.OpenScene("Assets/GundamLobby/Scenes/HomeLobby.unity", OpenSceneMode.Single);

            var bc = Object.FindAnyObjectByType<BattleController>(FindObjectsInactive.Include);
            if (!bc || !bc.catalog)
                return "ERROR: Missing BattleController or BattleModeCatalog in HomeLobby.";

            var cat = bc.catalog;
            cat.modes = new[]
            {
                new BattleModeDefinition {
                    title = "CITY STREET",
                    subtitle = "LV 1-5 · 5 LEVELS",
                    code = "MAP 01 · LV 1-5",
                    icon = BattleModeIcon.Kind.Campaign,
                    recommendedLevel = 5,
                    energyCost = 0,
                    description = "18m Gundam urban boulevard between skyscrapers. Play 5 escalating levels from Recon Skirmish to Sector Boss with Deep Bot AI."
                },
                new BattleModeDefinition {
                    title = "WAREHOUSE · 09",
                    subtitle = "LV 6-10 · 5 LEVELS",
                    code = "MAP 02 · LV 6-10",
                    icon = BattleModeIcon.Kind.Arena,
                    recommendedLevel = 10,
                    energyCost = 0,
                    description = "18m Sci-Fi industrial warehouse with steel catwalks and containers. 5 progressive levels with Guard-Break Deep Bot AI."
                },
                new BattleModeDefinition {
                    title = "DESERT OUTPOST",
                    subtitle = "LV 11-15 · 5 LEVELS",
                    code = "MAP 03 · LV 11-15",
                    icon = BattleModeIcon.Kind.Challenge,
                    recommendedLevel = 15,
                    energyCost = 0,
                    description = "Red Canyon desert outpost amidst sandstone cliffs and wind dust. 5 tactical levels unlocking GRU dodge-reading & Tactical Guard."
                },
                new BattleModeDefinition {
                    title = "SUNKEN HARBOR",
                    subtitle = "LV 16-20 · 5 LEVELS",
                    code = "MAP 04 · LV 16-20",
                    icon = BattleModeIcon.Kind.Campaign,
                    recommendedLevel = 20,
                    energyCost = 0,
                    description = "42m deep underwater sunken port with submerged cranes and marine lights. 5 underwater levels against coordinated RX-78-2 squads."
                },
                new BattleModeDefinition {
                    title = "VOLCANIC CALDERA",
                    subtitle = "LV 21-25 · 5 LEVELS",
                    code = "MAP 05 · LV 21-25",
                    icon = BattleModeIcon.Kind.Arena,
                    recommendedLevel = 25,
                    energyCost = 0,
                    description = "Basalt island surrounded by flowing lava and 360 ash clouds. 5 intense levels featuring full 6-skill Squad Overdrive Deep Bot AI."
                },
                new BattleModeDefinition {
                    title = "ORBITAL FRONTIER",
                    subtitle = "LV 26-30 · 5 LEVELS",
                    code = "MAP 06 · LV 26-30",
                    icon = BattleModeIcon.Kind.Challenge,
                    recommendedLevel = 30,
                    energyCost = 0,
                    description = "Zero-gravity space sector above rotating Earth, warships, and asteroids. 5 endgame levels culminating in the LV.30 Final Boss."
                },
                new BattleModeDefinition {
                    title = "TRAINING",
                    subtitle = "FREE PRACTICE · 6 MAPS",
                    code = "TRAINING",
                    icon = BattleModeIcon.Kind.Training,
                    recommendedLevel = 1,
                    energyCost = 0,
                    description = "Select any of the 6 hologram maps and deploy with 5/5 Full Burst, -35% enemy damage, and live practice tools (+5 Burst, Heal, Reset, Next Map)."
                },
                new BattleModeDefinition {
                    title = "CHALLENGE",
                    subtitle = "6 MAPS · FINAL BOSS",
                    code = "CHALLENGE · 1.5X",
                    icon = BattleModeIcon.Kind.Challenge,
                    recommendedLevel = 30,
                    energyCost = 0,
                    description = "6-map gauntlet scaling Easy → Extreme with Deep Bot AI, ending at Orbital Frontier against 1 Giant Final Boss with 50% HP Factory Audition Domain!"
                }
            };

            cat.locationNames = new[]
            {
                "CITY STREET",
                "WAREHOUSE SECTOR 09",
                "DESERT OUTPOST",
                "SUNKEN HARBOR",
                "VOLCANIC CALDERA",
                "ORBITAL FRONTIER"
            };

            cat.locationPoints = new[]
            {
                new Vector3(-5.0f, Height(-5.0f, -2.6f), -2.6f),
                new Vector3( 4.8f, Height( 4.8f, -2.4f), -2.4f),
                new Vector3(-5.0f, Height(-5.0f,  1.6f),  1.6f),
                new Vector3(-0.2f, Height(-0.2f, -4.3f), -4.3f),
                new Vector3( 4.7f, Height( 4.7f,  1.6f),  1.6f),
                new Vector3( 0.0f, 3.85f,                 0.4f), // Floating high above the hologram terrain!
            };
            EditorUtility.SetDirty(cat);

            var map = bc.mapPivot;
            var cyanMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/GundamLobby/Battle/Materials/Table Cyan Indicator.mat");
            var amberMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/GundamLobby/Battle/Materials/Table Amber Markings.mat");
            var holoMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/GundamLobby/Battle/Materials/Holographic Cyan.mat");

            var toDelete = new List<GameObject>();
            for (int i = 0; i < map.childCount; i++)
            {
                var ch = map.GetChild(i).gameObject;
                if (ch.name.StartsWith("Deployment beacon") || ch.name.StartsWith("Orbital Floating"))
                    toDelete.Add(ch);
            }
            foreach (var go in toDelete) Object.DestroyImmediate(go);

            for (int i = 0; i < 5; i++)
            {
                var pt = cat.locationPoints[i];
                var beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beacon.name = "Deployment beacon " + i;
                beacon.transform.SetParent(map, false);
                beacon.transform.localPosition = pt + Vector3.up * 0.07f;
                beacon.transform.localScale = new Vector3(0.52f, 0.04f, 0.52f);
                Object.DestroyImmediate(beacon.GetComponent<Collider>());
                var r = beacon.GetComponent<Renderer>();
                r.sharedMaterial = cyanMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            // Floating Orbital Frontier (Map #6) above hologram terrain
            Vector3 orbPt = cat.locationPoints[5];
            float groundUnderOrb = Height(orbPt.x, orbPt.z);

            var projBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            projBase.name = "Deployment beacon 5 GroundAnchor";
            projBase.transform.SetParent(map, false);
            projBase.transform.localPosition = new Vector3(orbPt.x, groundUnderOrb + 0.04f, orbPt.z);
            projBase.transform.localScale = new Vector3(0.68f, 0.025f, 0.68f);
            Object.DestroyImmediate(projBase.GetComponent<Collider>());
            var pr = projBase.GetComponent<Renderer>();
            pr.sharedMaterial = amberMat ? amberMat : cyanMat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;

            var orbRoot = new GameObject("Orbital Floating Beacon");
            orbRoot.transform.SetParent(map, false);
            orbRoot.transform.localPosition = orbPt;

            var orbCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orbCore.name = "Orbital Hologram Core";
            orbCore.transform.SetParent(orbRoot.transform, false);
            orbCore.transform.localPosition = Vector3.zero;
            orbCore.transform.localScale = new Vector3(0.56f, 0.56f, 0.56f);
            Object.DestroyImmediate(orbCore.GetComponent<Collider>());
            var cr = orbCore.GetComponent<Renderer>();
            cr.sharedMaterial = cyanMat;
            cr.shadowCastingMode = ShadowCastingMode.Off;
            cr.receiveShadows = false;

            var ringHolder = new GameObject("Orbital Rings");
            ringHolder.transform.SetParent(orbRoot.transform, false);
            ringHolder.transform.localPosition = Vector3.zero;
            ringHolder.transform.localRotation = Quaternion.Euler(18f, 0f, -12f);

            var innerMesh = CreateOrUpdateOrbitalRingMesh(
                "Assets/GundamLobby/Battle/Meshes/Orbital Pin Ring Inner.asset",
                "Orbital Pin Ring Inner", 0.88f, new Color(0.32f, 0.94f, 1f, 0.95f));
            var outerMesh = CreateOrUpdateOrbitalRingMesh(
                "Assets/GundamLobby/Battle/Meshes/Orbital Pin Ring Outer.asset",
                "Orbital Pin Ring Outer", 1.24f, new Color(0.95f, 0.78f, 0.35f, 0.72f));

            var r1 = new GameObject("Orbital Ring Inner", typeof(MeshFilter), typeof(MeshRenderer));
            r1.transform.SetParent(ringHolder.transform, false);
            r1.GetComponent<MeshFilter>().sharedMesh = innerMesh;
            var r1Rend = r1.GetComponent<MeshRenderer>();
            r1Rend.sharedMaterial = holoMat;
            r1Rend.shadowCastingMode = ShadowCastingMode.Off;

            var r2 = new GameObject("Orbital Ring Outer", typeof(MeshFilter), typeof(MeshRenderer));
            r2.transform.SetParent(ringHolder.transform, false);
            r2.transform.localRotation = Quaternion.Euler(-28f, 25f, 16f);
            r2.GetComponent<MeshFilter>().sharedMesh = outerMesh;
            var r2Rend = r2.GetComponent<MeshRenderer>();
            r2Rend.sharedMaterial = holoMat;
            r2Rend.shadowCastingMode = ShadowCastingMode.Off;

            // Rebuild Deployment Light Beams mesh (5 ground + 1 projection tether up to floating Orbital!)
            var beamsGo = map.Find("Deployment Light Beams");
            if (beamsGo)
            {
                var beamVerts = new List<Vector3>();
                var beamColors = new List<Color>();
                var beamIndices = new List<int>();
                for (int i = 0; i < 5; i++)
                {
                    var pt = cat.locationPoints[i];
                    for (int axis = 0; axis < 2; axis++)
                    {
                        int start = beamVerts.Count;
                        Vector3 side = axis == 0 ? Vector3.right * 0.45f : Vector3.forward * 0.45f;
                        beamVerts.Add(pt - side);
                        beamVerts.Add(pt + side);
                        beamVerts.Add(pt + side + Vector3.up * 2.1f);
                        beamVerts.Add(pt - side + Vector3.up * 2.1f);
                        beamColors.Add(new Color(0.12f, 0.75f, 1f, 0.28f));
                        beamColors.Add(new Color(0.12f, 0.75f, 1f, 0.28f));
                        beamColors.Add(new Color(0.12f, 0.75f, 1f, 0f));
                        beamColors.Add(new Color(0.12f, 0.75f, 1f, 0f));
                        beamIndices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                    }
                }
                Vector3 gBase = new Vector3(orbPt.x, groundUnderOrb, orbPt.z);
                Vector3 oTop = new Vector3(orbPt.x, orbPt.y - 0.35f, orbPt.z);
                for (int axis = 0; axis < 2; axis++)
                {
                    int start = beamVerts.Count;
                    Vector3 sideB = axis == 0 ? Vector3.right * 0.30f : Vector3.forward * 0.30f;
                    Vector3 sideT = axis == 0 ? Vector3.right * 0.14f : Vector3.forward * 0.14f;
                    beamVerts.Add(gBase - sideB);
                    beamVerts.Add(gBase + sideB);
                    beamVerts.Add(oTop + sideT);
                    beamVerts.Add(oTop - sideT);
                    beamColors.Add(new Color(0.20f, 0.85f, 1f, 0.34f));
                    beamColors.Add(new Color(0.20f, 0.85f, 1f, 0.34f));
                    beamColors.Add(new Color(0.95f, 0.80f, 0.40f, 0.20f));
                    beamColors.Add(new Color(0.95f, 0.80f, 0.40f, 0.20f));
                    beamIndices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                }

                var mf = beamsGo.GetComponent<MeshFilter>();
                var beamMesh = mf.sharedMesh;
                if (beamMesh)
                {
                    beamMesh.Clear();
                    beamMesh.SetVertices(beamVerts);
                    beamMesh.SetColors(beamColors);
                    beamMesh.SetTriangles(beamIndices, 0);
                    beamMesh.RecalculateBounds();
                    EditorUtility.SetDirty(beamMesh);
                }
            }

            // Expand Projected Location Labels upward & wire 6 pins
            var screenRoot = bc.battleCanvas.transform.Find("Battle Screen");
            var pinArea = (RectTransform)screenRoot.Find("Projected Location Labels");
            pinArea.anchoredPosition = new Vector2(366f, -155f);
            pinArea.sizeDelta = new Vector2(1056f, 863f);

            var pinList = new List<BattleMapPin>();
            for (int i = 0; i < 6; i++)
            {
                Transform existing = pinArea.Find("Deploy Location " + i);
                GameObject pinGo = existing
                    ? existing.gameObject
                    : Object.Instantiate(pinArea.Find("Deploy Location 0").gameObject, pinArea);
                pinGo.name = "Deploy Location " + i;

                var pin = pinGo.GetComponent<BattleMapPin>();
                pin.owner = bc;
                pin.index = i;
                pin.label = pinGo.GetComponentInChildren<TMP_Text>(true);
                pin.hover = pinGo.GetComponent<LobbyHover>();
                pin.label.text = cat.locationNames[i];
                pin.floatingBeacon = (i == 5) ? orbRoot.transform : null;
                pin.orbitalRing = (i == 5) ? ringHolder.transform : null;
                var prt = pinGo.GetComponent<RectTransform>();
                prt.sizeDelta = new Vector2(i == 5 ? 255f : 230f, 38f);
                pin.SetSelected(i == 0);
                pinList.Add(pin);
            }
            bc.pins = pinList.ToArray();

            // Rebuild right-hand Mode Cards -> 8 sleek cards (6 Maps + Training + Challenge)
            var headingTxt = screenRoot.Find("Mode section heading")?.GetComponent<TMP_Text>();
            if (headingTxt) headingTxt.text = "BATTLE MODES";
            var countTxt = screenRoot.Find("Mode count")?.GetComponent<TMP_Text>();
            if (countTxt) countTxt.text = "08";

            var cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GundamLobby/Battle/Prefabs/BattleModeCard.prefab");
            var cardList = new List<BattleModeCard>();
            for (int i = 0; i < 8; i++)
            {
                Transform existing = screenRoot.Find("Battle Mode " + i);
                GameObject cardGo = existing
                    ? existing.gameObject
                    : (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, screenRoot);
                cardGo.name = "Battle Mode " + i;

                var crt = cardGo.GetComponent<RectTransform>();
                crt.anchoredPosition = new Vector2(1468f, -(180f + i * 76f));
                crt.sizeDelta = new Vector2(424f, 70f);

                var numRt = cardGo.transform.Find("Number")?.GetComponent<RectTransform>();
                if (numRt) { numRt.anchoredPosition = new Vector2(16f, -15f); numRt.sizeDelta = new Vector2(44f, 38f); }
                var titleRt = cardGo.transform.Find("Title")?.GetComponent<RectTransform>();
                if (titleRt) { titleRt.anchoredPosition = new Vector2(72f, -8f); titleRt.sizeDelta = new Vector2(280f, 32f); }
                var subRt = cardGo.transform.Find("Subtitle")?.GetComponent<RectTransform>();
                if (subRt) { subRt.anchoredPosition = new Vector2(73f, -40f); subRt.sizeDelta = new Vector2(280f, 22f); }
                var iconRt = cardGo.transform.Find("Mode icon")?.GetComponent<RectTransform>();
                if (iconRt) { iconRt.anchoredPosition = new Vector2(364f, -15f); iconRt.sizeDelta = new Vector2(38f, 38f); }
                var borderRt = cardGo.transform.Find("Selected border")?.GetComponent<RectTransform>();
                if (borderRt) { borderRt.anchoredPosition = new Vector2(1f, -1f); borderRt.sizeDelta = new Vector2(422f, 68f); }

                var card = cardGo.GetComponent<BattleModeCard>();
                card.owner = bc;
                card.index = i;
                if (card.numberLabel) card.numberLabel.fontSize = 22f;
                if (card.titleLabel) card.titleLabel.fontSize = 22f;
                if (card.subtitleLabel) card.subtitleLabel.fontSize = 14f;
                card.Bind(cat.modes[i], i == 0);
                cardList.Add(card);
            }
            bc.cards = cardList.ToArray();

            for (int i = 8; i < 12; i++)
            {
                var extra = screenRoot.Find("Battle Mode " + i);
                if (extra) Object.DestroyImmediate(extra.gameObject);
            }

            EditorUtility.SetDirty(bc);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return $"OK: 8 cards (6 Maps + Training + Challenge), 6 hologram pins (Orbital floating y={orbPt.y:F2} over terrain y={groundUnderOrb:F2}).";
        }
    }
}
