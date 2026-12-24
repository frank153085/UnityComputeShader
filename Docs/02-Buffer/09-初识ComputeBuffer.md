# 第 09 章　初识 ComputeBuffer

[教程首页](../../README.md) · [上一章](../01-Basics/08-高斯模糊图像处理器.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/09.md)

**如果要相加的是两个整数数组，还需要给它们安排宽、高和颜色通道吗？** 这一章把第 03 章的二维网格缩成一排。每个线程认领一个下标，读取两个整数，再把和写入第三个数组。

你已经会算线程组数量、做越界保护。本章要跟踪一个整数从 C# 发到 GPU、参与计算、再回到 C# 的全过程。建议先只读 `ArraySum.Add()`，把画表格的 `Show()` 留到最后。

## 1　先运行，再预测

停止播放，通过 **Tools → Compute Shader Tutorial → 第 09 章 → 打开场景** 载入 [Chapter09.unity](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter09/Chapter09.unity)。也可以在 Project 里搜索 `Chapter09 t:Scene`。按 **Play**，切到 **Game**。

默认是 **8 项、+0、开头**。左表每行对应一个下标。先遮住最后两列，算出下标 7 那一行。A 是 8，B 是 14，GPU 和 CPU 两列都应显示 22。

![8 个输入正好占满一组，全部与 CPU 一致](../Images/Chapter09/start.png)

1. 点 **9**。预测新增的一项由哪个线程组负责。组数从 1 增加到 2，只有最后一行使用第二组的底色。
2. 点 **17 → +10 → 末尾**。下标 16 的 A 是 17，B 是 42。核对 GPU、CPU 两列是否都是 59。
3. 切回 **开头**。表头仍显示 17 项全部核对通过，表格只显示其中 9 行。改变可见范围不需要重新计算。

![17 项分成三组，最后一个下标为 16，结果为 59](../Images/Chapter09/change.png)

