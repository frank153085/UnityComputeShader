# 《Unity Compute Shader 从入门到进阶》教学计划

[返回教程首页](../README.md) · [阅读第一章](01-Basics/01-初识ComputeShader.md) · [参考资料](References.md)

面向能读懂基本 C#、第一次接触 Compute Shader 的 Unity 开发者。无需先学 ShaderLab、CUDA 或整条渲染管线。学习进度由每篇的自测决定，不设学习时长。

**工程基线**为 Unity 2022.3.62f3、URP 14.0.12。每章至少交付一个可单独打开并播放的 Unity 场景。读者可以直接观察结果，也可以跟随文档从空场景复现。首次阅读可依次学习第 01–32 章，再从第 34 章继续，或按兴趣直接进入第六篇的独立选修项目。调试知识在用到时讲解，第七篇集中深入。

## 当前进度与续写入口

| 批次 | 章节 | 本批成果 | 进度 |
| --- | --- | --- | --- |
| 1 | 01–04 | 首页、基础调用、线程与索引可视化 | 已完成并验证 |
| 2 | 05–08 | 参数、纹理、多阶段图像处理 | 已完成并验证 |
| 3 | 09–16 | GPU 数据管理 | 已完成并验证 |
| 4 | 17–25 | 线程协作与并行算法 | 已完成并验证 |
| 5 | 26–33 | GPU 绘制与粒子系统 | 26–32 已完成并验证，33 待编写 |
| 6 | 34–41 | GPU 剔除、LOD 与草地 | 已完成并验证 |
| 7 | 42–47 | 独立选修项目 | 42、47 已完成并验证，43–46 待编写 |
| 8 | 48–54 | 调试、性能实验与跨平台检查 | 待编写 |

**当前交付**　42 / 54 章。第一至三篇、第五篇已完成。第四篇已写到间接调度，第六篇可选 Boids 鸟群或 GPU 光线追踪。可通过 [Unity 教程入口](../Assets/ComputeShaderTutorial/Editor/TutorialWindow.cs) 打开 42 个独立场景。各章末尾记录了验证环境和结果。

