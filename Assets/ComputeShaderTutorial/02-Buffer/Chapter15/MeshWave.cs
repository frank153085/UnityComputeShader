using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter15
{
    public sealed class MeshWave : BufferLesson
    {
        [SerializeField] private Shader previewShader;
        private const int Columns = 65, Rows = 33;
        private Mesh mesh;
        private GraphicsBuffer vertices;
        private Material material;
        private RenderTexture picture;
        private float amplitude;
        private int waves, stride, offset;
        private bool compare;

        protected override void Setup()
        {
            if (previewShader == null) throw new InvalidOperationException("请绑定网格预览 Shader。");
            amplitude = 0.6f;
            waves = 2;
            compare = true;
            CreateGrid();
            // 所有 CPU 端网格设置完成后，再获取底层顶点缓冲区。
            int stream = mesh.GetVertexAttributeStream(VertexAttribute.Position);
            stride = mesh.GetVertexBufferStride(stream);
            offset = mesh.GetVertexAttributeOffset(VertexAttribute.Position);
            vertices = mesh.GetVertexBuffer(stream);

            material = new Material(previewShader);
            picture = new RenderTexture(768, 768, 0);
            if (!picture.Create()) throw new InvalidOperationException("无法创建网格预览。");
            view.Title("15", "直接写入网格顶点");
            view.Options(0, "振幅", new[] { "0", "0.6", "1" }, 1,
                i => { amplitude = i == 1 ? 0.6f : i / 2f; Deform(); });
            view.Options(1, "波数", new[] { "1 道", "2 道", "4 道" }, 1,
                i => { waves = 1 << i; Deform(); });
            view.Options(2, "网格预览", new[] { "上下对照", "仅结果" }, 0,
                i => { compare = i == 0; Draw(); });
            Deform();
        }

        private void CreateGrid()
        {
            mesh = new Mesh { name = "Wave grid" };
            mesh.vertexBufferTarget |= GraphicsBuffer.Target.Raw;
            var points = new Vector3[Columns * Rows];
            var triangles = new int[(Columns - 1) * (Rows - 1) * 6];
            int t = 0;
            for (int z = 0; z < Rows; z++)
            for (int x = 0; x < Columns; x++)
            {
                int i = z * Columns + x;
                points[i] = new Vector3(2f * x / (Columns - 1) - 1, 0, 2f * z / (Rows - 1) - 1);
                if (z == Rows - 1 || x == Columns - 1) continue;
                triangles[t++] = i;
                triangles[t++] = i + Columns;
                triangles[t++] = i + 1;
                triangles[t++] = i + 1;
                triangles[t++] = i + Columns;
                triangles[t++] = i + Columns + 1;
            }
            mesh.vertices = points;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2.2f);
        }

        private void Deform()
        {
            int kernel = shader.FindKernel("Wave");
            shader.SetBuffer(kernel, "_Vertices", vertices);
            shader.SetInt("_Stride", stride);
            shader.SetInt("_Offset", offset);
            shader.SetFloat("_Amplitude", amplitude);
            shader.SetInt("_Waves", waves);
            Dispatch1D(kernel, mesh.vertexCount);
            Draw();
        }

        // 两次绘制共用同一个 GPU 网格。预览着色器可将 y 置零还原平面。
        private void Draw()
        {
            using (var cmd = new CommandBuffer { name = "Wave preview" })
            {
                cmd.SetRenderTarget(picture);
                cmd.ClearRenderTarget(false, true, new Color(0.008f, 0.017f, 0.04f, 1));
                var props = new MaterialPropertyBlock();
                if (compare)
                {
                    props.SetVector("_Panel", new Vector4(0, 0.49f, 1, 0));
                    cmd.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0, props);
                }
                props.SetVector("_Panel", compare ? new Vector4(1, -0.49f, 1, 0) : new Vector4(1, 0, 1.75f, 0));
                cmd.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0, props);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            view.Show(picture, compare ? "上方为初始平面    /    下方为 GPU 变形" : "GPU 变形网格",
                $"{Columns} × {Rows}    ·    {mesh.vertexCount} 个顶点\n步长 {stride} B    ·    Position 偏移 {offset} B");
        }

        protected override void ReleaseResources()
        {
            vertices?.Dispose();
            vertices = null;
            if (picture != null) { picture.Release(); Destroy(picture); }
            if (material != null) Destroy(material);
            if (mesh != null) Destroy(mesh);
            picture = null;
            material = null;
            mesh = null;
        }
    }
}
