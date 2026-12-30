using System;
using UnityEngine;

namespace ComputeShaderTutorial.Chapter47
{
    public sealed class RayLab : BufferLesson
    {
        private const int Side = 512;
        private readonly int[] goals = { 1, 16, 64 };
        private ComputeBuffer history;
        private RenderTexture picture;
        private int kernel, groupsX, groupsY, orbit, mode, samples, target;

        protected override void Setup()
        {
            if (!SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBFloat))
                throw new NotSupportedException("本章预览需要支持随机写入的 ARGBFloat 纹理。");
            history = new ComputeBuffer(Side * Side, 4 * sizeof(float));
            picture = new RenderTexture(Side, Side, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear)
            {
                enableRandomWrite = true,
                name = "Ray tracing preview"
            };
            if (!picture.Create()) throw new InvalidOperationException("创建光线追踪预览失败。");
            kernel = shader.FindKernel("Trace");
            shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
            groupsX = Mathf.CeilToInt(Side / (float)x);
            groupsY = Mathf.CeilToInt(Side / (float)y);
            shader.SetInt("_Side", Side);
            shader.SetBuffer(kernel, "_History", history);
            shader.SetTexture(kernel, "_Picture", picture);

            orbit = 0;
            mode = 2;
            target = 1;
            view.Title("47", "追踪光线，累积样本");
            view.Options(0, "相机方位    /    切换后丢弃旧视角", new[] { "左转", "正面", "右转" }, 1,
                i => { orbit = (i - 1) * 30; Rebuild(); });
            view.Options(1, "光照层次    /    最多一次镜面反射", new[] { "直接照明", "加入阴影", "再加反射" }, 2,
                i => { mode = i; Rebuild(); });
            view.Options(2, "每像素目标样本数", new[] { "1 次", "16 次", "64 次" }, 0,
                i => { target = goals[i]; if (target < samples) samples = 0; Accumulate(); });
            Rebuild();
        }

        private void Rebuild()
        {
            // 轨道相机由正交基和一个透视视场定义，不依赖场景中的主相机。
            float angle = orbit * Mathf.Deg2Rad;
            Vector3 eye = new Vector3(7.6f * Mathf.Sin(angle), 2.65f, -7.6f * Mathf.Cos(angle));
            Vector3 forward = (new Vector3(0, 1.08f, 0) - eye).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 up = Vector3.Cross(forward, right);
            shader.SetVector("_Eye", eye);
            shader.SetVector("_Forward", forward);
            shader.SetVector("_Right", right);
            shader.SetVector("_Up", up);
            shader.SetInt("_Mode", mode);
            samples = 0;
            Accumulate();
        }

        private void Accumulate()
        {
            // 每次调度为每个像素增加一个样本。第 0 个样本直接覆盖历史。
            while (samples < target)
            {
                shader.SetInt("_Sample", samples);
                shader.Dispatch(kernel, groupsX, groupsY, 1);
                samples++;
            }
            view.Show(picture, "观察球体轮廓、阴影边缘和球面里的倒影",
                $"方位 {orbit}°    ·    每像素 {samples} 个样本\n" +
                $"512 × 512    ·    主光线 {Side * Side * samples:N0} 条");
        }

        protected override void ReleaseResources()
        {
            history?.Release();
            history = null;
            if (picture != null)
            {
                picture.Release();
                Destroy(picture);
                picture = null;
            }
        }
    }
}
