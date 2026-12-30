using System;
using UnityEngine;

namespace ComputeShaderTutorial
{
    // 16²、8²、4²、2²、1² 顺次存入同一缓冲区。每一级都有独立的写入范围。
    public sealed class HiZLevels : IDisposable
    {
        public const int Side = 16, LevelCount = 5;
        public ComputeBuffer Depth { get; private set; }

        public HiZLevels()
        {
            Depth = new ComputeBuffer(Offset(LevelCount), sizeof(float));
        }

        public static int Offset(int level)
        {
            int start = 0;
            for (int l = 0; l < level; l++)
            {
                int width = Side >> l;
                start += width * width;
            }
            return start;
        }

        public void Build(ComputeShader shader, int wallX, bool reversed)
        {
            int kernel = shader.FindKernel("BuildDepth");
            shader.SetBuffer(kernel, "_Depth", Depth);
            shader.SetInt("_WallX", wallX);
            shader.SetInt("_Reversed", reversed ? 1 : 0);
            for (int level = 0; level < LevelCount; level++)
            {
                int width = Side >> level;
                shader.SetInt("_Width", width);
                shader.SetInt("_DstOffset", Offset(level));
                shader.SetInt("_SrcOffset", level == 0 ? 0 : Offset(level - 1));
                int groups = (width + 7) / 8;
                shader.Dispatch(kernel, groups, groups, 1);
            }
        }

        public void Dispose()
        {
            Depth?.Release();
            Depth = null;
        }
    }
}
