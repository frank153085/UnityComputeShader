using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter28
{
    public sealed class VertexIds : RenderLesson
    {
        private readonly Bounds bounds = new Bounds(Vector3.zero, new Vector3(10, 10, 1));
        private ComputeBuffer cells;
        private int side, mode, corner;

        protected override void Configure()
        {
            cells = new ComputeBuffer(9, 4 * sizeof(float));
            side = 2;
            mode = 0;
            corner = -1;
            view.Title("28", "两个编号，各管什么");
            view.Options(0, "按哪个编号着色", new[] { "顶点编号", "实例编号" }, 0,
                i => { mode = i; RefreshColors(); });
            view.Options(1, "实例数    /    从左下角起，逐行排列", new[] { "1 个", "4 个", "9 个" }, 1,
                i => { side = i + 1; BuildCells(); });
            view.Options(2, "高亮每个实例的同一个角", new[] { "全部", "顶点 0", "顶点 1", "顶点 2" }, 0,
                i => { corner = i - 1; RefreshColors(); });
            BuildCells();
        }

        private void BuildCells()
        {
            int kernel = shader.FindKernel("Layout");
            shader.SetInt("_Side", side);
            shader.SetBuffer(kernel, "_Cells", cells);
            Dispatch1D(kernel, side * side);
            material.SetBuffer("_Cells", cells);
            RefreshColors();
        }

        private void RefreshColors()
        {
            material.SetInteger("_Mode", mode);
            material.SetInteger("_Corner", corner);
            int count = side * side;
            Show("顶点 0 在左下，1 在右下，2 在顶部",
                $"顶点编号 0～2    ·    实例编号 0～{count - 1}\n" +
                $"每个实例 3 个顶点    ·    共 {3 * count} 个顶点位置");
        }

        protected override void RenderFrame()
        {
            // 每个实例都用同一套三个局部顶点。
            Graphics.DrawProcedural(material, bounds, MeshTopology.Triangles,
                3, side * side, preview, null, ShadowCastingMode.Off, false, PreviewLayer);
        }

        protected override void ReleaseLesson()
        {
            cells?.Release();
            cells = null;
        }
    }
}
