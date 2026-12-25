# 第 19 章　groupshared 共享内存

[教程首页](../../README.md) · [上一章](18-竞态条件与原子操作.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/19.md)

**八个线程各看左、中、右三个数，真的要从输入缓冲区读 24 次吗？** 相邻窗口大部分重叠。把共同需要的数据先装进组内共享内存，八个线程就能从同一份副本取得各自的邻居。

先回顾[第 08 章](../01-Basics/08-高斯模糊图像处理器.md)的邻域读取和[第 04 章](../01-Basics/04-四种线程索引.md)的组内编号。本章要学会画出每组的读取区间，解释多余线程为何也要参与，并判断读取次数减少能说明什么。

## 1　先运行，再预测

停止播放，通过 **Tools → Compute Shader Tutorial → 第 19 章 → 打开场景** 载入 [Chapter19.unity](../../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter19/Chapter19.unity)。也可以在 Project 里搜索 `Chapter19 t:Scene`。按 **Play**，切到 **Game**。

默认 **16 项、半径 1、阶跃**。输入前八项都是 1，后八项都是 4。橙线位于下标 7 和 8 之间。看上去只隔着一条线，这两个位置分别属于组 0 和组 1。先算算两个位置各自的三个数之和。

![16 项阶跃信号，直接读取与组内缓存的结果一致，输入取值次数分别为 48 和 20](../Images/Chapter19/start.png)

1. 下标 7 应为 `1 + 1 + 4 = 6`，下标 8 应为 `1 + 4 + 4 = 9`。核对中间两行的浅色格，再看下方两根条形的数字。
2. 选 **13 项**，保持半径 1。最后一组只有五个有效输出。先预测哪一根条形会变短。
3. 再点 **半径 2 → 单点**。现在只有下标 8 的值为 9。检查输出中出现了几个 9，它们是否跨过组边界。

![13 项、半径 2，单点影响下标 6 到 10，直接读取 65 次，缓存读取 24 次](../Images/Chapter19/change.png)

