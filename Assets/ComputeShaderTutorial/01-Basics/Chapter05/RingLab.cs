using UnityEngine;

namespace ComputeShaderTutorial.Chapter05
{
    public class RingLab : ComputeLesson
    {
        private readonly Color[] colors =
        {
            new Color(1f, 0.21f, 0.12f),
            new Color(0.015f, 0.64f, 0.52f),
            new Color(0.28f, 0.14f, 0.98f)
        };
        private Vector2 center;
        private float radius;
        private int colorIndex;
        private float thickness = 6f;

        protected override void Setup()
        {
            PrepareOutput(256, 256);
            center = new Vector2(128, 128);
            radius = 72;
            colorIndex = 0;
            view.Title("05", "用参数控制一个圆", 4);
            view.Slider(0, "圆心 X   /   px", 0, 256, (int)center.x, v => { center.x = v; Draw(); });
            view.Slider(1, "圆心 Y   /   px", 0, 256, (int)center.y, v => { center.y = v; Draw(); });
            view.Slider(2, "半径   /   px", 8, 120, (int)radius, v => { radius = v; Draw(); });
            view.Slider(3, "环宽   /   px", 1, 8, (int)thickness, v => { thickness = v; Draw(); });
            view.Options(4, "填充颜色", new[] { "珊瑚", "青绿", "蓝紫" }, colorIndex,
                i => { colorIndex = i; Draw(); });
            Draw();
        }

        private void Draw()
        {
            int kernel = shader.FindKernel("DrawCircle");
            shader.SetTexture(kernel, "_Result", Output);
            shader.SetVector("_Center", new Vector4(center.x, center.y, 0, 0));
            shader.SetFloat("_Radius", radius);
            shader.SetVector("_Color", colors[colorIndex]);
            shader.SetFloat("_Thickness", thickness);
            Dispatch2D(kernel, Output);

            view.Show(Output, "像素坐标    /    256 × 256 px",
                $"_Center = ({center.x}, {center.y})     _Radius = {radius}\n直径 {2 * radius} px");
        }
    }
}
