#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Audits Meshy source models, normalized prefabs and the Stage1 scene.
    /// Automatic changes are restricted to direct model children of prefab roots.
    /// Source FBX rotation is always retained; facing uses Quaternion.Euler(0, yaw, 0) * sourceRotation.
    /// </summary>
    public sealed class MeshyAxisAuditWindow : EditorWindow
    {
        private const string Stage1ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private static readonly string[] ModelFolders =
        {
            "Assets/_Game/Art/Models",
            "Assets/Art/Models/Meshy_Hero"
        };
        private static readonly string[] PrefabFolders =
        {
            "Assets/_Game/Prefabs",
            "Assets/_Game/Art/Models/Meshy/Prefabs"
        };
        private static readonly Dictionary<string, float> KnownYaw = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
        {
            { "G04_Cow_BW", 180f }, { "04_Sheep_Shaved", 180f }, { "05_Sheep_WoolBall", 90f }, { "06_Chicken", 180f },
            { "B08_ThatchAwning", 180f }, { "B09_WaterTrough", 180f },
            { "A11_ConicalHaystack", 180f }, { "E03_ShopShell", 180f },
            { "F01_RideOnMower", 90f }, { "F02_CombineHarvester", 90f }, { "F06_GrassPickup", 180f },
            { "D01_BakeryOven", 180f }, { "D02_LoomMachine", 180f }, { "D03_CheeseMachine", 180f },
            { "E02_TractorBarn", 180f }, { "E04_ShopShelf", 180f }, { "E13_BlueGarage", 180f },
            { "G01_Hat_Cashier", 0f }, { "G01_Hat_Chicken", 0f }, { "G01_Hat_Cow", 0f },
            { "G01_Hat_Mechanic", 0f }, { "G01_Hat_Sheep", 0f }, { "A10_AppleTree", 0f }
        };

        private sealed class Row
        {
            public string scope;
            public string asset;
            public string node;
            public string before;
            public string after;
            public string status;
            public string action;
        }

        private readonly List<Row> _rows = new List<Row>();
        private Vector2 _scroll;
        private bool _applySafeFixes;

        [MenuItem("CozyMow/资产：Meshy 轴向巡检与修复", false, 31)]
        public static void Open()
        {
            GetWindow<MeshyAxisAuditWindow>("Meshy Axis Audit").Show();
        }

        public static void BatchAuditOnly()
        {
            Run(false);
        }

        public static void BatchAuditAndFix()
        {
            bool fix = true;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-meshyAuditOnly") fix = false;
            Run(fix);
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("扫描 Models、Prefabs 与 Stage1。仅自动修复 Prefab 的直接 Model 子节点；Humanoid、未知正面和场景根节点需人工复核。", MessageType.Info);
            _applySafeFixes = EditorGUILayout.ToggleLeft("应用安全修复（Pivot / 负缩放 / 已知 Yaw）", _applySafeFixes);
            if (GUILayout.Button("运行巡检")) Run(_applySafeFixes);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                EditorGUILayout.LabelField($"{row.status}  {row.scope}  {row.asset}", row.action);
            }
            EditorGUILayout.EndScrollView();
        }

        private static void Run(bool applySafeFixes)
        {
            var window = GetWindow<MeshyAxisAuditWindow>("Meshy Axis Audit");
            window._rows.Clear();
            window.AuditModels();
            window.AuditPrefabs(applySafeFixes);
            window.AuditStage1Scene();
            window.WriteReports(applySafeFixes);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            window.Repaint();
            Debug.Log($"[MeshyAxisAudit] Completed. Rows={window._rows.Count}, safeFixes={applySafeFixes}. Reports: Docs/Design/Meshy_Axis_Audit.md/.csv");
        }

        private void AuditModels()
        {
            foreach (string path in FindAssets("t:Model", ModelFolders))
            {
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) continue;
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                bool humanoid = importer != null && importer.animationType == ModelImporterAnimationType.Human;
                Transform[] transforms = model.GetComponentsInChildren<Transform>(true);
                bool compensated = false;
                bool nonUniform = false;
                bool negative = false;
                for (int i = 0; i < transforms.Length; i++)
                {
                    Transform t = transforms[i];
                    compensated |= Quaternion.Angle(t.localRotation, Quaternion.identity) > 0.01f;
                    nonUniform |= IsNonUniform(t.localScale);
                    negative |= HasNegative(t.localScale);
                }
                string id = Path.GetFileNameWithoutExtension(path);
                string facing = KnownYaw.ContainsKey(id)
                    ? $"configured +Z yaw={KnownYaw[id]:0}°; verify visually"
                    : "REVIEW: no authoritative front metadata";
                string status = humanoid || !KnownYaw.ContainsKey(id) ? "REVIEW" : "PASS";
                Add("Model", path, model.name,
                    $"sourceRotation={(compensated ? "retained" : "identity")}; scale={(negative ? "negative" : nonUniform ? "non-uniform" : "uniform/one")}",
                    "source unchanged", status,
                    $"{facing}; bakeAxisConversion={(importer != null && importer.bakeAxisConversion)}; humanoid={humanoid}");
            }
        }

        private void AuditPrefabs(bool applySafeFixes)
        {
            foreach (string path in FindAssets("t:Prefab", PrefabFolders))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                bool dirty = false;
                try
                {
                    Transform model = FindDirectModelChild(root.transform);
                    if (model == null)
                    {
                        Add("Prefab", path, root.name, "no direct model child", "unchanged", "REVIEW", "Skipped: no safe automatic repair target");
                        continue;
                    }

                    bool humanoid = IsHumanoid(model);
                    Quaternion beforeRotation = model.localRotation;
                    Vector3 beforePosition = model.localPosition;
                    Vector3 beforeScale = model.localScale;
                    Bounds beforeBounds = CalculateRendererBounds(root);
                    string before = Describe(root.transform, model, beforeBounds);

                    if (!humanoid && applySafeFixes)
                    {
                        if (HasNegative(model.localScale))
                        {
                            model.localScale = Abs(model.localScale);
                            dirty = true;
                        }

                        string sourcePath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(model.gameObject);
                        string id = Path.GetFileNameWithoutExtension(sourcePath);
                        if (string.IsNullOrEmpty(sourcePath)) id = InferModelId(root.name);
                        if (KnownYaw.TryGetValue(id, out float yaw))
                        {
                            GameObject source = string.IsNullOrEmpty(sourcePath) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                            Quaternion sourceRotation = source != null ? source.transform.localRotation : StripYaw(beforeRotation, yaw);
                            Quaternion target = Quaternion.Euler(0f, yaw, 0f) * sourceRotation;
                            if (Quaternion.Angle(beforeRotation, target) > 0.01f)
                            {
                                model.localRotation = target;
                                dirty = true;
                            }
                        }

                        // Bottom-center pivot: align renderer bounds to X/Z=0 and minimum Y=0.
                        if (TryGetBoundsOffset(root.transform, out Vector3 offset) && offset.sqrMagnitude > 0.000001f)
                        {
                            model.localPosition -= offset;
                            dirty = true;
                        }
                    }

                    if (dirty)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    }
                    Bounds afterBounds = CalculateRendererBounds(root);
                    bool unknownFacing = !HasKnownFacing(root.name, model);
                    string status = humanoid || unknownFacing || IsNonUniform(model.localScale) || Quaternion.Angle(root.transform.localRotation, Quaternion.identity) > 0.01f
                        ? "REVIEW" : dirty ? "FIXED" : "PASS";
                    Add("Prefab", path, model.name, before, Describe(root.transform, model, afterBounds), status,
                        dirty ? "Safe-fixed model child only" : humanoid ? "Humanoid: no automatic rotation" : unknownFacing ? "Facing requires visual review" : "No safe fix required");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private void AuditStage1Scene()
        {
            Scene scene = EditorSceneManager.OpenScene(Stage1ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    Transform[] nodes = roots[i].GetComponentsInChildren<Transform>(true);
                    for (int n = 0; n < nodes.Length; n++)
                    {
                        Transform t = nodes[n];
                        if (!IsMeshyNode(t)) continue;
                        string id = InferModelId(t.name);
                        bool known = KnownYaw.ContainsKey(id);
                        bool humanoid = IsHumanoid(t);
                        string status = humanoid || !known || HasNegative(t.localScale) ? "REVIEW" : "INFO";
                        Add("Scene", Stage1ScenePath, GetPath(t),
                            $"rotation={t.localRotation.eulerAngles:F2}; scale={t.localScale:F3}",
                            "scene unchanged", status,
                            humanoid ? "Humanoid: manual review" : known ? $"Expected scene/build yaw={KnownYaw[id]:0}°; verify source compensation multiplication" : "Unknown facing metadata; no shape-based guessing");
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Transform FindDirectModelChild(Transform root)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == "Model" || child.GetComponentsInChildren<Renderer>(true).Length > 0) return child;
            }
            return null;
        }

        private static bool IsMeshyNode(Transform t)
        {
            if (t.name.IndexOf("Meshy", StringComparison.OrdinalIgnoreCase) >= 0 || t.name == "MachineModel") return true;
            string source = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
            return source.StartsWith("Assets/_Game/Art/Models/", StringComparison.OrdinalIgnoreCase)
                || source.StartsWith("Assets/Art/Models/Meshy_Hero/", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsHumanoid(Component component)
        {
            Animator animator = component.GetComponentInChildren<Animator>(true);
            return animator != null && animator.avatar != null && animator.avatar.isHuman;
        }

        private static string InferModelId(string name)
        {
            foreach (KeyValuePair<string, float> pair in KnownYaw)
                if (name.IndexOf(pair.Key, StringComparison.OrdinalIgnoreCase) >= 0) return pair.Key;
            return string.Empty;
        }

        private static bool HasKnownFacing(string rootName, Transform model)
        {
            string source = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(model.gameObject);
            return KnownYaw.ContainsKey(InferModelId(rootName)) || KnownYaw.ContainsKey(InferModelId(source));
        }

        private static Quaternion StripYaw(Quaternion rotation, float yaw)
        {
            // Fallback only for already normalized generated prefabs without a linked source.
            return Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * rotation;
        }

        private static bool TryGetBoundsOffset(Transform root, out Vector3 offset)
        {
            offset = Vector3.zero;
            Bounds bounds;
            if (!TryCalculateRendererBounds(root.gameObject, out bounds)) return false;
            Vector3 bottomCenter = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            offset = root.InverseTransformPoint(bottomCenter) - root.InverseTransformPoint(root.position);
            offset = new Vector3(offset.x, offset.y, offset.z);
            return true;
        }

        private static Bounds CalculateRendererBounds(GameObject root)
        {
            return TryCalculateRendererBounds(root, out Bounds bounds) ? bounds : new Bounds(root.transform.position, Vector3.zero);
        }

        private static bool TryCalculateRendererBounds(GameObject root, out Bounds bounds)
        {
            bounds = new Bounds(root.transform.position, Vector3.zero);
            bool found = false;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || renderer.name.IndexOf("BlobShadow", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            return found;
        }

        private static string Describe(Transform root, Transform model, Bounds bounds)
        {
            Vector3 localBottom = root.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            return $"rootRot={root.localRotation.eulerAngles:F1}; modelRot={model.localRotation.eulerAngles:F1}; scale={model.localScale:F3}; bottomCenter={localBottom:F3}";
        }

        private static bool IsNonUniform(Vector3 scale)
        {
            return Mathf.Abs(scale.x - scale.y) > 0.0001f || Mathf.Abs(scale.x - scale.z) > 0.0001f || Mathf.Abs(scale.y - scale.z) > 0.0001f;
        }

        private static bool HasNegative(Vector3 scale) { return scale.x < 0f || scale.y < 0f || scale.z < 0f; }
        private static Vector3 Abs(Vector3 scale) { return new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)); }

        private static IEnumerable<string> FindAssets(string filter, string[] folders)
        {
            var paths = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < folders.Length; i++)
            {
                if (!Directory.Exists(folders[i])) continue;
                string[] guids = AssetDatabase.FindAssets(filter, new[] { folders[i] });
                for (int g = 0; g < guids.Length; g++) paths.Add(AssetDatabase.GUIDToAssetPath(guids[g]));
            }
            return paths;
        }

        private static string GetPath(Transform transform)
        {
            string path = transform.name;
            while (transform.parent != null) { transform = transform.parent; path = transform.name + "/" + path; }
            return path;
        }

        private void Add(string scope, string asset, string node, string before, string after, string status, string action)
        {
            _rows.Add(new Row { scope = scope, asset = asset, node = node, before = before, after = after, status = status, action = action });
        }

        private void WriteReports(bool fixesApplied)
        {
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design"));
            Directory.CreateDirectory(directory);
            var md = new StringBuilder();
            var csv = new StringBuilder();
            md.AppendLine("# Meshy 轴向自动巡检报告");
            md.AppendLine();
            md.AppendLine($"- 生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            md.AppendLine($"- 模式：{(fixesApplied ? "巡检并应用 Prefab 模型子节点安全修复" : "只读巡检")}");
            md.AppendLine("- 范围：`Assets/_Game/Art/Models/`、`Assets/_Game/Prefabs/`、`Assets/Art/Models/Meshy_Hero/`、Stage1 主场景。");
            md.AppendLine("- 规则：保留源 FBX 补偿旋转；正面使用 `Quaternion.Euler(0,yaw,0) * sourceRotation`；Bottom-Center Pivot；BlobShadow 不参与边界。非均匀缩放只报告，负缩放仅在模型子节点取正。Humanoid 与未知正面不自动旋转。");
            md.AppendLine("- 命名说明：本地 E03 为 ShopShell，鸡舍为 C05；本报告不重命名资产。正面仍须通过场景实机截图最终确认，REVIEW 不代表已验收。");
            md.AppendLine();
            md.AppendLine("| 状态 | 范围 | 资产 | 节点 | 修复前 | 修复后 | 处理 |");
            md.AppendLine("|---|---|---|---|---|---|---|");
            csv.AppendLine("Status,Scope,Asset,Node,Before,After,Action");
            for (int i = 0; i < _rows.Count; i++)
            {
                Row r = _rows[i];
                md.AppendLine($"| {r.status} | {r.scope} | {Md(r.asset)} | {Md(r.node)} | {Md(r.before)} | {Md(r.after)} | {Md(r.action)} |");
                csv.AppendLine(string.Join(",", Csv(r.status), Csv(r.scope), Csv(r.asset), Csv(r.node), Csv(r.before), Csv(r.after), Csv(r.action)));
            }
            File.WriteAllText(Path.Combine(directory, "Meshy_Axis_Audit.md"), md.ToString(), new UTF8Encoding(true));
            File.WriteAllText(Path.Combine(directory, "Meshy_Axis_Audit.csv"), csv.ToString(), new UTF8Encoding(true));
        }

        private static string Md(string value) { return (value ?? string.Empty).Replace("|", "\\|").Replace("\n", " "); }
        private static string Csv(string value) { return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\""; }
    }
}
#endif
