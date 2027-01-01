using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CozyMowRanch
{
    public enum InteractableCategory
    {
        GrassPatch = 0,
        GatherNode = 1,
        Npc = 2,
        Obstacle = 3,
        Prop = 4,
        CustomZone = 5
    }

    /// <summary>
    /// 通用可摆放交互物数据与轻量运行组件（支持石头/矿石/树木/采集点/NPC/装饰与交互区）。
    /// 运行期 Update 保持 0 B GC Alloc，无 GetComponent / LINQ / 高频字符串拼接。
    /// </summary>
    public class PlacedInteractable : MonoBehaviour
    {
        [Header("Catalog Metadata")]
        public InteractableCategory category = InteractableCategory.Prop;
        public string templateId = "";
        public string displayName = "";
        [Tooltip("留空表示进入场景立即解锁交互；填写如 plot_quarry_clay 则随地块解锁")]
        public string requiredPlotId = "";
        public string prefabAssetPath = "";

        [Header("Gather Node Settings (category == GatherNode)")]
        public RanchV10Resource resource = RanchV10Resource.Stone;
        public RanchV10Tool toolType = RanchV10Tool.Pick;
        public int toolMinLv = 1;
        public int yieldPerAction = 2;
        public float regrowSeconds = 25f;
        public float interactRadius = 1.85f;

        [Header("NPC Settings (category == Npc)")]
        public string npcRole = "Shopper";
        public string npcDialogue = "你好呀，欢迎来到暖阳牧场！";
        public float npcRoamRadius = 0f;
        public float npcRoamSpeed = 1.15f;
        public float npcTalkRadius = 2.4f;
        public bool npcFacePlayer = true;
        public float npcTalkCooldown = 8f;

        // Cached runtime state (0 GC in Update)
        private RanchGameManager _gm;
        private Vector3 _homePos;
        private Vector3 _roamTarget;
        private float _roamWaitTimer;
        private float _talkCooldownTimer;
        private float _bobPhase;
        private Animator _animator;
        private bool _hasIsMovingParam;
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

        private void Awake()
        {
            _homePos = transform.position;
            _roamTarget = _homePos;
            _bobPhase = (transform.position.x * 0.73f + transform.position.z * 1.17f);
            if (category == InteractableCategory.Npc)
            {
                _animator = GetComponentInChildren<Animator>(true);
                if (_animator != null && _animator.runtimeAnimatorController != null)
                {
                    var ps = _animator.parameters;
                    for (int i = 0; i < ps.Length; i++)
                    {
                        if (ps[i].nameHash == IsMovingHash)
                        {
                            _hasIsMovingParam = true;
                            break;
                        }
                    }
                }
            }
        }

        private void Start()
        {
            if (category == InteractableCategory.Npc)
            {
                _gm = FindObjectOfType<RanchGameManager>();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || category != InteractableCategory.Npc) return;

            float dt = Time.deltaTime;
            if (_talkCooldownTimer > 0f) _talkCooldownTimer -= dt;

            bool moving = false;
            Vector3 pos = transform.position;

            // Optional roaming within roam radius around placed home position
            if (npcRoamRadius > 0.2f)
            {
                float dx = _roamTarget.x - pos.x;
                float dz = _roamTarget.z - pos.z;
                float distSq = dx * dx + dz * dz;
                if (distSq > 0.04f)
                {
                    float dist = Mathf.Sqrt(distSq);
                    float step = Mathf.Min(dist, npcRoamSpeed * dt);
                    pos.x += (dx / dist) * step;
                    pos.z += (dz / dist) * step;
                    transform.position = pos;

                    float targetYaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    Quaternion targetRot = Quaternion.Euler(0f, targetYaw, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(dt * 6f));
                    moving = true;
                }
                else
                {
                    _roamWaitTimer -= dt;
                    if (_roamWaitTimer <= 0f)
                    {
                        _roamWaitTimer = UnityEngine.Random.Range(1.8f, 4.2f);
                        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        float rad = UnityEngine.Random.Range(0.25f, npcRoamRadius);
                        _roamTarget = new Vector3(
                            _homePos.x + Mathf.Cos(ang) * rad,
                            _homePos.y,
                            _homePos.z + Mathf.Sin(ang) * rad);
                    }
                }
            }

            if (_hasIsMovingParam && _animator != null)
            {
                _animator.SetBool(IsMovingHash, moving);
            }

            // Player proximity interaction (face player + dialogue bubble/toast)
            if (_gm == null) return;
            Vector3 playerPos = _gm.PlayerPos;
            float pdx = playerPos.x - pos.x;
            float pdz = playerPos.z - pos.z;
            float pDistSq = pdx * pdx + pdz * pdz;
            float talkRad = Mathf.Max(0.8f, npcTalkRadius);

            if (pDistSq <= talkRad * talkRad)
            {
                if (npcFacePlayer && !moving && pDistSq > 0.01f)
                {
                    float yaw = Mathf.Atan2(pdx, pdz) * Mathf.Rad2Deg;
                    Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, q, Mathf.Clamp01(dt * 7f));
                }

                if (_talkCooldownTimer <= 0f && !string.IsNullOrEmpty(npcDialogue))
                {
                    _talkCooldownTimer = Mathf.Max(2f, npcTalkCooldown);
                    _gm.AddPopup(pos + Vector3.up * 2.0f, npcDialogue, new Color(1f, 0.96f, 0.72f));
                }
            }
            else if (!moving && _animator == null)
            {
                // Subtle alive idle breathing bob for static/unrigged NPCs
                _bobPhase += dt * 2.2f;
                transform.position = new Vector3(pos.x, _homePos.y + Mathf.Sin(_bobPhase) * 0.025f, pos.z);
            }
        }

        [Serializable]
        public sealed class PlacementRecord
        {
            public string templateId;
            public string displayName;
            public int category;
            public string prefabAssetPath;
            public string requiredPlotId;
            public float posX, posY, posZ;
            public float rotY;
            public float scaleX = 1f, scaleY = 1f, scaleZ = 1f;

            // Gather
            public int resource;
            public int toolType;
            public int toolMinLv = 1;
            public int yieldPerAction = 2;
            public float regrowSeconds = 25f;
            public float interactRadius = 1.85f;

            // NPC
            public string npcRole;
            public string npcDialogue;
            public float npcRoamRadius;
            public float npcTalkRadius = 2.4f;
            public bool npcFacePlayer = true;

            // GrassPatch
            public bool isGrassPatch;
            public float grassSizeX = 4f;
            public float grassSizeZ = 4f;
            public float grassPitch = 0.52f;
            public int grassCropGroup;
            public float grassMaxHp = 10f;
            public float grassRegrowSeconds = 25f;
            public float grassTuftScale = 0.94f;
            public float grassHeightRatio = 0.72f;
        }

        [Serializable]
        public sealed class PlacementLayoutData
        {
            public int version = 1;
            public string layoutName = "default";
            public PlacementRecord[] items = Array.Empty<PlacementRecord>();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Color col = GetCategoryColor(category);
            col.a = 0.35f;
            Handles.color = col;
            float r = category == InteractableCategory.Npc ? Mathf.Max(0.5f, npcTalkRadius)
                : category == InteractableCategory.GatherNode ? Mathf.Max(0.5f, interactRadius)
                : 0f;
            if (r > 0f)
            {
                Handles.DrawWireDisc(transform.position + Vector3.up * 0.06f, Vector3.up, r);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Color col = GetCategoryColor(category);
            col.a = 0.95f;
            Handles.color = col;

            if (category == InteractableCategory.Npc)
            {
                Handles.DrawWireDisc(transform.position + Vector3.up * 0.08f, Vector3.up, Mathf.Max(0.5f, npcTalkRadius));
                if (npcRoamRadius > 0.2f)
                {
                    Handles.color = new Color(0.38f, 0.85f, 1f, 0.8f);
                    Handles.DrawWireDisc(transform.position + Vector3.up * 0.05f, Vector3.up, npcRoamRadius);
                }
            }
            else if (category == InteractableCategory.GatherNode)
            {
                Handles.DrawWireDisc(transform.position + Vector3.up * 0.08f, Vector3.up, Mathf.Max(0.5f, interactRadius));
            }

            // Forward (+Z) arrow
            Vector3 start = transform.position + Vector3.up * 0.25f;
            Vector3 end = start + transform.forward * 0.95f;
            Handles.DrawLine(start, end);
            Handles.SphereHandleCap(0, end, Quaternion.identity, 0.12f, EventType.Repaint);

            string title = string.IsNullOrEmpty(displayName) ? gameObject.name : displayName;
            string extra = category == InteractableCategory.GatherNode
                ? $" [{resource} x{yieldPerAction}]"
                : category == InteractableCategory.Npc
                    ? $" [NPC:{npcRole}]"
                    : "";
            Handles.Label(transform.position + Vector3.up * 1.9f, title + extra);
        }

        private static Color GetCategoryColor(InteractableCategory cat)
        {
            switch (cat)
            {
                case InteractableCategory.GrassPatch: return new Color(0.35f, 0.92f, 0.38f);
                case InteractableCategory.GatherNode: return new Color(1.0f, 0.72f, 0.22f);
                case InteractableCategory.Npc: return new Color(0.34f, 0.80f, 1.0f);
                case InteractableCategory.Obstacle: return new Color(0.95f, 0.42f, 0.32f);
                case InteractableCategory.CustomZone: return new Color(0.95f, 0.92f, 0.35f);
                default: return new Color(0.82f, 0.82f, 0.88f);
            }
        }
#endif
    }
}
