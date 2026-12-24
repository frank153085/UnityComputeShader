using System;
using UnityEngine;

namespace ComputeShaderTutorial
{
    // 第 03–08 章共用的资源生命周期。各章的 Setup 定义交互，计算逻辑仍在各章脚本中。
    public abstract class ComputeLesson : MonoBehaviour
    {
        [SerializeField] protected ComputeShader shader;
        protected LessonView view;
        public RenderTexture Output { get; private set; }
        public RenderTexture Intermediate { get; private set; }
        public Texture2D Source { get; private set; }

        protected abstract void Setup();

        protected void OnEnable()
        {
            view = new LessonView(transform);
            try
            {
                if (shader == null)
                    throw new InvalidOperationException("请在场景组件的 Shader 字段绑定本章的 .compute 文件。");
                if (!SystemInfo.supportsComputeShaders ||
                    !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBFloat))
                    throw new NotSupportedException("当前图形设备不支持计算着色器或 ARGBFloat 随机写入。");
                Setup();
            }
            catch (Exception error)
            {
                view.ShowError(error.Message);
                Debug.LogException(error, this);
            }
        }

        protected void LateUpdate() => view.Resize();

        // 第 03 章会切换纹理尺寸。只在宽高改变时重建。
        protected void PrepareOutput(int width, int height)
        {
            if (Output != null && Output.width == width && Output.height == height)
                return;

            Release(Output);
            Output = CreateTarget(width, height);
        }

        // 后三章共用同一幅测试图。两步处理时额外创建一张中间纹理。
        protected void PrepareImage(bool twoPasses)
        {
            Source = TestPattern.Create();
            PrepareOutput(Source.width, Source.height);
            if (twoPasses)
                Intermediate = CreateTarget(Source.width, Source.height);
        }

        private static RenderTexture CreateTarget(int width, int height)
        {
            var target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBFloat)
            {
                enableRandomWrite = true,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            if (target.Create())
                return target;

            Destroy(target);
            throw new InvalidOperationException("无法创建计算纹理，请检查显卡和图形 API。");
        }

        // 第 03 章推导的调度公式。后续各章传入目标尺寸，所有入口均为二维、组深度为 1。
        protected void Dispatch2D(int kernel, RenderTexture target)
        {
            shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
            int groupsX = Mathf.CeilToInt(target.width / (float)x);
            int groupsY = Mathf.CeilToInt(target.height / (float)y);
            shader.Dispatch(kernel, groupsX, groupsY, 1);
        }

        private static void Release(RenderTexture target)
        {
            if (target == null)
                return;
            target.Release();
            Destroy(target);
        }

        protected void OnDisable()
        {
            view?.Dispose();
            view = null;
            Release(Output);
            Release(Intermediate);
            if (Source != null)
                Destroy(Source);
            Output = null;
            Intermediate = null;
            Source = null;
        }
    }
}
