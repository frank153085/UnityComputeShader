using UnityEngine;

namespace ComputeShaderTutorial.Chapter37
{
    public sealed class ChooseLod : RenderLesson
    {
        private const int Side = 13, Count = Side * Side;
        private readonly Mesh[] meshes = new Mesh[3];
        private readonly ComputeBuffer[] lists = new ComputeBuffer[3], args = new ComputeBuffer[3];
        private readonly MaterialPropertyBlock[] properties = new MaterialPropertyBlock[3];
        private readonly int[] counts = new int[3];
        private ComputeBuffer gems;
        private int centerX, near, far, triangles;
        private bool forceHigh;

        protected override void Configure()
        {
            DrivenCommon.CheckSupport();
            gems = new ComputeBuffer(Count, 4 * sizeof(float));
            material.SetBuffer("_Gems", gems);
            int[] sides = { 8, 5, 3 };
            for (int i = 0; i < 3; i++)
            {
                meshes[i] = DrivenCommon.Gem(sides[i]);
                lists[i] = new ComputeBuffer(Count, sizeof(uint), ComputeBufferType.Append);
                args[i] = DrivenCommon.Arguments(meshes[i]);
                properties[i] = new MaterialPropertyBlock();
                properties[i].SetBuffer("_Visible", lists[i]);
            }
            DrivenCommon.Overview(preview, Side, true);
            near = 3;
            far = 5;
            centerX = 0;
            forceHigh = false;
            view.Title("37", "按距离选择网格");
            view.Options(0, "两条切换距离    /    包含上界", new[] { "2 和 4", "3 和 5", "4 和 6" }, 1,
                i => { near = 2 + i; far = near + 2; Classify(); });
            view.Options(1, "参考点的 X 坐标    /    Z 固定为 0", new[] { "−3", "0", "+3" }, 1,
                i => { centerX = (i - 1) * 3; Classify(); });
            view.Options(2, "网格选择", new[] { "按距离", "全部高精度" }, 0,
                i => { forceHigh = i == 1; Classify(); });
            Classify();
        }

        private void Classify()
        {
            foreach (var list in lists) list.SetCounterValue(0);
            int kernel = shader.FindKernel("Classify");
            shader.SetInt("_Side", Side);
            shader.SetInt("_CenterX", centerX);
            shader.SetInt("_Near2", near * near);
            shader.SetInt("_Far2", far * far);
            shader.SetInt("_ForceHigh", forceHigh ? 1 : 0);
            shader.SetBuffer(kernel, "_Gems", gems);
            shader.SetBuffer(kernel, "_High", lists[0]);
            shader.SetBuffer(kernel, "_Medium", lists[1]);
            shader.SetBuffer(kernel, "_Low", lists[2]);
            Dispatch1D(kernel, Count);
            for (int i = 0; i < 3; i++)
                ComputeBuffer.CopyCount(lists[i], args[i], sizeof(uint));

            // 面板读取统计量，不依赖每个列表中的排列顺序。
            triangles = 0;
            var fields = new uint[5];
            for (int i = 0; i < 3; i++)
            {
                args[i].GetData(fields);
                counts[i] = (int)fields[1];
                triangles += counts[i] * (int)fields[0] / 3;
            }
            Show("金色 16 面    /    青色 10 面    /    蓝色 6 面",
                $"高 {counts[0]}    ·    中 {counts[1]}    ·    低 {counts[2]}\n" +
                $"共 {triangles} 个三角形    ·    全高精度 {Count * 16} 个");
        }

        protected override void RenderFrame()
        {
            for (int i = 0; i < 3; i++)
                DrivenCommon.Draw(meshes[i], material, args[i], PreviewLayer, preview, properties[i]);
        }

        protected override void ReleaseLesson()
        {
            gems?.Release();
            gems = null;
            for (int i = 0; i < 3; i++)
            {
                lists[i]?.Release();
                args[i]?.Release();
                lists[i] = args[i] = null;
                if (meshes[i] != null) Destroy(meshes[i]);
                meshes[i] = null;
                properties[i] = null;
            }
        }
    }
}
