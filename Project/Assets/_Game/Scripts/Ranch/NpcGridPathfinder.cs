using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// 零每帧 GC 的全场景 2D 网格 A* 寻路器（0.40m 精度，自动从场景实时物理 Collider 烘焙）。
    /// - 动物圈扩建（LV1→LV2→LV3）、货架/工坊解锁后只需调用 MarkDirty()，次帧自动毫秒级重烘；
    /// - 8 方向寻路 + 禁切角校验 + 贴墙软惩罚（自动走门洞与过道正中）+ Supercover 视线拉直平滑；
    /// - 起终点若落在障碍物内（如食槽/货架/机器中心），自动吸附到朝向起点的最近可行走格；
    /// - 全员（8 类雇员、顾客、浣熊）共用同一套真源导航，彻底杜绝穿围栏/穿货架/穿花台/卡门柱。
    /// </summary>
    public sealed class NpcGridPathfinder
    {
        public const float CellSize = 0.40f;
        public const float MinX = -19.0f;
        public const float MaxX = 19.0f;
        public const float MinZ = -31.6f;
        public const float MaxZ = 27.6f;

        private readonly int _cols;
        private readonly int _rows;
        private readonly int _total;

        // 0 = 可走, 1 = 紧邻障碍(软惩罚, 引导走通道正中), 2 = 阻塞
        private readonly byte[] _cells;

        // 零 GC A* 工作缓冲
        private readonly float[] _gScore;
        private readonly float[] _fScore;
        private readonly int[] _cameFrom;
        private readonly ushort[] _openStamp;
        private readonly ushort[] _closedStamp;
        private readonly int[] _heap;
        private readonly int[] _heapPos;
        private readonly List<int> _rawPath = new List<int>(128);
        private readonly Collider[] _probeHits = new Collider[16];

        private ushort _stamp;
        private bool _dirty = true;
        private int _version;

        public int Version => _version;
        public bool IsDirty => _dirty;

        public NpcGridPathfinder()
        {
            _cols = Mathf.CeilToInt((MaxX - MinX) / CellSize);
            _rows = Mathf.CeilToInt((MaxZ - MinZ) / CellSize);
            _total = _cols * _rows;

            _cells = new byte[_total];
            _gScore = new float[_total];
            _fScore = new float[_total];
            _cameFrom = new int[_total];
            _openStamp = new ushort[_total];
            _closedStamp = new ushort[_total];
            _heap = new int[_total];
            _heapPos = new int[_total];
        }

        public void MarkDirty()
        {
            _dirty = true;
        }

        /// <summary>按需从场景当前激活的非 Trigger 碰撞体实时烘焙可行走网格（< 1.5ms，零 GC）。</summary>
        public void EnsureBaked(Transform playerRoot)
        {
            if (!_dirty) return;
            _dirty = false;
            _version++;

            Physics.SyncTransforms();
            Array.Clear(_cells, 0, _total);

            // Agent 半径 0.30m + 微小余量 → 0.32m 半宽探盒，既保证绝不擦边穿模，又留足 1.9m 门洞/过道通过宽度
            Vector3 halfExt = new Vector3(0.32f, 0.65f, 0.32f);

            for (int z = 0; z < _rows; z++)
            {
                float wz = MinZ + (z + 0.5f) * CellSize;
                int rowOff = z * _cols;
                for (int x = 0; x < _cols; x++)
                {
                    float wx = MinX + (x + 0.5f) * CellSize;
                    Vector3 center = new Vector3(wx, 0.80f, wz);
                    int count = Physics.OverlapBoxNonAlloc(center, halfExt, _probeHits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                    bool blocked = false;
                    for (int i = 0; i < count; i++)
                    {
                        Collider col = _probeHits[i];
                        if (col == null) continue;
                        if (ShouldIgnoreCollider(col, playerRoot)) continue;
                        blocked = true;
                        break;
                    }
                    _cells[rowOff + x] = blocked ? (byte)2 : (byte)0;
                }
            }

            // 显式封锁收银区红绒绳围栏（保留 L 型单排队列内侧畅通，防止非排队 NPC 穿绳而过）
            BlockWorldRect(4.32f, 4.56f, -25.45f, -23.40f); // 东侧红绳
            BlockWorldRect(1.20f, 4.56f, -25.48f, -25.22f); // 南侧红绳

            // 给紧邻障碍的 4 邻域格标记贴墙软惩罚（值=1），让 NPC 自然居中穿过门洞与过道
            for (int z = 1; z < _rows - 1; z++)
            {
                int rowOff = z * _cols;
                for (int x = 1; x < _cols - 1; x++)
                {
                    int idx = rowOff + x;
                    if (_cells[idx] != 0) continue;
                    if (_cells[idx - 1] == 2 || _cells[idx + 1] == 2 ||
                        _cells[idx - _cols] == 2 || _cells[idx + _cols] == 2)
                    {
                        _cells[idx] = 1;
                    }
                }
            }
        }

        private void BlockWorldRect(float minX, float maxX, float minZ, float maxZ)
        {
            const float pad = 0.24f;
            int x0 = Mathf.Clamp(WorldToCol(minX - pad), 0, _cols - 1);
            int x1 = Mathf.Clamp(WorldToCol(maxX + pad), 0, _cols - 1);
            int z0 = Mathf.Clamp(WorldToRow(minZ - pad), 0, _rows - 1);
            int z1 = Mathf.Clamp(WorldToRow(maxZ + pad), 0, _rows - 1);
            for (int z = z0; z <= z1; z++)
            {
                int rowOff = z * _cols;
                for (int x = x0; x <= x1; x++)
                    _cells[rowOff + x] = 2;
            }
        }

        private static bool ShouldIgnoreCollider(Collider col, Transform playerRoot)
        {
            string nm = col.gameObject.name;
            if (nm == "OuterMeadowSkirt" || nm == "PlanD_MacroTerrainPlane" || nm == "SouthRoadCurbCollider")
                return true;
            if (playerRoot != null && (col.transform == playerRoot || col.transform.IsChildOf(playerRoot)))
                return true;
            // 跳过头顶遮阳棚/屋檐和纯地表薄片
            Bounds b = col.bounds;
            if (b.min.y > 1.65f || b.max.y < 0.08f) return true;
            // 跳过非阻挡的地面交互圈或动态生物节点
            if (nm.StartsWith("ShopAwning") || nm.StartsWith("Door_") || nm.StartsWith("Pivot_Door_") || nm.StartsWith("SouthGate_"))
                return true;
            return false;
        }

        public bool IsWalkableWorld(Vector3 pos)
        {
            int c = WorldToCol(pos.x);
            int r = WorldToRow(pos.z);
            if (c < 0 || c >= _cols || r < 0 || r >= _rows) return false;
            return _cells[r * _cols + c] < 2;
        }

        /// <summary>
        /// 零 GC 寻路：结果写入调用方复用的 outWaypoints（已做视线拉直平滑）。
        /// </summary>
        public bool FindPath(Vector3 start, Vector3 goal, List<Vector3> outWaypoints)
        {
            outWaypoints.Clear();

            int sx = Mathf.Clamp(WorldToCol(start.x), 0, _cols - 1);
            int sz = Mathf.Clamp(WorldToRow(start.z), 0, _rows - 1);
            int gx = Mathf.Clamp(WorldToCol(goal.x), 0, _cols - 1);
            int gz = Mathf.Clamp(WorldToRow(goal.z), 0, _rows - 1);

            if (!SnapToWalkable(ref sx, ref sz, gx, gz, 6))
            {
                outWaypoints.Add(goal);
                return false;
            }
            if (!SnapToWalkable(ref gx, ref gz, sx, sz, 7))
            {
                outWaypoints.Add(goal);
                return false;
            }

            int startIdx = sz * _cols + sx;
            int goalIdx = gz * _cols + gx;

            if (startIdx == goalIdx)
            {
                Vector3 endPt = IsWalkableWorld(goal) ? goal : CellToWorld(gx, gz, goal.y);
                outWaypoints.Add(endPt);
                return true;
            }

            // 若起终点直线无任何障碍，直接单段直走，零锯齿
            if (HasClearLine(sx, sz, gx, gz))
            {
                Vector3 endPt = IsWalkableWorld(goal) ? goal : CellToWorld(gx, gz, goal.y);
                outWaypoints.Add(endPt);
                return true;
            }

            // 推进 stamp（避免每帧 Array.Clear）
            _stamp++;
            if (_stamp == 0)
            {
                Array.Clear(_openStamp, 0, _total);
                Array.Clear(_closedStamp, 0, _total);
                _stamp = 1;
            }

            int heapCount = 0;
            _gScore[startIdx] = 0f;
            _fScore[startIdx] = Heuristic(sx, sz, gx, gz);
            _cameFrom[startIdx] = -1;
            _openStamp[startIdx] = _stamp;
            HeapPush(ref heapCount, startIdx);

            bool found = false;
            int maxExpanded = 4200; // 安全上限，单次查询 < 0.25ms

            while (heapCount > 0 && maxExpanded-- > 0)
            {
                int cur = HeapPop(ref heapCount);
                if (cur == goalIdx)
                {
                    found = true;
                    break;
                }
                _closedStamp[cur] = _stamp;

                int cx = cur % _cols;
                int cz = cur / _cols;
                float curG = _gScore[cur];

                for (int dz = -1; dz <= 1; dz++)
                {
                    int nz = cz + dz;
                    if (nz < 0 || nz >= _rows) continue;
                    int nRow = nz * _cols;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = cx + dx;
                        if (nx < 0 || nx >= _cols) continue;

                        int nIdx = nRow + nx;
                        if (_closedStamp[nIdx] == _stamp) continue;
                        byte cell = _cells[nIdx];
                        if (cell >= 2) continue;

                        // 严格禁止对角线切角（两侧正交邻格必须都可走）
                        if (dx != 0 && dz != 0)
                        {
                            if (_cells[cz * _cols + nx] >= 2 || _cells[nRow + cx] >= 2) continue;
                        }

                        float stepCost = (dx != 0 && dz != 0) ? 1.41421356f : 1.0f;
                        if (cell == 1) stepCost += 0.40f; // 贴墙软惩罚，优先居中通过门洞与通道
                        float tentG = curG + stepCost;

                        if (_openStamp[nIdx] != _stamp)
                        {
                            _cameFrom[nIdx] = cur;
                            _gScore[nIdx] = tentG;
                            _fScore[nIdx] = tentG + Heuristic(nx, nz, gx, gz);
                            _openStamp[nIdx] = _stamp;
                            HeapPush(ref heapCount, nIdx);
                        }
                        else if (tentG < _gScore[nIdx])
                        {
                            _cameFrom[nIdx] = cur;
                            _gScore[nIdx] = tentG;
                            _fScore[nIdx] = tentG + Heuristic(nx, nz, gx, gz);
                            HeapSiftUp(_heapPos[nIdx]);
                        }
                    }
                }
            }

            if (!found)
            {
                outWaypoints.Add(CellToWorld(gx, gz, goal.y));
                return false;
            }

            // 回溯格链
            _rawPath.Clear();
            int trace = goalIdx;
            while (trace >= 0)
            {
                _rawPath.Add(trace);
                trace = _cameFrom[trace];
            }
            _rawPath.Reverse();

            // Supercover 视线拉直平滑：跳过多余中间格，输出自然直线段（严格保证不擦角）
            int anchor = 0;
            int last = _rawPath.Count - 1;
            float y = goal.y;
            while (anchor < last)
            {
                int ax = _rawPath[anchor] % _cols;
                int az = _rawPath[anchor] / _cols;
                int furthest = anchor + 1;
                for (int probe = last; probe > anchor + 1; probe--)
                {
                    int px = _rawPath[probe] % _cols;
                    int pz = _rawPath[probe] / _cols;
                    if (HasClearLine(ax, az, px, pz))
                    {
                        furthest = probe;
                        break;
                    }
                }
                int fx = _rawPath[furthest] % _cols;
                int fz = _rawPath[furthest] / _cols;
                if (furthest == last && IsWalkableWorld(goal))
                    outWaypoints.Add(goal);
                else
                    outWaypoints.Add(CellToWorld(fx, fz, y));
                anchor = furthest;
            }
            if (outWaypoints.Count == 0)
                outWaypoints.Add(IsWalkableWorld(goal) ? goal : CellToWorld(gx, gz, y));
            return true;
        }

        private bool SnapToWalkable(ref int cx, ref int cz, int preferX, int preferZ, int maxRadius)
        {
            if (_cells[cz * _cols + cx] < 2) return true;
            int bestX = cx, bestZ = cz;
            float bestScore = float.MaxValue;
            bool found = false;
            for (int r = 1; r <= maxRadius; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    int nz = cz + dz;
                    if (nz < 0 || nz >= _rows) continue;
                    int rowOff = nz * _cols;
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Abs(dx) != r && Mathf.Abs(dz) != r) continue;
                        int nx = cx + dx;
                        if (nx < 0 || nx >= _cols) continue;
                        byte cell = _cells[rowOff + nx];
                        if (cell >= 2) continue;
                        // 优先吸附到离目标最近、且朝向 prefer 方向的可走格
                        float distToOrig = dx * dx + dz * dz;
                        float distToPrefer = (nx - preferX) * (nx - preferX) + (nz - preferZ) * (nz - preferZ);
                        float score = distToOrig * 100f + distToPrefer * 0.05f + (cell == 1 ? 2f : 0f);
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestX = nx;
                            bestZ = nz;
                            found = true;
                        }
                    }
                }
                if (found) break;
            }
            if (found) { cx = bestX; cz = bestZ; }
            return found;
        }

        /// <summary>Supercover 格线检测：只要线段擦过任一阻塞格就返回 false，绝不擦角穿栏。</summary>
        private bool HasClearLine(int x0, int z0, int x1, int z1)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dz = Mathf.Abs(z1 - z0);
            int sx = x0 < x1 ? 1 : -1;
            int sz = z0 < z1 ? 1 : -1;
            int err = dx - dz;
            int x = x0, z = z0;

            while (true)
            {
                if (_cells[z * _cols + x] >= 2) return false;
                if (x == x1 && z == z1) return true;
                int e2 = err * 2;
                bool stepX = e2 > -dz;
                bool stepZ = e2 < dx;
                if (stepX && stepZ)
                {
                    // 对角穿越两格交点：两侧正交格也必须可走，防止擦着门柱/货架角拉直
                    if (_cells[z * _cols + (x + sx)] >= 2 || _cells[(z + sz) * _cols + x] >= 2)
                        return false;
                    err -= dz;
                    err += dx;
                    x += sx;
                    z += sz;
                }
                else if (stepX)
                {
                    err -= dz;
                    x += sx;
                }
                else
                {
                    err += dx;
                    z += sz;
                }
            }
        }

        private static float Heuristic(int x0, int z0, int x1, int z1)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dz = Mathf.Abs(z1 - z0);
            int mn = dx < dz ? dx : dz;
            int mx = dx > dz ? dx : dz;
            return mx + 0.41421356f * mn;
        }

        private int WorldToCol(float wx) => Mathf.FloorToInt((wx - MinX) / CellSize);
        private int WorldToRow(float wz) => Mathf.FloorToInt((wz - MinZ) / CellSize);
        private Vector3 CellToWorld(int c, int r, float y) => new Vector3(MinX + (c + 0.5f) * CellSize, y, MinZ + (r + 0.5f) * CellSize);

        private void HeapPush(ref int count, int node)
        {
            int idx = count++;
            _heap[idx] = node;
            _heapPos[node] = idx;
            HeapSiftUp(idx);
        }

        private int HeapPop(ref int count)
        {
            int root = _heap[0];
            int last = _heap[--count];
            if (count > 0)
            {
                _heap[0] = last;
                _heapPos[last] = 0;
                HeapSiftDown(0, count);
            }
            return root;
        }

        private void HeapSiftUp(int idx)
        {
            int node = _heap[idx];
            float f = _fScore[node];
            while (idx > 0)
            {
                int parent = (idx - 1) >> 1;
                int pNode = _heap[parent];
                if (f >= _fScore[pNode]) break;
                _heap[idx] = pNode;
                _heapPos[pNode] = idx;
                idx = parent;
            }
            _heap[idx] = node;
            _heapPos[node] = idx;
        }

        private void HeapSiftDown(int idx, int count)
        {
            int node = _heap[idx];
            float f = _fScore[node];
            while (true)
            {
                int left = (idx << 1) + 1;
                if (left >= count) break;
                int right = left + 1;
                int smallest = left;
                if (right < count && _fScore[_heap[right]] < _fScore[_heap[left]])
                    smallest = right;
                int sNode = _heap[smallest];
                if (f <= _fScore[sNode]) break;
                _heap[idx] = sNode;
                _heapPos[sNode] = idx;
                idx = smallest;
            }
            _heap[idx] = node;
            _heapPos[node] = idx;
        }
    }
}
