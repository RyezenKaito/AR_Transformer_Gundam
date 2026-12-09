using UnityEngine;
using UnityEngine.UI;

namespace GundamGame.BossDomain
{
    /// <summary>
    /// Zero-GC pooled UI VFX engine mounted inside the Audition HUD Canvas:
    /// - 128 Crystalline Shatter Shards (rotating polygons with burst velocity, air drag, gravity & flash)
    /// - 52 Glowing 4-Point Audition Stars (floating stardust & firework twinkle)
    /// - 20 Expanding Shockwave Rings
    /// - 10 Anamorphic Lens Flare Streaks
    /// Drives shatter bursts for Correct Arrow Hits, Wrong Key Fractures, SPACE Sequence Explosions,
    /// Mistake Shield Shatters, and Grand Outcome Finale!
    /// </summary>
    public sealed class AuditionVfxEngine : MonoBehaviour
    {
        const int MaxShards = 128;
        const int MaxStars = 52;
        const int MaxRings = 20;
        const int MaxStreaks = 10;

        struct Shard
        {
            public RectTransform rt;
            public Image img;
            public Vector2 pos, vel;
            public float gravity, drag, angle, spin, startScale, endScale, age, life;
            public Color color;
            public bool flashWhite;
            public bool active;
        }

        struct Star
        {
            public RectTransform rt;
            public Image img;
            public Vector2 pos, vel;
            public float gravity, angle, spin, baseScale, twinklePhase, age, life;
            public Color color;
            public bool active;
        }

        struct Ring
        {
            public RectTransform rt;
            public Image img;
            public Vector2 pos;
            public float startSize, endSize, age, life;
            public Color color;
            public bool active;
        }

        struct Streak
        {
            public RectTransform rt;
            public Image img;
            public Vector2 pos;
            public float startW, endW, height, angle, age, life;
            public Color color;
            public bool active;
        }

        AuditionProceduralSprites sprites;
        RectTransform layerRoot;

        readonly Shard[] shards = new Shard[MaxShards];
        readonly Star[] stars = new Star[MaxStars];
        readonly Ring[] rings = new Ring[MaxRings];
        readonly Streak[] streaks = new Streak[MaxStreaks];

        int shardCursor, starCursor, ringCursor, streakCursor;
        bool initialized;

        public void Initialize(RectTransform vfxParent, AuditionProceduralSprites spriteBank)
        {
            if (initialized) return;
            layerRoot = vfxParent;
            sprites = spriteBank;

            for (int i = 0; i < MaxRings; i++)
            {
                var (rt, img) = CreateElement("Ring_" + i, sprites.ShockwaveRing);
                rings[i] = new Ring { rt = rt, img = img };
            }
            for (int i = 0; i < MaxStreaks; i++)
            {
                var (rt, img) = CreateElement("Streak_" + i, sprites.StreakFlare);
                streaks[i] = new Streak { rt = rt, img = img };
            }
            for (int i = 0; i < MaxShards; i++)
            {
                var (rt, img) = CreateElement("Shard_" + i, sprites.Shards[i % sprites.Shards.Length]);
                shards[i] = new Shard { rt = rt, img = img };
            }
            for (int i = 0; i < MaxStars; i++)
            {
                var (rt, img) = CreateElement("Star_" + i, sprites.StarSpark);
                stars[i] = new Star { rt = rt, img = img };
            }
            initialized = true;
        }

        (RectTransform, Image) CreateElement(string name, Sprite sp)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(layerRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            go.SetActive(false);
            return (rt, img);
        }

        public Vector2 ToLayerPos(RectTransform target)
        {
            if (!target || !layerRoot) return Vector2.zero;
            Vector3 worldCenter = target.TransformPoint(target.rect.center);
            Vector3 local = layerRoot.InverseTransformPoint(worldCenter);
            return new Vector2(local.x, local.y);
        }

