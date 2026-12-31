# Unity Compute Shader 从入门到进阶

第一次学 Compute Shader，先试着回答一个问题。**点击一次按钮后，谁给一张 512 × 512 纹理上的每个像素换了颜色？**

[从第 01 章开始](Docs/01-Basics/01-初识ComputeShader.md) · [第一篇实践 · 高斯模糊](Docs/01-Basics/08-高斯模糊图像处理器.md) · [第二篇 · GPU 数据管理](Docs/02-Buffer/09-初识ComputeBuffer.md) · [第三篇 · GPU 并行编程](Docs/03-ParallelProgramming/17-GPU硬件与执行模型.md) · [第四篇 · GPU 图形渲染](Docs/04-GPURendering/26-计算与渲染Shader协作.md) · [第五篇 · GPU 驱动渲染](Docs/05-GPUDriven/34-GPU驱动渲染原理.md) · [第六篇 · Boids 鸟群](Docs/06-Applications/42-Boids鸟群.md) · [GPU 光线追踪](Docs/06-Applications/47-GPU光线追踪.md) · [54 章学习计划与编写进度](Docs/StudyPlan.md) · [术语表](Docs/Glossary.md) · [学习资料与项目](Docs/References.md)

## 先运行，再读源码

1. 用 Unity **2022.3.62f3** 打开本工程，等待脚本编译完成。工程使用 **URP 14.0.12**。
2. 打开 **Tools → Compute Shader Tutorial**，在第 01 章点击 **打开场景**。也可以在 Project 窗口搜索 `Chapter01 t:Scene` 并双击。
3. 按 **Play**，切到 **Game**。先看到青绿色方块和「已提交 1 次」，再点一次「珊瑚」，观察方块和数字。
4. 回到[第一章](Docs/01-Basics/01-初识ComputeShader.md)，跟着一次点击读完 C# 和 HLSL。初次学习不需要安装额外插件。

## 可运行章节

已完成 **42 / 54 章**，包括第 01–32、34–42 和 47 章。每章都有独立场景、运行截图、练习和参考答案。切换章节前先停止播放。

### 第一篇　Compute Shader 入门

