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

## 学习第 09–16 章时

对照工程里的 [BufferLesson.cs](../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) 读启停和一维调度。要看某个具体算法时，优先打开本章同名的 C# 和 HLSL 源码。表格和方块由 [LessonBoard.cs](../Assets/ComputeShaderTutorial/Common/LessonBoard.cs) 绘制。

| 章节 | 对照场景思考 | 推荐阅读 |
| --- | --- | --- |
| [09　数组加法](02-Buffer/09-初识ComputeBuffer.md) | 17 项整数一共多少字节，哪几行真的在传数据？ | [ComputeBuffer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.html)、[SetData](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.SetData.html) 与 [GetData](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.GetData.html) |
| [10　只读和可写](02-Buffer/10-只读与可写缓冲区.md) | 同为 ComputeBuffer，两个入口参数的读写权限由谁规定？ | [SetBuffer 的绑定方式](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetBuffer.html) 和 [Unity 计算着色器手册](https://docs.unity3d.com/2022.3/Documentation/Manual/class-ComputeShader.html) |
| [11　内存布局](02-Buffer/11-CSharp与HLSL内存布局.md) | 字段交换后为何总大小不变？ | [Marshal.OffsetOf](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.marshal.offsetof?view=net-8.0) 与 [结构化缓冲区的步长](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/GraphicsBuffer.Target.Structured.html) |
| [12　资源生命周期](02-Buffer/12-GPU资源生命周期.md) | 只读末项时，GetData 的源偏移以什么为单位？ | [局部回读](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.GetData.html) 和 [Release](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.Release.html) |
| [13　异步回读](02-Buffer/13-同步与异步回读.md) | 请求何时完成，返回的数据能保留多久？ | [AsyncGPUReadback.Request](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Rendering.AsyncGPUReadback.Request.html)、[请求的 GetData](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Rendering.AsyncGPUReadbackRequest.GetData.html) 和 [WaitForCompletion](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Rendering.AsyncGPUReadbackRequest.WaitForCompletion.html) |
| [14　追加与消费](02-Buffer/14-Append与Consume.md) | 哪个调用负责清零，哪个调用复制剩余数量？ | [SetCounterValue](https://docs.unity3d.com/cn/2022.3/ScriptReference/ComputeBuffer.SetCounterValue.html)、[CopyCount](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.CopyCount.html) 与 [ConsumeStructuredBuffer](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/sm5-object-consumestructuredbuffer) |
| [15　直接改写顶点](02-Buffer/15-GraphicsBuffer与原始数据访问.md) | 如何从 Position 找到正确的缓冲区和字节地址？ | [Mesh.GetVertexBuffer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh.GetVertexBuffer.html)、[属性偏移](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh.GetVertexAttributeOffset.html) 和 [HLSL Store3](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/sm5-object-rwbyteaddressbuffer-store3) |
| [16　双缓冲](02-Buffer/16-Ping-Pong双缓冲.md) | 为什么每次交换后都要重新绑定纹理？ | [Unity SetTexture](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetTexture.html) 与 [生命游戏的 B3/S23 规则](https://mail.conwaylife.com/wiki/GoL) |

**源码选读**　先在 [MinimalCompute 的 2022.3 分支](https://github.com/cinight/MinimalCompute/tree/2022.3) 中找同步与异步读取的调用位置，再对照本工程的 [ReadbackLab.cs](../Assets/ComputeShaderTutorial/02-Buffer/Chapter13/ReadbackLab.cs)，标出数据的申请者、请求发出位置和释放位置。接着读 [Catlike Coding 的 Compute Shaders](https://catlikecoding.com/unity/tutorials/basics/compute-shaders/)，观察怎样让绘制阶段使用 GPU 上保留的位置。

## 学习第 17–25 章时

先在场景里做一次预测，再读下面对应的图或 API 说明。GPU Gems 中的 CUDA 和早期图形着色器代码用于理解算法，工程中的 C# 绑定和 HLSL 入口以随章源码为准。

| 章节 | 对照场景思考 | 推荐阅读 |
| --- | --- | --- |
| [17　执行模型](03-ParallelProgramming/17-GPU硬件与执行模型.md) | 线程组、波和通道分别描述什么？计时器包住了什么调用？ | [NVIDIA SIMT 执行模型](https://docs.nvidia.com/cuda/cuda-programming-guide/03-advanced/advanced-kernel-programming.html)、[HLSL 波宽](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/wavegetlanecount) 和 [Unity GPU Profiler](https://docs.unity3d.com/2022.3/Documentation/Manual/ProfilerGPU.html) |
| [18　原子计数](03-ParallelProgramming/18-竞态条件与原子操作.md) | 哪次写入需要原子性？能否据此判断其他线程都已完成？ | [InterlockedAdd 的参数和同步限制](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/interlockedadd) |
| [19　共享缓存](03-ParallelProgramming/19-groupshared共享内存.md) | 每组的缓存属于谁？组内编号怎样映射到缓存槽？ | [groupshared 声明](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/dx-graphics-hlsl-variable-syntax) 和 [SV_GroupIndex](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/sv-groupindex) |
| [20　同步](03-ParallelProgramming/20-内存屏障与线程同步.md) | 哪种依赖可以用组内会合解决，哪种要留给后续调度？ | [组内屏障](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/groupmemorybarrierwithgroupsync) 和 [Unity 资源依赖](https://docs.unity3d.com/cn/2022.3/ScriptReference/Rendering.GraphicsFence.html) |
| [21　归约](03-ParallelProgramming/21-并行归约.md) | 能否把每轮都写回全局内存的版本改成先在组内求和？ | [NVIDIA 并行归约讲义（PDF）](https://developer.download.nvidia.com/assets/cuda/files/reduction.pdf) |
| [22　前缀和](03-ParallelProgramming/22-并行前缀和.md) | 间距翻倍时，每项已经覆盖了多少个输入？ | [GPU Gems 3 第 39 章的扫描示意图](https://developer.nvidia.com/gpugems/gpugems3/part-vi-gpu-computing/chapter-39-parallel-prefix-sum-scan-cuda) |
| [23　保序筛选](03-ParallelProgramming/23-流压缩.md) | 保留标记怎样变成无冲突的写入地址？ | [GPU Gems 3 第 39 章的流压缩应用](https://developer.nvidia.com/gpugems/gpugems3/part-vi-gpu-computing/chapter-39-parallel-prefix-sum-scan-cuda) 和 [GPU Gems 2 第 36 章](https://developer.nvidia.com/gpugems/gpugems2/part-iv-general-purpose-computation-gpus-primer/chapter-36-stream-reduction) |
| [24　排序网络](03-ParallelProgramming/24-双调排序.md) | 为什么前几轮会故意比较出降序段？ | [GPU Gems 2 第 46 章的双调排序网络](https://developer.nvidia.com/gpugems/gpugems2/part-vi-simulation-and-numerical-algorithms/chapter-46-improved-gpu-sorting) |
| [25　空间查询](03-ParallelProgramming/25-空间哈希.md) | 为什么桶变少时访问次数会增加，命中集合却应保持不变？ | [GPU Gems 3 第 32 章的空间划分](https://developer.nvidia.com/gpugems/gpugems3/part-v-physics-simulation/chapter-32-broad-phase-collision-detection-cuda) 和 [InterlockedExchange](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/interlockedexchange) |

**源码选读**　先对照 [ScanLab.compute](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter22/ScanLab.compute) 和 [CompactLab.compute](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter23/CompactLab.compute) 的扫描入口，跟踪一个下标怎样从求和变成写入位置。再到 [SpatialLab.compute](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter25/SpatialLab.compute) 找出每个点的桶头和下一个点如何连接。

## 学习第 26–32 章时

先看 [RenderLesson.cs](../Assets/ComputeShaderTutorial/Common/RenderLesson.cs) 中的预览相机，再打开各章的 `RenderFrame()` 看提交了什么。第 32 章回到计算阶段，打开 `GroupArgs.Run()`，从第一条筛选命令追到最后一次回读。

| 章节 | 对照场景思考 | 推荐阅读 |
| --- | --- | --- |
| [26　计算与渲染](04-GPURendering/26-计算与渲染Shader协作.md) | 两个入口的同名变量怎样指向同一块缓冲区？ | [计算入口绑定](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetBuffer.html)、[材质绑定](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Material.SetBuffer.html) 与 [Camera.Render](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Camera.Render.html) |
| [27　实例化](04-GPURendering/27-GPUInstancing.md) | 每批上限会怎样影响提交次数？ | [DrawMeshInstanced](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstanced.html)、[RenderMeshInstanced](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.RenderMeshInstanced.html) 和 [Frame Debugger](https://docs.unity3d.com/2022.3/Documentation/Manual/FrameDebugger.html) |
| [28　两个编号](04-GPURendering/28-顶点与实例编号.md) | 哪个编号选择格子，哪个编号选择三角形的角？ | [Microsoft 的系统值语义](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/dx-graphics-hlsl-semantics) 与 [顶点、实例编号](https://learn.microsoft.com/en-us/windows/win32/direct3d11/d3d10-graphics-programming-guide-input-assembler-stage-using) |
| [29　程序化绘制](04-GPURendering/29-DrawProcedural.md) | 8 段彩带为何有 18 个顶点却提交 48 个索引？ | [DrawProcedural 的两种重载](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawProcedural.html) 和 [索引缓冲区](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/GraphicsBuffer.Target.Index.html) |
| [30　间接绘制参数](04-GPURendering/30-间接绘制参数.md) | 复制计数时为什么要跳过 4 字节？ | [非索引间接绘制](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawProceduralIndirect.html) 与 [CopyCount](https://docs.unity3d.com/cn/2022.3/ScriptReference/ComputeBuffer.CopyCount.html) |
| [31　整批边界](04-GPURendering/31-DrawMeshInstancedIndirect.md) | 包围盒的尺寸改变，实例的位置会跟着变吗？ | [网格间接绘制](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstancedIndirect.html) 与 [Bounds.size](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Bounds-size.html) |
| [32　间接调度](04-GPURendering/32-DispatchIndirect.md) | 筛选出 9 项，为什么参数的第一个数可能是 2？ | [DispatchIndirect](https://docs.unity3d.com/cn/2022.3/ScriptReference/ComputeShader.DispatchIndirect.html)、[参数缓冲区类型](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBufferType.IndirectArguments.html) 与 [目标入口的组尺寸](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.GetKernelThreadGroupSizes.html) |

**源码选读**　并排打开 [DrawArgs.cs](../Assets/ComputeShaderTutorial/04-GPURendering/Chapter30/DrawArgs.cs) 和 [GroupArgs.cs](../Assets/ComputeShaderTutorial/04-GPURendering/Chapter32/GroupArgs.cs)，搜索 `CopyCount`，标出目标缓冲区和字节偏移。再看 [MinimalCompute 的 2022.3 分支](https://github.com/cinight/MinimalCompute/tree/2022.3) 中的粒子绘制示例，找出粒子数量由哪一步决定，为第 33 章做准备。

## 学习第 34–41 章时

| 章节 | 带着什么问题读 | 阅读入口 |
| --- | --- | --- |
| [34　全量基线](05-GPUDriven/34-GPU驱动渲染原理.md) | CPU 提供哪些字段，GPU 补上哪个字段？ | [DrawMeshInstancedIndirect 的参数](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstancedIndirect.html)和 [CopyCount 的目标偏移](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.CopyCount.html) |
| [35　距离剔除](05-GPUDriven/35-距离剔除.md) | 圆周上的点为什么刚好差四个？ | 在 [DistanceCull.compute](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter35/DistanceCull.compute) 找到半径平方的比较，手算四个坐标轴端点 |
| [36　视锥剔除](05-GPUDriven/36-视锥剔除.md) | 怎样获得测试相机的六个平面？ | [Unity 的 CalculateFrustumPlanes](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/GeometryUtility.CalculateFrustumPlanes.html)，对照脚本传入 GPU 的法线和常数项 |
| [37　分级](05-GPUDriven/37-GPULOD选择.md) | 每个列表有多少条记录，每条记录选用什么网格？ | 比较 [ChooseLod.cs](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/ChooseLod.cs) 和 [DrivenCommon.cs](../Assets/ComputeShaderTutorial/05-GPUDriven/DrivenCommon.cs) 的网格、计数和属性绑定 |
| [38　深度金字塔](05-GPUDriven/38-HiZ深度金字塔.md) | 怎样在不同深度方向保留最远值？ | [Unity 的平台深度差异](https://docs.unity3d.com/2022.3/Documentation/Manual/SL-PlatformDifferences.html)与 [Hi-Z 及非二次幂边界](https://miketuritzin.com/post/hierarchical-depth-buffers/) |
| [39　遮挡剔除](05-GPUDriven/39-遮挡剔除.md) | 粗查一级时哪些圆片会被多保留？ | 在 [OcclusionCull.compute](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter39/OcclusionCull.compute) 中追踪投影范围与查询层级，对照 [firstbithigh](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/firstbithigh) |
| [40　URP 集成](05-GPUDriven/40-URPRendererFeature集成.md) | 按哪个时机拍照才能看到上色结果？ | [URP 14 的 Renderer Feature](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/api/UnityEngine.Rendering.Universal.ScriptableRendererFeature.html)、[事件顺序](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/api/UnityEngine.Rendering.Universal.RenderPassEvent.html)和 [DispatchCompute](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Rendering.CommandBuffer.DispatchCompute.html) |
| [41　草地](05-GPUDriven/41-GPU草地.md) | 怎样让叶尖摆动，同时让根部固定？ | [GPU Gems 第 7 章](https://developer.nvidia.com/gpugems/gpugems/part-i-natural-effects/chapter-7-rendering-countless-blades-waving-grass)，对比 [GrassField.shader](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter41/GrassField.shader) 中的高度权重 |

## 学习第 42、47 章时

- **[Boids 鸟群](06-Applications/42-Boids鸟群.md)**　先读 [Craig Reynolds 的论文（PDF）](https://www.red3d.com/cwr/papers/1987/SIGGRAPH87.pdf) 中的三条局部规则，再对照 [Sebastian Lague 的计算着色器](https://github.com/SebLague/Boids/blob/master/Assets/Scripts/BoidCompute.compute) 与本工程的 [BoidLab.compute](../Assets/ComputeShaderTutorial/06-Applications/Chapter42/BoidLab.compute)，标出谁在寻找邻居，谁在更新位置。
- **[GPU 光线追踪](06-Applications/47-GPU光线追踪.md)**　从 [Ray Tracing in One Weekend](https://raytracing.github.io/books/RayTracingInOneWeekend.html) 的球体求交开始，在 [RayLab.compute](../Assets/ComputeShaderTutorial/06-Applications/Chapter47/RayLab.compute) 追踪一条光线。想理解增加样本如何影响像素估计，再看 [PBRT 的采样与积分](https://pbr-book.org/4ed/Sampling_and_Reconstruction/Sampling_and_Integration)。

## 开源项目与后续阅读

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
