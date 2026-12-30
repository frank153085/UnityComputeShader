using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial
{
    // 第 34–37 章的固定几何、相机与网格间接绘制。各章自己决定列表里放哪些下标。
    public static class DrivenCommon
    {
        public static void CheckSupport()
        {
            if (!SystemInfo.supportsIndirectArgumentsBuffer)
                throw new System.NotSupportedException("当前设备不支持间接参数缓冲区。");
        }

        // 两座共用底面的角锥。所有顶点到原点的距离不超过 1。
        public static Mesh Gem(int sides)
        {
            int n = 6 * sides;
            var vertices = new Vector3[n];
            var indices = new int[n];
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(i, sides), b = Ring((i + 1) % sides, sides);
                int k = i * 6;
                vertices[k] = Vector3.up;
                vertices[k + 1] = b;
                vertices[k + 2] = a;
                vertices[k + 3] = Vector3.down;
                vertices[k + 4] = a;
                vertices[k + 5] = b;
            }
            for (int i = 0; i < n; i++) indices[i] = i;
            var mesh = new Mesh { name = $"Crystal {sides}" };
            mesh.vertices = vertices;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Vector3 Ring(int i, int sides)
        {
            float angle = 2 * Mathf.PI * i / sides;
            return new Vector3(0.90f * Mathf.Cos(angle), 0, 0.90f * Mathf.Sin(angle));
        }

        public static void Overview(Camera camera, int side, bool overhead)
        {
            camera.transform.position = overhead ? new Vector3(0, 25, 0) : new Vector3(9, 18, -21);
            camera.transform.LookAt(Vector3.zero, overhead ? Vector3.forward : Vector3.up);
            camera.orthographicSize = side * (overhead ? 0.54f : 0.68f);
        }

        public static ComputeBuffer Arguments(Mesh mesh)
        {
            var args = new ComputeBuffer(5, sizeof(uint), ComputeBufferType.IndirectArguments);
            args.SetData(new uint[] { mesh.GetIndexCount(0), 0, mesh.GetIndexStart(0), mesh.GetBaseVertex(0), 0 });
            return args;
        }

        public static void Draw(Mesh mesh, Material material, ComputeBuffer args, int layer,
            Camera camera, MaterialPropertyBlock properties = null)
        {
            // 最大网格为 17 × 17，中心在原点。整批范围要覆盖每个实例的几何。
            var bounds = new Bounds(Vector3.zero, new Vector3(18, 6, 18));
            Graphics.DrawMeshInstancedIndirect(mesh, 0, material, bounds, args, 0, properties,
                ShadowCastingMode.Off, false, layer, camera, LightProbeUsage.Off);
        }
    }
}
