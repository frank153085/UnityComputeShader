# 第 14 章　Append 与 Consume

[教程首页](../../README.md) · [上一章](13-同步与异步回读.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/14.md)

**有 10 个数，保留其中大于等于 5 的数。一个线程知道自己是否命中，怎么知道该写到第几个空位？** 本章用追加缓冲区管理这个位置，再从同一份结果中取回元素。

你已经会固定长度的数组计算和回读。这次要分清分配容量、当前有效数量和已取数量，学会防止追加溢出与空缓冲区消费。

## 1　先运行，再预测

停止播放，通过 **Tools → Compute Shader Tutorial → 第 14 章 → 打开场景** 载入 [Chapter14.unity](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter14/Chapter14.unity)。也可以在 Project 里搜索 `Chapter14 t:Scene`。按 **Play**，切到 **Game**。

默认阈值为 5。第一排是 10 个输入，青色表示满足条件。中排蓝色格子的数量来自 GPU 计数器。最下排暂时为空，等你取出元素。

![10 个输入中有 5 个满足条件，计数器为 5](../Images/Chapter14/start.png)

1. 先在纸上写出符合条件的值，再点 **取全部**。确认这五个数都在最下排。你的顺序可以与截图不同。
2. 点 **清零并筛选**，再点 **取一个**。剩余数应该从 5 变成 4。继续点 **取全部**，确认剩余变成 0。
3. 选 **10** 再点 **取一个**。此时没有符合条件的值，程序应跳过消费。切到 **0** 观察全部命中的情况。

![取完后计数器变为零，最下方保留实际读回的五个值](../Images/Chapter14/change.png)