| 章节 | 动手做什么 | 场景 | 核心源码 |
| --- | --- | --- | --- |
| [01　初识 Compute Shader](Docs/01-Basics/01-初识ComputeShader.md) | 让 GPU 给纹理填色，观察提交次数 | [Chapter01.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter01/Chapter01.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.compute) |
| [02　Compute Shader 的语法结构](Docs/01-Basics/02-ComputeShader的语法结构.md) | 调整 Alpha、切换 RGBA 通道，预测写入的四个数 | [Chapter02.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter02/Chapter02.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.compute) |
| [03　线程、线程组与 Dispatch](Docs/01-Basics/03-线程与线程组.md) | 切换组尺寸，把宽度从 512 改为 513，检查最后一列 | [Chapter03.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter03/Chapter03.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter03/GroupGrid.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter03/GroupGrid.compute) |
| [04　四种线程索引](Docs/01-Basics/04-四种线程索引.md) | 用同一个像素对照全局、组号、组内和展平索引 | [Chapter04.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter04/Chapter04.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter04/ThreadIds.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter04/ThreadIds.compute) |
| [05　C# 参数传递](Docs/01-Basics/05-CSharp参数传递.md) | 拖动圆心和半径，观察参数如何影响圆的轮廓 | [Chapter05.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter05/Chapter05.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter05/CircleLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter05/CircleLab.compute) |
| [06　纹理读取与写入](Docs/01-Basics/06-纹理读取与写入.md) | 从原图读像素，核对灰度、反色和亮度倍率 | [Chapter06.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter06/Chapter06.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter06/TextureLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter06/TextureLab.compute) |
| [07　多 Kernel 与计算流程](Docs/01-Basics/07-多Kernel与计算流程.md) | 交换亮度和反色的顺序，逐步检查中间结果 | [Chapter07.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter07/Chapter07.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter07/PipelineLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter07/PipelineLab.compute) |
| [08　阶段实践 · 图像处理器](Docs/01-Basics/08-高斯模糊图像处理器.md) | 分两次完成高斯模糊，比较复制边缘和补黑 | [Chapter08.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter08/Chapter08.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter08/GaussianLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter08/GaussianLab.compute) |

第一篇要求图形设备支持计算着色器和可随机写入的 `ARGBFloat` 纹理。第 06–08 章还用到 `RGBAFloat` 输入图，由[测试图脚本](Assets/ComputeShaderTutorial/Common/TestPattern.cs)在运行时生成。若运行异常，先看 Game 窗口提示和 Console，再按正文中的排查表定位。

### 第二篇　GPU 数据管理

第 09–11 章从一个数组下标读到一条记录的字节布局，第 12–14 章练习申请、回读和筛选。第 15、16 章分别通过网格和生命游戏判断能否原地更新数据。

| 章节 | 动手做什么 | 场景 | 核心源码 |
| --- | --- | --- | --- |
| [09　初识 ComputeBuffer](Docs/02-Buffer/09-初识ComputeBuffer.md) | 让 GPU 做数组加法，逐项核对 CPU 结果 | [Chapter09.unity](Assets/ComputeShaderTutorial/02-Buffer/Chapter09/Chapter09.unity) | [C#](Assets/ComputeShaderTutorial/02-Buffer/Chapter09/ArraySum.cs) · [HLSL](Assets/ComputeShaderTutorial/02-Buffer/Chapter09/ArraySum.compute) |
| [10　StructuredBuffer 与 RWStructuredBuffer](Docs/02-Buffer/10-只读与可写缓冲区.md) | 批量移动 20 个物体，检查只读输入 | [Chapter10.unity](Assets/ComputeShaderTutorial/02-Buffer/Chapter10/Chapter10.unity) | [C#](Assets/ComputeShaderTutorial/02-Buffer/Chapter10/MotionLab.cs) · [HLSL](Assets/ComputeShaderTutorial/02-Buffer/Chapter10/MotionLab.compute) |
| [11　C# 与 HLSL 内存布局](Docs/02-Buffer/11-CSharp与HLSL内存布局.md) | 查看字段在字节中的位置，拦截错位的布局 | [Chapter11.unity](Assets/ComputeShaderTutorial/02-Buffer/Chapter11/Chapter11.unity) | [C#](Assets/ComputeShaderTutorial/02-Buffer/Chapter11/LayoutLab.cs) · [HLSL](Assets/ComputeShaderTutorial/02-Buffer/Chapter11/LayoutLab.compute) |
| [12　GPU 资源生命周期](Docs/02-Buffer/12-GPU资源生命周期.md) | 反复扩容、复用与释放，核对资源计数 | [Chapter12.unity](Assets/ComputeShaderTutorial/02-Buffer/Chapter12/Chapter12.unity) | [C#](Assets/ComputeShaderTutorial/02-Buffer/Chapter12/LifetimeLab.cs) · [HLSL](Assets/ComputeShaderTutorial/02-Buffer/Chapter12/LifetimeLab.compute) |
| [13　同步与异步回读](Docs/02-Buffer/13-同步与异步回读.md) | 比较调用时间和数据到达时的帧差 | [Chapter13.unity](Assets/ComputeShaderTutorial/02-Buffer/Chapter13/Chapter13.unity) | [C#](Assets/ComputeShaderTutorial/02-Buffer/Chapter13/ReadbackLab.cs) · [HLSL](Assets/ComputeShaderTutorial/02-Buffer/Chapter13/ReadbackLab.compute) |
| [14　Append 与 Consume](Docs/02-Buffer/14-Append与Consume.md) | 按阈值筛选，取一个或取全部，观察计数器 | [Chapter14.unity](Assets/ComputeShaderTutorial/02-Buffer/Chapter14/Chapter14.unity) | [C#](Assets/ComputeShaderTutorial/02-Buffer/Chapter14/FilterStack.cs) · [HLSL](Assets/ComputeShaderTutorial/02-Buffer/Chapter14/FilterStack.compute) |
| [15　GraphicsBuffer 与原始数据访问](Docs/02-Buffer/15-GraphicsBuffer与原始数据访问.md) | 用字节地址改写网格顶点，观察波形 | [Chapter15.unity](Assets/ComputeShaderTutorial/02-Buffer/Chapter15/Chapter15.unity) | [C#](Assets/ComputeShaderTutorial/02-Buffer/Chapter15/MeshWave.cs) · [HLSL](Assets/ComputeShaderTutorial/02-Buffer/Chapter15/MeshWave.compute) |
| [16　Ping-Pong 双缓冲](Docs/02-Buffer/16-Ping-Pong双缓冲.md) | 单步推进生命游戏，对照当前代与上一代 | [Chapter16.unity](Assets/ComputeShaderTutorial/02-Buffer/Chapter16/Chapter16.unity) | [C#](Assets/ComputeShaderTutorial/02-Buffer/Chapter16/LifeLab.cs) · [HLSL](Assets/ComputeShaderTutorial/02-Buffer/Chapter16/LifeLab.compute) |

**第 14 章补充**　[四种结构化缓冲区怎么选](Docs/02-Buffer/14.1-四种结构化缓冲区的区别.md) 用同一个筛选示例对照 `StructuredBuffer`、`RWStructuredBuffer`、`AppendStructuredBuffer` 和 `ConsumeStructuredBuffer`。

第 13 章在不支持异步回读的设备上仍可试用同步路径。第 15 章还使用[网格预览着色器](Assets/ComputeShaderTutorial/02-Buffer/Chapter15/WavePreview.shader)。第 16 章需支持 `ARGBFloat` 随机写入。各章文末记录了实际验证范围。

### 第三篇　GPU 并行编程

先问每个线程读哪里、写哪里，再判断它需要等谁。第 17–20 章用计数和数组交换研究协作，第 21–23 章把求和变成保序筛选，第 24–25 章用排序和空间查询练习验证复杂算法。

| 章节 | 动手做什么 | 场景 | 核心源码 |
| --- | --- | --- | --- |
| [17　GPU 硬件与执行模型](Docs/03-ParallelProgramming/17-GPU硬件与执行模型.md) | 固定工作量，对比三种线程组的覆盖范围和 CPU 调用耗时 | [Chapter17.unity](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter17/Chapter17.unity) | [C#](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter17/GroupTiming.cs) · [HLSL](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter17/GroupTiming.compute) |
| [18　竞态条件与原子操作](Docs/03-ParallelProgramming/18-竞态条件与原子操作.md) | 让 4096 个线程写同一个计数器，比较普通加法和原子加法 | [Chapter18.unity](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter18/Chapter18.unity) | [C#](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter18/CounterLab.cs) · [HLSL](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter18/CounterLab.compute) |
| [19　groupshared 共享内存](Docs/03-ParallelProgramming/19-groupshared共享内存.md) | 用邻域求和检查组边界，对比两种写法的理论读取次数 | [Chapter19.unity](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter19/Chapter19.unity) | [C#](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter19/TileLab.cs) · [HLSL](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter19/TileLab.compute) |
| [20　内存屏障与线程同步](Docs/03-ParallelProgramming/20-内存屏障与线程同步.md) | 先在组内翻转，再跨组循环移位，追踪一个数的来源 | [Chapter20.unity](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter20/Chapter20.unity) | [C#](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter20/BarrierLab.cs) · [HLSL](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter20/BarrierLab.compute) |
| [21　Parallel Reduction 并行归约](Docs/03-ParallelProgramming/21-并行归约.md) | 让九个数两两相加，跟踪每一轮落单的尾项 | [Chapter21.unity](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter21/Chapter21.unity) | [C#](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter21/ReductionLab.cs) · [HLSL](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter21/ReductionLab.compute) |
| [22　Prefix Sum 并行前缀和](Docs/03-ParallelProgramming/22-并行前缀和.md) | 切换是否包含当前项，按间距 1、2、4 逐轮累加 | [Chapter22.unity](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter22/Chapter22.unity) | [C#](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter22/ScanLab.cs) · [HLSL](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter22/ScanLab.compute) |
| [23　Stream Compaction 流压缩](Docs/03-ParallelProgramming/23-流压缩.md) | 将标记变成连续下标，检查两个 7 是否保留原顺序 | [Chapter23.unity](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter23/Chapter23.unity) | [C#](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter23/CompactLab.cs) · [HLSL](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter23/CompactLab.compute) |
| [24　Bitonic Sort 双调排序](Docs/03-ParallelProgramming/24-双调排序.md) | 单步播放六轮比较交换，切换升序、降序与重复值 | [Chapter24.unity](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter24/Chapter24.unity) | [C#](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter24/BitonicLab.cs) · [HLSL](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter24/BitonicLab.compute) |
| [25　Spatial Hash 空间哈希](Docs/03-ParallelProgramming/25-空间哈希.md) | 移动查询点，比较两种桶数下的访问次数、候选与命中 | [Chapter25.unity](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter25/Chapter25.unity) | [C#](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter25/SpatialLab.cs) · [HLSL](Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter25/SpatialLab.compute) |

第三篇用小规模数据和同步回读显示中间结果。第 17 章区分提交和回读的 CPU 耗时，第 18 章特意保留有竞态的普通写入作为对照。运行时优先核对结果，耗时和竞态读数可能与截图不同。

### 第四篇　GPU 图形渲染

第 26–29 章先从一个顶点跟到一整批实例，再拆开彩带看三角形如何连接。第 30–32 章把绘制和调度命令排在一起，比较哪些字段能直接接收 GPU 计数，哪些字段要先换算成线程组数。

| 章节 | 动手做什么 | 场景 | 核心源码 |
| --- | --- | --- | --- |
| [26　计算与渲染 Shader 协作](Docs/04-GPURendering/26-计算与渲染Shader协作.md) | 让计算着色器写位置，顶点着色器直接读取，驱动动态波面 | [Chapter26.unity](Assets/ComputeShaderTutorial/04-GPURendering/Chapter26/Chapter26.unity) | [C#](Assets/ComputeShaderTutorial/04-GPURendering/Chapter26/WaveField.cs) · [计算](Assets/ComputeShaderTutorial/04-GPURendering/Chapter26/WaveField.compute) · [渲染](Assets/ComputeShaderTutorial/04-GPURendering/Chapter26/WaveField.shader) |
| [27　GPU Instancing](Docs/04-GPURendering/27-GPUInstancing.md) | 用 289 个立方体比较逐个提交与分批实例化 | [Chapter27.unity](Assets/ComputeShaderTutorial/04-GPURendering/Chapter27/Chapter27.unity) | [C#](Assets/ComputeShaderTutorial/04-GPURendering/Chapter27/InstanceGrid.cs) · [计算](Assets/ComputeShaderTutorial/04-GPURendering/Chapter27/InstanceGrid.compute) · [渲染](Assets/ComputeShaderTutorial/04-GPURendering/Chapter27/InstanceGrid.shader) |
| [28　SV_VertexID 与 SV_InstanceID](Docs/04-GPURendering/28-顶点与实例编号.md) | 给三角形按顶点或实例着色，追踪同一个角 | [Chapter28.unity](Assets/ComputeShaderTutorial/04-GPURendering/Chapter28/Chapter28.unity) | [C#](Assets/ComputeShaderTutorial/04-GPURendering/Chapter28/VertexIds.cs) · [计算](Assets/ComputeShaderTutorial/04-GPURendering/Chapter28/VertexIds.compute) · [渲染](Assets/ComputeShaderTutorial/04-GPURendering/Chapter28/VertexIds.shader) |
| [29　DrawProcedural](Docs/04-GPURendering/29-DrawProcedural.md) | 从顶点缓冲区与索引表绘制螺旋彩带，叠加三角网格 | [Chapter29.unity](Assets/ComputeShaderTutorial/04-GPURendering/Chapter29/Chapter29.unity) | [C#](Assets/ComputeShaderTutorial/04-GPURendering/Chapter29/RibbonDraw.cs) · [计算](Assets/ComputeShaderTutorial/04-GPURendering/Chapter29/RibbonDraw.compute) · [渲染](Assets/ComputeShaderTutorial/04-GPURendering/Chapter29/RibbonDraw.shader) |
| [30　Indirect Arguments 间接绘制参数](Docs/04-GPURendering/30-间接绘制参数.md) | 筛选花瓣，把 GPU 计数器写入四字段绘制命令 | [Chapter30.unity](Assets/ComputeShaderTutorial/04-GPURendering/Chapter30/Chapter30.unity) | [C#](Assets/ComputeShaderTutorial/04-GPURendering/Chapter30/DrawArgs.cs) · [计算](Assets/ComputeShaderTutorial/04-GPURendering/Chapter30/DrawArgs.compute) · [渲染](Assets/ComputeShaderTutorial/04-GPURendering/Chapter30/DrawArgs.shader) |
| [31　DrawMeshInstancedIndirect](Docs/04-GPURendering/31-DrawMeshInstancedIndirect.md) | 间接绘制立方体方阵，移动整批包围盒观察剔除 | [Chapter31.unity](Assets/ComputeShaderTutorial/04-GPURendering/Chapter31/Chapter31.unity) | [C#](Assets/ComputeShaderTutorial/04-GPURendering/Chapter31/MeshBounds.cs) · [计算](Assets/ComputeShaderTutorial/04-GPURendering/Chapter31/MeshBounds.compute) · [渲染](Assets/ComputeShaderTutorial/04-GPURendering/Chapter31/MeshBounds.shader) |
| [32　DispatchIndirect 间接调度](Docs/04-GPURendering/32-DispatchIndirect.md) | 由筛选数量生成下一轮组数，对照按需和全量调度 | [Chapter32.unity](Assets/ComputeShaderTutorial/04-GPURendering/Chapter32/Chapter32.unity) | [C#](Assets/ComputeShaderTutorial/04-GPURendering/Chapter32/GroupArgs.cs) · [计算](Assets/ComputeShaderTutorial/04-GPURendering/Chapter32/GroupArgs.compute) |

第 26–31 章共用[预览相机与渲染循环](Assets/ComputeShaderTutorial/Common/RenderLesson.cs)，在 URP 中以程序生成的数据和 Unity 内建立方体完成绘制，无需下载素材。第 30–32 章还要求设备支持间接参数缓冲区。第 32 章用[数据面板](Assets/ComputeShaderTutorial/Common/LessonBoard.cs)展示线程与计算结果。第 33 章 GPU 粒子系统留作本篇阶段实践。

### 第五篇　GPU 驱动渲染

学完第 32 章即可从第 34 章开始。先在全量绘制下记录规模，再分别验证距离、视锥、LOD 和遮挡判断。最后把这些数据与真实的绘制顺序、草地网格的开销联系起来。

| 章节 | 动手做什么 | 场景 | 核心源码 |
| --- | --- | --- | --- |
| [34　GPU 驱动渲染原理](Docs/05-GPUDriven/34-GPU驱动渲染原理.md) | 切换方阵规模和波形，记录全量绘制基线 | [Chapter34.unity](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter34/Chapter34.unity) | [C#](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter34/FullDraw.cs) · [计算](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter34/FullDraw.compute) · [渲染](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter34/FullDraw.shader) |
| [35　距离剔除](Docs/05-GPUDriven/35-距离剔除.md) | 移动筛选中心，检查圆周上的晶体能否保留 | [Chapter35.unity](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter35/Chapter35.unity) | [C#](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter35/DistanceCull.cs) · [计算](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter35/DistanceCull.compute) · [渲染](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter35/DistanceCull.shader) |
| [36　视锥剔除](Docs/05-GPUDriven/36-视锥剔除.md) | 对照俯视图与测试相机，观察跨越视锥边界的包围球 | [Chapter36.unity](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter36/Chapter36.unity) | [C#](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter36/FrustumCull.cs) · [计算](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter36/FrustumCull.compute) · [渲染](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter36/FrustumCull.shader) |
| [37　GPU LOD 选择](Docs/05-GPUDriven/37-GPULOD选择.md) | 调整分级距离，核对三种网格的实例数和三角形数 | [Chapter37.unity](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/Chapter37.unity) | [C#](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/ChooseLod.cs) · [计算](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/ChooseLod.compute) · [渲染](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/ChooseLod.shader) |
| [38　Hi-Z 深度金字塔](Docs/05-GPUDriven/38-HiZ深度金字塔.md) | 逐级检查深度归约，切换正向和反向深度 | [Chapter38.unity](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter38/Chapter38.unity) | [C#](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter38/DepthPyramid.cs) · [计算](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter38/DepthPyramid.compute) |
| [39　遮挡剔除](Docs/05-GPUDriven/39-遮挡剔除.md) | 移动遮挡墙，对照剔除前后的画面和提交数量 | [Chapter39.unity](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter39/Chapter39.unity) | [C#](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter39/OcclusionCull.cs) · [计算](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter39/OcclusionCull.compute) · [渲染](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter39/OcclusionCull.shader) |
| [40　URP Renderer Feature 集成](Docs/05-GPUDriven/40-URPRendererFeature集成.md) | 移动着色时机，对比同一帧的阶段快照和最终纹理 | [Chapter40.unity](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/Chapter40.unity) | [C#](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/FeatureLab.cs) · [计算](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/FeatureLab.compute) · [Feature](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/MapFeature.cs) |
| [41　阶段实践 · GPU 草地](Docs/05-GPUDriven/41-GPU草地.md) | 切换剔除和 LOD，核算草叶三角形数，观察叶尖随风摆动 | [Chapter41.unity](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter41/Chapter41.unity) | [C#](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter41/GrassField.cs) · [计算](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter41/GrassField.compute) · [渲染](Assets/ComputeShaderTutorial/05-GPUDriven/Chapter41/GrassField.shader) |

第 34–37、39、41 章需要间接绘制支持。第 40 章运行时会临时切换当前画质级别的 URP 管线，请单独打开该场景并保持画质级别不变。停用组件时恢复原管线。第 41 章单独运行，无需手动安装 Renderer Feature。

### 第六篇　综合应用实践（选修）

两个项目可独立学习。想了解多个对象如何彼此影响，从鸟群开始。想看一个像素怎样累积成图，从光线追踪开始。场景所需的几何和数据均由代码生成，无需下载额外素材。

| 章节 | 动手做什么 | 场景 | 核心源码 |
| --- | --- | --- | --- |
| [42　Boids 鸟群](Docs/06-Applications/42-Boids鸟群.md) | 单步跟踪 0 号鸟，分别调整分离、对齐和聚集权重 | [Chapter42.unity](Assets/ComputeShaderTutorial/06-Applications/Chapter42/Chapter42.unity) | [C#](Assets/ComputeShaderTutorial/06-Applications/Chapter42/BoidLab.cs) · [计算](Assets/ComputeShaderTutorial/06-Applications/Chapter42/BoidLab.compute) · [渲染](Assets/ComputeShaderTutorial/06-Applications/Chapter42/BoidLab.shader) |
| [47　GPU 光线追踪](Docs/06-Applications/47-GPU光线追踪.md) | 追踪阴影和反射，对比 1、16、64 次采样及相机转动后的重置 | [Chapter47.unity](Assets/ComputeShaderTutorial/06-Applications/Chapter47/Chapter47.unity) | [C#](Assets/ComputeShaderTutorial/06-Applications/Chapter47/RayLab.cs) · [计算](Assets/ComputeShaderTutorial/06-Applications/Chapter47/RayLab.compute) |

后续章节按[教学计划](Docs/StudyPlan.md)更新。原有 `SampleScene` 与构建场景列表保留，教学场景请从上面的入口单独打开。
