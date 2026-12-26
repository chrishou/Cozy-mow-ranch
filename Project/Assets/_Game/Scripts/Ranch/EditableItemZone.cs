using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CozyMowRanch
{
    /// <summary>
    /// Editor-visible and editable rounded-rectangle item interaction zone.
    /// Keep root Transform upright (rotation = (0, yawY, 0), localScale = (widthX, 1, depthZ))
    /// so you can freely drag, resize X/Z, and rotate Y directly in Scene View!
    /// Runtime automatically honors the live Transform for both visuals and hit detection.
    /// </summary>
    [ExecuteAlways]
    public class EditableItemZone : MonoBehaviour
    {
        public string zoneTag = "";
        public string displayLabel = "";
        public Color idleColor = new Color(1.0f, 1.0f, 1.0f, 0.92f);
        public Color activeColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        public float idleAlpha = 0.50f;
        public float activeAlpha = 1.00f;

        private const string VisualChildName = "ZoneVisualQuad";
        private static Material _sharedZoneMat;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int FillTintId = Shader.PropertyToID("_FillTint");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ShowProgressId = Shader.PropertyToID("_ShowProgress");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int AspectId = Shader.PropertyToID("_Aspect");

        private MeshRenderer _visualRenderer;
        private MaterialPropertyBlock _mpb;
        private Vector3 _lastScale;

        private static Material GetSharedMaterial()
        {
            if (_sharedZoneMat != null) return _sharedZoneMat;
            Shader sh = Shader.Find("CozyMow/URP/SquareZone") ?? Shader.Find("CozyMow/URP/InteractRing");
            if (sh == null) return null;
            _sharedZoneMat = new Material(sh)
            {
                name = "Mat_EditableSquareZone_Shared",
                enableInstancing = true,
                renderQueue = 3008,
                hideFlags = HideFlags.HideAndDontSave
            };
            return _sharedZoneMat;
        }

        private void OnEnable()
        {
            idleColor = new Color(1.0f, 1.0f, 1.0f, 0.92f);
            activeColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
            EnsureVisualChild();
            if (!Application.isPlaying)
                ApplyVisualState(false, 0f, false);
        }

        private void Update()
        {
            if (Application.isPlaying) return;
            EnsureVisualChild();
            Vector3 s = transform.localScale;
            if ((s - _lastScale).sqrMagnitude > 0.0001f)
            {
                _lastScale = s;
                ApplyVisualState(false, 0f, false);
            }
        }

        public void EnsureVisualChild()
        {
            Transform child = transform.Find(VisualChildName);
            if (child == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = VisualChildName;
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) Destroy(col);
                    else DestroyImmediate(col);
                }
                child = go.transform;
                child.SetParent(transform, false);
                child.localPosition = Vector3.zero;
                child.localRotation = Quaternion.Euler(90f, 0f, 0f);
                child.localScale = Vector3.one;
                go.hideFlags = HideFlags.NotEditable; // Click parent zone easily in Scene View!
            }
            if (_visualRenderer == null) _visualRenderer = child.GetComponent<MeshRenderer>();
            if (_visualRenderer != null)
            {
                Material mat = GetSharedMaterial();
                if (mat != null && _visualRenderer.sharedMaterial != mat)
                    _visualRenderer.sharedMaterial = mat;
                _visualRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _visualRenderer.receiveShadows = false;
            }
        }

        public void SetZoneVisible(bool visible)
        {
            EnsureVisualChild();
            if (_visualRenderer != null && _visualRenderer.enabled != visible)
                _visualRenderer.enabled = visible;
        }

        public void ApplyVisualState(bool inside, float progress01, bool showProg)
        {
            EnsureVisualChild();
            if (_visualRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            Vector3 s = transform.lossyScale;
            float sx = Mathf.Max(0.1f, Mathf.Abs(s.x));
            float sz = Mathf.Max(0.1f, Mathf.Abs(s.z));
            float aspect = sx / sz;
            Color border = inside ? activeColor : idleColor;
            _mpb.SetColor(BaseColorId, border);
            _mpb.SetColor(FillTintId, new Color(border.r, border.g, border.b, inside ? 0.16f : 0.08f));
            _mpb.SetFloat(ShowProgressId, showProg ? 1f : 0f);
            _mpb.SetFloat(ProgressId, Mathf.Clamp01(progress01));
            _mpb.SetFloat(AlphaId, inside ? activeAlpha : idleAlpha);
            _mpb.SetFloat(AspectId, aspect);
            _visualRenderer.SetPropertyBlock(_mpb);
            _lastScale = transform.localScale;
        }

        /// <summary>Oriented rectangle hit-test in the zone's live rotated/scaled Transform space.</summary>
        public bool ContainsWorldPoint(Vector3 worldPos, float extraMarginMeters = 0f)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            Vector3 s = transform.lossyScale;
            float sx = Mathf.Max(0.1f, Mathf.Abs(s.x));
            float sz = Mathf.Max(0.1f, Mathf.Abs(s.z));
            float halfX = 0.48f + (extraMarginMeters / sx);
            float halfZ = 0.48f + (extraMarginMeters / sz);
            return Mathf.Abs(local.x) <= halfX && Mathf.Abs(local.z) <= halfZ;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Color c = idleColor;
            c.a = 0.35f;
            Gizmos.color = c;
            Matrix4x4 prev = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(0.93f, 0.04f, 0.93f));
            Gizmos.matrix = prev;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.96f, 0.35f, 0.95f);
            Matrix4x4 prev = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(0.96f, 0.08f, 0.96f));
            // Direction indicator along local +Z
            Gizmos.DrawLine(Vector3.zero, new Vector3(0f, 0.08f, 0.55f));
            Gizmos.DrawSphere(new Vector3(0f, 0.08f, 0.55f), 0.04f);
            Gizmos.matrix = prev;

            string lbl = string.IsNullOrEmpty(displayLabel) ? zoneTag : $"{displayLabel} ({zoneTag})";
            if (!string.IsNullOrEmpty(lbl))
                Handles.Label(transform.position + Vector3.up * 0.45f, lbl);
        }
#endif
    }
}
