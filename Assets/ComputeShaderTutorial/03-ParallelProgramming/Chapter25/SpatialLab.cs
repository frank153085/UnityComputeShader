using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter25
{
    public sealed class SpatialLab : BufferLesson
    {
        private const int Side = 8, CellSize = 10, Extent = Side * CellSize;
        private readonly int[] radii = { 6, 10, 15 };
        private readonly Vector2Int[] points =
        {
            new Vector2Int(2, 3),   new Vector2Int(11, 5),  new Vector2Int(18, 14), new Vector2Int(23, 4),
            new Vector2Int(39, 16), new Vector2Int(51, 5),  new Vector2Int(62, 10), new Vector2Int(75, 3),
            new Vector2Int(4, 24),  new Vector2Int(13, 31), new Vector2Int(25, 26), new Vector2Int(32, 34),
            new Vector2Int(43, 21), new Vector2Int(47, 34), new Vector2Int(60, 23), new Vector2Int(73, 30),
            new Vector2Int(6, 44),  new Vector2Int(21, 58), new Vector2Int(25, 45), new Vector2Int(29, 39),
            new Vector2Int(31, 51), new Vector2Int(35, 55), new Vector2Int(41, 44), new Vector2Int(45, 51),
            new Vector2Int(56, 41), new Vector2Int(62, 56), new Vector2Int(69, 48), new Vector2Int(76, 58),
            new Vector2Int(8, 70),  new Vector2Int(16, 66), new Vector2Int(27, 73), new Vector2Int(36, 61),
            new Vector2Int(46, 69), new Vector2Int(55, 76), new Vector2Int(64, 66), new Vector2Int(77, 78)
        };
        private Vector2Int query;
        private int buckets, radius, candidates, hits, visits, mismatches, reach;
        private int[] flags, counts;
        private ComputeBuffer positions, heads, next, output, visitCounts;

        protected override void Setup()
        {
            query = new Vector2Int(35, 45);
            buckets = 64;
            radius = 10;
            flags = new int[points.Length];
            int maxReach = Mathf.CeilToInt(radii[radii.Length - 1] / (float)CellSize);
            int maxWidth = maxReach * 2 + 1;
            counts = new int[maxWidth * maxWidth];
            positions = new ComputeBuffer(points.Length, 2 * sizeof(int));
            heads = new ComputeBuffer(Side * Side, sizeof(int));
            next = new ComputeBuffer(points.Length, sizeof(int));
            output = new ComputeBuffer(points.Length, sizeof(int));
            visitCounts = new ComputeBuffer(counts.Length, sizeof(int));
            positions.SetData(points);

            view.Title("25", "网格里的邻域查询", 4);
            view.Slider(0, "查询点 X", 0, Extent - 1, query.x, x => { query.x = x; Query(); });
            view.Slider(1, "查询点 Y", 0, Extent - 1, query.y, y => { query.y = y; Query(); });
            view.Options(2, "距离半径", new[] { "6", "10", "15" }, 1,
                i => { radius = radii[i]; Query(); });
            view.Options(3, "哈希表容量", new[] { "64 桶", "4 桶" }, 0,
                i => { buckets = i == 0 ? 64 : 4; Build(); });
            Build();
        }

        // 位置不变时，拖动查询点可直接复用已建好的桶链。
        private void Build()
        {
            var empty = new int[heads.count];
            for (int i = 0; i < empty.Length; i++) empty[i] = -1;
            heads.SetData(empty);
            int kernel = shader.FindKernel("Build");
            BindTable(kernel);
            Dispatch1D(kernel, points.Length);
            Query();
        }

        private void BindTable(int kernel)
        {
            shader.SetInt("_CellSize", CellSize);
            shader.SetInt("_Side", Side);
            shader.SetInt("_Buckets", buckets);
            shader.SetBuffer(kernel, "_Positions", positions);
            shader.SetBuffer(kernel, "_Heads", heads);
            shader.SetBuffer(kernel, "_Next", next);
        }

        private void Query()
        {
            reach = Mathf.CeilToInt(radius / (float)CellSize);
            int width = 2 * reach + 1;
            int cellCount = width * width;
            System.Array.Clear(flags, 0, flags.Length);
            output.SetData(flags);

            int kernel = shader.FindKernel("Query");
            BindTable(kernel);
            shader.SetInts("_Center", query.x, query.y);
            shader.SetInt("_Radius", radius);
            shader.SetInt("_Reach", reach);
            shader.SetInt("_PointCount", points.Length);
            shader.SetBuffer(kernel, "_Flags", output);
            shader.SetBuffer(kernel, "_Visits", visitCounts);
            Dispatch1D(kernel, cellCount);

            output.GetData(flags);
            visitCounts.GetData(counts, 0, 0, cellCount);
            candidates = hits = visits = mismatches = 0;
            for (int i = 0; i < cellCount; i++) visits += counts[i];
            for (int i = 0; i < points.Length; i++)
            {
                if (flags[i] != 0) candidates++;
                bool found = flags[i] == 2;
                if (found) hits++;
                // 独立全量检查，不使用桶号或候选筛选。
                bool expected = (points[i] - query).sqrMagnitude <= radius * radius;
                if (found != expected) mismatches++;
            }
            Show();
        }

        private void Show()
        {
            board.Begin("白色为圆心    /    橙色仅候选    /    青色为命中点",
                $"访问桶链节点 {visits} 次    ·    候选 {candidates}    ·    命中 {hits}\n" +
                $"CPU 全量核对 {points.Length} 个点    ·    差异 {mismatches}");
            board.Heading($"查询点   ({query.x}, {query.y})", $"半径 {radius}   /   {buckets} 桶");
            const int left = 60, bottom = 434, cell = 45;
            const float scale = cell / (float)CellSize;
            for (int x = 0; x < Side; x++)
            {
                board.Center(left + x * cell, bottom + 2, cell, x.ToString(), Soft, 14);
                board.Center(19, bottom - (x + 1) * cell + 8, 36, x.ToString(), Soft, 14);
                for (int y = 0; y < Side; y++)
                {
                    bool near = Mathf.Abs(x - query.x / CellSize) <= reach &&
                                Mathf.Abs(y - query.y / CellSize) <= reach;
                    board.Block(left + x * cell, bottom - (y + 1) * cell, cell - 2, cell - 2,
                        near ? Line : Ink);
                }
            }
            float cx = left + query.x * scale;
            float cy = bottom - query.y * scale;
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI * 2 / 64;
                float x = cx + radius * scale * Mathf.Cos(angle);
                float y = cy + radius * scale * Mathf.Sin(angle);
                if (x >= left && x < left + Side * cell && y > bottom - Side * cell && y <= bottom)
                    board.Block(x - 1, y - 1, 2, 2, Soft);
            }
            for (int i = 0; i < points.Length; i++)
            {
                float size = flags[i] == 2 ? 13 : flags[i] == 1 ? 10 : 7;
                Color color = flags[i] == 2 ? Mint : flags[i] == 1 ? Gold : Blue;
                board.Block(left + points[i].x * scale - size / 2, bottom - points[i].y * scale - size / 2,
                    size, size, color);
            }
            board.Block(cx - 8, cy - 1, 16, 2, Color.white);
            board.Block(cx - 1, cy - 8, 2, 16, Color.white);
        }

        protected override void ReleaseResources()
        {
            positions?.Release();
            heads?.Release();
            next?.Release();
            output?.Release();
            visitCounts?.Release();
            positions = heads = next = output = visitCounts = null;
        }
    }
}
