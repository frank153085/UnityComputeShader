using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter39
{
    public sealed class OcclusionCull : RenderLesson
    {
        private readonly Bounds bounds = new Bounds(new Vector3(0, 0, 3), new Vector3(10, 10, 6));
        private readonly uint[] fields = { 6, 0, 0, 0 };
        private HiZLevels pyramid;
        private ComputeBuffer objects, visible, args;
        private MaterialPropertyBlock walls;
        private int wallX, mode;
        private bool culling, showWalls;

        protected override void Configure()
        {
            if (!SystemInfo.supportsIndirectArgumentsBuffer)
                throw new System.NotSupportedException("当前设备不支持间接参数缓冲区。");
            wallX = 4;
            mode = 1;
            culling = showWalls = true;
            pyramid = new HiZLevels();
            var data = CreateObjects();
            objects = new ComputeBuffer(data.Length, 4 * sizeof(float));
            objects.SetData(data);
            visible = new ComputeBuffer(data.Length, sizeof(uint), ComputeBufferType.Append);
            args = new ComputeBuffer(4, sizeof(uint), ComputeBufferType.IndirectArguments);
            args.SetData(fields);
            material.SetBuffer("_Objects", objects);
            material.SetBuffer("_Visible", visible);
            material.SetInteger("_IsWall", 0);
            walls = new MaterialPropertyBlock();
            walls.SetInteger("_IsWall", 1);

            view.Title("39", "哪些圆片可以不画", 4);
            view.Options(0, "中间墙面的位置", new[] { "左移", "居中", "右移" }, 1,
                i => { wallX = 1 + 3 * i; Build(); });
            view.Options(1, "提交圆片前", new[] { "关闭剔除", "开启剔除" }, 1,
                i => { culling = i == 1; Cull(); });
            view.Options(2, "深度采样    /    开启剔除时生效", new[] { "只查 L0", "匹配尺寸", "再粗一级" }, 1,
                i => { mode = i; Cull(); });
            view.Options(3, "观察方式    /    只改变墙面绘制", new[] { "正常画面", "隐藏墙面" }, 0,
                i => { showWalls = i == 0; Refresh(); });
            Build();
        }

        // 4 × 4 个大区，每个大区内放 16 个小圆片、4 个中圆片或 1 个大圆片。
        private static Vector4[] CreateObjects()
        {
            var items = new List<Vector4>();
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                int size = 1 << ((x + 2 * y) % 3);
                for (int j = 0; j < 4; j += size)
                for (int i = 0; i < 4; i += size)
                {
                    float distance = (1 + 2 * ((3 * items.Count + x + y) % 4)) / 8f;
                    items.Add(new Vector4(4 * x + i, 4 * y + j, size, distance));
                }
            }
            return items.ToArray();
        }

        private void Build()
        {
            material.SetInteger("_WallX", wallX);
            pyramid.Build(shader, wallX, false);
            Cull();
        }

        private void Cull()
        {
            visible.SetCounterValue(0);
            int kernel = shader.FindKernel("Cull");
            shader.SetInt("_Mode", mode);
            shader.SetInt("_CullEnabled", culling ? 1 : 0);
            shader.SetBuffer(kernel, "_Objects", objects);
            shader.SetBuffer(kernel, "_Pyramid", pyramid.Depth);
            shader.SetBuffer(kernel, "_Visible", visible);
            Dispatch1D(kernel, objects.count);
            ComputeBuffer.CopyCount(visible, args, sizeof(uint));
            args.GetData(fields); // 仅为面板显示，绘制直接使用 args。
            Refresh();
        }

        private void Refresh()
        {
            int count = (int)fields[1];
            Show(showWalls ? "三面墙参与深度测试    /    对比开关画面" : "保留墙的深度数据    /    只显示提交的圆片",
                $"候选 {objects.count}    ·    提交 {count}    ·    剔除 {objects.count - count}\n" +
                (showWalls ? "用全量绘制检查是否漏画" : "空位表示这次没有提交该圆片"));
        }

        protected override void RenderFrame()
        {
            if (showWalls)
                Graphics.DrawProcedural(material, bounds, MeshTopology.Triangles, 6, 3, preview,
                    walls, ShadowCastingMode.Off, false, PreviewLayer);
            Graphics.DrawProceduralIndirect(material, bounds, MeshTopology.Triangles,
                args, 0, preview, null, ShadowCastingMode.Off, false, PreviewLayer);
        }

        protected override void ReleaseLesson()
        {
            pyramid?.Dispose();
            pyramid = null;
            objects?.Release();
            visible?.Release();
            args?.Release();
            objects = visible = args = null;
        }
    }
}