- 第 01 章　[正文](01-Basics/01-初识ComputeShader.md) · [场景](../Assets/ComputeShaderTutorial/01-Basics/Chapter01/Chapter01.unity) · [练习答案](Exercises/01.md)
- 第 02 章　[正文](01-Basics/02-ComputeShader的语法结构.md) · [场景](../Assets/ComputeShaderTutorial/01-Basics/Chapter02/Chapter02.unity) · [练习答案](Exercises/02.md)
- 第 03 章　[正文](01-Basics/03-线程与线程组.md) · [场景](../Assets/ComputeShaderTutorial/01-Basics/Chapter03/Chapter03.unity) · [练习答案](Exercises/03.md)
- 第 04 章　[正文](01-Basics/04-四种线程索引.md) · [场景](../Assets/ComputeShaderTutorial/01-Basics/Chapter04/Chapter04.unity) · [练习答案](Exercises/04.md)
- 第 05 章　[正文](01-Basics/05-CSharp参数传递.md) · [场景](../Assets/ComputeShaderTutorial/01-Basics/Chapter05/Chapter05.unity) · [练习答案](Exercises/05.md)
- 第 06 章　[正文](01-Basics/06-纹理读取与写入.md) · [场景](../Assets/ComputeShaderTutorial/01-Basics/Chapter06/Chapter06.unity) · [练习答案](Exercises/06.md)
- 第 07 章　[正文](01-Basics/07-多Kernel与计算流程.md) · [场景](../Assets/ComputeShaderTutorial/01-Basics/Chapter07/Chapter07.unity) · [练习答案](Exercises/07.md)
- 第 08 章　[正文](01-Basics/08-高斯模糊图像处理器.md) · [场景](../Assets/ComputeShaderTutorial/01-Basics/Chapter08/Chapter08.unity) · [练习答案](Exercises/08.md)
- 第 09 章　[正文](02-Buffer/09-初识ComputeBuffer.md) · [场景](../Assets/ComputeShaderTutorial/02-Buffer/Chapter09/Chapter09.unity) · [练习答案](Exercises/09.md)
- 第 10 章　[正文](02-Buffer/10-只读与可写缓冲区.md) · [场景](../Assets/ComputeShaderTutorial/02-Buffer/Chapter10/Chapter10.unity) · [练习答案](Exercises/10.md)
- 第 11 章　[正文](02-Buffer/11-CSharp与HLSL内存布局.md) · [场景](../Assets/ComputeShaderTutorial/02-Buffer/Chapter11/Chapter11.unity) · [练习答案](Exercises/11.md)
- 第 12 章　[正文](02-Buffer/12-GPU资源生命周期.md) · [场景](../Assets/ComputeShaderTutorial/02-Buffer/Chapter12/Chapter12.unity) · [练习答案](Exercises/12.md)
- 第 13 章　[正文](02-Buffer/13-同步与异步回读.md) · [场景](../Assets/ComputeShaderTutorial/02-Buffer/Chapter13/Chapter13.unity) · [练习答案](Exercises/13.md)
- 第 14 章　[正文](02-Buffer/14-Append与Consume.md) · [场景](../Assets/ComputeShaderTutorial/02-Buffer/Chapter14/Chapter14.unity) · [练习答案](Exercises/14.md)
- 第 15 章　[正文](02-Buffer/15-GraphicsBuffer与原始数据访问.md) · [场景](../Assets/ComputeShaderTutorial/02-Buffer/Chapter15/Chapter15.unity) · [练习答案](Exercises/15.md)
- 第 16 章　[正文](02-Buffer/16-Ping-Pong双缓冲.md) · [场景](../Assets/ComputeShaderTutorial/02-Buffer/Chapter16/Chapter16.unity) · [练习答案](Exercises/16.md)
- 第 17 章　[正文](03-ParallelProgramming/17-GPU硬件与执行模型.md) · [场景](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter17/Chapter17.unity) · [练习答案](Exercises/17.md)
- 第 18 章　[正文](03-ParallelProgramming/18-竞态条件与原子操作.md) · [场景](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter18/Chapter18.unity) · [练习答案](Exercises/18.md)
- 第 19 章　[正文](03-ParallelProgramming/19-groupshared共享内存.md) · [场景](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter19/Chapter19.unity) · [练习答案](Exercises/19.md)
- 第 20 章　[正文](03-ParallelProgramming/20-内存屏障与线程同步.md) · [场景](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter20/Chapter20.unity) · [练习答案](Exercises/20.md)
- 第 21 章　[正文](03-ParallelProgramming/21-并行归约.md) · [场景](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter21/Chapter21.unity) · [练习答案](Exercises/21.md)
- 第 22 章　[正文](03-ParallelProgramming/22-并行前缀和.md) · [场景](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter22/Chapter22.unity) · [练习答案](Exercises/22.md)
- 第 23 章　[正文](03-ParallelProgramming/23-流压缩.md) · [场景](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter23/Chapter23.unity) · [练习答案](Exercises/23.md)
- 第 24 章　[正文](03-ParallelProgramming/24-双调排序.md) · [场景](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter24/Chapter24.unity) · [练习答案](Exercises/24.md)
- 第 25 章　[正文](03-ParallelProgramming/25-空间哈希.md) · [场景](../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter25/Chapter25.unity) · [练习答案](Exercises/25.md)
- 第 26 章　[正文](04-GPURendering/26-计算与渲染Shader协作.md) · [场景](../Assets/ComputeShaderTutorial/04-GPURendering/Chapter26/Chapter26.unity) · [练习答案](Exercises/26.md)
- 第 27 章　[正文](04-GPURendering/27-GPUInstancing.md) · [场景](../Assets/ComputeShaderTutorial/04-GPURendering/Chapter27/Chapter27.unity) · [练习答案](Exercises/27.md)
- 第 28 章　[正文](04-GPURendering/28-顶点与实例编号.md) · [场景](../Assets/ComputeShaderTutorial/04-GPURendering/Chapter28/Chapter28.unity) · [练习答案](Exercises/28.md)
- 第 29 章　[正文](04-GPURendering/29-DrawProcedural.md) · [场景](../Assets/ComputeShaderTutorial/04-GPURendering/Chapter29/Chapter29.unity) · [练习答案](Exercises/29.md)
- 第 30 章　[正文](04-GPURendering/30-间接绘制参数.md) · [场景](../Assets/ComputeShaderTutorial/04-GPURendering/Chapter30/Chapter30.unity) · [练习答案](Exercises/30.md)
- 第 31 章　[正文](04-GPURendering/31-DrawMeshInstancedIndirect.md) · [场景](../Assets/ComputeShaderTutorial/04-GPURendering/Chapter31/Chapter31.unity) · [练习答案](Exercises/31.md)
- 第 32 章　[正文](04-GPURendering/32-DispatchIndirect.md) · [场景](../Assets/ComputeShaderTutorial/04-GPURendering/Chapter32/Chapter32.unity) · [练习答案](Exercises/32.md)
- 第 34 章　[正文](05-GPUDriven/34-GPU驱动渲染原理.md) · [场景](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter34/Chapter34.unity) · [练习答案](Exercises/34.md)
- 第 35 章　[正文](05-GPUDriven/35-距离剔除.md) · [场景](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter35/Chapter35.unity) · [练习答案](Exercises/35.md)
- 第 36 章　[正文](05-GPUDriven/36-视锥剔除.md) · [场景](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter36/Chapter36.unity) · [练习答案](Exercises/36.md)
- 第 37 章　[正文](05-GPUDriven/37-GPULOD选择.md) · [场景](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/Chapter37.unity) · [练习答案](Exercises/37.md)
- 第 38 章　[正文](05-GPUDriven/38-HiZ深度金字塔.md) · [场景](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter38/Chapter38.unity) · [练习答案](Exercises/38.md)
- 第 39 章　[正文](05-GPUDriven/39-遮挡剔除.md) · [场景](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter39/Chapter39.unity) · [练习答案](Exercises/39.md)
- 第 40 章　[正文](05-GPUDriven/40-URPRendererFeature集成.md) · [场景](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/Chapter40.unity) · [练习答案](Exercises/40.md)
- 第 41 章　[正文](05-GPUDriven/41-GPU草地.md) · [场景](../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter41/Chapter41.unity) · [练习答案](Exercises/41.md)
- 第 42 章　[正文](06-Applications/42-Boids鸟群.md) · [场景](../Assets/ComputeShaderTutorial/06-Applications/Chapter42/Chapter42.unity) · [练习答案](Exercises/42.md)
- 第 47 章　[正文](06-Applications/47-GPU光线追踪.md) · [场景](../Assets/ComputeShaderTutorial/06-Applications/Chapter47/Chapter47.unity) · [练习答案](Exercises/47.md)

