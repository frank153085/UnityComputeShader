using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter41
{
    public sealed class GrassField : RenderLesson
    {
        private const int Side = 160, Count = Side * Side, Blades = 4;
        private readonly Bounds bounds = new Bounds(new Vector3(0, 0, 4), new Vector3(27, 5, 27));
        private readonly Vector4[] planes = new Vector4[6];
        private readonly uint[] nearFields = new uint[5], farFields = new uint[5];
        private ComputeBuffer roots, nearList, farList, nearArgs, farArgs;
        private Mesh detailed, simple, ground, sky;
        private MaterialPropertyBlock nearProps, farProps, groundProps, skyProps;
        private int cull;
        private bool useLod, playing;
        private float time;

        protected override void Configure()
        {
            if (!SystemInfo.supportsIndirectArgumentsBuffer)
                throw new System.NotSupportedException("需要间接绘制支持。");
            preview.orthographic = false;
            preview.fieldOfView = 48;
            preview.transform.position = new Vector3(0, 2.15f, -8.5f);
            preview.transform.LookAt(new Vector3(0, 0.55f, 2));
            detailed = Tuft(3);
            simple = Tuft(1);
            ground = Ground();
            sky = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

            roots = new ComputeBuffer(Count, 16);
            nearList = new ComputeBuffer(Count, 16, ComputeBufferType.Append);
            farList = new ComputeBuffer(Count, 16, ComputeBufferType.Append);
            nearArgs = Arguments(detailed);
            farArgs = Arguments(simple);
            nearProps = Properties(1, nearList);
            farProps = Properties(2, farList);
            groundProps = Properties(0, roots);
            skyProps = Properties(-1, roots);

            // 根位置与镜头、风无关。整片草地只需播种一次。
            int scatter = shader.FindKernel("Scatter");
            shader.SetInt("_Side", Side);
            shader.SetBuffer(scatter, "_Seeds", roots);
            Dispatch1D(scatter, Count);

            cull = 2;
            useLod = true;
            playing = false;
            time = 0;
            view.Title("41", "风中的 GPU 草地", 4);
            view.Options(0, "可见性    /    球半径 1，距离上限 15",
                new[] { "全部", "仅视锥", "视锥和距离" }, 2, i => { cull = i; Classify(); });
            view.Options(1, "每丛四叶    /    9 单位处切换模型",
                new[] { "全高模", "按距分级" }, 1, i => { useLod = i == 1; Classify(); });
            view.Options(2, "着色    /    青色为高模，金色为低模",
                new[] { "自然色", "层级色" }, 0, i => material.SetInteger("_Debug", i));
            view.Options(3, "风    /    根部固定，叶尖摆幅最大",
                new[] { "静止", "吹拂" }, 0, i => { playing = i == 1; time = 0; });
            Classify();
        }

        private void Classify()
        {
            Plane[] frustum = GeometryUtility.CalculateFrustumPlanes(preview);
            for (int i = 0; i < 6; i++)
            {
                Vector3 normal = frustum[i].normal;
                planes[i] = new Vector4(normal.x, normal.y, normal.z, frustum[i].distance);
            }
            nearList.SetCounterValue(0);
            farList.SetCounterValue(0);
            int select = shader.FindKernel("SelectGrass");
            shader.SetVectorArray("_Planes", planes);
            shader.SetVector("_Eye", preview.transform.position);
            shader.SetInt("_CullMode", cull);
            shader.SetInt("_UseLod", useLod ? 1 : 0);
            shader.SetBuffer(select, "_Roots", roots);
            shader.SetBuffer(select, "_Near", nearList);
            shader.SetBuffer(select, "_Far", farList);
            Dispatch1D(select, Count);
            ComputeBuffer.CopyCount(nearList, nearArgs, sizeof(uint));
            ComputeBuffer.CopyCount(farList, farArgs, sizeof(uint));

            // 只在选项变化时回读面板统计，绘制直接使用 GPU 参数。
            nearArgs.GetData(nearFields);
            farArgs.GetData(farFields);
            uint n = nearFields[1], f = farFields[1];
            uint triangles = (nearFields[0] * n + farFields[0] * f) / 3;
            Show("仅统计草丛的提交量    /    不含地表与天空",
                $"高模 {n:N0}    ·    低模 {f:N0}    ·    共 {n + f:N0} 丛\n" +
                $"草叶三角形 {triangles:N0}    ·    全量 {Count:N0} 丛");
        }

        private static ComputeBuffer Arguments(Mesh mesh)
        {
            var buffer = new ComputeBuffer(5, sizeof(uint), ComputeBufferType.IndirectArguments);
            buffer.SetData(new[] { mesh.GetIndexCount(0), 0u, mesh.GetIndexStart(0), mesh.GetBaseVertex(0), 0u });
            return buffer;
        }

        private static MaterialPropertyBlock Properties(int kind, ComputeBuffer list)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetInteger("_Kind", kind);
            properties.SetBuffer("_Instances", list);
            return properties;
        }

        protected override void RenderFrame()
        {
            if (playing) time += Time.deltaTime;
            material.SetFloat("_Wind", time);
            // 天空和地表共用同一个着色器，用不同的属性块区分。
            Graphics.DrawMesh(sky, Matrix4x4.Translate(new Vector3(0, 1, 1)), material, PreviewLayer,
                preview, 0, skyProps, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
            Graphics.DrawMesh(ground, Matrix4x4.identity, material, PreviewLayer,
                preview, 0, groundProps, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
            Draw(detailed, nearArgs, nearProps);
            Draw(simple, farArgs, farProps);
        }

        private void Draw(Mesh mesh, ComputeBuffer args, MaterialPropertyBlock props)
        {
            Graphics.DrawMeshInstancedIndirect(mesh, 0, material, bounds, args, 0, props,
                ShadowCastingMode.Off, false, PreviewLayer, preview, LightProbeUsage.Off);
        }

        // 顶点的 x 表示左右边，y 是高度比例，z 是这丛里的叶片编号。
        private static Mesh Tuft(int segments)
        {
            var points = new Vector3[Blades * (2 * segments + 1)];
            var indices = new int[Blades * (2 * segments - 1) * 3];
            int v = 0, t = 0;
            for (int b = 0; b < Blades; b++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = v;
                    points[v++] = new Vector3(-1, s / (float)segments, b);
                    points[v++] = new Vector3(1, s / (float)segments, b);
                    indices[t++] = a; indices[t++] = a + 1; indices[t++] = a + 2;
                    if (s == segments - 1) continue;
                    indices[t++] = a + 2; indices[t++] = a + 1; indices[t++] = a + 3;
                }
                points[v++] = new Vector3(0, 1, b);
            }
            return new Mesh { name = "Tuft " + segments, vertices = points, triangles = indices };
        }

        private static Mesh Ground()
        {
            const int side = 65;
            var points = new Vector3[side * side];
            var indices = new int[6 * (side - 1) * (side - 1)];
            int t = 0;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector3(i % side * 0.5f - 16, 0, i / side * 0.5f - 8);
                if (i % side == side - 1 || i / side == side - 1) continue;
                indices[t++] = i; indices[t++] = i + side; indices[t++] = i + 1;
                indices[t++] = i + 1; indices[t++] = i + side; indices[t++] = i + side + 1;
            }
            return new Mesh { name = "Hills", vertices = points, triangles = indices, bounds = new Bounds(
                new Vector3(0, 0, 8), new Vector3(32, 3, 32)) };
        }

        protected override void ReleaseLesson()
        {
            roots?.Release();
            nearList?.Release();
            farList?.Release();
            nearArgs?.Release();
            farArgs?.Release();
            roots = nearList = farList = nearArgs = farArgs = null;
            if (detailed) Destroy(detailed);
            if (simple) Destroy(simple);
            if (ground) Destroy(ground);
        }
    }
}