        /// <summary>Crystalline shell shatter when pressing a correct arrow key!</summary>
        public void BurstCorrectKey(Vector2 pos, bool isChance, int stepIndex)
        {
            if (!initialized) return;
            Color primary = isChance ? new Color(1f, 0.45f, 0.92f) : new Color(0.28f, 0.96f, 1f);
            Color gold = new Color(1f, 0.86f, 0.24f);

            // Expanding cyan/gold shockwave ring
            SpawnRing(pos, 46f, 178f, 0.30f, Color.Lerp(primary, gold, 0.35f));
            // Crisp horizontal lens flare kick
            SpawnStreak(pos, 70f, 250f, 44f, UnityEngine.Random.Range(-10f, 10f), 0.22f, Color.white);

            // 14 crystalline glass shards exploding outward with sparkling spin
            int count = 14;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.22f, 0.22f);
                float spd = UnityEngine.Random.Range(210f, 490f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Color c = (i % 3 == 0) ? Color.white : (i % 2 == 0 ? gold : primary);
                SpawnShard(
                    pos + dir * UnityEngine.Random.Range(8f, 24f),
                    dir * spd + new Vector2(0f, UnityEngine.Random.Range(45f, 135f)),
                    gravity: 540f,
                    drag: 1.9f,
                    spin: UnityEngine.Random.Range(-620f, 620f),
                    startScale: UnityEngine.Random.Range(15f, 28f),
                    endScale: 3f,
                    life: UnityEngine.Random.Range(0.36f, 0.58f),
                    color: c,
                    flashWhite: true);
            }

