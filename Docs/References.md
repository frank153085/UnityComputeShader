# 学习资料与源码阅读指南

[教程首页](../README.md) · [学习计划](StudyPlan.md) · [第一章](01-Basics/01-初识ComputeShader.md)

## 学习第一章时

先运行本工程的示例。带着下面的问题查阅资料，一次读对应段落即可。

| 想弄清楚的问题 | 推荐阅读 |
| --- | --- |
| Unity 如何调用 GPU 函数？ | [Unity 2022.3 计算着色器手册](https://docs.unity3d.com/cn/2022.3/Manual/class-ComputeShader.html)，读“计算着色器资源”和“调用计算着色器” |
| 为什么要先允许写入、再创建纹理？ | [RenderTexture.enableRandomWrite](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/RenderTexture-enableRandomWrite.html) |
| 传递纹理和传递颜色有什么区别？ | [SetTexture](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetTexture.html) 和 [SetVector](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetVector.html) |
| Dispatch 的数字怎样对应到像素坐标？ | [Unity Dispatch](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.Dispatch.html)、[Microsoft numthreads](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/sm5-attributes-numthreads)、[SV_DispatchThreadID](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/sv-dispatchthreadid) |
| 另一套项目如何组织同一类计算？ | [MinimalCompute 的 01_1_Basic](https://github.com/cinight/MinimalCompute/tree/2022.3/Assets/01_Compute_Texture/01_1_Basic)，查找 `FindKernel`、`SetTexture` 和 `Dispatch`，对照本章的三个调用 |

## 学习第二章时

先打开[第 02 章](01-Basics/02-ComputeShader的语法结构.md)，依次选择「原色」和「A」，再对照下列资料。

| 想弄清楚的问题 | 推荐阅读 |
| --- | --- |
| 为什么 `.ggg` 合法而 `.xgb` 不合法？ | [Microsoft Learn · HLSL 分量运算](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/dx-graphics-hlsl-per-component-math)，重点看向量的分量名称、重排与写入掩码 |
| 如何把一个模式编号传给 GPU？ | [Unity 2022.3 · SetInt](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetInt.html)，对照 [ChannelLab.cs](../Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.cs) 和 [ChannelLab.compute](../Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.compute) 里的 `_Channel` |
| 为什么写入 0.25，屏幕取色却未必是 64？ | [Unity 2022.3 · 线性或伽马工作流程](https://docs.unity3d.com/cn/2022.3/Manual/LinearRendering-LinearOrGammaWorkflow.html)，区分计算时的线性值和显示时的颜色编码 |

## 学习第 03–08 章时

先在场景里完成一次预测，再带着下表中的问题阅读资料。第 06–08 章共用[同一张测试图](../Assets/ComputeShaderTutorial/Common/TestPattern.cs)，可以一路追踪灰色块中的像素 `(48, 12)`。

| 章节 | 运行后要回答的问题 | 推荐阅读 |
| --- | --- | --- |
| [03　线程组](01-Basics/03-线程与线程组.md) | 多一列为什么多出一整列组？ | 对照 [Unity Dispatch](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.Dispatch.html) 和 [HLSL numthreads](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/sm5-attributes-numthreads) 的三个参数 |
| [04　索引](01-Basics/04-四种线程索引.md) | (13, 10) 为什么能对应到组内序号 21？ | 对照 [SV_DispatchThreadID](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/sv-dispatchthreadid) 与 [SV_GroupIndex](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/sv-groupindex) 的坐标换算 |
| [05　参数](01-Basics/05-CSharp参数传递.md) | 圆心和半径如何交给同一批线程？ | 查 [SetVector](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetVector.html) 和 [SetFloat](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetFloat.html)，再看 [saturate](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/dx-graphics-hlsl-saturate) 怎样限制边缘权重 |
| [06　纹理](01-Basics/06-纹理读取与写入.md) | 为什么读一个二维像素需要三个整数？ | 阅读 [HLSL Load](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/dx-graphics-hlsl-to-load) 中 Texture2D 的坐标说明 |
| [07　多 Kernel](01-Basics/07-多Kernel与计算流程.md) | 同名纹理为什么要在两次调度前分别绑定？ | 阅读 [Unity SetTexture](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetTexture.html)，对照 [PipelineLab.cs](../Assets/ComputeShaderTutorial/01-Basics/Chapter07/PipelineLab.cs) 中的 `RunPass` |
| [08　高斯模糊](01-Basics/08-高斯模糊图像处理器.md) | 为什么拆成两次扫描，哪些权重可以复用？ | [GPU Gems 3 第 40 章](https://developer.nvidia.com/gpugems/gpugems3/part-vi-gpu-computing/chapter-40-incremental-computation-gaussian)，先读高斯权重和一维滤波部分，再选读递推优化 |

## 随后续章节选读

| 篇 | 资料 | 阅读重点 |
| --- | --- | --- |
| 一、二 | [Catlike Coding · Compute Shaders](https://catlikecoding.com/unity/tutorials/basics/compute-shaders/) | 从 CPU 计算迁移到 GPU，了解缓冲区与绘制如何配合。原文使用 Unity 2020.3。 |
| 二 | [MinimalCompute 2022.3 分支](https://github.com/cinight/MinimalCompute/tree/2022.3) | 对照 `03_1`、`03_2` 的同步和异步回读，再读 `02_5`、`04_2` 的粒子绘制。优先使用 URP 场景。 |
| 三 | [GPU Gems 3 第 39 章](https://developer.nvidia.com/gpugems/gpugems3/part-vi-gpu-computing/chapter-39-parallel-prefix-sum-scan-cuda) | 画出每轮前缀和的数据依赖，CUDA 代码只作算法参考。 |
| 四 | [Unity Learn · URP 计算着色器](https://learn.unity.com/tutorial/urp-recipe-compute-shaders?version=6.2) | 追踪粒子数据如何从计算着色器传到绘制阶段。教程基于 Unity 6。 |
| 五 | [Unity URP 大规模草地渲染](https://github.com/ColinLeung-NiloCat/UnityURP-MobileDrawMeshInstancedIndirectExample) | 从 Core 目录跟踪粗剔除、实例筛选和间接绘制。使用旧版 URP，重点读流程。 |
| 六 | [Sebastian Lague · Boids](https://github.com/SebLague/Boids) | 对照 `BoidManager.cs` 和 `BoidCompute.compute`，找出每帧回读的位置。 |
| 六 | [Sebastian Lague · Fluid-Sim](https://github.com/SebLague/Fluid-Sim) | 先读二维模拟中 `FluidSim2D.cs` 的 `RunSimulationStep`，再对照各个 Kernel。 |
| 六 | [Keijiro · ComputeMarchingCubes](https://github.com/keijiro/ComputeMarchingCubes) | 观察等值面重建和网格写入，当前仓库使用 Unity 6。 |
| 七 | [Unity GPU Profiler](https://docs.unity3d.com/cn/2022.3/Manual/ProfilerGPU.html) 与 [RenderDoc 集成](https://docs.unity3d.com/cn/2022.3/Manual/RenderDocIntegration.html) | 对照耗时与资源内容，区分 CPU 提交和 GPU 执行。 |

外部项目可单独下载阅读。运行时按各自的编辑器和渲染管线版本打开，复用代码或资源前检查仓库许可。本教程无需导入这些项目。
