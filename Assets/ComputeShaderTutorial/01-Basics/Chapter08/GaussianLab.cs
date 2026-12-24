using UnityEngine;

namespace ComputeShaderTutorial.Chapter08
{
    public class GaussianLab : ComputeLesson
    {
        private readonly float[] sigmas = { 1f, 2f, 4f, 8f };
        private int sigmaIndex, edge, stage, radius;

        protected override void Setup()
        {
            PrepareImage(true);
            sigmaIndex = 2;
            edge = 0;
            stage = 3;
            view.Title("08", "两次扫描的高斯模糊");
            view.Options(0, "标准差 σ   /   px", new[] { "1", "2", "4", "8" }, sigmaIndex,
                i => { sigmaIndex = i; Process(); });
            view.Options(1, "边缘以外的采样值", new[] { "复制边缘", "补黑" }, edge,
                i => { edge = i; Process(); });
            view.Options(2, "预览阶段", new[] { "原图", "横向", "完成", "左右对照" }, stage,
                i => { stage = i; Preview(); });
            Process();
        }

        private void Process()
        {
            float sigma = sigmas[sigmaIndex];
            radius = Mathf.CeilToInt(3f * sigma);
            shader.SetFloat("_Sigma", sigma);
            shader.SetInt("_Radius", radius);
            shader.SetInt("_Edge", edge);

            RunPass(shader.FindKernel("Horizontal"), Source, Intermediate);
            RunPass(shader.FindKernel("Vertical"), Intermediate, Output);
            Preview();
        }

        private void RunPass(int kernel, Texture source, RenderTexture destination)
        {
            shader.SetTexture(kernel, "_Source", source);
            shader.SetTexture(kernel, "_Result", destination);
            Dispatch2D(kernel, destination);
        }

        private void Preview()
        {
            int taps = 2 * radius + 1;
            Texture shown = stage == 0 ? (Texture)Source : stage == 1 ? Intermediate : Output;
            string[] captions = { "原始输入", "横向模糊", "横向 + 纵向", "左半原图    /    右半高斯模糊" };
            view.Show(shown, captions[stage],
                $"半径 {radius} px    ·    每个方向 {taps} 个采样位置\n二维直接计算 {taps * taps}    /    分两次 {2 * taps}",
                stage == 3 ? Source : null);
        }
    }
}
