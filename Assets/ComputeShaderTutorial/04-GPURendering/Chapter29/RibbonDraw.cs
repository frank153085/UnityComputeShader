using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter29
{
    public sealed class RibbonDraw : RenderLesson
    {
        private const int MaxSegments = 128;
        private readonly Bounds bounds = new Bounds(Vector3.zero, new Vector3(10, 10, 1));
        private ComputeBuffer vertices;
        private GraphicsBuffer indices;
        private int segments, turns, quarters, indexCount;
        private bool wire;

        protected override void Configure()
        {
            vertices = new ComputeBuffer(2 * (MaxSegments + 1), 4 * sizeof(float));
            CreateIndices();
            segments = MaxSegments;
            turns = 2;
            quarters = 4;
            wire = false;
            view.Title("29", "用索引织出一条彩带", 4);
            view.Options(0, "分段数    /    控制曲线的平滑程度", new[] { "8 段", "32 段", "128 段" }, 2,
                i => { segments = 8 << (2 * i); BuildVertices(); });
            view.Options(1, "螺旋圈数", new[] { "1 圈", "2 圈" }, 1,
                i => { turns = i + 1; BuildVertices(); });
            view.Options(2, "提交的索引范围    /    从头开始", new[] { "四分之一", "一半", "全部" }, 2,
                i => { quarters = 1 << i; RefreshDraw(); });
            view.Options(3, "显示方式", new[] { "彩带", "叠加三角网格" }, 0,
                i => { wire = i == 1; RefreshDraw(); });
            BuildVertices();
        }

        private void CreateIndices()
        {
            // 相邻两段共用同一对接缝顶点。连接顺序只需生成一次。
            var data = new uint[6 * MaxSegments];
            for (int s = 0; s < MaxSegments; s++)
            {
                uint a = 2u * (uint)s;
                int k = 6 * s;
                data[k]     = a;
                data[k + 1] = a + 1u;
                data[k + 2] = a + 2u;
                data[k + 3] = a + 2u;
                data[k + 4] = a + 1u;
                data[k + 5] = a + 3u;
            }
            indices = new GraphicsBuffer(GraphicsBuffer.Target.Index, data.Length, sizeof(uint));
            indices.SetData(data);
        }

        private void BuildVertices()
        {
            int kernel = shader.FindKernel("BuildRibbon");
            shader.SetInt("_Segments", segments);
            shader.SetInt("_Turns", turns);
            shader.SetBuffer(kernel, "_Vertices", vertices);
            Dispatch1D(kernel, segments + 1);
            material.SetBuffer("_Vertices", vertices);
            material.SetInteger("_Segments", segments);
            RefreshDraw();
        }

        private void RefreshDraw()
        {
            int visible = segments * quarters / 4;
            indexCount = visible * 6;
            material.SetInteger("_Wire", wire ? 1 : 0);
            Show("每段使用 4 个顶点，两个三角形共用一条边",
                $"生成 {2 * (segments + 1)} 个顶点    ·    显示 {visible} / {segments} 段\n" +
                $"提交 {indexCount} 个索引    ·    绘制 {indexCount / 3} 个三角形");
        }

        protected override void RenderFrame()
        {
            Graphics.DrawProcedural(material, bounds, MeshTopology.Triangles,
                indices, indexCount, 1, preview, null, ShadowCastingMode.Off, false, PreviewLayer);
        }

        protected override void ReleaseLesson()
        {
            indices?.Dispose();
            indices = null;
            vertices?.Release();
            vertices = null;
        }
    }
}
