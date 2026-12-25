using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter26
{
    public sealed class WaveField : RenderLesson
    {
        private const int Side = 33;
        private Mesh grid;
        private ComputeBuffer positions;
        private int kernel, pattern;
        private float amplitude, phase;
        private bool playing;

        protected override void Configure()
        {
            preview.transform.position = new Vector3(13, 21, -23);
            preview.transform.LookAt(Vector3.zero);
            preview.orthographicSize = 11.8f;
            preview.farClipPlane = 80;
            grid = CreateGrid();
            positions = new ComputeBuffer(Side * Side, 4 * sizeof(float));
            kernel = shader.FindKernel("Wave");
            material.enableInstancing = false;
            material.SetBuffer("_Positions", positions);
            material.SetInteger("_Side", Side);

            pattern = 0;
            amplitude = 1.6f;
            phase = 0;
            playing = false;
            view.Title("26", "一份位置，两段着色器");
            view.Options(0, "波形", new[] { "环形波", "斜向波" }, 0,
                i => { pattern = i; Calculate(); });
            view.Options(1, "振幅    /    世界单位", new[] { "0", "0.8", "1.6" }, 2,
                i => { amplitude = i * 0.8f; Calculate(); });
            view.Options(2, "相位    /    选角度可停止播放", new[] { "0°", "90°", "180°", "播放" }, 0,
                i => { playing = i == 3; if (!playing) phase = i * Mathf.PI * 0.5f; Calculate(); });
            Calculate();
            Show("蓝色为低处，金色为高处    /    33 × 33",
                "1,089 个位置    ·    每项 16 字节\n计算写入位置，顶点着色器直接读取");
        }

        // CPU 只准备连接关系和整数格点编号。最终位置来自 GPU。
        private Mesh CreateGrid()
        {
            var tags = new Vector3[Side * Side];
            var indices = new int[(Side - 1) * (Side - 1) * 6];
            int t = 0;
            for (int z = 0; z < Side; z++)
            for (int x = 0; x < Side; x++)
            {
                int i = z * Side + x;
                tags[i] = new Vector3(x, 0, z);
                if (x == Side - 1 || z == Side - 1) continue;
                indices[t++] = i;
                indices[t++] = i + Side;
                indices[t++] = i + 1;
                indices[t++] = i + 1;
                indices[t++] = i + Side;
                indices[t++] = i + Side + 1;
            }
            var mesh = new Mesh { name = "Wave lattice" };
            mesh.vertices = tags;
            mesh.triangles = indices;
            // 剔除时要覆盖实际波面，不能直接使用编号的范围。
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(16.2f, 3.4f, 16.2f));
            return mesh;
        }

        private void Calculate()
        {
            shader.SetInt("_Side", Side);
            shader.SetInt("_Pattern", pattern);
            shader.SetFloat("_Amplitude", amplitude);
            shader.SetFloat("_Phase", phase);
            shader.SetBuffer(kernel, "_Positions", positions);
            Dispatch1D(kernel, Side * Side);
        }

        protected override void RenderFrame()
        {
            if (playing)
            {
                phase = Mathf.Repeat(phase + Time.deltaTime * 2, 2 * Mathf.PI);
                Calculate();
            }
            // 网格只创建一次。即使波面静止，也要逐帧提交绘制。
            Graphics.DrawMesh(grid, Matrix4x4.identity, material, PreviewLayer, preview,
                0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }

        protected override void ReleaseLesson()
        {
            positions?.Release();
            positions = null;
            if (grid != null) Destroy(grid);
            grid = null;
        }
    }
}
