using UnityEngine;

namespace ComputeShaderTutorial.Chapter03
{
    public class GroupGrid : ComputeLesson
    {
        private readonly string[] kernels = { "Grid4", "Grid8x4", "Grid8", "Grid16x8" };
        private readonly Vector2Int[] sizes = { new Vector2Int(512, 512), new Vector2Int(513, 512), new Vector2Int(65, 64), new Vector2Int(65, 65) };
        private int sizeIndex, kernelIndex;
        private bool zoom, lines;

        protected override void Setup()
        {
            sizeIndex = 0;
            kernelIndex = System.Array.IndexOf(kernels, "Grid8");
            zoom = false;
            lines = true;
            view.Title("03", "线程组如何覆盖纹理", 4);
            view.Options(0, "纹理尺寸", new[] { "512 × 512", "513 × 512", "65 × 64", "65 × 65" }, sizeIndex,
                i => { sizeIndex = i; Draw(); });
            view.Options(1, "每组线程数", new[] { "4 × 4" , "8 × 4","8 × 8", "16 × 8" }, kernelIndex,
                i => { kernelIndex = i; Draw(); });
            view.Options(2, "预览范围", new[] { "整张纹理", "右侧 32 × 32" }, 0,
                i => { zoom = i == 1; Draw(); });
            view.Options(3, "组边界", new[] { "隐藏", "显示" }, 1,
                i => { lines = i == 1; Draw(); });
            Draw();
        }

        private void Draw()
        {
            Vector2Int size = sizes[sizeIndex];
            PrepareOutput(size.x, size.y);

            // 入口决定组尺寸。换入口时重新查询，不在 C# 中猜测。
            int kernel = shader.FindKernel(kernels[kernelIndex]);
            shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
            int groupsX = Mathf.CeilToInt(size.x / (float)x);
            int groupsY = Mathf.CeilToInt(size.y / (float)y);

            shader.SetTexture(kernel, "_Result", Output);
            shader.SetInt("_Lines", lines ? 1 : 0);
            shader.Dispatch(kernel, groupsX, groupsY, 1);

            int width = groupsX * (int)x;
            int height = groupsY * (int)y;
            // 右侧按覆盖高度计算，已经包含右上角。上侧只算纹理宽度内的部分。
            int rightExtra = (width - size.x) * height;
            int topExtra = (height - size.y) * size.x;
            int extra = rightExtra + topExtra;
            // 放大只改变 RawImage 的 UV 范围，仍然计算整张纹理。
            Rect uv = zoom ? new Rect((size.x - 32f) / size.x, 0, 32f / size.x, 32f / size.y)
                           : new Rect(0, 0, 1, 1);
            view.Show(Output, zoom ? "右侧局部    /    32 × 32 px" : $"完整输出    /    {size.x} × {size.y} px",
                $"Dispatch ({groupsX}, {groupsY}, 1)    ·    覆盖 {width} × {height}\n" +
                $"提前返回 {extra} 个线程 = 右侧 {rightExtra} + 上侧 {topExtra}", uv: uv);
        }
    }
}
