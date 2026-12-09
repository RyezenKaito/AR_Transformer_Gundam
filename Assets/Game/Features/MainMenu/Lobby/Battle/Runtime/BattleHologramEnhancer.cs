using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GundamLobby
{
    /// <summary>
    /// Runtime AAA visual upgrade for the Battle Holographic Tactical Map:
    /// - High-density glowing topographic grid + major/minor elevation coloring
    /// - Animated radar sweep arm + concentric compass range rings & degree ticks
    /// - Parabolic holographic route arcs connecting Sectors 01 -> 06 with animated data pulses
    /// - 6 biome-themed 3D holographic mini-landmarks (Skyscrapers, Warehouse Gantry, Canyon Arch,
    ///   Submerged Crane + Sonar, Volcano Caldera, and Wireframe Orbital Earth + Satellite)
    /// - Smoothly gliding 3D Holographic Target Lock Reticle tracking the active selected map.
    /// </summary>
    public sealed class BattleHologramEnhancer : MonoBehaviour
    {
        public static readonly Color[] BiomeColors =
        {
            new Color(0.16f, 0.88f, 1.00f, 1f), // 01 City Street — Electric Cyan
            new Color(1.00f, 0.72f, 0.18f, 1f), // 02 Warehouse Sector 09 — Industrial Amber
            new Color(1.00f, 0.56f, 0.24f, 1f), // 03 Desert Outpost — Red Canyon Gold
            new Color(0.12f, 0.78f, 0.96f, 1f), // 04 Sunken Harbor — Deep Marine Aqua
            new Color(1.00f, 0.34f, 0.16f, 1f), // 05 Volcanic Caldera — Molten Magma
            new Color(0.42f, 0.92f, 1.00f, 1f), // 06 Orbital Frontier — Celestial Cyan/Gold
        };

        BattleController owner;
        Transform root;
        Transform radarSweep;
        Transform reticleRoot;
        Transform reticleInner;
        Transform reticleOuter;
        Transform orbitalGlobeWire;
        Transform orbitalSatellite;
        readonly List<Transform> sonarRings = new();
        readonly List<Transform> routePulses = new();
        readonly List<Vector3[]> routeCurves = new();
        readonly List<Object> ownedAssets = new();

        Material holoLineMat;
        Material holoSoftMat;
        Vector3[] cachedPoints;
        int selectedIndex;
        bool built;

        public void EnsureBuilt(BattleController controller)
        {
            owner = controller;
            if (built || !owner || !owner.mapPivot || !owner.catalog || owner.catalog.locationPoints == null) return;
            built = true;

            cachedPoints = owner.catalog.locationPoints;
            var holoShader = Shader.Find("GundamLobby/BattleHologram");
            if (!holoShader) holoShader = Shader.Find("Universal Render Pipeline/Unlit");

            holoLineMat = new Material(holoShader) { name = "Holo AAA Crisp Lines" };
            holoLineMat.SetColor("_BaseColor", Color.white);
            if (holoLineMat.HasProperty("_GlowIntensity")) holoLineMat.SetFloat("_GlowIntensity", 1.55f);
            if (holoLineMat.HasProperty("_ScanSpeed")) holoLineMat.SetFloat("_ScanSpeed", 0.36f);
            if (holoLineMat.HasProperty("_ContourDensity")) holoLineMat.SetFloat("_ContourDensity", 3.4f);
            ownedAssets.Add(holoLineMat);

            holoSoftMat = new Material(holoShader) { name = "Holo AAA Soft Fill" };
            holoSoftMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.85f));
            if (holoSoftMat.HasProperty("_GlowIntensity")) holoSoftMat.SetFloat("_GlowIntensity", 1.15f);
            if (holoSoftMat.HasProperty("_ScanSpeed")) holoSoftMat.SetFloat("_ScanSpeed", 0.36f);
            if (holoSoftMat.HasProperty("_ContourDensity")) holoSoftMat.SetFloat("_ContourDensity", 4.0f);
            ownedAssets.Add(holoSoftMat);

            root = new GameObject("AAA Hologram Overlay").transform;
            root.SetParent(owner.mapPivot, false);
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;

            // Hide legacy dull primitive discs & coarse crossed quads so our crisp biome beacons shine cleanly
            HideLegacyBeacons(owner.mapPivot);

            // 1. Upgrade Terrain Grid & Surface sharpness
            UpgradeTerrainDetail(owner.mapPivot);

            // 2. Tactical Compass Rings, Degree Ticks & Sweeping Radar Arm
            BuildCompassAndRadar();

            // 3. Campaign Progression Route Arcs (01 -> 02 -> 03 -> 04 -> 05 -> 06)
            BuildRouteArcs();

            // 4. 6 Biome-Specific Glowing 3D Landmarks
            for (int i = 0; i < cachedPoints.Length && i < 6; i++)
                BuildBiomeLandmark(i, cachedPoints[i], BiomeColors[i]);

            // 5. Dynamic 3D Target Lock Reticle
            BuildTargetReticle();
            SetSelectedLocation(owner.SelectedLocation);
        }

        public void SetSelectedLocation(int index)
        {
            selectedIndex = index;
            if (!built || !reticleRoot || cachedPoints == null || index < 0 || index >= cachedPoints.Length) return;
            reticleRoot.localPosition = cachedPoints[index] + Vector3.up * (index == 5 ? 0f : 0.06f);
        }

        void Update()
        {
            if (!built || !owner || !owner.IsOpen) return;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            if (radarSweep)
                radarSweep.Rotate(0f, -26f * dt, 0f, Space.Self);

            if (reticleRoot && cachedPoints != null && selectedIndex >= 0 && selectedIndex < cachedPoints.Length)
            {
                Vector3 target = cachedPoints[selectedIndex] + Vector3.up * (selectedIndex == 5 ? Mathf.Sin(t * 2.1f) * 0.16f : 0.08f);
                reticleRoot.localPosition = Vector3.Lerp(reticleRoot.localPosition, target, 1f - Mathf.Exp(-dt * 12f));
                if (reticleInner) reticleInner.Rotate(0f, 55f * dt, 0f, Space.Self);
                if (reticleOuter) reticleOuter.Rotate(0f, -34f * dt, 0f, Space.Self);
            }

            if (orbitalGlobeWire)
                orbitalGlobeWire.Rotate(0f, 18f * dt, 0f, Space.Self);

            if (orbitalSatellite)
                orbitalSatellite.Rotate(0f, 68f * dt, 0f, Space.Self);

            // Expanding sonar ripples on Map 04 Sunken Harbor
            for (int i = 0; i < sonarRings.Count; i++)
            {
                var ring = sonarRings[i];
                if (!ring) continue;
                float phase = Mathf.Repeat(t * 0.55f + i * 0.5f, 1f);
                float sc = Mathf.Lerp(0.45f, 1.55f, phase);
                ring.localScale = new Vector3(sc, 1f, sc);
            }

            // Animated data pulses gliding along the campaign route arcs
            for (int i = 0; i < routePulses.Count && i < routeCurves.Count; i++)
            {
                var pulse = routePulses[i];
                var curve = routeCurves[i];
                if (!pulse || curve == null || curve.Length < 2) continue;
                float u = Mathf.Repeat(t * 0.36f + i * 0.19f, 1f);
                float f = u * (curve.Length - 1);
                int idx = Mathf.Clamp(Mathf.FloorToInt(f), 0, curve.Length - 2);
                pulse.localPosition = Vector3.Lerp(curve[idx], curve[idx + 1], f - idx);
            }
        }

        void HideLegacyBeacons(Transform map)
        {
            for (int i = 0; i < map.childCount; i++)
            {
                var ch = map.GetChild(i);
                if (ch.name.StartsWith("Deployment beacon ") || ch.name == "Deployment Light Beams")
                    ch.gameObject.SetActive(false);
            }
        }

        void UpgradeTerrainDetail(Transform map)
        {
            // Hide legacy rectangular terrain meshes (which cut off straight at z=-6 leaving an empty front crescent)
            var oldSurf = map.Find("Holographic Terrain Surface");
            var oldGrid = map.Find("Holographic Terrain Grid");
            if (oldSurf) oldSurf.gameObject.SetActive(false);
            if (oldGrid) oldGrid.gameObject.SetActive(false);

            // Build a FULL-ELLIPSE holographic terrain surface + crisp square grid extending all the way to the table rim (10.65 x 7.22)
            const float rx = 10.65f;
            const float rz = 7.22f;
            const int nx = 109;
            const int nz = 75;

            var surfVerts = new List<Vector3>(nx * nz);
            var surfCols = new List<Color>(nx * nz);
            var surfTris = new List<int>(nx * nz * 6);
            var gridVerts = new List<Vector3>(nx * nz * 4);
            var gridCols = new List<Color>(nx * nz * 4);
            var gridIdx = new List<int>(nx * nz * 4);

            var ptGrid = new Vector3[nx * nz];
            var rGrid = new float[nx * nz];
            var hGrid = new float[nx * nz];

            for (int z = 0; z < nz; z++)
            {
                float pz = -rz + (2f * rz) * z / (nz - 1f);
                for (int x = 0; x < nx; x++)
                {
                    float px = -rx + (2f * rx) * x / (nx - 1f);
                    int i = z * nx + x;
                    float rn = Mathf.Sqrt((px * px) / (rx * rx) + (pz * pz) / (rz * rz));
                    float clampedX = px, clampedZ = pz;
                    if (rn > 1f)
                    {
                        clampedX = px / rn;
                        clampedZ = pz / rn;
                    }
                    float h = TerrainHeightEllipse(clampedX, clampedZ, rx, rz);
                    ptGrid[i] = new Vector3(clampedX, h, clampedZ);
                    rGrid[i] = rn;
                    hGrid[i] = h;

                    float rimFade = Mathf.Clamp01((1.03f - Mathf.Min(rn, 1.03f)) * 7f);
                    surfVerts.Add(ptGrid[i]);
                    surfCols.Add(new Color(0.05f, 0.66f, 0.92f, (0.048f + h * 0.045f) * rimFade));
                }
            }

            // Triangles strictly inside/on the ellipse rim
            for (int z = 0; z < nz - 1; z++)
            {
                for (int x = 0; x < nx - 1; x++)
                {
                    int i00 = z * nx + x;
                    int i10 = i00 + 1;
                    int i01 = i00 + nx;
                    int i11 = i01 + 1;
                    if (rGrid[i00] <= 1.015f && rGrid[i10] <= 1.015f && rGrid[i01] <= 1.015f)
                    {
                        surfTris.Add(i00); surfTris.Add(i01); surfTris.Add(i10);
                    }
                    if (rGrid[i10] <= 1.015f && rGrid[i01] <= 1.015f && rGrid[i11] <= 1.015f)
                    {
                        surfTris.Add(i10); surfTris.Add(i01); surfTris.Add(i11);
                    }
                }
            }
            AddTriMesh("Full Ellipse Holo Surface", root, surfVerts, surfCols, surfTris, holoSoftMat);

            // Crisp full-ellipse Cartesian grid: straight horizontal & vertical lines clipped EXACTLY onto x²/rx² + z²/rz² = 1
            void AddStraightEdge(float x0, float z0, float x1, float z1, bool major)
            {
                float h0 = TerrainHeightEllipse(x0, z0, rx, rz);
                float h1 = TerrainHeightEllipse(x1, z1, rx, rz);
                float baseAlpha = major ? 0.42f : 0.23f;
                Color c0 = major
                    ? new Color(0.24f, 0.94f, 1f, baseAlpha + h0 * 0.16f)
                    : new Color(0.10f, 0.74f, 0.96f, baseAlpha + h0 * 0.12f);
                Color c1 = major
                    ? new Color(0.24f, 0.94f, 1f, baseAlpha + h1 * 0.16f)
                    : new Color(0.10f, 0.74f, 0.96f, baseAlpha + h1 * 0.12f);

                int s = gridVerts.Count;
                gridVerts.Add(new Vector3(x0, h0 + 0.008f, z0));
                gridVerts.Add(new Vector3(x1, h1 + 0.008f, z1));
                gridCols.Add(c0);
                gridCols.Add(c1);
                gridIdx.Add(s);
                gridIdx.Add(s + 1);
            }

            float stepX = (2f * rx) / (nx - 1f);
            float stepZ = (2f * rz) / (nz - 1f);

            // Horizontal lines clipped cleanly to [-xMax, +xMax]
            for (int z = 0; z < nz; z++)
            {
                float pz = -rz + stepZ * z;
                float u = (pz * pz) / (rz * rz);
                if (u >= 0.999f) continue;
                float xMax = rx * Mathf.Sqrt(1f - u);
                bool majorZ = (z % 4 == 0);
                for (int x = 0; x < nx - 1; x++)
                {
                    float xa = -rx + stepX * x;
                    float xb = -rx + stepX * (x + 1);
                    if (xb <= -xMax || xa >= xMax) continue;
                    AddStraightEdge(Mathf.Max(xa, -xMax), pz, Mathf.Min(xb, xMax), pz, majorZ);
                }
            }

            // Vertical lines clipped cleanly to [-zMax, +zMax]
            for (int x = 0; x < nx; x++)
            {
                float px = -rx + stepX * x;
                float u = (px * px) / (rx * rx);
                if (u >= 0.999f) continue;
                float zMax = rz * Mathf.Sqrt(1f - u);
                bool majorX = (x % 4 == 0);
                for (int z = 0; z < nz - 1; z++)
                {
                    float za = -rz + stepZ * z;
                    float zb = -rz + stepZ * (z + 1);
                    if (zb <= -zMax || za >= zMax) continue;
                    AddStraightEdge(px, Mathf.Max(za, -zMax), px, Mathf.Min(zb, zMax), majorX);
                }
            }

            // Crisp outer elliptical border ring sealing the grid cleanly right along the table edge
            AddEllipseLines(gridVerts, gridCols, gridIdx, rx, rz, 0.02f, 160, new Color(0.32f, 0.95f, 1f, 0.72f));
            AddLineMesh("Full Ellipse Holo Grid", root, gridVerts, gridCols, gridIdx);
        }

        static float TerrainHeightEllipse(float x, float z, float rx, float rz)
        {
            float rn = Mathf.Sqrt((x * x) / (rx * rx) + (z * z) / (rz * rz));
            float edge = Mathf.Clamp01((1f - rn) * 3.4f);
            float a = Mathf.Exp(-((x + 3f) * (x + 3f) + (z - 1f) * (z - 1f)) / 12f) * 1.15f;
            float b = Mathf.Exp(-((x - 4f) * (x - 4f) + (z + 1f) * (z + 1f)) / 7f) * 0.85f;
            return edge * (0.12f + Mathf.PerlinNoise(x * 0.34f + 11f, z * 0.34f + 7f) * 0.55f + a + b);
        }

        void BuildCompassAndRadar()
        {
            var compass = new GameObject("Tactical Compass").transform;
            compass.SetParent(root, false);
            compass.localPosition = new Vector3(0f, 0.04f, 0f);

            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var idx = new List<int>();

            // 3 crisp elliptical range rings matching the full tactical table (10.65 x 7.22)
            AddEllipseLines(verts, cols, idx, 3.6f, 2.45f, 0f, 96, new Color(0.22f, 0.88f, 1f, 0.24f));
            AddEllipseLines(verts, cols, idx, 7.1f, 4.82f, 0f, 128, new Color(0.22f, 0.88f, 1f, 0.30f));
            AddEllipseLines(verts, cols, idx, 10.62f, 7.20f, 0.02f, 160, new Color(0.35f, 0.96f, 1f, 0.58f));

            // 36 crisp perimeter compass ticks (gold at cardinal N/E/S/W, cyan elsewhere)
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI * 2f / 36f;
                bool cardinal = i % 9 == 0;
                float inner = cardinal ? 0.92f : (i % 3 == 0 ? 0.95f : 0.972f);
                float sx = Mathf.Sin(a), cz = Mathf.Cos(a);
                int s = verts.Count;
                verts.Add(new Vector3(sx * 10.62f * inner, 0.03f, cz * 7.20f * inner));
                verts.Add(new Vector3(sx * 10.62f, 0.03f, cz * 7.20f));
                Color c = cardinal ? new Color(1f, 0.80f, 0.28f, 0.92f) : new Color(0.24f, 0.90f, 1f, 0.48f);
                cols.Add(c); cols.Add(c);
                idx.Add(s); idx.Add(s + 1);
            }
            AddLineMesh("Compass Rings", compass, verts, cols, idx);

            // Sweeping radar laser arm + faint phosphor wedge reaching all the way to the rim
            radarSweep = new GameObject("Radar Sweep").transform;
            radarSweep.SetParent(compass, false);
            radarSweep.localPosition = new Vector3(0f, 0.08f, 0f);

            var sv = new List<Vector3>();
            var sc = new List<Color>();
            var st = new List<int>();
            const int wedgeSegs = 14;
            const float wedgeRad = 28f * Mathf.Deg2Rad;
            sv.Add(Vector3.zero);
            sc.Add(new Color(0.20f, 0.95f, 1f, 0.14f));
            for (int i = 0; i <= wedgeSegs; i++)
            {
                float u = i / (float)wedgeSegs;
                float a = -u * wedgeRad;
                sv.Add(new Vector3(Mathf.Sin(a) * 10.50f, 0f, Mathf.Cos(a) * 7.10f));
                sc.Add(new Color(0.18f, 0.92f, 1f, (1f - u) * (1f - u) * 0.16f));
                if (i < wedgeSegs)
                {
                    st.Add(0); st.Add(i + 1); st.Add(i + 2);
                }
            }
            AddTriMesh("Radar Wedge", radarSweep, sv, sc, st, holoSoftMat);

            var armV = new List<Vector3> { Vector3.zero, new Vector3(0f, 0.01f, 7.10f) };
            var armC = new List<Color> { new Color(0.45f, 0.98f, 1f, 0.85f), new Color(0.45f, 0.98f, 1f, 0.15f) };
            var armI = new List<int> { 0, 1 };
            AddLineMesh("Radar Arm", radarSweep, armV, armC, armI);
        }

        void BuildRouteArcs()
        {
            if (cachedPoints.Length < 6) return;
            var arcsRoot = new GameObject("Campaign Route Arcs").transform;
            arcsRoot.SetParent(root, false);

            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var idx = new List<int>();

            int[] order = { 0, 1, 2, 3, 4, 5 };
            for (int k = 0; k < order.Length - 1; k++)
            {
                Vector3 a = cachedPoints[order[k]] + Vector3.up * 0.14f;
                Vector3 b = cachedPoints[order[k + 1]] + Vector3.up * (order[k + 1] == 5 ? -0.15f : 0.14f);
                const int steps = 28;
                var curve = new Vector3[steps + 1];
                float arcHeight = order[k + 1] == 5 ? 1.0f : 0.72f;
                Color ca = BiomeColors[order[k]];
                Color cb = BiomeColors[order[k + 1]];

                for (int s = 0; s <= steps; s++)
                {
                    float u = s / (float)steps;
                    Vector3 p = Vector3.Lerp(a, b, u);
                    p.y += Mathf.Sin(u * Mathf.PI) * arcHeight;
                    curve[s] = p;
                    if (s > 0)
                    {
                        int v0 = verts.Count;
                        verts.Add(curve[s - 1]);
                        verts.Add(curve[s]);
                        Color c0 = Color.Lerp(ca, cb, (s - 1f) / steps); c0.a = 0.28f;
                        Color c1 = Color.Lerp(ca, cb, u); c1.a = 0.28f;
                        cols.Add(c0); cols.Add(c1);
                        idx.Add(v0); idx.Add(v0 + 1);
                    }
                }
                routeCurves.Add(curve);

                // Small glowing data packet gliding along this arc
                var pkt = new GameObject("RoutePulse_" + k).transform;
                pkt.SetParent(arcsRoot, false);
                var pv = new List<Vector3>();
                var pc = new List<Color>();
                var pi = new List<int>();
                AddDiamondLines(pv, pc, pi, Vector3.zero, 0.11f, new Color(0.85f, 0.98f, 1f, 0.95f));
                AddLineMesh("Packet", pkt, pv, pc, pi);
                routePulses.Add(pkt);
            }

            AddLineMesh("Route Curves", arcsRoot, verts, cols, idx);
        }

        void BuildBiomeLandmark(int index, Vector3 pt, Color accent)
        {
            var holder = new GameObject($"Biome Landmark {index:00}").transform;
            holder.SetParent(root, false);

            // For Map 06 (Orbital Frontier), place ground projector underneath and attach globe overlay to existing Orbital Floating Beacon!
            if (index == 5)
            {
                float groundY = TerrainHeight(pt.x, pt.z);
                holder.localPosition = new Vector3(pt.x, groundY + 0.03f, pt.z);

                // Triple-ring golden-cyan ground projector pad + sleek tapered projection cone
                var gv = new List<Vector3>();
                var gc = new List<Color>();
                var gi = new List<int>();
                AddCircleLines(gv, gc, gi, Vector3.zero, 0.56f, 48, new Color(1f, 0.80f, 0.28f, 0.95f));
                AddCircleLines(gv, gc, gi, Vector3.zero, 0.84f, 48, new Color(0.26f, 0.92f, 1f, 0.72f));
                AddCircleLines(gv, gc, gi, Vector3.up * 0.16f, 0.42f, 36, new Color(0.45f, 0.95f, 1f, 0.65f));
                float tetherH = Mathf.Max(0.8f, pt.y - groundY - 0.55f);
                for (int k = 0; k < 4; k++)
                {
                    float ang = k * Mathf.PI * 0.5f;
                    int s = gv.Count;
                    gv.Add(new Vector3(Mathf.Sin(ang) * 0.34f, 0f, Mathf.Cos(ang) * 0.34f));
                    gv.Add(new Vector3(Mathf.Sin(ang) * 0.12f, tetherH, Mathf.Cos(ang) * 0.12f));
                    gc.Add(new Color(0.28f, 0.90f, 1f, 0.52f));
                    gc.Add(new Color(1f, 0.82f, 0.32f, 0.32f));
                    gi.Add(s); gi.Add(s + 1);
                }
                AddLineMesh("Orbital Ground Projector", holder, gv, gc, gi);

                // Attach crisp wireframe holographic Earth + orbiting satellite onto existing Orbital Floating Beacon
                Transform orbRoot = owner.mapPivot.Find("Orbital Floating Beacon");
                if (orbRoot)
                {
                    orbitalGlobeWire = new GameObject("Orbital Wireframe Globe").transform;
                    orbitalGlobeWire.SetParent(orbRoot, false);
                    orbitalGlobeWire.localPosition = Vector3.zero;

                    var wv = new List<Vector3>();
                    var wc = new List<Color>();
                    var wi = new List<int>();
                    // 3 latitude rings + 4 meridian rings -> unmistakable holographic Earth!
                    float rGlobe = 0.44f;
                    AddCircleLines(wv, wc, wi, Vector3.zero, rGlobe, 48, new Color(0.35f, 0.96f, 1f, 0.92f));
                    AddCircleLines(wv, wc, wi, Vector3.up * (rGlobe * 0.52f), rGlobe * 0.85f, 36, new Color(0.28f, 0.90f, 1f, 0.65f));
                    AddCircleLines(wv, wc, wi, Vector3.down * (rGlobe * 0.52f), rGlobe * 0.85f, 36, new Color(0.28f, 0.90f, 1f, 0.65f));
                    for (int m = 0; m < 4; m++)
                    {
                        float yaw = m * Mathf.PI * 0.25f;
                        const int seg = 40;
                        int start = wv.Count;
                        for (int s = 0; s < seg; s++)
                        {
                            float phi = s * Mathf.PI * 2f / seg;
                            float cx = Mathf.Cos(phi) * rGlobe;
                            float sy = Mathf.Sin(phi) * rGlobe;
                            wv.Add(new Vector3(cx * Mathf.Cos(yaw), sy, cx * Mathf.Sin(yaw)));
                            wc.Add(new Color(0.25f, 0.88f, 1f, 0.58f));
                            wi.Add(start + s);
                            wi.Add(start + (s + 1) % seg);
                        }
                    }
                    AddLineMesh("Earth Latitude Longitude", orbitalGlobeWire, wv, wc, wi);

                    // Orbiting mini gold satellite node
                    orbitalSatellite = new GameObject("Orbital Satellite Pivot").transform;
                    orbitalSatellite.SetParent(orbRoot, false);
                    orbitalSatellite.localRotation = Quaternion.Euler(22f, 0f, -15f);
                    var satV = new List<Vector3>();
                    var satC = new List<Color>();
                    var satI = new List<int>();
                    AddDiamondLines(satV, satC, satI, new Vector3(0.96f, 0f, 0f), 0.10f, new Color(1f, 0.84f, 0.30f, 1f));
                    AddLineMesh("Satellite", orbitalSatellite, satV, satC, satI);
                }
                return;
            }

            // Maps 01..05 ground landmarks
            holder.localPosition = pt + Vector3.up * 0.04f;
            var lv = new List<Vector3>();
            var lc = new List<Color>();
            var li = new List<int>();

            // Glowing double base rings (crisp hexagon + outer thin halo)
            AddCircleLines(lv, lc, li, Vector3.zero, 0.44f, 6, accent);
            AddCircleLines(lv, lc, li, Vector3.up * 0.02f, 0.62f, 32, new Color(accent.r, accent.g, accent.b, 0.55f));

            // Vertical holographic beacon spine
            int spStart = lv.Count;
            lv.Add(Vector3.up * 0.02f);
            lv.Add(Vector3.up * 0.82f);
            lc.Add(new Color(accent.r, accent.g, accent.b, 0.90f));
            lc.Add(new Color(accent.r, accent.g, accent.b, 0.12f));
            li.Add(spStart); li.Add(spStart + 1);

            switch (index)
            {
                case 0: // CITY STREET — 5 staggered glowing skyscrapers + spire
                    AddWireBox(lv, lc, li, new Vector3(-0.20f, 0.22f, -0.06f), new Vector3(0.14f, 0.44f, 0.14f), accent);
                    AddWireBox(lv, lc, li, new Vector3( 0.00f, 0.34f,  0.04f), new Vector3(0.16f, 0.68f, 0.16f), Color.Lerp(accent, Color.white, 0.25f));
                    AddWireBox(lv, lc, li, new Vector3( 0.21f, 0.25f, -0.04f), new Vector3(0.14f, 0.50f, 0.14f), accent);
                    AddWireBox(lv, lc, li, new Vector3(-0.10f, 0.15f,  0.18f), new Vector3(0.12f, 0.30f, 0.12f), new Color(accent.r, accent.g, accent.b, 0.72f));
                    AddWireBox(lv, lc, li, new Vector3( 0.14f, 0.14f,  0.18f), new Vector3(0.12f, 0.28f, 0.12f), new Color(accent.r, accent.g, accent.b, 0.72f));
                    break;

                case 1: // WAREHOUSE SECTOR 09 — Wide hangar bay + twin overhead crane gantries
                    AddWireBox(lv, lc, li, new Vector3(0f, 0.17f, 0f), new Vector3(0.56f, 0.34f, 0.36f), accent);
                    for (int g = -1; g <= 1; g += 2)
                    {
                        float gz = g * 0.14f;
                        int s = lv.Count;
                        lv.Add(new Vector3(-0.32f, 0f, gz)); lv.Add(new Vector3(-0.32f, 0.48f, gz));
                        lv.Add(new Vector3( 0.32f, 0.48f, gz)); lv.Add(new Vector3( 0.32f, 0f, gz));
                        Color gc = Color.Lerp(accent, Color.white, 0.22f);
                        lc.Add(gc); lc.Add(gc); lc.Add(gc); lc.Add(gc);
                        li.Add(s); li.Add(s + 1); li.Add(s + 1); li.Add(s + 2); li.Add(s + 2); li.Add(s + 3);
                    }
                    break;

                case 2: // DESERT OUTPOST — Red Canyon sandstone arch & mesas
                    AddWireBox(lv, lc, li, new Vector3(-0.24f, 0.20f, 0f), new Vector3(0.18f, 0.40f, 0.22f), accent);
                    AddWireBox(lv, lc, li, new Vector3( 0.24f, 0.24f, 0f), new Vector3(0.18f, 0.48f, 0.22f), accent);
                    // Arch span overhead
                    for (int s = 0; s < 10; s++)
                    {
                        float a0 = Mathf.PI * s / 10f;
                        float a1 = Mathf.PI * (s + 1) / 10f;
                        int v = lv.Count;
                        lv.Add(new Vector3(-Mathf.Cos(a0) * 0.26f, 0.36f + Mathf.Sin(a0) * 0.22f, 0f));
                        lv.Add(new Vector3(-Mathf.Cos(a1) * 0.26f, 0.36f + Mathf.Sin(a1) * 0.22f, 0f));
                        Color ac = Color.Lerp(accent, Color.white, 0.2f);
                        lc.Add(ac); lc.Add(ac);
                        li.Add(v); li.Add(v + 1);
                    }
                    break;

                case 3: // SUNKEN HARBOR — Submerged harbor crane + expanding animated sonar rings
                    AddWireBox(lv, lc, li, new Vector3(-0.14f, 0.24f, 0f), new Vector3(0.12f, 0.48f, 0.12f), accent);
                    int b0 = lv.Count;
                    lv.Add(new Vector3(-0.14f, 0.48f, 0f)); lv.Add(new Vector3(0.32f, 0.62f, 0f));
                    lv.Add(new Vector3( 0.32f, 0.62f, 0f)); lv.Add(new Vector3(0.32f, 0.26f, 0f));
                    lc.Add(Color.white); lc.Add(accent); lc.Add(accent); lc.Add(new Color(accent.r, accent.g, accent.b, 0.45f));
                    li.Add(b0); li.Add(b0 + 1); li.Add(b0 + 2); li.Add(b0 + 3);

                    for (int r = 0; r < 2; r++)
                    {
                        var sr = new GameObject("SonarRing_" + r).transform;
                        sr.SetParent(holder, false);
                        sr.localPosition = Vector3.up * 0.05f;
                        var rv = new List<Vector3>(); var rc = new List<Color>(); var ri = new List<int>();
                        AddCircleLines(rv, rc, ri, Vector3.zero, 0.45f, 36, new Color(0.24f, 0.90f, 1f, 0.55f));
                        AddLineMesh("Sonar", sr, rv, rc, ri);
                        sonarRings.Add(sr);
                    }
                    break;

                case 4: // VOLCANIC CALDERA — Wireframe volcano cone + glowing magma rim
                    const int segs = 12;
                    AddCircleLines(lv, lc, li, Vector3.up * 0.44f, 0.16f, segs, new Color(1f, 0.85f, 0.28f, 1f));
                    AddCircleLines(lv, lc, li, Vector3.up * 0.03f, 0.42f, segs, accent);
                    for (int k = 0; k < segs; k++)
                    {
                        float ang = k * Mathf.PI * 2f / segs;
                        int s = lv.Count;
                        lv.Add(new Vector3(Mathf.Sin(ang) * 0.42f, 0.03f, Mathf.Cos(ang) * 0.42f));
                        lv.Add(new Vector3(Mathf.Sin(ang) * 0.16f, 0.44f, Mathf.Cos(ang) * 0.16f));
                        lc.Add(accent);
                        lc.Add(new Color(1f, 0.82f, 0.26f, 0.95f));
                        li.Add(s); li.Add(s + 1);
                    }
                    break;
            }

            AddLineMesh($"LandmarkLines_{index}", holder, lv, lc, li);

            // Soft translucent vertical light column (clean 8-sided cylinder shell instead of flat crossed X-quads!)
            AddHoloBeamCylinder($"Beam_{index}", holder, 0.24f, 0.10f, 1.35f, new Color(accent.r, accent.g, accent.b, 0.20f));
        }

        void BuildTargetReticle()
        {
            reticleRoot = new GameObject("Selected Target Lock Reticle").transform;
            reticleRoot.SetParent(root, false);

            reticleOuter = new GameObject("Outer Brackets").transform;
            reticleOuter.SetParent(reticleRoot, false);
            var ov = new List<Vector3>(); var oc = new List<Color>(); var oi = new List<int>();
            Color gold = new Color(1f, 0.84f, 0.28f, 1f);
            // 4 sharp segmented targeting arcs
            for (int q = 0; q < 4; q++)
            {
                float startA = q * Mathf.PI * 0.5f + 0.18f;
                float endA = (q + 1) * Mathf.PI * 0.5f - 0.18f;
                const int arcSteps = 10;
                for (int s = 0; s < arcSteps; s++)
                {
                    float a0 = Mathf.Lerp(startA, endA, s / (float)arcSteps);
                    float a1 = Mathf.Lerp(startA, endA, (s + 1f) / arcSteps);
                    int v = ov.Count;
                    ov.Add(new Vector3(Mathf.Sin(a0) * 0.96f, 0.04f, Mathf.Cos(a0) * 0.96f));
                    ov.Add(new Vector3(Mathf.Sin(a1) * 0.96f, 0.04f, Mathf.Cos(a1) * 0.96f));
                    oc.Add(gold); oc.Add(gold);
                    oi.Add(v); oi.Add(v + 1);
                }
            }
            AddLineMesh("OuterArcs", reticleOuter, ov, oc, oi);

            reticleInner = new GameObject("Inner Lock Diamond").transform;
            reticleInner.SetParent(reticleRoot, false);
            var iv = new List<Vector3>(); var ic = new List<Color>(); var ii = new List<int>();
            AddCircleLines(iv, ic, ii, Vector3.up * 0.06f, 0.76f, 4, new Color(0.42f, 0.98f, 1f, 0.96f));
            AddLineMesh("InnerDiamond", reticleInner, iv, ic, ii);
        }

        // --- Procedural Mesh Helpers ---

        static float TerrainHeight(float x, float z)
        {
            float edge = Mathf.Clamp01((1f - Mathf.Max(Mathf.Abs(x) / 10f, Mathf.Abs(z) / 6f)) * 3f);
            float a = Mathf.Exp(-((x + 3f) * (x + 3f) + (z - 1f) * (z - 1f)) / 12f) * 1.15f;
            float b = Mathf.Exp(-((x - 4f) * (x - 4f) + (z + 1f) * (z + 1f)) / 7f) * 0.85f;
            return edge * (0.12f + Mathf.PerlinNoise(x * 0.34f + 11f, z * 0.34f + 7f) * 0.55f + a + b);
        }

        static float EdgeMask(float px, float pz)
            => Mathf.Clamp01((1f - Mathf.Sqrt(px * px / (10.7f * 10.7f) + pz * pz / (7.25f * 7.25f))) * 9f);

        void AddLineMesh(string name, Transform parent, List<Vector3> verts, List<Color> cols, List<int> indices)
        {
            var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetIndices(indices.ToArray(), MeshTopology.Lines, 0);
            mesh.RecalculateBounds();
            ownedAssets.Add(mesh);

            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = holoLineMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void AddTriMesh(string name, Transform parent, List<Vector3> verts, List<Color> cols, List<int> tris, Material mat)
        {
            var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            ownedAssets.Add(mesh);

            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void AddHoloBeamCylinder(string name, Transform parent, float rBot, float rTop, float height, Color col)
        {
            const int segs = 12;
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            Color topCol = new Color(col.r, col.g, col.b, 0f);
            for (int i = 0; i <= segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float s = Mathf.Sin(a), c = Mathf.Cos(a);
                verts.Add(new Vector3(s * rBot, 0f, c * rBot));
                verts.Add(new Vector3(s * rTop, height, c * rTop));
                cols.Add(col);
                cols.Add(topCol);
                if (i < segs)
                {
                    int v = i * 2;
                    tris.Add(v); tris.Add(v + 2); tris.Add(v + 1);
                    tris.Add(v + 1); tris.Add(v + 2); tris.Add(v + 3);
                }
            }
            AddTriMesh(name, parent, verts, cols, tris, holoSoftMat);
        }

        static void AddCircleLines(List<Vector3> v, List<Color> c, List<int> idx, Vector3 center, float r, int segs, Color col)
        {
            int start = v.Count;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                v.Add(center + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r));
                c.Add(col);
                idx.Add(start + i);
                idx.Add(start + (i + 1) % segs);
            }
        }

        static void AddEllipseLines(List<Vector3> v, List<Color> c, List<int> idx, float rx, float rz, float y, int segs, Color col)
        {
            int start = v.Count;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                v.Add(new Vector3(Mathf.Sin(a) * rx, y, Mathf.Cos(a) * rz));
                c.Add(col);
                idx.Add(start + i);
                idx.Add(start + (i + 1) % segs);
            }
        }

        static void AddDiamondLines(List<Vector3> v, List<Color> c, List<int> idx, Vector3 center, float s, Color col)
        {
            int b = v.Count;
            v.Add(center + Vector3.up * s);
            v.Add(center + Vector3.down * s);
            v.Add(center + Vector3.right * s);
            v.Add(center + Vector3.left * s);
            v.Add(center + Vector3.forward * s);
            v.Add(center + Vector3.back * s);
            for (int i = 0; i < 6; i++) c.Add(col);
            int[] pairs = { 0,2, 0,3, 0,4, 0,5, 1,2, 1,3, 1,4, 1,5, 2,4, 4,3, 3,5, 5,2 };
            for (int i = 0; i < pairs.Length; i++) idx.Add(b + pairs[i]);
        }

        static void AddWireBox(List<Vector3> v, List<Color> c, List<int> idx, Vector3 center, Vector3 size, Color col)
        {
            Vector3 h = size * 0.5f;
            int b = v.Count;
            v.Add(center + new Vector3(-h.x, -h.y, -h.z));
            v.Add(center + new Vector3( h.x, -h.y, -h.z));
            v.Add(center + new Vector3( h.x, -h.y,  h.z));
            v.Add(center + new Vector3(-h.x, -h.y,  h.z));
            v.Add(center + new Vector3(-h.x,  h.y, -h.z));
            v.Add(center + new Vector3( h.x,  h.y, -h.z));
            v.Add(center + new Vector3( h.x,  h.y,  h.z));
            v.Add(center + new Vector3(-h.x,  h.y,  h.z));
            for (int i = 0; i < 8; i++) c.Add(i >= 4 ? Color.Lerp(col, Color.white, 0.25f) : col);
            int[] edges = { 0,1, 1,2, 2,3, 3,0, 4,5, 5,6, 6,7, 7,4, 0,4, 1,5, 2,6, 3,7 };
            for (int i = 0; i < edges.Length; i++) idx.Add(b + edges[i]);
        }

        void OnDestroy()
        {
            for (int i = 0; i < ownedAssets.Count; i++)
                if (ownedAssets[i]) Destroy(ownedAssets[i]);
            ownedAssets.Clear();
        }
    }
}
