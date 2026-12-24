using UnityEngine;

namespace ComputeShaderTutorial.Chapter04
{
    public class ThreadIds : ComputeLesson
    {
        private readonly Vector2Int[] points = { new Vector2Int(7, 7), new Vector2Int(8, 7), new Vector2Int(13, 10) };
        private int mode, point;
        private bool mark;

        protected override void Setup()
        {
            PrepareOutput(32, 32);
            mode = 0;
            point = 2;
            mark = true;
            view.Title("04", "同一像素的四种编号");
            view.Options(0, "颜色来自哪个编号", new[] { "全局", "组号", "组内", "展平" }, mode,
                i => { mode = i; Draw(); });
            view.Options(1, "观察坐标   /   黄色像素", new[] { "(7, 7)", "(8, 7)", "(13, 10)" }, point,
                i => { point = i; Draw(); });
            view.Options(2, "标记覆盖原像素，隐藏后查看底色", new[] { "隐藏", "显示" }, 1,
                i => { mark = i == 1; Draw(); });
            Draw();
        }

        private void Draw()
        {
            Vector2Int p = points[point];
            int kernel = shader.FindKernel("Inspect");
            shader.SetTexture(kernel, "_Result", Output);
            shader.SetInt("_Mode", mode);
            shader.SetInts("_Probe", mark ? p.x : -1, mark ? p.y : -1);
            Dispatch2D(kernel, Output);

            // 界面用整除、取余复算观察点，不读取 GPU 内存。
            shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
            var group = new Vector2Int(p.x / (int)x, p.y / (int)y);
            var local = new Vector2Int(p.x % (int)x, p.y % (int)y);
            int index = local.y * (int)x + local.x;
            view.Show(Output, $"32 × 32 px    /    每组 {x} × {y}",
                $"全局 {p}     组号 {group}\n组内 {local}     展平 {index}");
        }
    }
}
