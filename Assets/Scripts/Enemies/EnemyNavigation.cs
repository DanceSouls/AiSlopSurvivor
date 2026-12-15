using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Flow field toward the player, shared by every enemy, so they walk around obstacles instead of pushing into them.
    /// The arena floor is a grid: cells near solid colliders (props, sandbag walls...) are blocked, and a Dijkstra search
    /// from the player's cell gives each cell the direction of the shortest path. An enemy that can see the player
    /// (no blocked cell on the straight line) still walks straight at them.
    /// </summary>
    public static class EnemyNavigation
    {
        const float CellSize = 0.5f;
        /// <summary>Obstacles are inflated by this much (≈ enemy radius) so paths keep enemies off their corners.</summary>
        const float Clearance = 0.45f;
        const float BlockedRefresh = 0.5f;
        const float FieldRefresh = 0.12f;
        /// <summary>Extra cost to cross a blocked cell: still allowed, so an enemy pushed into one can get out.</summary>
        const int BlockedPenalty = 400;
        const int ObstacleMask = 1; // Default layer: arena props, walls and player structures

        static GameManager owner;
        static int width, height, cellCount;
        static Vector2 origin;
        static bool[] blocked;
        static int[] cost;
        static Vector2[] flow;
        static float nextBlocked, nextField;
        static int playerCell = -1, fieldCell = -2;
        static bool fieldDirty;
        static Vector3 playerPos;
        static readonly Collider[] hits = new Collider[512];
        static readonly MinHeap heap = new MinHeap();

        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };
        static readonly int[] StepCost = { 10, 10, 10, 10, 14, 14, 14, 14 };

        /// <summary>
        /// Direction (flat, normalized) an enemy at pos should walk to reach the player around obstacles.
        /// Returns the straight direction when the player is in sight, the grid is not ready or pos is off the grid.
        /// </summary>
        public static Vector3 Direction(Vector3 pos, Vector3 toPlayer)
        {
            Vector3 straight = toPlayer.sqrMagnitude > 1e-6f ? toPlayer.normalized : Vector3.zero;
            if (!Prepare()) return straight;
            int c = CellOf(pos);
            if (c < 0 || playerCell < 0 || cost[c] == int.MaxValue) return straight;
            if (Clear(pos, playerPos)) return straight;

            Vector2 d = SampleFlow(pos);
            if (d.sqrMagnitude < 1e-4f) return straight;
            return new Vector3(d.x, 0f, d.y).normalized;
        }

        /// <summary>Forces the obstacle grid to be rebuilt on the next query (zone change, new structure...).</summary>
        public static void Invalidate() => nextBlocked = 0f;

        // ---------------------------------------------------------------- update

        static bool Prepare()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.config == null) return false;
            PlayerController player = gm.Player;
            if (player == null) return false;

            if (owner != gm || blocked == null)
            {
                owner = gm;
                Vector2 half = gm.config.arenaHalfSize;
                width = Mathf.Max(1, Mathf.CeilToInt(half.x * 2f / CellSize));
                height = Mathf.Max(1, Mathf.CeilToInt(half.y * 2f / CellSize));
                cellCount = width * height;
                origin = -half;
                blocked = new bool[cellCount];
                cost = new int[cellCount];
                flow = new Vector2[cellCount];
                nextBlocked = nextField = 0f;
                fieldCell = -2;
            }

            float now = Time.time;
            if (now >= nextBlocked)
            {
                nextBlocked = now + BlockedRefresh;
                if (RebuildBlocked()) fieldDirty = true;
            }

            playerPos = player.Position;
            playerCell = CellOf(playerPos);
            if (playerCell >= 0 && (fieldDirty || playerCell != fieldCell) && now >= nextField)
            {
                nextField = now + FieldRefresh;
                fieldDirty = false;
                fieldCell = playerCell;
                BuildField(playerCell);
            }
            return fieldCell >= 0;
        }

        /// <summary>Marks cells covered by solid colliders (inflated by Clearance). Returns true if anything changed.</summary>
        static bool RebuildBlocked()
        {
            Vector2 half = new Vector2(width, height) * (CellSize * 0.5f);
            int n = Physics.OverlapBoxNonAlloc(new Vector3(origin.x + half.x, 0.6f, origin.y + half.y),
                new Vector3(half.x + 1f, 0.55f, half.y + 1f), hits, Quaternion.identity, ObstacleMask, QueryTriggerInteraction.Ignore);

            bool changed = false;
            bool[] next = new bool[cellCount];
            for (int i = 0; i < n; i++)
            {
                Collider col = hits[i];
                if (col == null || !col.enabled) continue;
                Rigidbody rb = col.attachedRigidbody;
                if (rb != null && !rb.isKinematic) continue; // moving bodies are not obstacles
                Bounds b = col.bounds;
                if (b.size.y < 0.1f) continue; // flat things (decals, puddles)
                int x0 = Mathf.Max(0, Mathf.FloorToInt((b.min.x - Clearance - origin.x) / CellSize));
                int x1 = Mathf.Min(width - 1, Mathf.FloorToInt((b.max.x + Clearance - origin.x) / CellSize));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((b.min.z - Clearance - origin.y) / CellSize));
                int z1 = Mathf.Min(height - 1, Mathf.FloorToInt((b.max.z + Clearance - origin.y) / CellSize));
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                        next[z * width + x] = true;
            }
            for (int i = 0; i < cellCount; i++)
                if (next[i] != blocked[i])
                {
                    changed = true;
                    break;
                }
            blocked = next;
            return changed;
        }

        /// <summary>Dijkstra from the player's cell, then each cell points at its cheapest neighbor.</summary>
        static void BuildField(int start)
        {
            for (int i = 0; i < cellCount; i++) cost[i] = int.MaxValue;
            heap.Clear();
            cost[start] = 0;
            heap.Push(start, 0);
            while (heap.Count > 0)
            {
                heap.Pop(out int c, out int d);
                if (d > cost[c]) continue;
                int cx = c % width, cz = c / width;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + DX[k], nz = cz + DZ[k];
                    if (nx < 0 || nz < 0 || nx >= width || nz >= height) continue;
                    int nc = nz * width + nx;
                    if (k >= 4 && !blocked[c] && (blocked[cz * width + nx] || blocked[nz * width + cx])) continue; // no corner cutting
                    int nd = d + StepCost[k] + (blocked[nc] ? BlockedPenalty : 0);
                    if (nd >= cost[nc]) continue;
                    cost[nc] = nd;
                    heap.Push(nc, nd);
                }
            }

            for (int c = 0; c < cellCount; c++)
            {
                if (c == start || cost[c] == int.MaxValue)
                {
                    flow[c] = Vector2.zero;
                    continue;
                }
                int cx = c % width, cz = c / width;
                int best = cost[c];
                Vector2 dir = Vector2.zero;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + DX[k], nz = cz + DZ[k];
                    if (nx < 0 || nz < 0 || nx >= width || nz >= height) continue;
                    if (k >= 4 && !blocked[c] && (blocked[cz * width + nx] || blocked[nz * width + cx])) continue;
                    int nc = nz * width + nx;
                    if (cost[nc] < best)
                    {
                        best = cost[nc];
                        dir = new Vector2(DX[k], DZ[k]);
                    }
                }
                flow[c] = dir.normalized;
            }
        }

        // ---------------------------------------------------------------- queries

        static int CellOf(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x - origin.x) / CellSize);
            int z = Mathf.FloorToInt((p.z - origin.y) / CellSize);
            if (x < 0 || z < 0 || x >= width || z >= height) return -1;
            return z * width + x;
        }

        /// <summary>True if no blocked cell lies on the segment (start cell excluded: the enemy may be hugging an obstacle).</summary>
        static bool Clear(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            d.y = 0f;
            float len = d.magnitude;
            int steps = Mathf.CeilToInt(len / (CellSize * 0.5f));
            int startCell = CellOf(a);
            for (int i = 1; i < steps; i++)
            {
                int c = CellOf(a + d * (i / (float)steps));
                if (c >= 0 && c != startCell && blocked[c]) return false;
            }
            return true;
        }

        /// <summary>Bilinear blend of the four nearest cell directions (smooth turns).</summary>
        static Vector2 SampleFlow(Vector3 p)
        {
            float fx = (p.x - origin.x) / CellSize - 0.5f;
            float fz = (p.z - origin.y) / CellSize - 0.5f;
            int x0 = Mathf.FloorToInt(fx), z0 = Mathf.FloorToInt(fz);
            float tx = fx - x0, tz = fz - z0;
            Vector2 sum = Vector2.zero;
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 2; i++)
                {
                    int x = Mathf.Clamp(x0 + i, 0, width - 1), z = Mathf.Clamp(z0 + j, 0, height - 1);
                    float w = (i == 0 ? 1f - tx : tx) * (j == 0 ? 1f - tz : tz);
                    sum += flow[z * width + x] * w;
                }
            if (sum.sqrMagnitude < 1e-4f)
            {
                int c = CellOf(p);
                if (c >= 0) sum = flow[c];
            }
            return sum;
        }

        /// <summary>Binary min-heap of (cell, cost).</summary>
        class MinHeap
        {
            readonly List<int> cells = new List<int>(1024);
            readonly List<int> keys = new List<int>(1024);
            public int Count => cells.Count;

            public void Clear()
            {
                cells.Clear();
                keys.Clear();
            }

            public void Push(int cell, int key)
            {
                cells.Add(cell);
                keys.Add(key);
                int i = cells.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (keys[p] <= keys[i]) break;
                    Swap(i, p);
                    i = p;
                }
            }

            public void Pop(out int cell, out int key)
            {
                cell = cells[0];
                key = keys[0];
                int last = cells.Count - 1;
                cells[0] = cells[last];
                keys[0] = keys[last];
                cells.RemoveAt(last);
                keys.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < cells.Count && keys[l] < keys[m]) m = l;
                    if (r < cells.Count && keys[r] < keys[m]) m = r;
                    if (m == i) break;
                    Swap(i, m);
                    i = m;
                }
            }

            void Swap(int a, int b)
            {
                (cells[a], cells[b]) = (cells[b], cells[a]);
                (keys[a], keys[b]) = (keys[b], keys[a]);
            }
        }
    }
}
