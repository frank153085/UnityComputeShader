using UnityEngine;

namespace ComputeShaderTutorial.Chapter07
{
    public class PipelineLab : ComputeLesson
    {
        private readonly float[] gains = { 0.5f, 1f, 2f };
        private int order, gainIndex, stage;

        protected override void Setup()
        {
            PrepareImage(true);
            order = 0;
            gainIndex = 2;
            stage = 2;
            view.Title("07", "两步处理的先后顺序");
            view.Options(0, "执行顺序", new[] { "亮度 → 反色", "反色 → 亮度" }, order,
                i => { order = i; Process(); });
            view.Options(1, "亮度倍率", new[] { "0.5", "1", "2" }, gainIndex,
                i => { gainIndex = i; Process(); });
            view.Options(2, "查看哪一步", new[] { "原图", "第一步", "第二步" }, stage,
                i => { stage = i; Preview(); });
            Process();
        }

        private void Process()
        {
            int gain = shader.FindKernel("Gain");
            int invert = shader.FindKernel("Invert");
            shader.SetFloat("_Gain", gains[gainIndex]);

            RunPass(order == 0 ? gain : invert, Source, Intermediate);
            RunPass(order == 0 ? invert : gain, Intermediate, Output);
            Preview();
        }

        private void RunPass(int kernel, Texture source, RenderTexture destination)
        {
            // 每个入口分别绑定。第二次调度直接读第一次写好的 GPU 纹理。
            shader.SetTexture(kernel, "_Source", source);
            shader.SetTexture(kernel, "_Result", destination);
            Dispatch2D(kernel, destination);
        }

        private void Preview()
        {
            string first = order == 0 ? "Gain" : "Invert";
            string second = order == 0 ? "Invert" : "Gain";
            Texture shown = stage == 0 ? (Texture)Source : stage == 1 ? Intermediate : Output;
            string caption = stage == 0 ? "原始输入" : stage == 1 ? "第一步    /    " + first : "第二步    /    " + second;
            view.Show(shown, caption, $"Source → {first} → {second}\n两次 Dispatch    ·    预览切换不重算");
        }
    }
}
