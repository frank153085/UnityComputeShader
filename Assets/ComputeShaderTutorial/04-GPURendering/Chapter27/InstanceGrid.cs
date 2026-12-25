using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter27
{
    public sealed class InstanceGrid : RenderLesson
    {
        private const int MaxSide = 17;
        private int side, limit, submissions;
        private bool instanced;
        private Mesh cube;
        private ComputeBuffer colors;
        private Matrix4x4[] matrices;
        private Matrix4x4[][] batches;

        protected override void Configure()
        {
            cube = Cube;
            colors = new ComputeBuffer(MaxSide * MaxSide, 4 * sizeof(float));
            material.SetBuffer("_Colors", colors);
            preview.transform.position = new Vector3(14, 24, -22);
            preview.transform.LookAt(Vector3.zero);
            preview.farClipPlane = 80;

            side = 16;
            limit = 64;
            instanced = true;
            view.Title("27", "立方体的提交次数");
            view.Options(0, "网格大小", new[] { "8 × 8", "16 × 16", "17 × 17" }, 1,
                i => { side = i == 0 ? 8 : 15 + i; BuildGrid(); });
            view.Options(1, "绘制方式    /    保持图案不变", new[] { "逐个提交", "实例化" }, 1,
                i => { instanced = i == 1; submissions = -1; });
            view.Options(2, "每批上限    /    仅对实例化生效", new[] { "64 个", "256 个" }, 0,
                i => { limit = i == 0 ? 64 : 256; SplitBatches(); });
            BuildGrid();
        }

        private void BuildGrid()
        {
            // CPU 决定每个实例的变换。每个格子都有一个唯一的整数编号。
            int count = side * side;
            float center = (side - 1) * 0.5f;
            matrices = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
            {
                float x = i % side - center, z = i / side - center;
                float ring = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                float y = (center - ring) * 0.32f - side * 0.06f;
                matrices[i] = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.identity,
                    Vector3.one * 0.86f);
            }
            preview.orthographicSize = side * 0.74f;
            // GPU 在切换网格时计算颜色，两种绘制方式读同一份数据。
            int kernel = shader.FindKernel("Paint");
            shader.SetInt("_Side", side);
            shader.SetBuffer(kernel, "_Colors", colors);
            Dispatch1D(kernel, count);
            material.SetInteger("_Side", side);
            SplitBatches();
        }

        private void SplitBatches()
        {
            // 每批只保留有效矩阵，最后一批不补零。每帧直接复用这些数组。
            int count = matrices.Length;
            batches = new Matrix4x4[(count + limit - 1) / limit][];
            for (int b = 0; b < batches.Length; b++)
            {
                int start = b * limit;
                int length = Mathf.Min(limit, count - start);
                batches[b] = new Matrix4x4[length];
                Array.Copy(matrices, start, batches[b], 0, length);
            }
            submissions = -1;
        }

        protected override void RenderFrame()
        {
            material.enableInstancing = instanced;
            int calls = 0;
            if (instanced)
            {
                foreach (var batch in batches)
                {
                    Graphics.DrawMeshInstanced(cube, 0, material, batch, batch.Length, null,
                        ShadowCastingMode.Off, false, PreviewLayer, preview, LightProbeUsage.Off);
                    calls++;
                }
            }
            else
            {
                foreach (var matrix in matrices)
                {
                    Graphics.DrawMesh(cube, matrix, material, PreviewLayer, preview,
                        0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
                    calls++;
                }
            }

            if (submissions == calls) return;
            submissions = calls;
            int last = instanced ? batches[batches.Length - 1].Length : 1;
            Show("台阶高度来自 CPU    /    颜色来自 GPU",
                $"立方体 {matrices.Length} 个    ·    每帧提交 {calls} 次\n最后一次绘制 {last} 个    ·    仅统计本例 API");
        }

        protected override void ReleaseLesson()
        {
            colors?.Release();
            colors = null;
            matrices = null;
            batches = null;
        }
    }
}
