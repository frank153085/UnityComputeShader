using UnityEngine;

namespace ComputeShaderTutorial.Chapter36
{
    public sealed class FrustumCull : RenderLesson
    {
        private const int Side = 13, Count = Side * Side;
        private const float Radius = 0.44f;
        private readonly Vector4[] planes = new Vector4[6];
        private readonly uint[] fields = new uint[5];
        private Mesh mesh;
        private ComputeBuffer gems, visible, args, allArgs;
        private Camera testCamera;
        private RenderTexture testPicture;
        private MaterialPropertyBlock overview;
        private int centerX, fov, mode;

        protected override void Configure()
        {
            DrivenCommon.CheckSupport();
            mesh = DrivenCommon.Gem(8);
            gems = new ComputeBuffer(Count, 4 * sizeof(float));
            visible = new ComputeBuffer(Count, sizeof(uint), ComputeBufferType.Append);
            args = DrivenCommon.Arguments(mesh);
            allArgs = DrivenCommon.Arguments(mesh);
            allArgs.SetData(new uint[] { mesh.GetIndexCount(0), Count, 0, 0, 0 });
            material.SetBuffer("_Gems", gems);
            material.SetBuffer("_Visible", visible);
            material.SetFloat("_Radius", Radius);
            overview = new MaterialPropertyBlock();
            overview.SetInteger("_ShowAll", 1);
            DrivenCommon.Overview(preview, Side, true);

            // 独立的透视相机提供六个平面，俯视相机只用来观察分类。
            testPicture = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32);
            if (!testPicture.Create()) throw new System.InvalidOperationException("无法创建测试视图。");
            testCamera = new GameObject("Frustum Camera", typeof(Camera)).GetComponent<Camera>();
            testCamera.enabled = false;
            testCamera.transform.SetParent(transform, false);
            testCamera.CopyFrom(preview);
            testCamera.targetTexture = testPicture;
            testCamera.orthographic = false;
            testCamera.aspect = 1;
            testCamera.nearClipPlane = 5;
            testCamera.farClipPlane = 14;

            centerX = 0;
            fov = 36;
            mode = 0;
            view.Title("36", "用另一台相机看剔除");
            view.Options(0, "透视相机的 X 坐标", new[] { "−3", "0", "+3" }, 1,
                i => { centerX = (i - 1) * 3; Filter(); });
            view.Options(1, "垂直视场角", new[] { "24°", "36°", "52°" }, 1,
                i => { fov = i == 0 ? 24 : i == 1 ? 36 : 52; Filter(); });
            view.Options(2, "观察方式    /    不改变筛选结果", new[] { "全部判定", "只看保留", "测试相机" }, 0,
                i => { mode = i; RefreshView(); });
            Filter();
        }

        private void Filter()
        {
            testCamera.transform.position = new Vector3(centerX, 7, -9);
            testCamera.transform.LookAt(new Vector3(centerX, 0, 0));
            testCamera.fieldOfView = fov;
            Plane[] frustum = GeometryUtility.CalculateFrustumPlanes(testCamera);
            for (int i = 0; i < planes.Length; i++)
            {
                Vector3 n = frustum[i].normal;
                planes[i] = new Vector4(n.x, n.y, n.z, frustum[i].distance);
            }

            int kernel = shader.FindKernel("TestSpheres");
            visible.SetCounterValue(0);
            shader.SetVectorArray("_Planes", planes);
            shader.SetFloat("_Radius", Radius);
            shader.SetInt("_Side", Side);
            shader.SetBuffer(kernel, "_Gems", gems);
            shader.SetBuffer(kernel, "_Visible", visible);
            Dispatch1D(kernel, Count);
            ComputeBuffer.CopyCount(visible, args, sizeof(uint));
            args.GetData(fields);
            RefreshView();
        }

        private void RefreshView()
        {
            string title = mode == 2 ? "测试相机    /    只提交保留列表" : "俯视图    /    青色在内，金色跨界，灰蓝在外";
            string info = $"球半径 {Radius}    ·    近平面 5    ·    远平面 14\n" +
                          $"候选 {Count}    ·    保留 {fields[1]}    ·    剔除 {Count - fields[1]}";
            if (mode == 2) view.Show(testPicture, title, info);
            else Show(title, info);
        }

        protected override void RenderFrame()
        {
            if (mode == 2)
            {
                DrivenCommon.Draw(mesh, material, args, PreviewLayer, testCamera);
                testCamera.Render();
            }
            else if (mode == 0)
                DrivenCommon.Draw(mesh, material, allArgs, PreviewLayer, preview, overview);
            else
                DrivenCommon.Draw(mesh, material, args, PreviewLayer, preview);
        }

        protected override void ReleaseLesson()
        {
            if (testCamera != null)
            {
                testCamera.targetTexture = null;
                Destroy(testCamera.gameObject);
                testCamera = null;
            }
            if (testPicture != null)
            {
                testPicture.Release();
                Destroy(testPicture);
                testPicture = null;
            }
            gems?.Release();
            visible?.Release();
            args?.Release();
            allArgs?.Release();
            gems = visible = args = allArgs = null;
            if (mesh != null) Destroy(mesh);
            mesh = null;
        }
    }
}
