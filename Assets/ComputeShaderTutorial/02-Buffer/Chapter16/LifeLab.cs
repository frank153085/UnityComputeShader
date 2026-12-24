using System;
using UnityEngine;

namespace ComputeShaderTutorial.Chapter16
{
    public sealed class LifeLab : BufferLesson
    {
        private const int Size = 23;
        private RenderTexture a, b, front, back;
        private int pattern, generation;
        private bool wrap, previous;

        protected override void Setup()
        {
            if (!SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBFloat))
                throw new NotSupportedException("当前设备不支持 ARGBFloat 随机写入。");
            a = CreateGrid("A");
            b = CreateGrid("B");
            pattern = 0;
            wrap = previous = false;
            view.Title("16", "双缓冲生命游戏", 4);
            view.Options(0, "初始图案", new[] { "脉冲星", "闪烁器", "方块", "滑翔机" }, 0,
                i => { pattern = i; Restart(); });
            view.Options(1, "越过边界时    /    切换将重置", new[] { "视为空格", "循环相接" }, 0,
                i => { wrap = i == 1; Restart(); });
            view.Options(2, "推进模拟", new[] { "重置", "走一步", "走四步" }, 0,
                i => { if (i == 0) Restart(); else Advance(i == 1 ? 1 : 4); });
            view.Options(3, "查看哪一张", new[] { "当前代", "上一代" }, 0,
                i => { previous = i == 1; Show(); });
            Restart();
        }

        private RenderTexture CreateGrid(string label)
        {
            var grid = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGBFloat)
            {
                name = label, enableRandomWrite = true, filterMode = FilterMode.Point
            };
            if (grid.Create()) return grid;
            Destroy(grid);
            throw new InvalidOperationException("无法创建生命游戏纹理。");
        }

        private void Restart()
        {
            front = a;
            back = b;
            generation = 0;
            int kernel = shader.FindKernel("Seed");
            shader.SetInt("_Pattern", pattern);
            shader.SetTexture(kernel, "_Next", front);
            DispatchGrid(kernel);
            Show();
        }

        private void DispatchGrid(int kernel)
        {
            shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
            shader.Dispatch(kernel, Mathf.CeilToInt(Size / (float)x), Mathf.CeilToInt(Size / (float)y), 1);
        }

        private void Advance(int steps)
        {
            int kernel = shader.FindKernel("Step");
            shader.SetInt("_Wrap", wrap ? 1 : 0);
            for (int i = 0; i < steps; i++)
            {
                shader.SetTexture(kernel, "_Current", front);
                shader.SetTexture(kernel, "_Next", back);
                DispatchGrid(kernel);
                // 只交换角色，不复制像素。旧的输入恰好保留上一代。
                (front, back) = (back, front);
                generation++;
            }
            Show();
        }

        private void Show()
        {
            bool showBack = previous && generation > 0;
            var selected = showBack ? back : front;
            int shown = showBack ? generation - 1 : generation;
            string caption = previous && generation == 0 ? "第 0 代尚无上一代，显示初始图案"
                : $"正在查看第 {shown} 代    /    纹理 {selected.name}";
            view.Show(selected, caption, $"当前第 {generation} 代    ·    {Size} × {Size} 格\n下一步读取 {front.name}    →    写入 {back.name}");
        }

        protected override void ReleaseResources()
        {
            if (a != null) { a.Release(); Destroy(a); }
            if (b != null) { b.Release(); Destroy(b); }
            a = b = front = back = null;
        }
    }
}
