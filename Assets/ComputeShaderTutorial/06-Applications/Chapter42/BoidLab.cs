using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter42
{
    public sealed class BoidLab : RenderLesson
    {
        private const int Count = 96;
        private const float Radius = 1.5f, Personal = 0.7f, Dt = 1f / 60f;
        private readonly int[] classes = new int[Count];
        private readonly Bounds bounds = new Bounds(Vector3.zero, new Vector3(10, 10, 2));
        private ComputeBuffer front, back, labels;
        private int stepKernel, inspectKernel, separation, alignment, cohesion, steps;
        private float accumulator;
        private bool playing;

        protected override void Configure()
        {
            front = new ComputeBuffer(Count, 4 * sizeof(float));
            back = new ComputeBuffer(Count, 4 * sizeof(float));
            labels = new ComputeBuffer(Count, sizeof(int));
            stepKernel = shader.FindKernel("Step");
            inspectKernel = shader.FindKernel("Inspect");
            separation = 3;
            alignment = 2;
            cohesion = 1;
            shader.SetFloat("_Radius", Radius);
            shader.SetFloat("_Personal", Personal);
            shader.SetFloat("_Dt", Dt);
            material.SetFloat("_Radius", Radius);
            material.SetFloat("_Personal", Personal);
            material.SetBuffer("_Labels", labels);

            view.Title("42", "鸟群的三条局部规则", 4);
            view.Slider(0, "分离    /    避开近邻", 0, 6, separation, v => separation = v);
            view.Slider(1, "对齐    /    跟随邻居方向", 0, 6, alignment, v => alignment = v);
            view.Slider(2, "聚集    /    靠向邻居中心", 0, 6, cohesion, v => cohesion = v);
            view.Options(3, "固定步长    /    重置保留权重",
                new[] { "暂停", "单步", "60 步", "播放", "重置" }, 0, Control);
            Control(4);
        }

        private void Control(int option)
        {
            playing = option == 3;
            accumulator = 0;
            if (option == 4)
            {
                var seed = new Vector4[Count];
                seed[0] = new Vector4(0, 0, 1, 0);
                for (int i = 1; i < Count; i++)
                {
                    // 黄金角排布方便重复实验，初始速度沿切线。
                    float a = i * 2.399963f, r = 0.42f * Mathf.Sqrt(i);
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    seed[i] = new Vector4(r * c, r * s, -s, c);
                }
                front.SetData(seed);
                steps = 0;
            }
            if (option == 1 || option == 2) Advance(option == 1 ? 1 : 60);
            Inspect();
        }

        private void Advance(int count)
        {
            shader.SetVector("_Weights", new Vector4(separation, alignment, cohesion, 0));
            for (int i = 0; i < count; i++)
            {
                shader.SetBuffer(stepKernel, "_Read", front);
                shader.SetBuffer(stepKernel, "_Write", back);
                Dispatch1D(stepKernel, Count);
                (front, back) = (back, front);
                steps++;
            }
        }

        private void Inspect()
        {
            // 用更新后的同一份快照决定邻居、圆心和鸟的位置。
            shader.SetBuffer(inspectKernel, "_Read", front);
            shader.SetBuffer(inspectKernel, "_Classes", labels);
            Dispatch1D(inspectKernel, Count);
            material.SetBuffer("_Birds", front);
            material.SetFloat("_TimeStep", steps * Dt);
            const string legend = "白色为 0 号，橙色为近邻，金色为其余邻居";
            if (playing)
            {
                Show(legend, "96 只鸟    ·    固定步长 1/60 秒\n暂停后读取 0 号的邻居数");
                return;
            }

            labels.GetData(classes);
            int nearby = 0, close = 0;
            foreach (int kind in classes)
            {
                if (kind == 1 || kind == 2) nearby++;
                if (kind == 2) close++;
            }
            Show(legend, $"第 {steps} 步    ·    0 号邻居 {nearby} 只    ·    其中近邻 {close} 只\n" +
                "外圈半径 1.5    ·    内圈半径 0.7");
        }

        protected override void RenderFrame()
        {
            if (playing)
            {
                // 每帧最多追四步，长帧时舍去多余时间，防止积压。
                accumulator = Mathf.Min(4 * Dt, accumulator + Time.deltaTime);
                int count = Mathf.FloorToInt(accumulator / Dt);
                if (count > 0)
                {
                    accumulator -= count * Dt;
                    Advance(count);
                    Inspect();
                }
            }
            // 0 号实例画观察圈与背景，其余实例各画一只鸟。
            Graphics.DrawProcedural(material, bounds, MeshTopology.Triangles,
                18, Count + 1, preview, null, ShadowCastingMode.Off, false, PreviewLayer);
        }

        protected override void ReleaseLesson()
        {
            front?.Release();
            back?.Release();
            labels?.Release();
            front = back = labels = null;
        }
    }
}
