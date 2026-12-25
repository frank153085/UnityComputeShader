using System;
using UnityEngine;

namespace ComputeShaderTutorial
{
    // 预览相机只接收本章的绘制，主相机继续显示 LessonView。
    public abstract class RenderLesson : BufferLesson
    {
        [SerializeField] private Shader previewShader;
        protected const int PreviewLayer = 30;
        protected Camera preview;
        protected Material material;
        private RenderTexture picture;
        private bool ready;

        // 内建资源由 Unity 持有，示例无需销毁它。
        protected Mesh Cube { get; private set; }
        protected abstract void Configure();
        protected abstract void RenderFrame();
        protected virtual void ReleaseLesson() { }

        protected sealed override void Setup()
        {
            if (previewShader == null || !previewShader.isSupported)
                throw new InvalidOperationException("请绑定本章的预览 Shader，并检查当前图形 API。");
            if (!SystemInfo.supportsInstancing)
                throw new NotSupportedException("当前设备不支持 GPU 实例化。");

            picture = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32)
                { name = "Lesson Preview" };
            if (!picture.Create()) throw new InvalidOperationException("无法创建预览纹理。");
            preview = new GameObject("Lesson Camera", typeof(Camera)).GetComponent<Camera>();
            preview.enabled = false;
            preview.transform.SetParent(transform, false);
            preview.transform.position = new Vector3(0, 0, -10);
            preview.orthographic = true;
            preview.orthographicSize = 5;
            preview.nearClipPlane = 0.1f;
            preview.farClipPlane = 100;
            preview.targetTexture = picture;
            preview.aspect = 1;
            preview.clearFlags = CameraClearFlags.SolidColor;
            preview.backgroundColor = new Color32(11, 22, 41, 255);
            preview.cullingMask = 1 << PreviewLayer;
            preview.allowHDR = false;
            preview.allowMSAA = false;
            preview.useOcclusionCulling = false;
            Cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            material = new Material(previewShader) { enableInstancing = true };
            Configure();
            ready = true;
        }

        // Graphics.Draw 系列只为当前帧提交一次工作。参数不变时，计算结果可以跨帧保留。
        protected void Update()
        {
            if (!ready) return;
            RenderFrame();
            // 专用相机禁用自动渲染，在绘制提交后更新预览，再由主相机显示界面。
            preview.Render();
        }

        protected void Show(string caption, string details)
            => view.Show(picture, caption, details);

        protected sealed override void ReleaseResources()
        {
            ready = false;
            ReleaseLesson();
            if (preview != null)
            {
                preview.enabled = false;
                preview.targetTexture = null;
                Destroy(preview.gameObject);
                preview = null;
            }
            if (picture != null)
            {
                picture.Release();
                Destroy(picture);
                picture = null;
            }
            if (material != null)
            {
                Destroy(material);
                material = null;
            }
        }
    }
}
