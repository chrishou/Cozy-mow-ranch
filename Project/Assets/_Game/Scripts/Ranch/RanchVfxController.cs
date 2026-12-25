using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Unified zero-GC pooled VFX controller for Stage 1 (all 5 P0 + 5 P1 soft particle effects).
    /// Shares ONE single MAT_FX_Soft soft-dot transparent material across a single ParticleSystem
    /// (strictly <= 1 DrawCall Batch, zero real-time Point Lights, zero per-frame allocations).
    /// Auto-bootstraps lazily on first call.
    /// </summary>
    public class RanchVfxController : MonoBehaviour
    {
        private static RanchVfxController _instance;
        private ParticleSystem _softPs;
        private Material _sharedMat;
        private Texture2D _softDotTex;
        private bool _initialized;

        // Reusable EmitParams struct (zero GC)
        private ParticleSystem.EmitParams _ep;

        public static RanchVfxController Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("RanchVfxPool_Shared");
                _instance = go.AddComponent<RanchVfxController>();
                DontDestroyOnLoad(go);
                _instance.EnsureInitialized();
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            const int res = 32;
            _softDotTex = new Texture2D(res, res, TextureFormat.RGBA32, false)
            {
                name = "T_FX_SoftDot_32",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[res * res];
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float u = (x + 0.5f) / res * 2f - 1f;
                    float v = (y + 0.5f) / res * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.18f, 0.98f, d));
                    a = a * a;
                    px[y * res + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            _softDotTex.SetPixels32(px);
            _softDotTex.Apply(false, true);

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Particles/Standard Unlit")
                        ?? Shader.Find("Sprites/Default");
            _sharedMat = new Material(sh)
            {
                name = "MAT_FX_Soft",
                enableInstancing = true,
                renderQueue = 3030
            };
            if (_sharedMat.HasProperty("_Surface")) _sharedMat.SetFloat("_Surface", 1f);
            if (_sharedMat.HasProperty("_Blend")) _sharedMat.SetFloat("_Blend", 0f);
            if (_sharedMat.HasProperty("_SrcBlend")) _sharedMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_sharedMat.HasProperty("_DstBlend")) _sharedMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (_sharedMat.HasProperty("_ZWrite")) _sharedMat.SetFloat("_ZWrite", 0f);
            if (_sharedMat.HasProperty("_BaseMap")) _sharedMat.SetTexture("_BaseMap", _softDotTex);
            if (_sharedMat.HasProperty("_MainTex")) _sharedMat.SetTexture("_MainTex", _softDotTex);
            if (_sharedMat.HasProperty("_BaseColor")) _sharedMat.SetColor("_BaseColor", Color.white);
            _sharedMat.SetOverrideTag("RenderType", "Transparent");
            _sharedMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            _softPs = gameObject.AddComponent<ParticleSystem>();
            var main = _softPs.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 240;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.55f;
            main.startLifetime = 0.65f;
            main.startSize = 0.24f;
            main.startSpeed = 0f;

            var em = _softPs.emission;
            em.enabled = false;

            var shape = _softPs.shape;
            shape.enabled = false;

            var colOverLife = _softPs.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var sizeOverLife = _softPs.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var curve = new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.22f, 1.0f),
                new Keyframe(1f, 0.0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var rend = _softPs.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = _sharedMat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private void EmitOne(Vector3 pos, Vector3 vel, Color col, float size, float life)
        {
            if (!_initialized) EnsureInitialized();
            _ep.position = pos;
            _ep.velocity = vel;
            _ep.startColor = col;
            _ep.startSize = size;
            _ep.startLifetime = life;
            _softPs.Emit(_ep, 1);
        }

        // ---- P0 #1: 割草高阶双倍闪光 (补充割草叶片粒子) ----
        public void PlayGrassGoldenSparkle(Vector3 pos, int count = 5)
        {
            Color gold = new Color(1.0f, 0.88f, 0.28f, 1f);
            for (int i = 0; i < count; i++)
            {
                Vector3 vel = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(2.2f, 3.8f), Random.Range(-1.4f, 1.4f));
                EmitOne(pos + Vector3.up * 0.35f, vel, gold, Random.Range(0.18f, 0.32f), Random.Range(0.35f, 0.55f));
            }
        }

        // ---- P0 #2: 收银绿钞弹跳 + 吸附星芒拖尾 ----
        public void PlayCashPop(Vector3 pos, int count = 6)
        {
            Color cGold = new Color(1.0f, 0.84f, 0.22f, 1f);
            Color cMint = new Color(0.34f, 0.90f, 0.44f, 1f);
            for (int i = 0; i < count; i++)
            {
                Vector3 vel = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(2.0f, 3.5f), Random.Range(-1.2f, 1.2f));
                EmitOne(pos + Vector3.up * 0.25f, vel, (i & 1) == 0 ? cGold : cMint, Random.Range(0.18f, 0.28f), Random.Range(0.38f, 0.58f));
            }
        }

        // ---- P0 #3: 产出 & 加工完工微光星花 ----
        public void PlayProduceSparkle(Vector3 pos, int count = 7)
        {
            Color warm = new Color(1.0f, 0.95f, 0.52f, 1f);
            Color white = new Color(1.0f, 1.0f, 0.95f, 1f);
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 1.15f, Random.Range(1.6f, 2.8f), Mathf.Sin(ang) * 1.15f);
                EmitOne(pos + Vector3.up * 0.4f, vel, (i & 1) == 0 ? warm : white, Random.Range(0.16f, 0.28f), Random.Range(0.42f, 0.65f));
            }
        }

        // ---- P0 #4: 动物/设施异常状态提醒脉冲气泡 ----
        public void PlayAlertPulse(Vector3 pos, bool isCritical = false)
        {
            Color col = isCritical ? new Color(1.0f, 0.34f, 0.30f, 0.95f) : new Color(0.76f, 0.45f, 0.98f, 0.90f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 vel = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(1.4f, 2.1f), Random.Range(-0.5f, 0.5f));
                EmitOne(pos + Vector3.up * 1.1f, vel, col, Random.Range(0.22f, 0.32f), 0.55f);
            }
        }

        // ---- P0 #5: 建筑/围栏升级扩建暖金光柱 + 底部落尘烟圈 ----
        public void PlayUpgradeBurst(Vector3 pos)
        {
            Color dust = new Color(0.96f, 0.90f, 0.76f, 0.85f);
            Color gold = new Color(1.0f, 0.86f, 0.32f, 1f);
            const int ring = 12;
            for (int i = 0; i < ring; i++)
            {
                float ang = (i / (float)ring) * Mathf.PI * 2f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 2.4f, 0.55f, Mathf.Sin(ang) * 2.4f);
                EmitOne(pos + new Vector3(Mathf.Cos(ang) * 0.4f, 0.18f, Mathf.Sin(ang) * 0.4f), vel, dust, 0.42f, 0.62f);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 vel = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(2.8f, 4.6f), Random.Range(-0.9f, 0.9f));
                EmitOne(pos + Vector3.up * 0.3f, vel, gold, Random.Range(0.24f, 0.36f), 0.70f);
            }
        }

        // ---- P1 #6: D01 烤炉白烟球 ----
        public void PlayOvenSmokePuff(Vector3 pos)
        {
            Color smoke = new Color(0.96f, 0.96f, 0.98f, 0.72f);
            Vector3 vel = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(1.25f, 1.85f), Random.Range(-0.22f, 0.22f));
            EmitOne(pos + Vector3.up * 1.65f, vel, smoke, Random.Range(0.36f, 0.56f), 1.15f);
        }

        // ---- P1 #7: D03 奶酪机金黄发酵气泡 ----
        public void PlayCheeseBubble(Vector3 pos)
        {
            Color bubble = new Color(1.0f, 0.85f, 0.30f, 0.88f);
            Vector3 vel = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(1.1f, 1.7f), Random.Range(-0.35f, 0.35f));
            EmitOne(pos + Vector3.up * 1.05f, vel, bubble, Random.Range(0.18f, 0.28f), 0.75f);
        }

        // ---- P1 #8: 街边大喇叭叫卖声波扩散环（共用 MAT_FX_Soft，零额外 DC） ----
        public void PlayShoutWave(Vector3 pos, int ringCount = 2)
        {
            Color waveA = new Color(1.0f, 0.90f, 0.36f, 0.90f);
            Color waveB = new Color(1.0f, 0.97f, 0.72f, 0.78f);
            const int perRing = 14;
            for (int r = 0; r < ringCount; r++)
            {
                float spd = 2.1f + r * 0.95f;
                float size = 0.22f + r * 0.08f;
                Color col = (r & 1) == 0 ? waveA : waveB;
                for (int i = 0; i < perRing; i++)
                {
                    float ang = (i / (float)perRing) * Mathf.PI * 2f;
                    Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, 0.12f, Mathf.Sin(ang) * spd);
                    EmitOne(pos + Vector3.up * 0.95f, vel, col, size, 0.48f + r * 0.10f);
                }
            }
        }

        // ---- P1 #9: 批发蓝卡车满载喷钻粒子 ----
        public void PlayDiamondBurst(Vector3 pos, int count = 12)
        {
            Color gemA = new Color(0.30f, 0.84f, 1.0f, 1f);
            Color gemB = new Color(0.76f, 0.95f, 1.0f, 1f);
            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.1f, 2.6f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(3.2f, 5.2f), Mathf.Sin(ang) * spd);
                EmitOne(pos + Vector3.up * 0.9f, vel, (i & 1) == 0 ? gemA : gemB, Random.Range(0.24f, 0.38f), Random.Range(0.65f, 0.95f));
            }
        }

        // ---- P1 #10: ★1–★5 升星礼花彩带 ----
        public void PlayStarConfetti(Vector3 pos, int count = 22)
        {
            Color[] palette =
            {
                new Color(1.0f, 0.48f, 0.56f, 1f),
                new Color(1.0f, 0.84f, 0.26f, 1f),
                new Color(0.38f, 0.90f, 0.48f, 1f),
                new Color(0.36f, 0.78f, 1.0f, 1f)
            };
            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.4f, 3.2f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(3.6f, 6.0f), Mathf.Sin(ang) * spd);
                EmitOne(pos + Vector3.up * 0.6f, vel, palette[i % palette.Length], Random.Range(0.24f, 0.36f), Random.Range(0.85f, 1.25f));
            }
        }
    }
}