**第一篇复习**　03–05 章先算有多少组、每个线程在哪，再决定要写什么颜色。06–08 章沿用同一张 257 × 257 的测试图，从逐像素滤镜过渡到多次调度和邻域读取。共用的[纹理与调度代码](../Assets/ComputeShaderTutorial/Common/ComputeLesson.cs)和[界面代码](../Assets/ComputeShaderTutorial/Common/LessonView.cs)放在 `Common/` 中。

**第二篇复习**　09–11 章学习数据上传、记录访问和布局检查，12–14 章处理生命周期、回读和可变长度结果，15–16 章对比顶点原地改写与双缓冲模拟。各章自行管理资源，共用[组件启停与调度](../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)和[数据面板](../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)。

**第三篇复习**　17–20 章先标出每个线程写入的地址，区分独占、原子更新、组内同步与跨组依赖。21–23 章对照归约、扫描与压缩，手算重复值在输出中的位置。24–25 章用 CPU 对照检查每轮比较和每个候选点。可用[第 25 章的篇末自测](03-ParallelProgramming/25-空间哈希.md)串起这些概念。

**第四篇复习**　26–29 章沿着一个顶点追踪计算、缓冲区和绘制的对应关系。30–32 章对照四字段非索引绘制、五字段网格绘制与三字段计算调度。重点看 [CopyCount 写入的字节偏移](04-GPURendering/30-间接绘制参数.md)和[命中数换算为组数](04-GPURendering/32-DispatchIndirect.md)的区别。

**第五篇复习**　用[全量基线](05-GPUDriven/34-GPU驱动渲染原理.md)核对候选、入选和提交数量。先让物体跨过视锥与 LOD 边界，再在[遮挡剔除](05-GPUDriven/39-遮挡剔除.md)中比较开关前后的画面。用[阶段快照](05-GPUDriven/40-URPRendererFeature集成.md)检查先后顺序，用[草地](05-GPUDriven/41-GPU草地.md)区分模型成本与可见数量。

