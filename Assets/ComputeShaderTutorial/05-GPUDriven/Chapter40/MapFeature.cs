using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ComputeShaderTutorial.Chapter40
{
    public sealed class MapFeature : ScriptableRendererFeature
    {
        internal enum Step { Generate, Colorize, Capture }
        private MapPass generate, early, late, capture;

        public override void Create()
        {
            generate = new MapPass(Step.Generate, RenderPassEvent.BeforeRenderingPrePasses);
            early = new MapPass(Step.Colorize, RenderPassEvent.BeforeRenderingOpaques);
            capture = new MapPass(Step.Capture, RenderPassEvent.AfterRenderingOpaques);
            late = new MapPass(Step.Colorize, RenderPassEvent.BeforeRenderingTransparents);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            // Scene 视图和其他相机都不参与，避免重复写同一份结果。
            if (!renderingData.cameraData.camera.TryGetComponent<FeatureLab>(out var lesson) || !lesson.Ready)
                return;

            renderer.EnqueuePass(generate);
            if (lesson.Timing == 0) renderer.EnqueuePass(early);
            if (lesson.Timing == 1) renderer.EnqueuePass(late);
            renderer.EnqueuePass(capture);
        }

        private sealed class MapPass : ScriptableRenderPass
        {
            private readonly Step step;
            private readonly string label;

            public MapPass(Step step, RenderPassEvent when)
            {
                this.step = step;
                renderPassEvent = when;
                label = "Chapter 40 / " + step;
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (!renderingData.cameraData.camera.TryGetComponent<FeatureLab>(out var lesson) || !lesson.Ready)
                    return;
                var cmd = CommandBufferPool.Get(label);
                try
                {
                    lesson.Record(cmd, step);
                    context.ExecuteCommandBuffer(cmd);
                }
                finally
                {
                    CommandBufferPool.Release(cmd);
                }
            }
        }
    }
}
