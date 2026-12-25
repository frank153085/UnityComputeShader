# 第 17 章　GPU 硬件与执行模型

[教程首页](../../README.md) · [上一章](../02-Buffer/16-Ping-Pong双缓冲.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/17.md)

**同一张 257 × 129 的网格，用 561 组和 153 组都能算完。组数少的那种，工作量也更小吗？** 先用纸笔算覆盖范围，再跟着 CPU 计时器看它究竟测到了哪一段。

[第 03 章](../01-Basics/03-线程与线程组.md)学过如何凑够线程，[第 13 章](../02-Buffer/13-同步与异步回读.md)看过同步回读的代价。第三篇从这里开始，把线程之间的关系也纳入考虑。读完本章，你应该能解释线程组和硬件执行单元的关系，并为三种配置设计一次公平的结果检查。

## 1　先运行，找出必须相同的数字

停止播放，通过 **Tools → Compute Shader Tutorial → 第 17 章 → 打开场景** 载入 [Chapter17.unity](../../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter17/Chapter17.unity)。也可以在 Project 里搜索 `Chapter17 t:Scene`。按 **Play**，切到 **Game**。

默认 **257 × 129**，高亮 **8 × 8**。先看每行的「一致」，三行都应该是 **33153 / 33153**。再看提交和回读两列，它们可以不同。

![三种线程组形状都正确写出 33153 项，8 × 8 覆盖到 264 × 136](../Images/Chapter17/start.png)

1. 点 **16 × 4**。高亮行改变，组数和提前返回的线程数有没有变？观察覆盖范围的宽和高。
2. 点 **16 × 16**。组数降到 153，提前返回的线程数却变多了。先猜原因。
3. 保持这个高亮，切换到 **512 × 256**。三种配置都会重测。核对每行的「一致」，再切换高亮确认每种配置都有 0 个线程提前返回。
4. 点几次 **重新测量**。哪一列能保证和截图完全相同？如果最快的一行换了位置，先别下结论。

![512 × 256 可被三种组尺寸整除，16 × 16 只需 512 组](../Images/Chapter17/change.png)