**对照源码**　[C# · ArraySum.cs](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter09/ArraySum.cs) · [HLSL · ArraySum.compute](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter09/ArraySum.compute) · [共用启停与调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) · [数据面板](../../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)

## 2　从 C# 的 for 循环出发

如果只在 CPU 上计算，你多半会这样写。

```csharp
for (int i = 0; i < count; i++)
    result[i] = a[i] + b[i];
```

各行互不依赖。计算第 7 项时不需要第 6 项的和，所以可以把循环体交给许多线程，让全局线程编号提供 `i`。

```text
CPU    a[i] ── SetData ──▶ _A[i] ─┐
                                  ├── 加法 ──▶ _Sum[i] ── GetData ──▶ result[i]
CPU    b[i] ── SetData ──▶ _B[i] ─┘
```

前八章常用 `_Result[id.xy]` 定位像素。这一次用 `_Sum[id.x]` 定位第几个整数。数据没有颜色，也无需为它创建 RenderTexture。

## 3　跟着 C# 准备三块数据


```csharp
a = new int[count];
b = new int[count];
result = new int[count];
for (int i = 0; i < count; i++)
{
    a[i] = i + 1;
    b[i] = 2 * i + offset;
}
```

`offset` 由第二排按钮决定。默认 B 是 0、2、4、6……。切换 **+10** 后，只有 B 的每项增加了 10，所以输出的每项也应该正好增加 10。


```csharp
using (var inputA = new ComputeBuffer(count, sizeof(int)))
using (var inputB = new ComputeBuffer(count, sizeof(int)))
using (var output = new ComputeBuffer(count, sizeof(int)))
{
    inputA.SetData(a);
    inputB.SetData(b);
    int kernel = shader.FindKernel("Add");
    shader.SetBuffer(kernel, "_A", inputA);
    shader.SetBuffer(kernel, "_B", inputB);
    shader.SetBuffer(kernel, "_Sum", output);
    shader.SetInt("_Count", count);
    shader.GetKernelThreadGroupSizes(kernel, out uint x, out _, out _);
    threads = (int)x;
    groups = Mathf.CeilToInt(count / (float)threads);
    shader.Dispatch(kernel, groups, 1, 1);
    output.GetData(result);
}
```

这里有五个动作。

1. **申请空间**。`new ComputeBuffer(count, sizeof(int))` 的两个参数分别是元素数和每项字节数。一个 `int` 占 4 字节。17 项的单个缓冲区需要 68 字节的数据空间，三块合计 204 字节，不含驱动管理开销。
2. **上传输入**。`SetData` 把两份 C# 数组的内容送入对应缓冲区。GPU 要完整覆盖每个有效输出，所以不必先上传一份全零的结果数组。
3. **绑定名字**。`FindKernel("Add")` 找到入口，`SetBuffer` 把三个实际缓冲区依次绑定到 HLSL 的三个名字。`SetInt` 单独传入逻辑长度。改 C# 数组后，已经上传的内容不会自动跟着变。
4. **执行**。查询 x 方向每组线程数，向上取整后提交。这里只沿 x 展开，另外两轴都设为 1。
5. **取回与清理**。`GetData(result)` 等到结果可用并复制到 C# 数组。走出三个 `using` 时依次释放缓冲区。界面仍可显示数据，因为它读取的是已经复制好的数组。

这是一轮操作的完整往返。小数组主要用来看清步骤，申请资源和同步等待本身也有开销。第 12、13 章会分别处理这两个问题。

## 4　读 HLSL，检查最后一个下标

```hlsl
#pragma kernel Add

StructuredBuffer<int> _A;
StructuredBuffer<int> _B;
RWStructuredBuffer<int> _Sum;
int _Count;

[numthreads(8, 1, 1)]
void Add(uint3 id : SV_DispatchThreadID)
{
    uint i = id.x;
    if (i >= (uint)_Count) return;
    _Sum[i] = _A[i] + _B[i];
}
```

`StructuredBuffer<int>` 给入口提供只读的整数序列。`RWStructuredBuffer<int>` 允许读写。本例只写 `_Sum`，每个有效线程恰好负责一项。

| 元素数 | 组数 | 覆盖的下标 | 最后一个有效下标 | 提前退出 |
| ---: | ---: | --- | ---: | ---: |
| 8 | 1 | 0–7 | 7 | 0 |
| 9 | 2 | 0–15 | 8 | 7 |
| 17 | 3 | 0–23 | 16 | 7 |

以 17 项为例，第三组有 8 个线程，只有 `i = 16` 的线程能通过检查。检查必须放到读取 `_A[i]` 和 `_B[i]` 之前。若写成 `i > _Count`，就会放过第一个非法下标 17。

## 5　让核对表发现一次错误

在着色器副本中把最后一行改为 `_Sum[i] = _A[i] + _B[i] + 1;`。预测左表会出现多少行不一致，再按 Play。对 8 项来说，应该是 **一致 0 / 8**。只恢复这一行就能再次通过。

| 现象 | 怎么查 |
| --- | --- |
| 控制台提示资源未绑定 | 核对入口名、三个带下划线的参数名和本次 Kernel 索引 |
| 只有最后一项不对 | 用 9 项检查组数是否为 2，除法是否先转成浮点 |
| 界面只能看到 9 行 | 选 **末尾**，总核对数与显示行数独立 |
| 数组修改后输出仍旧 | 确认修改之后重新调用了 `SetData` 和 `Dispatch` |

## 从空场景复现

1. 停止播放，新建场景并保留一台标签为 **MainCamera** 的相机。要与截图一致，可以用纯色背景 `#101929`。
2. 在空物体上挂 `ArraySum.cs`，将同目录的 `ArraySum.compute` 拖到 **Shader** 字段。
3. 保留工程的 `Common/` 目录。基类 [BufferLesson](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) 在启用时创建[界面](../../Assets/ComputeShaderTutorial/Common/LessonView.cs)并调用本章的 `Setup()`，停用时调用 `ReleaseResources()`。无需手动添加 Canvas。
4. 另存练习场景，按 Play 对照首图。做代码实验时先复制着色器并重新绑定。若修改 C#，把脚本副本和类改为同一个新名字，在练习场景里替换原组件。

## 自测与下一章

1. 33 个整数，每组 8 个线程，需要调度多少组？三个缓冲区的数据部分共占多少字节？
2. 如果只把 A 和 B 的绑定互换，现有加法能发现吗？怎样用一组输入辨别？
3. 在副本中改成 A 减 B，怎样同时更新 GPU 和 CPU 的检查逻辑？偏移为 10 时下标 16 应是多少？

[对照参考答案](../Exercises/09.md) · [ComputeBuffer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.html) · [SetData](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.SetData.html) · [SetBuffer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetBuffer.html)

**本章小结**　把独立的循环迭代映射到线程下标，就能在 GPU 上处理一列数据。下一章把一个整数换成一条包含位置和速度的记录。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。检查 3 种长度 × 2 个偏移的全部 68 项，以及开头与末尾预览。三种调度组数和所有加法结果都与 CPU 一致。

测试脚本触发 Unity 按钮事件，检查组件停用和重新启用，使用相机离屏渲染 1440 × 810 和 540 × 960 两种布局。截图来自本次运行。另用 DXC 检查过“给加法结果加 1 和数组相减”的着色器改法。播放验证覆盖随章原版场景，未覆盖练习改动、独立播放器、移动设备或其他图形 API。

[上一章](../01-Basics/08-高斯模糊图像处理器.md) · [教程首页](../../README.md) · [下一章 · StructuredBuffer 与 RWStructuredBuffer](10-只读与可写缓冲区.md)