            // 6 Audition 4-point twinkling star sparkles rising upward
            for (int i = 0; i < 6; i++)
            {
                float ang = UnityEngine.Random.Range(0.15f, Mathf.PI - 0.15f);
                float spd = UnityEngine.Random.Range(90f, 260f);
                SpawnStar(
                    pos + UnityEngine.Random.insideUnitCircle * 18f,
                    new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 50f),
                    gravity: 160f,
                    baseScale: UnityEngine.Random.Range(20f, 38f),
                    life: UnityEngine.Random.Range(0.38f, 0.62f),
                    color: i % 2 == 0 ? gold : Color.white);
            }
        }

        /// <summary>Violent crimson/ember glass fracture shatter when pressing the WRONG arrow key or missing!</summary>
        public void BurstWrongKey(Vector2 pos)
        {
            if (!initialized) return;
            Color crimson = new Color(1f, 0.16f, 0.24f);
            Color ember = new Color(1f, 0.52f, 0.18f);
            Color darkGlass = new Color(0.75f, 0.08f, 0.14f);

            // Sharp crimson danger shockwave + tilted electric glitch slash
            SpawnRing(pos, 52f, 220f, 0.34f, crimson);
            SpawnStreak(pos, 90f, 340f, 36f, UnityEngine.Random.Range(-28f, 28f), 0.24f, crimson);
            SpawnStreak(pos, 60f, 260f, 22f, UnityEngine.Random.Range(-65f, 65f), 0.20f, ember);

            // 24 heavy jagged crimson/ember glass shards shattering and plunging with strong gravity!
            for (int i = 0; i < 24; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(150f, 540f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Color c = (i % 5 == 0) ? Color.white : (i % 3 == 0 ? ember : (i % 2 == 0 ? crimson : darkGlass));
                SpawnShard(
                    pos + dir * UnityEngine.Random.Range(4f, 26f),
                    dir * spd + new Vector2(0f, UnityEngine.Random.Range(-40f, 170f)),
                    gravity: 1180f,
                    drag: 1.25f,
                    spin: UnityEngine.Random.Range(-880f, 880f),
                    startScale: UnityEngine.Random.Range(18f, 36f),
                    endScale: 6f,
                    life: UnityEngine.Random.Range(0.48f, 0.78f),
                    color: c,
                    flashWhite: (i % 4 == 0));
            }
        }

        /// <summary>Grand SPACE Beat-4 explosion: ALL arrows simultaneously shatter into prism shards + star fireworks!</summary>
        public void BurstSpaceFinish(Vector2[] orbPositions, Color primary, Color accent, int tier)
        {
            if (!initialized || orbPositions == null || orbPositions.Length == 0) return;

            Vector2 center = Vector2.zero;
            for (int i = 0; i < orbPositions.Length; i++) center += orbPositions[i];
            center /= orbPositions.Length;

            // Huge horizontal light sweep across the entire capsule (surpasses reference video!)
            SpawnStreak(center, 180f, 1180f, tier >= 3 ? 96f : 64f, 0f, 0.42f, Color.Lerp(primary, Color.white, 0.45f));
            SpawnRing(center, 80f, tier >= 3 ? 520f : 360f, 0.46f, primary);
            if (tier >= 3)
                SpawnRing(center, 40f, 380f, 0.36f, Color.white);

            int shardsPerOrb = tier >= 3 ? 11 : (tier == 2 ? 8 : 6);
            int starsPerOrb = tier >= 3 ? 5 : 3;

            for (int o = 0; o < orbPositions.Length; o++)
            {
                Vector2 p = orbPositions[o];
                SpawnRing(p, 38f, 195f, 0.32f, accent);

                for (int i = 0; i < shardsPerOrb; i++)
                {
                    float ang = (i / (float)shardsPerOrb) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.25f, 0.25f);
                    float spd = UnityEngine.Random.Range(240f, tier >= 3 ? 680f : 500f);
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    Color c = (i % 3 == 0) ? Color.white : (i % 2 == 0 ? primary : accent);
                    SpawnShard(
                        p + dir * UnityEngine.Random.Range(6f, 20f),
                        dir * spd + new Vector2(0f, UnityEngine.Random.Range(90f, 240f)),
                        gravity: 660f,
                        drag: 1.75f,
                        spin: UnityEngine.Random.Range(-760f, 760f),
                        startScale: UnityEngine.Random.Range(16f, 32f),
                        endScale: 3f,
                        life: UnityEngine.Random.Range(0.46f, 0.78f),
                        color: c,
                        flashWhite: true);
                }

                // Rising Audition star fountain (signature 11.90s look elevated to HD!)
                for (int s = 0; s < starsPerOrb; s++)
                {
                    float vx = UnityEngine.Random.Range(-220f, 220f);
                    float vy = UnityEngine.Random.Range(140f, 440f);
                    Color sc = (s % 3 == 0) ? Color.white : (s % 2 == 0 ? primary : new Color(1f, 0.56f, 0.96f));
                    SpawnStar(
                        p + UnityEngine.Random.insideUnitCircle * 24f,
                        new Vector2(vx, vy),
                        gravity: 230f,
                        baseScale: UnityEngine.Random.Range(24f, 48f),
                        life: UnityEngine.Random.Range(0.55f, 0.95f),
                        color: sc);
                }
            }
        }

        /// <summary>Shatters a lost Mistake Shield on the top bar into flying emerald-to-crimson shards!</summary>
        public void BurstShieldBreak(Vector2 pos)
        {
            if (!initialized) return;
            SpawnRing(pos, 22f, 125f, 0.30f, new Color(1f, 0.22f, 0.28f));
            for (int i = 0; i < 16; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(120f, 360f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Color c = (i % 2 == 0) ? new Color(1f, 0.24f, 0.30f) : new Color(0.28f, 0.96f, 0.78f);
                SpawnShard(
                    pos,
                    dir * spd + new Vector2(0f, 80f),
                    gravity: 980f,
                    drag: 1.3f,
                    spin: UnityEngine.Random.Range(-720f, 720f),
                    startScale: UnityEngine.Random.Range(12f, 22f),
                    endScale: 3f,
                    life: UnityEngine.Random.Range(0.45f, 0.75f),
                    color: c,
                    flashWhite: true);
            }
        }

        /// <summary>Massive celebratory or overload shatter burst on final 15s Audition outcome.</summary>
        public void BurstOutcome(Vector2 center, bool playerWon)
        {
            if (!initialized) return;
            Color c1 = playerWon ? new Color(0.28f, 1f, 0.80f) : new Color(1f, 0.18f, 0.26f);
            Color c2 = playerWon ? new Color(1f, 0.88f, 0.26f) : new Color(1f, 0.50f, 0.14f);

            SpawnRing(center, 100f, 760f, 0.65f, c1);
            SpawnRing(center, 60f, 540f, 0.50f, c2);
            SpawnStreak(center, 240f, 1500f, 110f, 0f, 0.55f, Color.white);

            for (int i = 0; i < 48; i++)
            {
                float ang = (i / 48f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.12f, 0.12f);
                float spd = UnityEngine.Random.Range(280f, 860f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                SpawnShard(
                    center + dir * 24f,
                    dir * spd + new Vector2(0f, playerWon ? 160f : 60f),
                    gravity: playerWon ? 540f : 1050f,
                    drag: 1.4f,
                    spin: UnityEngine.Random.Range(-780f, 780f),
                    startScale: UnityEngine.Random.Range(20f, 38f),
                    endScale: 4f,
                    life: UnityEngine.Random.Range(0.65f, 1.15f),
                    color: (i % 3 == 0) ? Color.white : (i % 2 == 0 ? c1 : c2),
                    flashWhite: true);
            }
            if (playerWon)
            {
                for (int s = 0; s < 24; s++)
                {
                    SpawnStar(
                        center + UnityEngine.Random.insideUnitCircle * 90f,
                        new Vector2(UnityEngine.Random.Range(-420f, 420f), UnityEngine.Random.Range(120f, 520f)),
                        gravity: 220f,
                        baseScale: UnityEngine.Random.Range(28f, 56f),
                        life: UnityEngine.Random.Range(0.75f, 1.25f),
                        color: s % 2 == 0 ? c2 : Color.white);
                }
            }
        }

        public void ClearAll()
        {
            if (!initialized) return;
            for (int i = 0; i < MaxShards; i++) { shards[i].active = false; if (shards[i].rt) shards[i].rt.gameObject.SetActive(false); }
            for (int i = 0; i < MaxStars; i++) { stars[i].active = false; if (stars[i].rt) stars[i].rt.gameObject.SetActive(false); }
            for (int i = 0; i < MaxRings; i++) { rings[i].active = false; if (rings[i].rt) rings[i].rt.gameObject.SetActive(false); }
            for (int i = 0; i < MaxStreaks; i++) { streaks[i].active = false; if (streaks[i].rt) streaks[i].rt.gameObject.SetActive(false); }
        }

        void SpawnShard(Vector2 pos, Vector2 vel, float gravity, float drag, float spin, float startScale, float endScale, float life, Color color, bool flashWhite)
        {
            ref var s = ref shards[shardCursor];
            shardCursor = (shardCursor + 1) % MaxShards;
            s.active = true;
            s.pos = pos;
            s.vel = vel;
            s.gravity = gravity;
            s.drag = drag;
            s.angle = UnityEngine.Random.Range(0f, 360f);
            s.spin = spin;
            s.startScale = startScale;
            s.endScale = endScale;
            s.age = 0f;
            s.life = life;
            s.color = color;
            s.flashWhite = flashWhite;
            s.rt.gameObject.SetActive(true);
            s.rt.anchoredPosition = pos;
            s.rt.sizeDelta = new Vector2(startScale, startScale);
            s.rt.localRotation = Quaternion.Euler(0f, 0f, s.angle);
            s.img.color = flashWhite ? Color.white : color;
        }

        void SpawnStar(Vector2 pos, Vector2 vel, float gravity, float baseScale, float life, Color color)
        {
            ref var st = ref stars[starCursor];
            starCursor = (starCursor + 1) % MaxStars;
            st.active = true;
            st.pos = pos;
            st.vel = vel;
            st.gravity = gravity;
            st.angle = UnityEngine.Random.Range(0f, 90f);
            st.spin = UnityEngine.Random.Range(-180f, 180f);
            st.baseScale = baseScale;
            st.twinklePhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            st.age = 0f;
            st.life = life;
            st.color = color;
            st.rt.gameObject.SetActive(true);
            st.rt.anchoredPosition = pos;
            st.rt.sizeDelta = new Vector2(baseScale, baseScale);
            st.img.color = color;
        }

        void SpawnRing(Vector2 pos, float startSize, float endSize, float life, Color color)
        {
            ref var r = ref rings[ringCursor];
            ringCursor = (ringCursor + 1) % MaxRings;
            r.active = true;
            r.pos = pos;
            r.startSize = startSize;
            r.endSize = endSize;
            r.age = 0f;
            r.life = life;
            r.color = color;
            r.rt.gameObject.SetActive(true);
            r.rt.anchoredPosition = pos;
            r.rt.sizeDelta = new Vector2(startSize, startSize);
            r.img.color = color;
        }

        void SpawnStreak(Vector2 pos, float startW, float endW, float height, float angle, float life, Color color)
        {
            ref var st = ref streaks[streakCursor];
            streakCursor = (streakCursor + 1) % MaxStreaks;
            st.active = true;
            st.pos = pos;
            st.startW = startW;
            st.endW = endW;
            st.height = height;
            st.angle = angle;
            st.age = 0f;
            st.life = life;
            st.color = color;
            st.rt.gameObject.SetActive(true);
            st.rt.anchoredPosition = pos;
            st.rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            st.rt.sizeDelta = new Vector2(startW, height);
            st.img.color = color;
        }

        void Update()
        {
            if (!initialized) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            for (int i = 0; i < MaxShards; i++)
            {
                if (!shards[i].active) continue;
                ref var s = ref shards[i];
                s.age += dt;
                if (s.age >= s.life)
                {
                    s.active = false;
                    s.rt.gameObject.SetActive(false);
                    continue;
                }
                float u = s.age / s.life;
                s.vel.y -= s.gravity * dt;
                s.vel *= Mathf.Max(0f, 1f - s.drag * dt);
                s.pos += s.vel * dt;
                s.angle += s.spin * dt;

                float sz = Mathf.Lerp(s.startScale, s.endScale, u * u);
                s.rt.anchoredPosition = s.pos;
                s.rt.sizeDelta = new Vector2(sz, sz);
                s.rt.localRotation = Quaternion.Euler(0f, 0f, s.angle);

                Color c = (s.flashWhite && u < 0.16f) ? Color.Lerp(Color.white, s.color, u / 0.16f) : s.color;
                c.a = Mathf.Clamp01(1f - Mathf.Pow(u, 2.2f));
                s.img.color = c;
            }

            for (int i = 0; i < MaxStars; i++)
            {
                if (!stars[i].active) continue;
                ref var st = ref stars[i];
                st.age += dt;
                if (st.age >= st.life)
                {
                    st.active = false;
                    st.rt.gameObject.SetActive(false);
                    continue;
                }
                float u = st.age / st.life;
                st.vel.y -= st.gravity * dt;
                st.vel *= Mathf.Max(0f, 1f - 1.5f * dt);
                st.pos += st.vel * dt;
                st.angle += st.spin * dt;

                float twinkle = 0.72f + 0.38f * Mathf.Sin(st.age * 28f + st.twinklePhase);
                float sz = st.baseScale * twinkle * (1f - u * 0.55f);
                st.rt.anchoredPosition = st.pos;
                st.rt.sizeDelta = new Vector2(sz, sz);
                st.rt.localRotation = Quaternion.Euler(0f, 0f, st.angle);
                Color c = st.color;
                c.a = Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 1.45f);
                st.img.color = c;
            }

            for (int i = 0; i < MaxRings; i++)
            {
                if (!rings[i].active) continue;
                ref var r = ref rings[i];
                r.age += dt;
                if (r.age >= r.life)
                {
                    r.active = false;
                    r.rt.gameObject.SetActive(false);
                    continue;
                }
                float u = r.age / r.life;
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                float sz = Mathf.Lerp(r.startSize, r.endSize, ease);
                r.rt.sizeDelta = new Vector2(sz, sz);
                Color c = r.color;
                c.a = Mathf.Clamp01((1f - u) * (1f - u) * 1.15f);
                r.img.color = c;
            }

            for (int i = 0; i < MaxStreaks; i++)
            {
                if (!streaks[i].active) continue;
                ref var st = ref streaks[i];
                st.age += dt;
                if (st.age >= st.life)
                {
                    st.active = false;
                    st.rt.gameObject.SetActive(false);
                    continue;
                }
                float u = st.age / st.life;
                float ease = 1f - Mathf.Pow(1f - u, 2.5f);
                float w = Mathf.Lerp(st.startW, st.endW, ease);
                float h = st.height * (1f - u * 0.78f);
                st.rt.sizeDelta = new Vector2(w, h);
                Color c = st.color;
                c.a = Mathf.Clamp01((1f - u) * 1.25f);
                st.img.color = c;
            }
        }
    }
}
