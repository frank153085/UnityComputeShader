# 第 32 章　DispatchIndirect 间接调度

[教程首页](../../README.md) · [上一章](31-DrawMeshInstancedIndirect.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/32.md)

**GPU 刚从 24 个数里挑出 9 个。每组 8 个线程，下一轮该派几组？谁来算这个数字？** 你可以在纸上算出 2。可是在真正的筛选流程里，CPU 在提交命令时还不知道这轮选中了多少项。

[第 14 章](../02-Buffer/14-Append与Consume.md)用过追加缓冲区和计数器，[第 30 章](30-间接绘制参数.md)把计数器复制给了绘制命令。这次要多做一步，把**命中项数换算成线程组数**。读完后，你应该能画出这条数据流，并解释哪些回读可以去掉。

## 1　先运行，看看哪一组没有启动

停止播放，在 **Tools → Compute Shader Tutorial** 中打开第 32 章的 [Chapter32.unity](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter32/Chapter32.unity)。也可以在 Project 里搜索 `Chapter32 t:Scene`。按 **Play**，切到 **Game**。

默认 **阈值 16、每组 8 个、按需调度**。24 个输入是打乱顺序的 1 到 24。上方每格第一行是原数，第二行显示通过筛选后的平方。小于 16 的数在第二行显示横线。

![九项命中，GPU 给出两组，十六个线程中有七个提前退出，第三组没有启动](../Images/Chapter32/start.png)

先找到第二排的 16。它刚好等于阈值，平方是 256。然后看下面的线程条。竖线分隔线程组，青色表示计算平方，橙色表示启动后退出，深色表示根本没有启动。

1. 点 **4 个**。仍有 9 个数参与计算，GPU 参数变成 `[3, 1, 1]`。三组一共 12 个线程，其中 3 个提前退出。
2. 再点 **全量调度**。参数行保留 `[3, 1, 1]` 并标为「仅对照」。实际变成 6 组，为什么平方结果没变？
3. 回到 **按需调度**，选阈值 **25**。观察「一致」是否仍为 24 / 24，找一找上一轮的 256 是否还在。

![每组四个线程，全量提交六组，九个有效、十五个提前退出，GPU 给出的三组参数只作对照](../Images/Chapter32/change.png)

上方格子的顺序是**原数组顺序**。下方色条的顺序是**最后一次调度的全局线程编号**。两者不会逐格对齐。比如第二个输入是 4，不满足条件，但第二个求平方线程仍有其他工作可做。

