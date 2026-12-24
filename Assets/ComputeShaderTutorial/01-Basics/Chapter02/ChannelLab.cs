using UnityEngine;

namespace ComputeShaderTutorial.Chapter02
{
    public class ChannelLab : MonoBehaviour
    {
        [SerializeField] private ComputeShader shader;

        // 输入值直接传给 HLSL，界面同时显示这四个数。
        public static readonly Color Coral = new Color(1f, 0.25f, 0.1f, 0.5f);
        public RenderTexture Output { get; private set; }
        public Color InputColor { get; private set; }
        public int Channel { get; private set; }
        public string ErrorMessage { get; private set; }

        private int kernel;

        private void OnEnable()
        {
            ErrorMessage = null;
            if (shader == null)
                ErrorMessage = "请在 Channel Lab 组件中绑定 ChannelLab.compute。";
            else if (!SystemInfo.supportsComputeShaders ||
                     !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBFloat))
                ErrorMessage = "当前设备不支持计算着色器或 ARGBFloat 纹理写入。";
            else if (!shader.HasKernel("ShowChannel"))
                ErrorMessage = "请检查 ShowChannel 入口及着色器编译错误。";

            if (ErrorMessage != null)
            {
                Debug.LogError(ErrorMessage, this);
                return;
            }

            kernel = shader.FindKernel("ShowChannel");
            Output = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGBFloat);
            Output.enableRandomWrite = true;
            if (!Output.Create())
            {
                ErrorMessage = "创建输出纹理失败，请检查 GPU 和纹理格式。";
                Debug.LogError(ErrorMessage, this);
                Destroy(Output);
                Output = null;
                return;
            }

            Render(Coral, 0);
        }

        // 选色、调整 Alpha、切换通道都从这里提交一次计算。
        public void Render(Color color, int channel)
        {
            if (Output == null)
                return;

            InputColor = color;
            Channel = channel;

            shader.SetTexture(kernel, "_Result", Output);
            shader.SetVector("_Color", color);
            shader.SetInt("_Channel", channel);

            shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
            int groupsX = Mathf.CeilToInt(Output.width / (float)x);
            int groupsY = Mathf.CeilToInt(Output.height / (float)y);
            shader.Dispatch(kernel, groupsX, groupsY, 1);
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
