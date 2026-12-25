using System.Collections.Generic;
using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 轻量级网格流场寻路：玩家所在格为源点做 Dijkstra，僵尸只需查表朝距离更低的邻格走。
    /// 60×60 的网格，每 0.2 秒左右重算一次，开销很小，也避免了引入额外插件。
    /// </summary>
    public class FlowField
    {
        public const float CellSize = 1f;
        public const int Width = 60;
        public const int Height = 60;
        public const float MinX = -30f;
        public const float MinZ = -30f;
        public const float MaxX = 30f;
        public const float MaxZ = 30f;
        public const float PlayableHalf = 28.4f;

        struct Obstacle
        {
            public Vector3 center;
            public Vector2 half;
            public Quaternion rotation;
        }

        struct HeapNode
        {
            public int index;
            public float distance;
        }

        readonly List<Obstacle> obstacles = new List<Obstacle>();
        readonly List<HeapNode> heap = new List<HeapNode>(2048);
        readonly float[] dist = new float[Width * Height];
        readonly bool[] blocked = new bool[Width * Height];
        readonly Vector2Int[] neighborCache = new Vector2Int[8];
        bool gridDirty = true;
        bool fieldValid;
        int sourceCell;
        float refreshTimer;
        Vector3 lastSource;

        public FlowField()
        {
            lastSource = new Vector3(9999f, 0f, 9999f);
        }

        public void AddObstacleBox(Vector3 center, Vector2 halfExtents, float yawDegrees)
        {
            obstacles.Add(new Obstacle
            {
                center = center,
                half = halfExtents,
                rotation = Quaternion.Euler(0f, yawDegrees, 0f)
            });
            gridDirty = true;
            fieldValid = false;
        }

        /// <summary>地图切换时清掉上一张地图的障碍；网格尺寸与寻路算法不变，下一次查询/更新自动重建。</summary>
        public void ClearObstacles()
        {
            obstacles.Clear();
            gridDirty = true;
            fieldValid = false;
            refreshTimer = 0f;
            lastSource = new Vector3(9999f, 0f, 9999f);
        }

        void RebuildBlockedGrid()
        {
            const float margin = 0.62f;
            for (int z = 0; z < Height; z++)
            {
                for (int x = 0; x < Width; x++)
                {
                    bool isBlocked = x == 0 || z == 0 || x == Width - 1 || z == Height - 1;
                    if (!isBlocked)
                    {
                        Vector3 c = CellCenter(x, z);
                        for (int i = 0; i < obstacles.Count; i++)
                        {
                            Obstacle o = obstacles[i];
                            Vector3 local = Quaternion.Inverse(o.rotation) * (c - o.center);
                            if (Mathf.Abs(local.x) <= o.half.x + margin && Mathf.Abs(local.z) <= o.half.y + margin)
                            {
                                isBlocked = true;
                                break;
                            }
                        }
                    }
                    blocked[z * Width + x] = isBlocked;
                }
            }
            gridDirty = false;
        }

        public static Vector3 CellCenter(int x, int z)
        {
            return new Vector3(MinX + (x + 0.5f) * CellSize, 0f, MinZ + (z + 0.5f) * CellSize);
        }

        public static int CellIndex(int x, int z)
        {
            return z * Width + x;
        }

        public static void WorldToCell(Vector3 p, out int x, out int z)
        {
            x = Mathf.Clamp(Mathf.FloorToInt((p.x - MinX) / CellSize), 0, Width - 1);
            z = Mathf.Clamp(Mathf.FloorToInt((p.z - MinZ) / CellSize), 0, Height - 1);
        }

        public bool IsWalkable(float x, float z)
        {
            if (gridDirty) RebuildBlockedGrid();
            int cx = Mathf.FloorToInt((x - MinX) / CellSize);
            int cz = Mathf.FloorToInt((z - MinZ) / CellSize);
            if (cx < 0 || cz < 0 || cx >= Width || cz >= Height) return false;
            return !blocked[cz * Width + cx];
        }

        public bool IsWalkable(Vector3 p)
        {
            return IsWalkable(p.x, p.z);
        }

        public bool IsFreeWithRadius(Vector3 p, float radius)
        {
            return IsWalkable(p.x, p.z)
                && IsWalkable(p.x + radius, p.z)
                && IsWalkable(p.x - radius, p.z)
                && IsWalkable(p.x, p.z + radius)
                && IsWalkable(p.x, p.z - radius);
        }

        /// <summary>找一个离目标点最近的可走格中心。</summary>
        public Vector3 NearestWalkable(Vector3 p)
        {
            if (gridDirty) RebuildBlockedGrid();
            int cx, cz;
            WorldToCell(p, out cx, out cz);
            if (!blocked[CellIndex(cx, cz)]) return p;
            for (int r = 1; r <= 6; r++)
            {
                float best = float.MaxValue;
                Vector3 bestPoint = p;
                for (int dz = -r; dz <= r; dz++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Abs(dx) != r && Mathf.Abs(dz) != r) continue;
                        int x = cx + dx;
                        int z = cz + dz;
                        if (x <= 0 || z <= 0 || x >= Width - 1 || z >= Height - 1) continue;
                        if (blocked[CellIndex(x, z)]) continue;
                        Vector3 center = CellCenter(x, z);
                        float d = (center - p).sqrMagnitude;
                        if (d < best)
                        {
                            best = d;
                            bestPoint = center;
                        }
                    }
                }
                if (best < float.MaxValue) return bestPoint;
            }
            return Vector3.zero;
        }

        public void UpdateField(Vector3 playerPosition, float deltaTime, bool force = false)
        {
            if (gridDirty) RebuildBlockedGrid();
            refreshTimer -= deltaTime;
            bool moved = (playerPosition - lastSource).sqrMagnitude > 0.16f;
            if (!force && fieldValid && refreshTimer > 0f && !moved) return;
            lastSource = playerPosition;
            refreshTimer = 0.2f;
            RebuildDistances(playerPosition);
        }

        void RebuildDistances(Vector3 playerPosition)
        {
            int sx, sz;
            WorldToCell(playerPosition, out sx, out sz);
            if (blocked[CellIndex(sx, sz)])
            {
                WorldToCell(NearestWalkable(playerPosition), out sx, out sz);
            }
            sourceCell = CellIndex(sx, sz);
            for (int i = 0; i < dist.Length; i++) dist[i] = float.PositiveInfinity;
            heap.Clear();
            dist[sourceCell] = 0f;
            HeapPush(sourceCell, 0f);

            while (heap.Count > 0)
            {
                HeapNode node = HeapPop();
                if (node.distance > dist[node.index] + 0.0001f) continue;
                int cx = node.index % Width;
                int cz = node.index / Width;
                for (int d = 0; d < 8; d++)
                {
                    int dx = ((d & 1) == 0) ? 0 : ((d & 2) == 0 ? 1 : -1);
                    int dz = ((d & 4) == 0) ? 0 : -1;
                    if (d == 0) { dx = 1; dz = 0; }
                    else if (d == 1) { dx = -1; dz = 0; }
                    else if (d == 2) { dx = 0; dz = 1; }
                    else if (d == 3) { dx = 0; dz = -1; }
                    else if (d == 4) { dx = 1; dz = 1; }
                    else if (d == 5) { dx = -1; dz = 1; }
                    else if (d == 6) { dx = 1; dz = -1; }
                    else { dx = -1; dz = -1; }

                    int nx = cx + dx;
                    int nz = cz + dz;
                    if (nx <= 0 || nz <= 0 || nx >= Width - 1 || nz >= Height - 1) continue;
                    if (blocked[CellIndex(nx, nz)]) continue;
                    bool diagonal = dx != 0 && dz != 0;
                    if (diagonal)
                    {
                        // 不允许从两个障碍的夹缝斜穿过去
                        if (blocked[CellIndex(cx + dx, cz)] || blocked[CellIndex(cx, cz + dz)]) continue;
                    }
                    float nd = node.distance + (diagonal ? 1.41421356f : 1f);
                    int ni = CellIndex(nx, nz);
                    if (nd < dist[ni])
                    {
                        dist[ni] = nd;
                        HeapPush(ni, nd);
                    }
                }
            }
            fieldValid = true;
        }

        void HeapPush(int index, float distance)
        {
            heap.Add(new HeapNode { index = index, distance = distance });
            int i = heap.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (heap[parent].distance <= heap[i].distance) break;
                HeapNode tmp = heap[parent];
                heap[parent] = heap[i];
                heap[i] = tmp;
                i = parent;
            }
        }

        HeapNode HeapPop()
        {
            HeapNode top = heap[0];
            int last = heap.Count - 1;
            heap[0] = heap[last];
            heap.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1;
                int r = l + 1;
                int smallest = i;
                if (l < heap.Count && heap[l].distance < heap[smallest].distance) smallest = l;
                if (r < heap.Count && heap[r].distance < heap[smallest].distance) smallest = r;
                if (smallest == i) break;
                HeapNode tmp = heap[i];
                heap[i] = heap[smallest];
                heap[smallest] = tmp;
                i = smallest;
            }
            return top;
        }

        bool HasLineOfSight(int ax, int az, int bx, int bz)
        {
            float dx = bx - ax;
            float dz = bz - az;
            float steps = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) / 0.34f;
            int count = Mathf.Max(1, Mathf.CeilToInt(steps));
            for (int i = 1; i < count; i++)
            {
                float t = i / (float)count;
                int x = Mathf.RoundToInt(ax + dx * t);
                int z = Mathf.RoundToInt(az + dz * t);
                if (x < 0 || z < 0 || x >= Width || z >= Height) return false;
                if (blocked[CellIndex(x, z)]) return false;
            }
            return true;
        }

        /// <summary>返回僵尸下一步应该前进的方向（水平面内已归一化）。</summary>
        public Vector3 GetDirection(Vector3 position, Vector3 fallbackTarget)
        {
            Vector3 toTarget = fallbackTarget - position;
            toTarget.y = 0f;
            if (!fieldValid) return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector3.forward;
            if (gridDirty) RebuildBlockedGrid();

            int cx, cz, tx, tz;
            WorldToCell(position, out cx, out cz);
            WorldToCell(fallbackTarget, out tx, out tz);
            int currentIndex = CellIndex(cx, cz);
            bool currentBlocked = blocked[currentIndex];

            if (!currentBlocked && !blocked[CellIndex(tx, tz)] && HasLineOfSight(cx, cz, tx, tz))
            {
                return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector3.forward;
            }

            float bestDist = currentBlocked ? float.PositiveInfinity : dist[currentIndex];
            Vector3 bestPoint = Vector3.zero;
            bool found = false;
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = cx + dx;
                    int nz = cz + dz;
                    if (nx <= 0 || nz <= 0 || nx >= Width - 1 || nz >= Height - 1) continue;
                    if (blocked[CellIndex(nx, nz)]) continue;
                    if (dx != 0 && dz != 0 && !currentBlocked)
                    {
                        if (blocked[CellIndex(cx + dx, cz)] || blocked[CellIndex(cx, cz + dz)]) continue;
                    }
                    float nd = dist[CellIndex(nx, nz)];
                    if (nd < bestDist - 0.001f)
                    {
                        bestDist = nd;
                        bestPoint = CellCenter(nx, nz);
                        found = true;
                    }
                }
            }
            if (found)
            {
                Vector3 d = bestPoint - position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.0001f) return d.normalized;
            }
            return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector3.forward;
        }

        public bool HasLineOfSightToSource(Vector3 position, Vector3 target)
        {
            if (gridDirty) RebuildBlockedGrid();
            int ax, az, bx, bz;
            WorldToCell(position, out ax, out az);
            WorldToCell(target, out bx, out bz);
            if (blocked[CellIndex(ax, az)] || blocked[CellIndex(bx, bz)]) return false;
            return HasLineOfSight(ax, az, bx, bz);
        }
    }
}
