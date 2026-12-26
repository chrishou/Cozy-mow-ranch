using UnityEngine;
using UnityEngine.Rendering;

namespace CozyMowRanch
{
    /// <summary>
    /// Prebuilt transparent world ring + billboard bar for the existing street-shout radius.
    /// No Decal, TextMesh, per-frame allocation, or renderer.material access.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StreetShoutFeedback : MonoBehaviour
    {
        private const float GroundY = 0.08f;
        private const float FlashDuration = 0.22f;
        private const float BarWidth = 1.05f;
        private const float BarHeight = 0.14f;
        private const int RingSegments = 64;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int UseFillId = Shader.PropertyToID("_UseFill");
        private static readonly Color ActiveColor = new Color(0.22f, 0.96f, 0.52f, 0.72f);
        private static readonly Color ActiveBarColor = new Color(0.26f, 0.96f, 0.46f, 1.0f);
        private static readonly Color CooldownBarColor = new Color(1.00f, 0.68f, 0.20f, 1.0f);
        private static readonly Color BackgroundColor = new Color(0.12f, 0.10f, 0.09f, 0.80f);
        private static readonly Color FlashColor = new Color(1.00f, 0.95f, 0.48f, 0.92f);

        private RanchGameManager _game;
        private Camera _camera;
        private Material _material;
        private Mesh _ringMesh;
        private Mesh _quadMesh;
        private MaterialPropertyBlock _properties;
        private Transform _ring;
        private Transform _barRoot;
        private Transform _barFill;
        private MeshRenderer _ringRenderer;
        private MeshRenderer _barBackgroundRenderer;
        private MeshRenderer _barFillRenderer;
        private float _flashLeft;
        private bool _wasActive;

        private void Awake()
        {
            _properties = new MaterialPropertyBlock();
            Shader shader = Shader.Find("CozyMow/StreetShoutFeedback");
            if (shader == null) { enabled = false; return; }
            _material = new Material(shader) { name = "MAT_StreetShoutFeedback_Runtime", enableInstancing = true, renderQueue = 3020 };
            _ringMesh = BuildRingMesh();
            _quadMesh = BuildQuadMesh();
            _ring = CreateRenderer("StreetShoutRadiusRing", _ringMesh, out _ringRenderer);
            _barRoot = new GameObject("StreetShoutBillboard").transform;
            _barRoot.SetParent(transform, false);
            CreateBarPart("Background", _barRoot, out _barBackgroundRenderer);
            _barFill = CreateBarPart("Fill", _barRoot, out _barFillRenderer);
            _ring.gameObject.SetActive(false);
            _barRoot.gameObject.SetActive(false);
        }

        private void Start()
        {
            _game = RanchGameManager.Instance;
        }

        public void Configure(RanchGameManager game)
        {
            _game = game;
        }

        private void LateUpdate()
        {
            if (_game == null || _material == null) return;
            float dt = Time.deltaTime;
            bool active = _game.StreetShoutActiveLeft > 0f;
            if (_wasActive && !active) _flashLeft = FlashDuration;
            if (active) _flashLeft = 0f;
            else if (_flashLeft > 0f) _flashLeft = Mathf.Max(0f, _flashLeft - dt);
            _wasActive = active;

            int state = RanchGameplayRules.GetStreetShoutVisualState(
                _game.StreetShoutActiveLeft, _flashLeft, _game.StreetShoutCooldownLeft,
                _game.StreetShoutActiveDuration, _game.StreetShoutCooldownDuration, out float fill);

            bool showRing = state == 1 || state == 2;
            _ring.gameObject.SetActive(showRing);
            if (showRing)
            {
                Vector3 player = transform.position;
                _ring.position = new Vector3(player.x, GroundY, player.z);
                _ring.rotation = Quaternion.identity;
                float radius = _game.StreetShoutRadius;
                // 肉眼清晰可见的向外扩散喊话声波环（0.35 -> 1.0 -> 脉冲扩散）
                float waveT = state == 1
                    ? Mathf.Clamp01(1f - _game.StreetShoutActiveLeft / Mathf.Max(0.01f, _game.StreetShoutActiveDuration))
                    : 1f;
                float pulse = state == 1
                    ? Mathf.Lerp(0.38f, 1.05f, 1f - (1f - waveT) * (1f - waveT))
                    : (1f + (1f - _flashLeft / FlashDuration) * 0.12f);
                _ring.localScale = new Vector3(radius * pulse, 1f, radius * pulse);
                Color ringColor = state == 2 ? FlashColor : ActiveColor;
                ringColor.a *= state == 1 ? Mathf.Lerp(1.0f, 0.35f, waveT) : (_flashLeft / FlashDuration);
                _properties.SetColor(BaseColorId, ringColor);
                _properties.SetFloat(FillId, 1f);
                _properties.SetFloat(UseFillId, 0f);
                _ringRenderer.SetPropertyBlock(_properties);
            }

            bool showBar = state == 1 || state == 3;
            _barRoot.gameObject.SetActive(showBar);
            if (!showBar) return;
            if (_camera == null) _camera = Camera.main;
            Vector3 headPosition = transform.position + Vector3.up * 2.12f;
            _barRoot.position = headPosition;
            if (_camera != null)
                _barRoot.rotation = Quaternion.LookRotation(headPosition - _camera.transform.position, Vector3.up);

            _properties.SetColor(BaseColorId, BackgroundColor);
            _properties.SetFloat(FillId, 1f);
            _properties.SetFloat(UseFillId, 0f);
            _barBackgroundRenderer.SetPropertyBlock(_properties);

            float clampedFill = Mathf.Clamp01(fill);
            _barFill.localScale = new Vector3(BarWidth * Mathf.Max(0.0001f, clampedFill), BarHeight, 1f);
            Vector3 fillPosition = _barFill.localPosition;
            fillPosition.x = -BarWidth * 0.5f + BarWidth * clampedFill * 0.5f;
            fillPosition.y = 0f;
            fillPosition.z = -0.002f;
            _barFill.localPosition = fillPosition;
            _properties.SetColor(BaseColorId, state == 1 ? ActiveBarColor : CooldownBarColor);
            _properties.SetFloat(FillId, clampedFill);
            _properties.SetFloat(UseFillId, 1f);
            _barFillRenderer.SetPropertyBlock(_properties);
        }

        private Transform CreateRenderer(string name, Mesh mesh, out MeshRenderer renderer)
        {
            var go = new GameObject(name);
            Transform child = go.transform;
            child.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return child;
        }

        private Transform CreateBarPart(string name, Transform parent, out MeshRenderer renderer)
        {
            var go = new GameObject(name);
            Transform child = go.transform;
            child.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            child.localScale = new Vector3(BarWidth, BarHeight, 1f);
            return child;
        }

        private static Mesh BuildRingMesh()
        {
            var vertices = new Vector3[(RingSegments + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[RingSegments * 6];
            for (int i = 0; i <= RingSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / RingSegments;
                float x = Mathf.Cos(angle);
                float z = Mathf.Sin(angle);
                int v = i * 2;
                vertices[v] = new Vector3(x * 0.88f, 0f, z * 0.88f);
                vertices[v + 1] = new Vector3(x, 0f, z);
                uv[v] = new Vector2(0f, i / (float)RingSegments);
                uv[v + 1] = new Vector2(1f, i / (float)RingSegments);
                if (i == RingSegments) continue;
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v + 2;
            }
            var mesh = new Mesh { name = "StreetShoutRing_UnitRadius" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildQuadMesh()
        {
            var mesh = new Mesh { name = "StreetShoutBillboardQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (_ringMesh != null) Destroy(_ringMesh);
            if (_quadMesh != null) Destroy(_quadMesh);
            if (_material != null) Destroy(_material);
        }
    }
}
