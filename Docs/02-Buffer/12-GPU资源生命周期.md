# 第 12 章　GPU 资源生命周期

[教程首页](../../README.md) · [上一章](11-CSharp与HLSL内存布局.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/12.md)

**上一轮申请了能放 8 个整数的缓冲区，这一轮只用 5 个，需要重建吗？** 第 09 章每次操作结束就释放资源，第 10 章则保留两块固定长度的缓冲区。这次把有效数量和容量分开，让你看见每次申请、复用与释放。

你需要能读懂 `ComputeBuffer(count, stride)` 和一次基本的调度。读完后，应该能在纸上预测一串操作结束时还持有几块缓冲区。

## 1　先运行，再预测

停止播放，通过 **Tools → Compute Shader Tutorial → 第 12 章 → 打开场景** 载入 [Chapter12.unity](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter12/Chapter12.unity)。也可以在 Project 里搜索 `Chapter12 t:Scene`。按 **Play**，切到 **Game**。

从刚按 Play 的状态开始，默认运行 8 项。每个方格代表一个整数位置，青色表示有效，蓝灰表示已分配但本轮不用，深色表示未分配。此时创建 1、复用 0、释放 0。

![缓冲区占用面板上八格为青色，首次创建一块资源](../Images/Chapter12/start.png)

1. 选 **5**。先猜右下角仍是 32 字节，还是变成了 20 字节。注意多出来的三格。
2. 选 **17**。容量变成 32。为什么刚好释放了一次？
3. 点一次 **启停三次**。先前如果还持有缓冲区，按钮会先释放它，再执行三轮申请、运算、释放。此时下方的“创建 − 释放”应为 0。

![经过 8、5、17 和三轮启停，累计创建 5 次，复用 1 次，释放 5 次](../Images/Chapter12/change.png)

