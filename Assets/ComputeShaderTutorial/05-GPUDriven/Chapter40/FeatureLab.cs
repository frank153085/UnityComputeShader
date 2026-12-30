using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ComputeShaderTutorial.Chapter40
{
    // 挂在教学相机上，Renderer Feature 按相机查找本组件。
    [RequireComponent(typeof(Camera))]
    public sealed class FeatureLab : BufferLesson
    {
        [SerializeField] private UniversalRenderPipelineAsset lessonPipeline;
        private const int Size = 512;
        private RenderPipelineAsset previous;
        private RenderTexture heightMap, working, snapshot;
        private int generate, colorize, timing, palette;
        private bool showFinal, installed;

        internal int Timing => timing;
        internal bool Ready => installed && isActiveAndEnabled;

        protected override void Setup()
        {
            if (!lessonPipeline) throw new InvalidOperationException("请绑定本章专用的 Lesson40Pipeline。");
            if (!SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBHalf))
                throw new NotSupportedException("本章需要可随机写入的 ARGBHalf 纹理。");
            generate = shader.FindKernel("Generate");
            colorize = shader.FindKernel("Colorize");
            heightMap = CreateMap("40 Height");
            working = CreateMap("40 Working");
            snapshot = CreateMap("40 Snapshot");
            timing = palette = 0;
            showFinal = false;
            view.Title("40", "谁先写入，谁先读取");
            view.Options(0, "着色时机    /    快照固定在不透明物之后",
                new[] { "不透明物前", "透明物前", "不着色" }, 0, i => { timing = i; Show(); });
            view.Options(1, "面板读取哪张纹理", new[] { "阶段快照", "最终纹理" }, 0,
                i => { showFinal = i == 1; Show(); });
            view.Options(2, "等高线配色", new[] { "海岛", "熔岩" }, 0, i => { palette = i; Show(); });
            Show();

            // 只在本场景运行时使用专用管线，不修改原 Renderer Data。
            previous = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = lessonPipeline;
            installed = true;
        }

        private static RenderTexture CreateMap(string label)
        {
            var texture = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGBHalf,
                RenderTextureReadWrite.Linear) { name = label, enableRandomWrite = true };
            if (texture.Create()) return texture;
            Destroy(texture);
            throw new InvalidOperationException("纹理创建失败 " + label);
        }

        private void Show()
        {
            string order = timing == 0 ? "生成 → 着色 → 快照" : timing == 1 ? "生成 → 快照 → 着色" : "生成 → 快照";
            string stage = showFinal ? "最终纹理" : "阶段快照";
            view.Show(showFinal ? working : snapshot, stage + "    /    同一帧内的纹理内容",
                $"顺序    {order}\n快照    AfterRenderingOpaques");
        }

        // 由 URP 的 Pass 调用。每帧先写满工作图，避免读到上一帧的颜色。
        internal void Record(CommandBuffer cmd, MapFeature.Step step)
        {
            if (step == MapFeature.Step.Capture)
            {
                cmd.CopyTexture(working, snapshot);
                return;
            }
            bool first = step == MapFeature.Step.Generate;
            int kernel = first ? generate : colorize;
            cmd.SetComputeIntParam(shader, "_Size", Size);
            cmd.SetComputeIntParam(shader, "_Palette", palette);
            cmd.SetComputeTextureParam(shader, kernel, first ? "_Height" : "_Source", heightMap);
            if (!first) cmd.SetComputeTextureParam(shader, kernel, "_Result", working);
            shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
            cmd.DispatchCompute(shader, kernel, 1 + (Size - 1) / (int)x, 1 + (Size - 1) / (int)y, 1);
            if (first) cmd.CopyTexture(heightMap, working);
        }

        protected override void ReleaseResources()
        {
            if (installed && QualitySettings.renderPipeline == lessonPipeline)
                QualitySettings.renderPipeline = previous;
            installed = false;
            foreach (var map in new[] { heightMap, working, snapshot })
            {
                if (!map) continue;
                map.Release();
                Destroy(map);
            }
            heightMap = working = snapshot = null;
        }
    }
}
