using UnityEngine;

namespace ComputeShaderTutorial.Chapter06
{
    public class TextureLab : ComputeLesson
    {
        private readonly float[] gains = { 0.5f, 1f, 1.5f, 2f };
        private int mode, gainIndex, display;

        protected override void Setup()
        {
            PrepareImage(false);
            mode = 1;
            gainIndex = 1;
            display = 2;
            view.Title("06", "逐像素处理图像");
            view.Options(0, "颜色处理", new[] { "保留 RGB", "灰度", "反色" }, mode,
                i => { mode = i; Process(); });
            view.Options(1, "亮度倍率   /   颜色处理后", new[] { "0.5", "1", "1.5", "2" }, gainIndex,
                i => { gainIndex = i; Process(); });
            view.Options(2, "查看", new[] { "原图", "结果", "左右对照" }, display,
                i => { display = i; Preview(); });
            Process();
        }

        private void Process()
        {
            int kernel = shader.FindKernel("Filter");
            // 同一坐标，从原图读，向另一张纹理写。反复操作不会累积修改。
            shader.SetTexture(kernel, "_Source", Source);
            shader.SetTexture(kernel, "_Result", Output);
            shader.SetInt("_Mode", mode);
            shader.SetFloat("_Gain", gains[gainIndex]);
            Dispatch2D(kernel, Output);
            Preview();
        }

        private void Preview()
        {
            string caption = display == 2 ? "左半原图    /    右半处理结果" : display == 0 ? "原图" : "处理结果";
            view.Show(display == 0 ? (Texture)Source : Output, caption,
                $"_Mode = {mode}     _Gain = {gains[gainIndex]}\n输入与输出均为 257 × 257 px",
                display == 2 ? Source : null);
        }
    }
}
