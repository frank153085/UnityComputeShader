using System;
using UnityEngine;

namespace ComputeShaderTutorial
{
    // 第二篇共用的界面与启停流程。每章自己管理所持有的 GPU 资源。
    public abstract class BufferLesson : MonoBehaviour
    {
        [SerializeField] protected ComputeShader shader;
        protected LessonView view;
        protected LessonBoard board;
        protected abstract void Setup();
        protected virtual void ReleaseResources() { }

        protected void OnEnable()
        {
            view = new LessonView(transform);
            board = new LessonBoard(view);
            try
            {
                if (shader == null)
                    throw new InvalidOperationException("请绑定本章的 Compute Shader。");
                if (!SystemInfo.supportsComputeShaders)
                    throw new NotSupportedException("当前设备不支持计算着色器。");
                Setup();
            }
            catch (Exception error)
            {
                ReleaseResources();
                view.ShowError(error.Message);
                Debug.LogException(error, this);
            }
        }

        protected void LateUpdate() => view.Resize();

        protected void OnDisable()
        {
            ReleaseResources();
            view?.Dispose();
            view = null;
            board = null;
        }

        // 一维任务的组深度与高度都为 1。第 09 章先手写一次，再在后续章节复用。
        protected void Dispatch1D(int kernel, int count)
        {
            if (count <= 0) return;
            shader.SetInt("_Count", count);
            shader.GetKernelThreadGroupSizes(kernel, out uint threads, out _, out _);
            int groups = 1 + (count - 1) / (int)threads;
            shader.Dispatch(kernel, groups, 1, 1);
        }
    }
}