**对照源码**　[C# · LifetimeLab.cs](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter12/LifetimeLab.cs) · [HLSL · LifetimeLab.compute](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter12/LifetimeLab.compute) · [共用启停与调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) · [数据面板](../../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)

## 2　三种容易混淆的数量

以选择 17 项为例，每项 4 字节，每组 8 个线程。

| 名称 | 本轮的值 | 谁决定它 |
| --- | ---: | --- |
| 有效数量 `count` | 17 | 用户选中了多少项 |
| 容量 `buffer.count` | 32 | 按不小于有效数量的二次幂申请 |
| 调度覆盖位置 | 24 | 3 组 × 每组 8 个线程 |

从下标 17 到 23 的线程提前退出。下标 24 到 31 连线程都没安排。两段都属于空闲容量，本轮不会读它们。**已分配的空间不等于本次有效数据。**

## 3　顺着 Execute 看分配和复用

```csharp
private bool Execute()
{
    bool allocate = buffer == null || buffer.count < count;
    if (allocate)
    {
        ReleaseResources();
        int capacity = Mathf.NextPowerOfTwo(count);
        buffer = new ComputeBuffer(capacity, sizeof(int));
        creates++;
    }
    else reuses++;

    int kernel = shader.FindKernel("Fill");
    shader.SetBuffer(kernel, "_Values", buffer);
    Dispatch1D(kernel, count);
    // 只读最后一个有效元素。容量之外和未写入的尾部都不访问。
    var sample = new int[1];
    buffer.GetData(sample, 0, count - 1, 1);
    last = sample[0];
    return allocate;
}
```

- `buffer == null` 表示目前没有持有资源。这里使用短路或，左边为真就不会访问右边的 `buffer.count`。
- 有资源但容量不足时，先释放旧缓冲区。示例会重新填充所有有效数据，所以可以丢弃旧内容。若要保留历史数据，需要另外设计拷贝步骤。
- `Mathf.NextPowerOfTwo` 将 17 扩为 32，将 33 扩为 64。这是本例为后续增长预留空间的策略。减少重复申请要以占用更多显存为代价。
- 容量足够时直接使用同一对象，只增加复用次数。每次都重新绑定当前对象，可以覆盖扩容后引用发生变化的情况。
- `Dispatch1D(kernel, count)` 把**有效数量**传给 `_Count`。调度完成后只回读一个数，便于验证最后一项。

完整的 HLSL 很短。

```hlsl
#pragma kernel Fill
RWStructuredBuffer<int> _Values;
int _Count;

[numthreads(8, 1, 1)]
void Fill(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)_Count) return;
    _Values[id.x] = (int)id.x + 1;
}
```

`buffer.GetData(sample, 0, count - 1, 1)` 的后三项分别是目标数组起点、源缓冲区起点、读取数量，单位是元素。选择 5 时只将第 4 号元素复制到 `sample[0]`，应得到 5。只取一个数仍然可能产生同步等待，下一章会专门观察。

## 4　释放一次和释放两次

```csharp
protected override void ReleaseResources()
{
    if (buffer == null) return;
    buffer.Release();
    buffer = null;
    releases++;
}
```

组件持有这一块资源。停止运行按钮、扩容和基类的 `OnDisable()` 都会调用同一段释放逻辑。第一次释放后把变量设为 `null`，下一次调用便直接返回。仅把变量设为 `null` 并不能代替主动释放。

从一次新的 Play 开始，按下表顺序核对。只有点击按钮才会增加对应的计数，表中不额外点击其他选项。

| 操作后 | 有效 / 容量 | 创建 | 复用 | 释放 | 持有 |
| --- | --- | ---: | ---: | ---: | ---: |
| 初次 8 | 8 / 8 | 1 | 0 | 0 | 1 |
| 选 5 | 5 / 8 | 1 | 1 | 0 | 1 |
| 选 17 | 17 / 32 | 2 | 1 | 1 | 1 |
| 启停三次 | 0 / 0 | 5 | 1 | 5 | 0 |
| 再点释放 | 0 / 0 | 5 | 1 | 5 | 0 |
| 再次运行 | 17 / 32 | 6 | 1 | 5 | 1 |

这里的“启停三次”只循环缓冲区操作。另做一次真实组件启停实验，在 Inspector 取消勾选 Lifetime Lab，再重新勾选。面板会重建，数量回到 8，同一组件实例中的累计次数保留。

## 5　判断是否有资源遗漏

本例只允许持有一块缓冲区，所以稳定状态下 `创建次数 − 释放次数` 只可能是 0 或 1。如果每次扩容后这个差值都增大，先查旧引用是否直接被新对象覆盖。这个数字只跟踪当前脚本的申请和释放，不能证明整个项目的显存状态。

在脚本副本里临时改为 `int capacity = count;`。从 8 项开始，依次点 **17 → 33 → 5**。观察 33 项时数据空间从原策略的 256 字节变为 132 字节。缩小到 5 后仍复用原容量。实验后恢复原来的扩容策略。

## 从空场景复现

1. 停止播放，新建场景并保留一台标签为 **MainCamera** 的相机。要与截图一致，可以用纯色背景 `#101929`。
2. 在空物体上挂 `LifetimeLab.cs`，将同目录的 `LifetimeLab.compute` 拖到 **Shader** 字段。
3. 保留工程的 `Common/` 目录。基类 [BufferLesson](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) 在启用时创建[界面](../../Assets/ComputeShaderTutorial/Common/LessonView.cs)并调用本章的 `Setup()`，停用时调用 `ReleaseResources()`。无需手动添加 Canvas。
4. 另存练习场景，按 Play 对照首图。做代码实验时先复制着色器并重新绑定。若修改 C#，把脚本副本和类改为同一个新名字，在练习场景里替换原组件。

## 自测与下一章

1. 从新的 Play 开始，操作顺序为 5、17、33、8、释放、释放。三个计数各是多少？
2. 假如当前容量为 64，有效数量为 5，为什么不应把 buffer.count 作为 _Count？
3. 把示例扩展到允许 0 项，调度、回读和资源保留分别要考虑什么？

[对照参考答案](../Exercises/12.md) · [ComputeBuffer.Release](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.Release.html) · [GetData 的局部读取参数](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.GetData.html)

**本章小结**　把资源交给明确的对象管理，容量决定是否重新申请，有效数量决定本轮工作。下一章把注意力转向 CPU 等待 GPU 的时间。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。逐项检查 8、5、17、33、8 的容量与 GPU 数值，验证重复运行、连续释放、三轮启停以及组件重启后的计数。释放后不再持有有效缓冲区。

测试脚本触发 Unity 按钮事件，检查组件停用和重新启用，使用相机离屏渲染 1440 × 810 和 540 × 960 两种布局。截图来自本次运行。验证覆盖随章原版场景，未覆盖练习改动、独立播放器、移动设备或其他图形 API。

[上一章](11-CSharp与HLSL内存布局.md) · [教程首页](../../README.md) · [下一章 · 同步与异步回读](13-同步与异步回读.md)