**第六篇选修**　从[双缓冲](02-Buffer/16-Ping-Pong双缓冲.md)进入[鸟群](06-Applications/42-Boids鸟群.md)，对比同一步里读旧状态与写新状态的对象。或从[纹理](01-Basics/06-纹理读取与写入.md)和[缓冲区](02-Buffer/09-初识ComputeBuffer.md)进入[光线追踪](06-Applications/47-GPU光线追踪.md)，追踪一个像素的样本如何累积、何时需要清空。

**后续编写**　第 33 章用 GPU 粒子系统串起生成、更新、消亡与绘制。先用固定数量验证粒子状态和渲染位置，再让当前存活数决定调度和绘制规模。可从[第 32 章自测第 3 题](Exercises/32.md)继续。第 43–46 章的独立选修项目与第七篇尚待编写，保留原章号。

## 第一篇　Compute Shader 入门

| 章 | 主题 | 可运行的场景与观察目标 |
| --- | --- | --- |
| 01 | [初识 Compute Shader](01-Basics/01-初识ComputeShader.md) | 在 GPU 上给纹理填色，点击按钮观察整张图换色 |
| 02 | [Compute Shader 的语法结构](01-Basics/02-ComputeShader的语法结构.md) | 切换 RGBA 通道，观察写入的颜色分量 |
| 03 | [线程、线程组与 Dispatch](01-Basics/03-线程与线程组.md) | 显示组边界，切换组大小和纹理尺寸，检查边缘覆盖 |
| 04 | [四种线程索引](01-Basics/04-四种线程索引.md) | 切换全局、组、组内与展平索引，绘制渐变、网格和棋盘格 |
| 05 | [C# 参数传递](01-Basics/05-CSharp参数传递.md) | 调整圆心、半径和颜色，实时绘制圆形 |
| 06 | [纹理读取与写入](01-Basics/06-纹理读取与写入.md) | 对比原图、灰度、反色与亮度调整 |
| 07 | [多 Kernel 与计算流程](01-Basics/07-多Kernel与计算流程.md) | 切换图像处理顺序，查看每一步的中间纹理 |
| 08 | [阶段实践 · 图像处理器](01-Basics/08-高斯模糊图像处理器.md) | 组合横向、纵向高斯模糊，对照原图检查边缘 |

**自测**　给出任意宽高，能算出调度组数，说明越界线程如何处理，并追踪一个像素从输入到输出的过程。

## 第二篇　GPU 数据管理

| 章 | 主题 | 可运行的场景与观察目标 |
| --- | --- | --- |
| 09 | [初识 ComputeBuffer](02-Buffer/09-初识ComputeBuffer.md) | GPU 数组加法，逐项对照 CPU 结果 |
| 10 | [StructuredBuffer 与 RWStructuredBuffer](02-Buffer/10-只读与可写缓冲区.md) | 批量更新物体位置，对照只读输入和可写输出 |
| 11 | [C# 与 HLSL 内存布局](02-Buffer/11-CSharp与HLSL内存布局.md) | 可视化结构体字段偏移与步长，在提交前检测不匹配 |
| 12 | [GPU 资源生命周期](02-Buffer/12-GPU资源生命周期.md) | 重复启停、调整容量，观察资源创建、复用和释放次数 |
| 13 | [同步与异步回读](02-Buffer/13-同步与异步回读.md) | 对比 GetData 和 AsyncGPUReadback 的等待时间及结果延迟 |
| 14 | [Append 与 Consume](02-Buffer/14-Append与Consume.md) | 按阈值筛选数据，显示计数器与取出的元素 |
| 15 | [GraphicsBuffer 与原始数据访问](02-Buffer/15-GraphicsBuffer与原始数据访问.md) | 直接修改网格顶点，显示原网格和变形结果 |
| 16 | [Ping-Pong 双缓冲](02-Buffer/16-Ping-Pong双缓冲.md) | 单步推进生命游戏，观察两张纹理交替读写 |

**自测**　能解释谁拥有每个资源、何时可读写、是否需要回读，以及停用时应释放什么。

## 第三篇　GPU 并行编程

| 章 | 主题 | 可运行的场景与观察目标 |
| --- | --- | --- |
| 17 | [GPU 硬件与执行模型](03-ParallelProgramming/17-GPU硬件与执行模型.md) | 固定工作量，对比三种线程组的覆盖范围和 CPU 调用耗时 |
| 18 | [竞态条件与原子操作](03-ParallelProgramming/18-竞态条件与原子操作.md) | 让 4096 个线程写同一个计数器，比较普通加法和原子加法 |
| 19 | [groupshared 共享内存](03-ParallelProgramming/19-groupshared共享内存.md) | 用邻域求和检查组边界，对比两种写法的理论读取次数 |
| 20 | [内存屏障与线程同步](03-ParallelProgramming/20-内存屏障与线程同步.md) | 分阶段观察组内协作，标出跨组依赖需要拆分的位置 |
| 21 | [Parallel Reduction 并行归约](03-ParallelProgramming/21-并行归约.md) | 逐轮缩小数组，检查每轮部分和与最终总和 |
| 22 | [Prefix Sum 并行前缀和](03-ParallelProgramming/22-并行前缀和.md) | 单步展示前缀和，比较包含和排除当前元素两种结果 |
| 23 | [Stream Compaction 流压缩](03-ParallelProgramming/23-流压缩.md) | 将筛选标记变成连续的输出索引 |
| 24 | [Bitonic Sort 双调排序](03-ParallelProgramming/24-双调排序.md) | 按比较阶段播放柱状图，检查最终顺序 |
| 25 | [Spatial Hash 空间哈希](03-ParallelProgramming/25-空间哈希.md) | 移动查询点，比较两种桶数下的访问次数、候选与命中 |

**自测**　能定位竞争写入，区分组内同步和跨组依赖，并用小规模 CPU 结果验证算法。

## 第四篇　GPU 图形渲染

| 章 | 主题 | 可运行的场景与观察目标 |
| --- | --- | --- |
| 26 | [计算与渲染 Shader 协作](04-GPURendering/26-计算与渲染Shader协作.md) | 让计算着色器写位置，顶点着色器直接读取，驱动动态波面 |
| 27 | [GPU Instancing](04-GPURendering/27-GPUInstancing.md) | 用 289 个立方体比较逐个提交与分批实例化 |
| 28 | [SV_VertexID 与 SV_InstanceID](04-GPURendering/28-顶点与实例编号.md) | 给三角形按顶点或实例着色，追踪同一个角 |
| 29 | [DrawProcedural](04-GPURendering/29-DrawProcedural.md) | 从顶点缓冲区与索引表绘制螺旋彩带，叠加三角网格 |
| 30 | [Indirect Arguments 间接绘制参数](04-GPURendering/30-间接绘制参数.md) | 筛选花瓣，把 GPU 计数器写入四字段绘制命令 |
| 31 | [DrawMeshInstancedIndirect](04-GPURendering/31-DrawMeshInstancedIndirect.md) | 间接绘制立方体方阵，移动整批包围盒观察剔除 |
| 32 | [DispatchIndirect 间接调度](04-GPURendering/32-DispatchIndirect.md) | 由筛选数量生成下一轮组数，对照按需和全量调度 |
| 33 | 阶段实践 · GPU 粒子系统 | 调整发射率，观察生成、更新、消亡与绘制 |

**自测**　能画出从模拟数据到实例绘制的路径，并让 GPU 决定有效实例数。

## 第五篇　GPU Driven Rendering

| 章 | 主题 | 可运行的场景与观察目标 |
| --- | --- | --- |
| 34 | [GPU 驱动渲染原理](05-GPUDriven/34-GPU驱动渲染原理.md) | 切换方阵规模和波形，记录全量绘制基线 |
| 35 | [距离剔除](05-GPUDriven/35-距离剔除.md) | 移动筛选中心，检查圆周上的晶体能否保留 |
| 36 | [视锥剔除](05-GPUDriven/36-视锥剔除.md) | 对照俯视图与测试相机，观察跨越视锥边界的包围球 |
| 37 | [GPU LOD 选择](05-GPUDriven/37-GPULOD选择.md) | 调整分级距离，核对三种网格的实例数和三角形数 |
| 38 | [Hi-Z 深度金字塔](05-GPUDriven/38-HiZ深度金字塔.md) | 逐级检查深度归约，切换正向和反向深度 |
| 39 | [遮挡剔除](05-GPUDriven/39-遮挡剔除.md) | 移动遮挡墙，对照剔除前后的画面和提交数量 |
| 40 | [URP Renderer Feature 集成](05-GPUDriven/40-URPRendererFeature集成.md) | 移动着色时机，对比同一帧的阶段快照和最终纹理 |
| 41 | [阶段实践 · GPU 草地](05-GPUDriven/41-GPU草地.md) | 切换剔除和 LOD，核算草叶三角形数，观察叶尖随风摆动 |

**自测**　能区分距离、视锥和遮挡剔除的作用，并用参考视图检查漏绘。涉及 URP 资源时使用示例专属配置，保留原工程默认设置。

## 第六篇　综合应用实践（选修）

| 章 | 主题 | 可运行的场景与观察目标 |
| --- | --- | --- |
| 42 | [Boids 鸟群](06-Applications/42-Boids鸟群.md) | 单步跟踪 0 号鸟，分别调整分离、对齐和聚集权重 |
| 43 | 水波模拟 | 点击产生扰动，改变阻尼，观察波传播 |
| 44 | 布料模拟 | 拖动固定点，观察迭代次数对约束误差的影响 |
| 45 | SPH 流体模拟 | 显示邻居、密度与压力，跟踪多阶段数据流 |
| 46 | Marching Cubes | 调节等值面阈值，查看生成的网格与三角形数 |
| 47 | [GPU 光线追踪](06-Applications/47-GPU光线追踪.md) | 追踪阴影和反射，对比 1、16、64 次采样及相机转动后的重置 |

**自测**　能选一个项目，讲清输入、状态、计算阶段、渲染方式和最容易出错的边界情况。

## 第七篇　性能分析与优化

| 章 | 主题 | 可运行的场景与观察目标 |
| --- | --- | --- |
| 48 | RenderDoc 调试 | 捕获一帧，核对某次 Dispatch 前后的资源 |
| 49 | GPU 性能分析 | 可调负载，对照 Unity Profiler 与可用的厂商工具 |
| 50 | 内存访问优化 | 在相同输入、相同输出下比较 AoS 和 SoA |
| 51 | 线程组大小与占用率 | 更换 Kernel 配置，结合硬件计数器解释耗时 |
| 52 | 分支发散与寄存器压力 | 比较不同分支分布及临时变量使用方式 |
| 53 | Async Compute | 比较串行与异步队列的时间线，检查依赖与回退路径 |
| 54 | 跨平台与工程实践 | 检测功能、纹理格式和尺寸限制，对照不同图形 API 的输出 |

**自测**　能记录设备、图形 API、分辨率、预热方式和样本范围，先验证结果一致，再判断优化是否有效。未测平台不推断结果。

## 后续编写约定

### 文件和入口

- 每篇在 `Docs/` 和 `Assets/ComputeShaderTutorial/` 下使用对应的同名子目录，依次为 `01-Basics`、`02-Buffer`、`03-ParallelProgramming`、`04-GPURendering`、`05-GPUDriven`、`06-Applications`、`07-Optimization`。
- 章号用两位数字。正文命名为 `NN-标题.md`，答案放在 `Docs/Exercises/NN.md`，配图放在 `Docs/Images/ChapterNN/`。每章场景放在所属篇的 `ChapterNN/ChapterNN.unity`，脚本、着色器与场景放在一起。
- 首页只列已交付的章节。统一入口为 Unity 的 `Tools → Compute Shader Tutorial`。按目录和章号发现已交付内容，不创建空场景占位。导航文档、练习和源码全部使用仓库内相对链接。
- 核心代码保留原生 Unity API 和中文注释。显示及交互代码与学习重点分开，重复使用的辅助功能成熟后再移到 `Common/`。

### 每章交付清单

- [ ] 说明目标、前置知识和打开场景后应看到的结果，给出一次可立刻动手的操作。
- [ ] 从现象讲到原理，配图解或运行截图，给出从空场景复现的步骤。
- [ ] 链接完整源码，逐行解释本章首次出现的关键调用，标清 C# 与 HLSL 的对应关系。
- [ ] 场景资源已绑定，直接播放，允许修改参数、对照结果。理论章节也要能观察现象。
- [ ] 给出预测、操作、观察和解释，列出常见错误、定位方法与可恢复的修改。
- [ ] 提供自测、独立答案、章节总结、扩展阅读与下一章衔接。
- [ ] 在目标版本验证导入、编译、播放、交互、结果正确性和重新启用。记录环境、操作、结果、未验证项与平台限制。只做静态检查时明确标注。
- [ ] 更新首页、进度表、下一章衔接、术语及资料索引，检查 Markdown 链接和 Unity 引用。