**对照源码**　[C# · GroupArgs.cs](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter32/GroupArgs.cs) · [计算 · GroupArgs.compute](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter32/GroupArgs.compute) · [共用调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) · [数据面板](../../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)

## 2　先用纸笔排出一份任务表

从左到右、从上到下数，满足 `value >= 16` 的原下标是 0、3、6、9、12、13、15、18、21。一种可能的追加结果如下。

```text
紧凑槽位      0    1    2    3    4    5    6    7    8
原下标        0    3    6    9   12   13   15   18   21
原值         17   21   19   23   18   16   22   24   20
写回的平方  289  441  361  529  324  256  484  576  400
```

在这份表里，槽位 5 先读到原下标 13，再从原数组读取 16，最后向结果数组下标 13 写入 256。GPU 并发追加时顺序可能变，16 也可能由另一个线程处理。只要每个原下标恰好入表一次，而且写回原下标，最终画面就相同。若还要求紧凑列表本身保序，可用[第 23 章的前缀和与流压缩](../03-ParallelProgramming/23-流压缩.md)。

设命中数为 K，组宽为 W。有效线程编号是 0 到 K − 1。一般用 `ceil(K / W)` 组覆盖它们。本例选用正整数除法，并在空任务时保留一组。

```text
按需组数 = max(1, (K + W − 1) / W)     这里使用整数除法
全量组数 = (24 + W − 1) / W
退出线程 = 实际组数 × W − K
```

| 阈值 | K | W | 按需组数 | 按需启动 / 退出 | 全量启动 / 退出 |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 24 | 8 | 3 | 24 / 0 | 24 / 0 |
| 9 | 16 | 8 | 2 | 16 / 0 | 24 / 8 |
| 16 | 9 | 8 | 2 | 16 / 7 | 24 / 15 |
| 16 | 9 | 4 | 3 | 12 / 3 | 24 / 15 |
| 25 | 0 | 4 | 1 | 4 / 4 | 24 / 24 |

保留一组是本例的空任务处理策略，方便直接观察所有线程都退出的情况。它不代表所有应用都必须启动这一组。后面的越界判断要放在读取任务表之前，才能安全处理 K 为 0 的情况。

## 3　沿着三个入口追踪一轮调度

```text
SelectItems       读 24 个输入，把满足条件的原下标追加到 selected
     ↓ CopyCount  把隐藏计数器复制到 counter，得到 K
BuildGroups       一个线程用 K 和 W 算出 [组数 X, 1, 1]，写入 args
     ↓ DispatchIndirect
Square4 或 Square8  只处理前 K 个槽位，按原下标写回平方
     ↓ GetData
教学面板           显示参数和结果，逐项和 CPU 对照
```

先打开 `GroupArgs.cs` 的 `Setup()`，把五块缓冲区逐一对上。它们在启用时创建，点按钮时复用，停用时由 `ReleaseResources()` 释放。

| C# 变量 | HLSL 中的名字 | 内容与容量 |
| --- | --- | --- |
| `input` | `_Values` | 24 个 int，原始输入 |
| `selected` | 筛选写 `_Selected`，求平方读 `_Indices` | 最多 24 个 uint，每个是原下标，另有追加计数器 |
| `counter` | `_Length` | 1 个 uint，保存 K，按字节地址读取 |
| `args` | `_Args` | 3 个 uint，依次保存 X、Y、Z 三维的线程组数 |
| `output` | `_Squares` | 24 个 int，按原顺序展示平方 |

```csharp
input = new ComputeBuffer(n, sizeof(int));
selected = new ComputeBuffer(n, sizeof(uint), ComputeBufferType.Append);
counter = new ComputeBuffer(1, sizeof(uint), ComputeBufferType.Raw);
args = new ComputeBuffer(3, sizeof(uint), ComputeBufferType.IndirectArguments);
output = new ComputeBuffer(n, sizeof(int));
```

在 `GroupArgs.compute` 开头核对资源声明。

```hlsl
StructuredBuffer<int> _Values;
AppendStructuredBuffer<uint> _Selected;
ByteAddressBuffer _Length;
RWBuffer<uint> _Args;
StructuredBuffer<uint> _Indices;
RWStructuredBuffer<int> _Squares;
int _Count, _Threshold, _Width;
```

重点区分 `counter` 和 `args`，两者都只装整数，访问方法却不同。

- `counter` 使用 Raw，HLSL 中用 `_Length.Load(0)` 读字节地址 0。
- `args` 使用 [IndirectArguments](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBufferType.IndirectArguments.html)。本章验证的 Direct3D 11 环境将写入视图设为 R32_UINT，配套声明为 `RWBuffer<uint>`，下标 0、1、2 依次写三个字段。把 Raw 与 IndirectArguments 同时用于这块 ComputeBuffer 会在本工程的 Direct3D 11 环境报错。

### 第一步　筛选并取得命中数

```hlsl
[numthreads(8, 1, 1)]
void SelectItems(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)_Count) return;
    // 重置本轮输出。零表示该位置未被后续计算写入。
    _Squares[id.x] = 0;
    if (_Values[id.x] >= _Threshold)
        _Selected.Append(id.x);
}
```

这里每个输入都由一个有效线程负责。先把对应的旧平方清零，再按阈值决定是否追加原下标。输入全是正整数，0 可以安全地表示未命中。如果数据里也允许 0，想区分「命中零」和「未命中」就需要单独保存标记。

```csharp
selected.SetCounterValue(0);
int filter = shader.FindKernel("SelectItems");
shader.SetInt("_Threshold", threshold);
shader.SetBuffer(filter, "_Values", input);
shader.SetBuffer(filter, "_Selected", selected);
shader.SetBuffer(filter, "_Squares", output);
Dispatch1D(filter, values.Length);
ComputeBuffer.CopyCount(selected, counter, 0);
```

`SetCounterValue(0)` 只把追加计数归零，旧列表尾部可能还有上次的数据。[CopyCount](https://docs.unity3d.com/cn/2022.3/ScriptReference/ComputeBuffer.CopyCount.html) 把当前计数复制到独立缓冲区的开头，偏移为 **0 字节**。这一步没有取回 CPU 数组。第 30 章用偏移 4，是为了跳过非索引绘制参数的第一个字段。

### 第二步　用一个线程填写三个字段

```hlsl
[numthreads(1, 1, 1)]
void BuildGroups(uint3 id : SV_DispatchThreadID)
{
    uint length = _Length.Load(0);
    uint width = (uint)_Width;
    // 空列表也发一组，所有线程都会在读取索引前退出。
    uint groups = max(1u, (length + width - 1u) / width);
    _Args[0] = groups;
    _Args[1] = 1u;
    _Args[2] = 1u;
}
```

`BuildGroups` 只写一条命令。C# 用 `Dispatch(build, 1, 1, 1)` 启动一组，这个入口自己的 `numthreads` 也是 1 × 1 × 1。**计算公式里的 width 却是下一轮的组宽**，它来自目标入口 `Square4` 或 `Square8`。

```csharp
int square = shader.FindKernel(width == 4 ? "Square4" : "Square8");
shader.GetKernelThreadGroupSizes(square, out uint threads, out _, out _);
int build = shader.FindKernel("BuildGroups");
shader.SetInt("_Width", (int)threads);
shader.SetBuffer(build, "_Length", counter);
shader.SetBuffer(build, "_Args", args);
shader.Dispatch(build, 1, 1, 1);
```

`GetKernelThreadGroupSizes` 查询着色器声明的固定尺寸。它不依赖筛选结果。选 8 个线程且 K 为 9 时，GPU 会写入 `[2, 1, 1]`。如果照搬第 30 章把命中数 9 直接当成 X 组数，最后就会多启动到 72 个线程。

### 第三步　读取参数，提交求平方

```csharp
shader.SetBuffer(square, "_Values", input);
shader.SetBuffer(square, "_Length", counter);
shader.SetBuffer(square, "_Indices", selected);
shader.SetBuffer(square, "_Squares", output);
if (indirect)
    shader.DispatchIndirect(square, args, 0);
else
    Dispatch1D(square, values.Length);
```

[DispatchIndirect](https://docs.unity3d.com/cn/2022.3/ScriptReference/ComputeShader.DispatchIndirect.html) 的最后一个参数是命令在缓冲区里的**起始字节偏移**。本例只存一条命令，从 0 开始读 12 字节。全量路径则按 24 项调用 [Dispatch1D](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)。为了在面板上并排核对，两条路径都先生成 GPU 参数，只有按需路径使用它来决定组数。

```hlsl
void Square(uint slot)
{
    if (slot >= _Length.Load(0)) return;
    uint original = _Indices[slot];
    int value = _Values[original];
    _Squares[original] = value * value;
}

[numthreads(4, 1, 1)]
void Square4(uint3 id : SV_DispatchThreadID)
{
    Square(id.x);
}

[numthreads(8, 1, 1)]
void Square8(uint3 id : SV_DispatchThreadID)
{
    Square(id.x);
}
```

`slot` 可能落在末组多余的线程里，也可能来自全量调度中完全用不到的组。先和真实长度 K 比较，再去读取 `_Indices[slot]`。这也解释了清空计数器时不必擦除全部旧索引。

## 4　把三种间接命令放在一起

| 章节 | 命令 | 开头的字段 | 一个容易混淆的数字 |
| --- | --- | --- | --- |
| [30](30-间接绘制参数.md) | 非索引 DrawProceduralIndirect | 每实例顶点数、实例数、起始顶点、起始实例 | 4 个整数，实例数在第二项 |
| [31](31-DrawMeshInstancedIndirect.md) | DrawMeshInstancedIndirect | 每实例索引数、实例数、起始索引、基顶点、起始实例 | 5 个整数，第一项按索引计数 |
| 32 | DispatchIndirect | X、Y、Z 三维组数 | 3 个整数，X 在第一项 |

C# 仍然负责按顺序提交命令。GPU 可以在执行时决定下一轮的规模。打开 `Run()` 最后几行，把三个 `GetData` 和面板代码一起移除，前面的调度仍有完整输入。换成下一章的粒子模拟，就可以让其他 GPU 阶段直接使用结果。

本例用 24 项小数据展示调度关系。额外的筛选、拷贝和生成参数也有开销。面板按参数推算线程覆盖范围，并没有测量 GPU 时间。要评价性能，需要去掉教学回读，固定输入和结果，在目标设备上分别测量完整流程。

## 5　用临界值做排错实验

复制一份 `GroupArgs.compute` 绑定到练习场景。只把筛选条件改成 `_Values[id.x] > _Threshold`，保留 CPU 检查中的大于等于。选 **16 → 8 个 → 按需调度**。

- 16 恰好被排除，原下标 13 的 256 变成横线。
- K 从 9 变到 8，组数从 2 变到 1，第二组完全不需要启动。
- 「一致」变成 **23 / 24**。一处条件写错，可能正好跨过线程组边界。

恢复 `>=` 再验证一次。遇到其他异常时，先从计数开始排查。

| 现象 | 先检查 |
| --- | --- |
| 每点一次按钮，K 就继续增加 | 筛选前是否调用了 SetCounterValue(0) |
| 正好整除时正确，多出一项就漏算 | 是否按目标组宽向上取整 |
| 参数没错，结果却出现在前几格 | 是否把紧凑槽位 slot 当成了原下标 original |
| 阈值 25 后仍看见旧平方 | 是否为所有输入执行了输出清零，是否先检查真实长度再读索引 |
| 缓冲区创建报错或参数看起来毫无规律 | 先看 Console，核对参数缓冲区类型、字段顺序和字节偏移 |

## 从空场景复现

1. 停止播放，新建场景，保留标签为 **MainCamera** 的相机。要与截图一致可将背景设为纯色 `#101929`。
2. 给空物体挂 `GroupArgs.cs`，把 `GroupArgs.compute` 拖入 **Shader**。本章展示数组与线程条，直接使用 [LessonBoard](../../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)，无需绑定渲染着色器。
3. 保留工程的 `Common/` 目录。设备需支持计算着色器和[间接参数缓冲区](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/SystemInfo-supportsIndirectArgumentsBuffer.html)。另存练习场景后播放。
4. 依次选阈值 1、25、16，观察所有项命中、空结果和部分命中。修改之前先复制要改的文件，确认组件引用的是副本。

## 自测与下一章

1. 若总输入有 65 项，筛选后 K = 17，每组 8 个线程，按需和全量各派几组？各自有多少线程提前退出？
2. 一块缓冲区紧密存放两条间接调度命令，第二条内容是 `[3, 1, 1]`。调用时应传哪个字节偏移？目标入口为 `numthreads(4, 1, 1)` 时启动几个线程？
3. 假如要同时更新和绘制 129 个存活粒子，每组 64 个线程，每个粒子绘制一个 6 顶点的非索引实例。两条命令分别填什么？可以直接把计数器复制到哪些位置？

[对照参考答案](../Exercises/32.md) · [Unity 间接调度](https://docs.unity3d.com/cn/2022.3/ScriptReference/ComputeShader.DispatchIndirect.html) · [Unity 计数复制](https://docs.unity3d.com/cn/2022.3/ScriptReference/ComputeBuffer.CopyCount.html) · [Unity 间接参数缓冲区](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBufferType.IndirectArguments.html)

**本章小结**　对同一个命中数 K，绘制阶段关心有多少个实例，计算阶段关心需要多少组线程。下一章计划用粒子的生成、更新、消亡和绘制把这两种命令串起来。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。四档阈值、两种组宽和两条调度路径共 16 种状态。每次检查追加数量、X/Y/Z 组数和全部 24 项结果，覆盖空列表、刚好整除和尾组只有一个有效线程。

**播放模式下的排错实验**　把筛选条件改为严格大于。在阈值 16、组宽 8 的按需调度下，K 降至 8，命令变为 `[1, 1, 1]`，下标 13 的结果为 0，一致数为 23 / 24。

通过 Unity 按钮事件验证交互，检查资源释放和组件重新启用。以 1440 × 810 和 540 × 960 两种布局离屏渲染，截图来自原版场景。播放验证覆盖原版及上述改码实验，未覆盖其他练习、独立播放器、移动设备或其他图形 API。

[上一章](31-DrawMeshInstancedIndirect.md) · [教程首页](../../README.md) · [第 33 章计划](../StudyPlan.md) · [进入第五篇 · GPU 驱动渲染原理](../05-GPUDriven/34-GPU驱动渲染原理.md)
