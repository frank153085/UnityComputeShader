using UnityEngine;

namespace ComputeShaderTutorial.Chapter01
{
    public class FirstCompute : MonoBehaviour
    {
        [SerializeField] private ComputeShader shader;

        public static readonly Color Teal = new Color(0.015f, 0.64f, 0.52f, 1f);
        public RenderTexture Output { get; private set; }
        public int DispatchCount { get; private set; }
        public string ErrorMessage { get; private set; }

        private int kernel;

        private void OnEnable()
        {
            DispatchCount = 0;
            ErrorMessage = null;

            // 1. 确认当前设备和场景引用可以运行本章。
            if (shader == null)
                ErrorMessage = "请在 First Compute 组件中绑定 FirstCompute.compute。";
            else if (!SystemInfo.supportsComputeShaders ||
                     !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBFloat))
                ErrorMessage = "当前设备不支持计算着色器或 ARGBFloat 纹理写入。";
            else if (!shader.HasKernel("Fill"))
                ErrorMessage = "找不到 Fill，请检查着色器入口和编译错误。";

            if (ErrorMessage != null)
            {
                Debug.LogError(ErrorMessage, this);
                return;
            }

            // 2. 找到入口，先允许按坐标写入，再创建 GPU 纹理。
            kernel = shader.FindKernel("Fill");
            Output = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGBFloat);
            Output.enableRandomWrite = true;
            if (!Output.Create())
            {
                ErrorMessage = "创建输出纹理失败，请检查图形设备和纹理格式。";
                Debug.LogError(ErrorMessage, this);
                Destroy(Output);
                Output = null;
                return;
            }

            // 3. 启用时只填充一次。选色按钮也调用同一个方法。
            Fill(Teal);
        }

        public void Fill(Color color)
        {
            if (Output == null)
                return;

            shader.SetTexture(kernel, "_Result", Output);
            shader.SetVector("_Color", color);

            // 从 HLSL 查询每组尺寸，向上取整以覆盖最右列和最下方的边缘。
            shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
            int groupsX = Mathf.CeilToInt(Output.width / (float)x);
            int groupsY = Mathf.CeilToInt(Output.height / (float)y);
            shader.Dispatch(kernel, groupsX, groupsY, 1);
            DispatchCount++;
        }

        private void OnDisable()
        {
            if (Output == null)
                return;

            Output.Release();
            Destroy(Output);
            Output = null;
        }
    }
}