**对照源码**　[C# · FilterStack.cs](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter14/FilterStack.cs) · [HLSL · FilterStack.compute](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter14/FilterStack.compute) · [共用启停与调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) · [数据面板](../../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)

## 2　先手算一次筛选

```text
输入       7  2  9  4  1  8  6  0  5  3
是否 ≥ 5   是 否 是 否 否 是 是 否 是 否
命中集合   {5, 6, 7, 8, 9}
```

| 阈值 | 初次筛选后 | 取一个后 | 再取全部后 |
| ---: | ---: | ---: | ---: |
| 0 | 10 | 9 | 0 |
| 5 | 5 | 4 | 0 |
| 9 | 1 | 0 | 0 |
| 10 | 0 | 0 | 0 |

上排标色由 CPU 根据输入和阈值绘制，提供对照。中排只展示 GPU 剩余数量，蓝色格子没有绑定具体数值。下排显示每批输出槽位中实际回读的数。

## 3　准备四块缓冲区

```csharp
int capacity = values.Length;
input = new ComputeBuffer(capacity, sizeof(int));
selected = new ComputeBuffer(capacity, sizeof(int), ComputeBufferType.Append);
counter = new ComputeBuffer(1, sizeof(int), ComputeBufferType.Raw);
output = new ComputeBuffer(capacity, sizeof(int));
input.SetData(values);
```

| C# 对象 | 内容 | 容量为什么这样选 |
| --- | --- | --- |
| `input` | 输入整数 | 10 个原始值 |
| `selected` | 带内部计数器的筛选结果 | 每个线程最多追加一次，最坏情况为 10 项 |
| `counter` | 复制出来的计数 | 1 个 4 字节整数 |
| `output` | 本批取出的数据 | 最多一次取完 10 项 |

`selected.count` 表示容量，即使其中只剩一个数也还是 10。当前有效数量由另一个内部计数器管理。`counter` 用 `ComputeBufferType.Raw`，满足 Direct3D 11 上 `CopyCount` 对目标类型的限制。

## 4　在两个入口中使用同一块缓冲区

```hlsl
#pragma kernel Filter
#pragma kernel Take

StructuredBuffer<int> _Input;
AppendStructuredBuffer<int> _Append;
ConsumeStructuredBuffer<int> _Consume;
RWStructuredBuffer<int> _Output;
int _Count, _Threshold;

[numthreads(8, 1, 1)]
void Filter(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)_Count) return;
    int value = _Input[id.x];
    if (value >= _Threshold) _Append.Append(value);
}

[numthreads(8, 1, 1)]
void Take(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)_Count) return;
    _Output[id.x] = _Consume.Consume();
}
```

**Filter** 里每个线程只负责一个输入。命中时调用 `_Append.Append(value)`，由追加操作分配写入位置并增加计数。多个线程可能同时命中，不能由线程下标推断最终排列。

**Take** 里每个有效线程调用一次 `_Consume.Consume()`，取出一个值并减少计数。用 `id.x` 写到独立的输出槽位，确保一项结果只被一个线程写入。并行线程获得值的先后顺序没有稳定保证。若必须保留输入顺序，后面的前缀和与流压缩章节会介绍如何计算确定的目标下标。

**补充讲解**　[四种结构化缓冲区怎么选](14.1-四种结构化缓冲区的区别.md) 从 `_Output[id.x] = _Consume.Consume()` 这一行看谁决定下标，再对照 C# 里的缓冲区绑定。

## 5　清零、追加、读计数

```csharp
private void Filter()
{
    taken.Clear();
    selected.SetCounterValue(0);
    int kernel = shader.FindKernel("Filter");
    shader.SetInt("_Threshold", threshold);
    shader.SetBuffer(kernel, "_Input", input);
    shader.SetBuffer(kernel, "_Append", selected);
    Dispatch1D(kernel, values.Length);
    remaining = ReadCount();
    Show();
}

private int ReadCount()
{
    // 将隐藏的计数器复制到独立的 4 字节缓冲区，再取回一个整数。
    ComputeBuffer.CopyCount(selected, counter, 0);
    var value = new int[1];
    counter.GetData(value);
    return value[0];
}
```

先清空面板的历史列表，再用 `SetCounterValue(0)` 重置 GPU 的追加位置。两者各管一份状态。绑定缓冲区本身不会把计数器清零。重置计数也不要求把以前存放的每一个字节擦掉。

`SetBuffer(kernel, "_Append", selected)` 让筛选入口把命中值写入 `selected`。调度后，`CopyCount(selected, counter, 0)` 将内部计数写到目标缓冲区的**字节偏移 0**，再由 `GetData` 把这个整数带回 CPU。这里为了让你看到计数选择同步读取，可能等待 GPU。

## 6　怎样确保不会取空

```csharp
private void Take(int requested)
{
    int count = Mathf.Min(requested, remaining);
    if (count == 0) return;
    int kernel = shader.FindKernel("Take");
    shader.SetBuffer(kernel, "_Consume", selected);
    shader.SetBuffer(kernel, "_Output", output);
    Dispatch1D(kernel, count);
    var batch = new int[count];
    output.GetData(batch, 0, 0, count);
    taken.AddRange(batch);
    remaining = ReadCount();
    Show();
}
```

安全检查有两层。第一层，C# 用 `Min` 将请求量限制在剩余数量以内，空批次直接返回。第二层，HLSL 让多余线程在 Consume 之前退出。假设剩下 5 项，仍需调度一组 8 个线程，其中只有前 5 个能真正取值。

第二次绑定的名字是 `_Consume`，实际对象依旧是 `selected`。如果在这里再次清零计数，先前的命中项就无法按原计划消费了。每批只读取 `count` 项，输出缓冲区尾部的旧值不会被误当成新数据。

**排错实验**　保持阈值 5，先取一个，再重复点两次 **清零并筛选**。每次都应回到 5 项且历史为空。若看到 10 项，先查筛选前是否重置计数。不要靠删除边界检查或强行多取来验证空缓冲区的行为。

## 从空场景复现

1. 停止播放，新建场景并保留一台标签为 **MainCamera** 的相机。要与截图一致，可以用纯色背景 `#101929`。
2. 在空物体上挂 `FilterStack.cs`，将同目录的 `FilterStack.compute` 拖到 **Shader** 字段。
3. 保留工程的 `Common/` 目录。基类 [BufferLesson](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) 在启用时创建[界面](../../Assets/ComputeShaderTutorial/Common/LessonView.cs)并调用本章的 `Setup()`，停用时调用 `ReleaseResources()`。无需手动添加 Canvas。
4. 另存练习场景，按 Play 对照首图。做代码实验时先复制着色器并重新绑定。若修改 C#，把脚本副本和类改为同一个新名字，在练习场景里替换原组件。

## 自测与下一章

1. 阈值为 5，取一个后再取全部。第二次绑定的 _Count 是多少？实际启动多少线程？
2. 判断筛选结果是否正确时，为什么不应逐个比较输出顺序？如果输入有重复值，应怎样验证？
3. 如果改为每个命中的线程追加原值和原值的十倍，原来的容量还够吗？哪些地方要改？

[对照参考答案](../Exercises/14.md) · [追加缓冲区](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBufferType.Append.html) · [重置计数](https://docs.unity3d.com/cn/2022.3/ScriptReference/ComputeBuffer.SetCounterValue.html) · [复制计数](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.CopyCount.html) · [ConsumeStructuredBuffer](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/sm5-object-consumestructuredbuffer)

**本章小结**　容量给出上限，计数给出本次可以使用的范围。下一章去掉整数数组的抽象，直接用字节地址访问已有网格的顶点数据。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。四档阈值逐一测试清零、取一个、取全部、空时再取。检查每批计数，把已取数据排序后与 CPU 筛选结果逐项比较，全部一致。

测试脚本触发 Unity 按钮事件，检查组件停用和重新启用，使用相机离屏渲染 1440 × 810 和 540 × 960 两种布局。截图来自本次运行。验证覆盖随章原版场景，未覆盖练习改动、独立播放器、移动设备或其他图形 API。

[上一章](13-同步与异步回读.md) · [教程首页](../../README.md) · [下一章 · GraphicsBuffer 与原始数据访问](15-GraphicsBuffer与原始数据访问.md)
