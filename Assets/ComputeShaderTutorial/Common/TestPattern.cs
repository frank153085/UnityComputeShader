using UnityEngine;

namespace ComputeShaderTutorial
{
    // 只在启用时生成一次线性测试图。保留奇数边长，检验最后一行和一列的处理。
    public static class TestPattern
    {
        public static Texture2D Create()
        {
            const int size = 257;
            var texture = new Texture2D(size, size, TextureFormat.RGBAFloat, false, true)
            {
                name = "Sunset test pattern",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = Pixel(x, y);

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Color Pixel(int x, int y)
        {
            // 已知色块用于手算。最后一格包含 1 像素宽的条纹。
            if (y < 24)
            {
                if (x < 32) return Color.black;
                if (x < 64) return new Color(0.25f, 0.25f, 0.25f);
                if (x < 96) return Color.red;
                if (x < 128) return Color.green;
                if (x < 160) return Color.blue;
                if (x < 192) return Color.white;
                return x % 2 == 0 ? Color.white : Color.black;
            }

            // 天空、太阳、两层山脊和水面提供渐变、曲边与水平细线。
            Color sky = Color.Lerp(new Color(1f, 0.32f, 0.09f), new Color(0.12f, 0.04f, 0.32f),
                                   (y - 96f) / 160f);
            if ((x - 164) * (x - 164) + (y - 166) * (y - 166) <= 42 * 42)
                sky = new Color(1f, 0.83f, 0.35f);
            if (y < 120 + 16 * Mathf.Sin(x * 0.032f) + 7 * Mathf.Cos(x * 0.081f))
                sky = new Color(0.19f, 0.045f, 0.19f);
            if (y < 99 + 0.34f * Mathf.Abs(x - 146) + 9 * Mathf.Sin(x * 0.069f))
                sky = new Color(0.022f, 0.034f, 0.115f);
            if (y >= 96) return sky;

            var water = Color.Lerp(new Color(0.012f, 0.045f, 0.14f), new Color(0.12f, 0.44f, 0.53f),
                                   (y - 24f) / 72f);
            if ((y % 5 == 0 || y % 11 == 0) &&
                Mathf.Abs(x - 164 - 7 * Mathf.Sin(y)) < 9 + (y * 17 % 31))
                return new Color(1f, 0.6f, 0.17f);
            return water;
        }
    }
}