**对照源码**　[C# · GroupTiming.cs](../../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter17/GroupTiming.cs) · [HLSL · GroupTiming.compute](../../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter17/GroupTiming.compute) · [共用启停与调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) · [数据面板](../../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)

## 2　从组数推回实际启动的线程数

每一维都要单独向上取整。以 8 × 8 为例，宽度 257 需要 32 个整组再补一组，高度 129 需要 16 个整组再补一组。传给 [Dispatch](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.Dispatch.html) 的参数是 **组数** `(33, 17, 1)`。展开以后才得到 `264 × 136` 个线程位置。

| 每组形状 | 每组线程 | 组数 X × Y | 覆盖宽 × 高 | 启动线程 | 提前返回 |
| --- | ---: | --- | --- | ---: | ---: |
| 8 × 8 | 64 | 33 × 17 | 264 × 136 | 35,904 | 2,751 |
| 16 × 4 | 64 | 17 × 33 | 272 × 132 | 35,904 | 2,751 |
| 16 × 16 | 256 | 17 × 9 | 272 × 144 | 39,168 | 6,015 |

想起第 03 章右上角那块重叠区域了吗？最省事的算法是 **覆盖面积减有效面积**。想分边计算，也可以把右侧交给全高，上侧只算有效宽度。第一行是 `7 × 136 + 257 × 7 = 2751`，右上角已经归在右侧。

第三行每组容纳的线程是第一行的四倍。即使组数下降，最后一排空出的区域也可能更大。把数学上需要的 33,153 次写入和硬件需要处理的边界判断分开看。

## 3　硬件怎样执行一组线程

可以从三个尺度看同一个入口。

| 尺度 | 谁确定 | 本例怎么读 |
| --- | --- | --- |
| 整次调度 Dispatch | C# 指定各维组数 | 组 0 和组 1 可以独立推进，不能依靠组号推断完成顺序 |
| 线程组 Thread Group | HLSL 的 [numthreads](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/sm5-attributes-numthreads) | 同一组可以用组内共享内存和组内屏障，后两项在第 19、20 章实验 |
| 波 Wave，NVIDIA 称为 Warp | GPU 的执行架构 | 硬件将多个线程组织起来执行指令，每个线程对应一个通道（lane） |

拿 [NVIDIA 的 32 线程 warp](https://docs.nvidia.com/cuda/cuda-programming-guide/03-advanced/advanced-kernel-programming.html) 来算，64 个线程可以分成 2 个 warp，256 个线程可以分成 8 个。换到能以 64 个通道执行一波的设备，数字会变成 1 和 4。[波宽与硬件有关](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/wavegetlanecount)，本例没有查询波宽，也不要求使用 Wave 指令。

同一波的线程可以对各自的数据执行同一条指令。靠近图像右边界时，有些通道通过检查继续计算，另一些提前结束。继续工作时只启用部分通道，这种分支分歧可能降低利用率。**提前返回的线程数不能直接换算成损失的毫秒数**，整波都退出和每波只退出几个通道的影响可能很不一样。

硬件还可能让多个组同时驻留在计算单元上。当一波等待数据时，可以调度其他就绪的波。每个线程需要的寄存器和每组需要的共享内存都会限制能同时驻留的工作量。这个例子没有测量驻留率，也没有一种组形状能据此被选为通用最优。

## 4　只改分组，保留同一个计算公式

打开 `GroupTiming.compute`。三个入口各自声明组形状，都把全局坐标交给同一个函数。

```hlsl
#pragma kernel Grid8x8
#pragma kernel Grid16x4
#pragma kernel Grid16x16

RWStructuredBuffer<int> _Output;
int2 _Size;

void Evaluate(uint2 p)
{
    if (any(p >= uint2(_Size))) return;
    uint index = p.y * (uint)_Size.x + p.x;
    _Output[index] = 3 * (int)p.x + 5 * (int)p.y + 1;
}

[numthreads(8, 8, 1)]
void Grid8x8(uint3 id : SV_DispatchThreadID)
{
    Evaluate(id.xy);
}

[numthreads(16, 4, 1)]
void Grid16x4(uint3 id : SV_DispatchThreadID)
{
    Evaluate(id.xy);
}

[numthreads(16, 16, 1)]
void Grid16x16(uint3 id : SV_DispatchThreadID)
{
    Evaluate(id.xy);
}
```

`any` 表示任一坐标越界就返回。有效线程按 **实际宽度** 展平下标，每个线程只写一个独占位置。试着跟踪最后一个有效点 `(256, 128)`。

- 写入下标为 `128 × 257 + 256 = 33152`，刚好是数组的最后一项。
- 结果为 `3 × 256 + 5 × 128 + 1 = 1409`。
- 右边的 `(257, 128)` 仍可能有线程启动，但会在算下标之前退出。若漏了判断，前几行的右侧线程还有可能写到下一行的开头。

C# 的 `Measure()` 从每个入口读取真实尺寸，所以切换形状时不用手动改除数。

```csharp
int kernel = shader.FindKernel(kernels[k]);
shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
var s = new Sample { x = (int)x, y = (int)y, matches = values.Length };
s.groupsX = Mathf.CeilToInt(width / (float)x);
s.groupsY = Mathf.CeilToInt(height / (float)y);
shader.SetBuffer(kernel, "_Output", output);
```

这里先转换为浮点数再除。若先做整数除法，`257 / 8` 已经只剩 32，之后再调用 `CeilToInt` 就找不回最后一组。

## 5　两段计时各自测到了什么

打开 `GroupTiming.cs` 的内层循环。程序复用一只 `Stopwatch`，分别包住两个 CPU 调用。

```csharp
for (int i = 0; i < values.Length; i++) values[i] = -1;
output.SetData(values);
timer.Restart();
shader.Dispatch(kernel, s.groupsX, s.groupsY, 1);
timer.Stop();
double submit = timer.Elapsed.TotalMilliseconds;

timer.Restart();
output.GetData(values);
timer.Stop();
if (run == 0) continue;
s.submitMs += submit / Repeats;
s.readMs += timer.Elapsed.TotalMilliseconds / Repeats;
```

| 环节 | 怎么解读 |
| --- | --- |
| 先填 −1 并上传 | 公式结果都为正。前一轮即使全对，这一轮漏写也会留下 −1 |
| 提交 ms | CPU 在调用 Dispatch 时经过的时间。调用返回时，GPU 可能仍在执行 |
| 回读 ms | CPU 在 [GetData](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.GetData.html) 中等待数据可用及复制数据的时间，可能包含之前排队的工作 |
| 一致 | CPU 从下标反推出 x、y，逐项核对公式，显示五轮中匹配项最少的一轮 |

每个入口先预热一次，后五轮分别求时间平均值。上传和 CPU 核对代码没有包在计时区间内，上传产生的 GPU 工作仍可能影响后续等待。工作量按钮和「重新测量」会调用 `Measure()`，只换高亮则调用 `Show()`，保留原来那批数字。

这两列相加也得不到内核独占 GPU 的时长。评估真实项目时，先保证结果正确，固定设备、图形 API 和输入，去掉每轮为了教学而做的同步回读，再在受支持的环境中用 [Unity GPU Profiler](https://docs.unity3d.com/2022.3/Documentation/Manual/ProfilerGPU.html) 或平台 GPU 工具观察对应工作，记录多次测量的分布。若工具只能看到整帧，报告中就写整帧耗时。

## 6　动手让核对失败一次

在练习用的着色器副本里，把 `Evaluate` 的常数 `+ 1` 暂改为 `+ 2`，保留 C# 中的旧公式。重新播放，默认三行的「一致」都应降到 **0 / 33153**，组数没有变化。恢复 `+ 1` 后再次核对。这个实验说明，耗时表里必须保留正确性检查。

| 现象 | 先检查 |
| --- | --- |
| 只有不能整除时结果变少 | 两个方向是否分别向上取整，展平时是否用了有效宽度 |
| 只有一行报错 | 该入口的名字、组尺寸和 SetBuffer 绑定，绑定要逐入口设置 |
| 切换高亮后时间没变 | 高亮只改变观察对象，要重新取样请点「重新测量」 |
| 回读远比提交耗时 | 检查同步等待和拷贝量，别把全部时间归到算术表达式上 |

## 从空场景复现

1. 新建场景，保留标签为 **MainCamera** 的相机。要与截图一致可以使用纯色背景 `#101929`。
2. 创建空物体，挂 `GroupTiming.cs`，把同目录的 `GroupTiming.compute` 拖入组件的 **Shader** 字段。保留工程的 `Common/` 目录，基类会创建界面并调用 `Setup()`。
3. 另存练习场景后播放。要改着色器，先复制文件并把副本绑定到练习场景。只复制场景仍会引用原着色器。

## 自测与下一章

1. 513 × 257、每组 16 × 4，Dispatch 的三个参数是什么？分别按面积差和两条边计算提前返回数。
2. 某设备每波 32 个线程。8 × 8 和 16 × 4 各有几波？波数相同能否推断耗时相同？
3. 某轮提交 0.01 ms，回读 0.20 ms。能不能说 GPU 计算花了 0.21 ms？如果只有最后一列漏写，默认工作量下应该看到多少项一致？

[对照参考答案](../Exercises/17.md) · [Unity 线程组尺寸查询](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.GetKernelThreadGroupSizes.html) · [Unity GPU 性能分析](https://docs.unity3d.com/2022.3/Documentation/Manual/ProfilerGPU.html)

**本章小结**　组形状决定启动范围，硬件决定如何调度线程。只要每个线程独占自己的输出，改变调度也能得到同一份结果。下一章让所有线程都去写第 0 项，观察这个条件被打破后会发生什么。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。在 257 × 129 与 512 × 256 两种工作量下，检查三种组形状的组数、切换高亮与重新测量。五轮中每轮的输出均逐项符合 CPU 公式，分别为 33,153 项和 131,072 项。计时只代表本机这次运行的 CPU 调用耗时。

**播放模式下的排错实验**　把 GPU 公式的常数改为 2，保持 CPU 公式不变，默认三行均为 0 / 33153。

测试脚本通过 Unity 按钮事件检查交互，验证组件停用和重新启用，使用相机离屏渲染 1440 × 810 和 540 × 960 两种布局。截图来自原版场景。播放验证仅覆盖原版及上面记录的改码实验，未覆盖其他练习、独立播放器、移动设备或其他图形 API。

[上一章](../02-Buffer/16-Ping-Pong双缓冲.md) · [教程首页](../../README.md) · [下一章 · 竞态条件与原子操作](18-竞态条件与原子操作.md)