**对照源码**　[C# · TileLab.cs](../../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter19/TileLab.cs) · [HLSL · TileLab.compute](../../Assets/ComputeShaderTutorial/03-ParallelProgramming/Chapter19/TileLab.compute) · [共用启停与调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) · [数据面板](../../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)

## 2　先让每个线程独立计算

这里用一维全 1 卷积核。半径为 1 时，输出是左邻、自己、右邻之和。半径为 2 时，窗口变成连续五项。为了直接核对整数，本例保留总和。如果做均值滤波，最后再用浮点数除以窗口长度即可。

先读 `TileLab.compute` 的第一个入口。

```hlsl
#pragma kernel Direct
#pragma kernel Tiled

#define WIDTH 8
#define MAX_RADIUS 2

StructuredBuffer<int> _Input;
RWStructuredBuffer<int> _Output;
int _Count, _Radius;

// 边界策略和第 08 章的复制边缘相同。
int ReadInput(int i)
{
    return _Input[clamp(i, 0, _Count - 1)];
}

[numthreads(WIDTH, 1, 1)]
void Direct(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)_Count) return;
    int sum = 0;
    for (int k = -_Radius; k <= _Radius; k++)
        sum += ReadInput((int)id.x + k);
    _Output[id.x] = sum;
}
```

`ReadInput` 将坐标限制在合法范围。对下标 0，左邻 −1 变成 0，窗口实际读取 `[0, 0, 1]` 这三个下标。重复的访问也要计入源码中的取值次数。请先把 `id.x` 转成带符号的 `int`，再加可能为负的偏移量。

与第 09 章的加法一样，`Direct` 中每个线程独立完成一次输出。没有其他线程需要它提供数据，多余线程可以一开始就退出。

## 3　把一组窗口叠在一起

只看组 0 的八个输出，先保留还没有做边界修正的下标。每行的方括号表示一个线程的读取范围。

```text
输出 0    [−1  0  1]
输出 1        [0  1  2]
输出 2           [1  2  3]
  ⋮
输出 7                          [6  7  8]

输入坐标   −1  0  1  2  3  4  5  6  7  8
缓存槽位    0  1  2  3  4  5  6  7  8  9
```

需要覆盖的范围只有 10 个位置。中间 8 个位置与这组负责的输出对应，额外的左右两项提供边界邻居，常称为 **halo**。组 0 从原始输入读下标 8，组 1 也会从原始输入读下标 7。两组无需等待对方，因为都在读调度前已准备好的数据。

把组宽记作 W，半径记作 R。一组的缓存长度就是 `W + 2R`。半径为 2 时，组 0 需要从 −2 到 9，共 12 项。

## 4　用 groupshared 合作装入数据

```hlsl
// 每个线程组各有一份。两端各为最大半径预留两个位置。
groupshared int tile[WIDTH + 2 * MAX_RADIUS];

[numthreads(WIDTH, 1, 1)]
void Tiled(uint3 id : SV_DispatchThreadID, uint3 group : SV_GroupID, uint lane : SV_GroupIndex)
{
    int first = (int)group.x * WIDTH - _Radius;
    // 每轮每个线程负责一个槽。第二轮补齐左右扩展后多出的槽位。
    for (int slot = (int)lane; slot < WIDTH + 2 * _Radius; slot += WIDTH)
        tile[slot] = ReadInput(first + slot);

    GroupMemoryBarrierWithGroupSync();
    if (id.x >= (uint)_Count) return;

    int sum = 0;
    for (int k = 0; k <= 2 * _Radius; k++)
        sum += tile[(int)lane + k];
    _Output[id.x] = sum;
}
```

### 每一组有自己的数组

`groupshared` 让同一线程组里的线程共同读写这段内存。组 0 的 `tile[0]` 和组 1 的 `tile[0]` 是两个位置。声明以最大半径 2 为上限，共预留 12 个整数，即 48 字节。半径 1 时只使用前 10 个槽。新一组或新一轮调度都要自己填充将要使用的槽位。

### 哪个线程负责哪个槽

`first` 表示缓存首槽对应的输入坐标。每个线程从自己的 `SV_GroupIndex` 开始，步幅为 8。以半径 1 为例，第一轮填槽 0 到 7，第二轮由线程 0、1 补齐槽 8、9。每个槽只有一个写入者。

以组 0 的线程 7 为例，`first = −1`。它最后从槽 7、8、9 求和，对应输入下标 6、7、8。这三个槽分别由线程 7、0、1 填写。**自己写完一个槽，不代表另外两个槽已经就绪。**

### 什么时候可以读取同伴的结果

`GroupMemoryBarrierWithGroupSync()` 让组内所有线程在同一处会合，确保屏障之前的共享内存访问完成后才继续。多余线程也要经过这次同步，之后才可以退出。

以 13 项、半径 2 为例。组 1 有效的输出是 8 到 12，组内编号为 0 到 4。该组 `first = 6`。输出 12 需要槽 4 到 8，分别对应原始坐标 10 到 14，其中 13、14 都会被限制到最后一项 12。槽 5、6、7 恰好由没有有效输出的三个线程写入。如果把退出条件移到函数开头，既会丢数据，又会破坏整组同步的前提。

## 5　让两个入口和 CPU 对照

`TileLab.Compare()` 上传一次相同输入，分别运行两个入口。两个入口都需要单独绑定资源。

```csharp
private int[] Run(string name, ComputeBuffer source, ComputeBuffer output)
{
    // 本例的窗口和非负。先填 -1，避免漏写时保留另一个入口的正确值。
    var data = new int[count];
    for (int i = 0; i < count; i++) data[i] = -1;
    output.SetData(data);
    int kernel = shader.FindKernel(name);
    shader.SetBuffer(kernel, "_Input", source);
    shader.SetBuffer(kernel, "_Output", output);
    Dispatch1D(kernel, count);
    output.GetData(data);
    return data;
}
```

`Dispatch1D` 将实际长度写入 `_Count`。第一次 `GetData` 将直接计算的结果保存到独立的 C# 数组，第二个入口可以复用同一块 GPU 输出缓冲区。每次运行前先给输出填入 −1。否则缓存版即使少写一个位置，也可能留下直接版的正确结果。表头的“一致”要求两个 GPU 值都等于 CPU 用相同边界规则算出的窗口和。

下方条形来自循环次数推导。直接读取的次数是 `N × (2R + 1)`，缓存版本是 `ceil(N / W) × (W + 2R)`，这里每组都完整加载一段。

| 有效项 N | 半径 R | 直接访问输入 | 缓存访问输入 |
| ---: | ---: | ---: | ---: |
| 16 | 1 | 48 | 20 |
| 13 | 1 | 39 | 20 |
| 16 | 2 | 80 | 24 |
| 13 | 2 | 65 | 24 |

这些次数只统计源码中对 `_Input` 的取值。它们没有计入共享内存读写，也没有测量显存事务、硬件缓存命中和同步等待。不能根据 80 和 24 就断言耗时缩短了相同比例。场景还为展示结果执行了同步回读。

## 6　用单点输入排错

先试一次漏写实验。在练习副本的 `Tiled` 里找到最后一行写入，把它改成 `if (id.x != 8u) _Output[id.x] = sum;`。保持 **16 项 → 半径 1 → 阶跃**。下标 8 在直接版是 9，在缓存版应该露出 −1，表头显示 **15 / 16**。恢复这行后再继续。这个修改发生在组内屏障之后，所有线程仍能完成同步。

在练习着色器副本中，把两个求和循环里相加的值都乘以 2，保持 C# 参考计算不变。选择 **16 项 → 半径 1 → 阶跃**。两个入口的输出仍然相同，但“一致”应为 0 / 16。这说明需要独立的参考结果。实验后恢复两处加法。

| 现象 | 优先检查 |
| --- | --- |
| 单点只有一组能看到 | 组边缘是否加载了另一侧的输入位置，是否错误地限制在本组内部 |
| 全部向右或向左错一格 | `first` 是否减去了半径，求和是否从槽 `lane` 开始 |
| 整组时正常，最后一组不完整时出错 | 界外线程是否仍参与装入和同步，读取是否先按数组长度修正 |
| 加大半径后出现问题 | 先查最大缓存长度，确认 UI 不会给出超过 `MAX_RADIUS` 的值 |

## 从空场景复现

1. 停止播放，新建场景并保留一台标签为 **MainCamera** 的相机。要与截图一致，可以用纯色背景 `#101929`。
2. 在一个空物体上挂 `TileLab.cs`，将同目录的 `TileLab.compute` 拖到组件的 **Shader** 字段。
3. 保留工程的 `Common/` 目录。基类 [BufferLesson](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) 创建[运行时界面](../../Assets/ComputeShaderTutorial/Common/LessonView.cs)并调用 `Setup()`。本章用 `using` 在运算和回读结束后释放临时缓冲区。
4. 另存练习场景，按 Play 对照首图。修改 HLSL 时，先复制一份着色器，再把副本绑定到练习场景的组件上。若还要修改 C#，复制脚本、同步改类名并替换原组件。

## 自测与下一章

1. 17 项、半径 2、每组 8 个线程，两个入口分别从输入缓冲区取值多少次？如果只有 1 项呢？
2. 13 项、半径 2，阶跃输入。跟踪全局下标 8，算出组号、组内编号、缓存槽和最后的和。
3. 想把半径 3 加进选项，需要改哪几处？以 16 项为例，每组实际使用多少字节，整轮缓存版从输入取值多少次？

[对照参考答案](../Exercises/19.md) · [HLSL 的 groupshared 声明](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/dx-graphics-hlsl-variable-syntax) · [SV_GroupIndex](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/sv-groupindex) · [组内同步](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/groupmemorybarrierwithgroupsync)

**本章小结**　把多个窗口重复读取的输入放进同一组的共享内存，先完整写入，再一起读取。下一章把原始输入换成其他线程刚刚产生的中间结果，看看什么时候必须拆成两次调度。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。对 13 和 16 项、半径 1 和 2、阶跃和单点共八种组合，独立计算边缘夹取后的窗口和。两种入口的 116 个对应位置均与 CPU 一致。还核对了面板中的理论取值次数。

**播放模式下的排错实验**　在缓存版中跳过下标 8 的写入，直接版读到 9，缓存版读到 −1，一致数为 15 / 16。窗口和翻倍及扩展到半径 3 的着色器另用 DXC 编译检查。

测试脚本通过 Unity 按钮事件检查交互，验证组件停用和重新启用，使用相机离屏渲染 1440 × 810 和 540 × 960 两种布局。截图来自原版场景。播放验证仅覆盖原版及上面记录的改码实验，未覆盖其他练习、独立播放器、移动设备或其他图形 API。

[上一章](18-竞态条件与原子操作.md) · [教程首页](../../README.md) · [下一章 · 内存屏障与线程同步](20-内存屏障与线程同步.md)
