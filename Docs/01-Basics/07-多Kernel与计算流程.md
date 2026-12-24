# 第 07 章　多 Kernel 与计算流程

[教程首页](../../README.md) · [上一章](06-纹理读取与写入.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/07.md)

**给照片调亮再反色，和先反色再调亮，能得到同一张图吗？** 第 06 章已经在一次调度内做过两项运算。本章把它们拆开，停在中间看一眼。

你需要能区分只读的 `_Source` 和可写的 `_Result`。本章的目标是用两个 Kernel 连接一条处理流程，能画出每次调度读写的纹理，并通过中间结果定位绑定错误。

## 1　先运行，再预测

停止上一章的播放，在 **Tools → Compute Shader Tutorial** 里点击第 07 章的 **打开场景**。也可以在 Project 窗口搜索 `Chapter07 t:Scene`，打开 [Chapter07.unity](../../Assets/ComputeShaderTutorial/01-Basics/Chapter07/Chapter07.unity)。按 **Play**，切到 **Game**。

默认选项为 **亮度 → 反色**、倍率 **2**、**第二步**。找到图像下方从左数第二块灰色，它在原图中的线性 RGB 分量都是 0.25。

![先调亮再反色，第二步预览中底部第二个色块为灰色](../Images/Chapter07/start.png)

**本章源码**　[C# · PipelineLab.cs](../../Assets/ComputeShaderTutorial/01-Basics/Chapter07/PipelineLab.cs) · [HLSL · PipelineLab.compute](../../Assets/ComputeShaderTutorial/01-Basics/Chapter07/PipelineLab.compute) · [纹理生命周期与调度](../../Assets/ComputeShaderTutorial/Common/ComputeLesson.cs) · [界面代码](../../Assets/ComputeShaderTutorial/Common/LessonView.cs) · [测试图生成](../../Assets/ComputeShaderTutorial/Common/TestPattern.cs)

1. 点 **原图** 记住色块，再点 **第一步**。色块变亮。点 **第二步**，这块灰看起来几乎没有变化。先别急着判断第二步没运行，看看白块变成了什么。
2. 保持 **第二步**，改成 **反色 → 亮度**。同一块灰色现在变成白色，水面和天空也发生了变化。
3. 只把倍率改成 **1**，来回切换两种顺序。对比最后一张，再对比中间一张。哪一步仍能看出区别？

![先反色再调亮，原先的灰块变白，天空出现大片亮色](../Images/Chapter07/change.png)

## 2　先把一个通道算完

令 `c` 是原图中一个颜色分量，`g` 是亮度倍率。亮度操作为 `Gain(c) = saturate(c × g)`，反色操作为 `Invert(c) = 1 - c`。两者都保留 Alpha。

以像素 `(48, 12)` 为例，三个 RGB 分量相等，只算其中一个就够了。

| 倍率 | 顺序 | 输入 | 第一步的输出 | 第二步的输出 |
| --- | --- | --- | --- | --- |
| 2 | 亮度 → 反色 | 0.25 | 0.50 | 1 − 0.50 = 0.50 |
| 2 | 反色 → 亮度 | 0.25 | 0.75 | saturate(1.50) = 1 |
| 1 | 亮度 → 反色 | 0.25 | 0.25 | 0.75 |
| 1 | 反色 → 亮度 | 0.25 | 0.75 | 0.75 |

第一行的 0.5 恰好满足 `1 - c = c`，反色后它保持原值。换白色块试一下，第一步是 1，第二步会变成 0。**单个像素不变，无法证明整个处理步骤没有执行。**

## 3　同一个文件里有两个入口

```hlsl
#pragma kernel Gain
#pragma kernel Invert

Texture2D<float4> _Source;
RWTexture2D<float4> _Result;
float _Gain;

[numthreads(8, 8, 1)]
void Gain(uint3 id : SV_DispatchThreadID)
{
    uint width, height;
    _Result.GetDimensions(width, height);
    if (id.x >= width || id.y >= height)
        return;

    float4 src = _Source.Load(int3(id.xy, 0));
    _Result[id.xy] = float4(saturate(src.rgb * _Gain), src.a);
}

[numthreads(8, 8, 1)]
void Invert(uint3 id : SV_DispatchThreadID)
{
    uint width, height;
    _Result.GetDimensions(width, height);
    if (id.x >= width || id.y >= height)
        return;

    float4 src = _Source.Load(int3(id.xy, 0));
    _Result[id.xy] = float4(1.0 - src.rgb, src.a);
}
```

两条 `#pragma kernel` 各声明一个可调度的入口。它们在文件里的排列顺序不会自动产生调用。每个入口各有一份 `numthreads` 和边界检查，C# 可以只调其中一个，也可以调两次同一个。

- `Gain` 读取 `_Gain`，对 RGB 乘倍率并截断。
- `Invert` 只需要眼前的像素，计算 `1 - RGB`。
- 两者都使用 `_Source` 和 `_Result` 这两个名字。具体对应哪两张纹理，由 C# 在每次调度前决定。

## 4　画出资源的去向

`PipelineLab.Setup()` 调用 `PrepareImage(true)`，创建原图、临时结果和最终结果。请在纸上画三格，在每个箭头上写入口名。

```text
亮度 → 反色     Source ── Gain ──▶ Intermediate ── Invert ──▶ Output
反色 → 亮度     Source ─ Invert ─▶ Intermediate ─── Gain ───▶ Output
```

`Process()` 负责选择两个入口的先后顺序。

```csharp
int gain = shader.FindKernel("Gain");
int invert = shader.FindKernel("Invert");
shader.SetFloat("_Gain", gains[gainIndex]);

RunPass(order == 0 ? gain : invert, Source, Intermediate);
RunPass(order == 0 ? invert : gain, Intermediate, Output);
Preview();
```

1. 两个 `FindKernel` 把入口名转换为索引。切换顺序时，变的是传给 `RunPass` 的索引。
2. `_Gain` 是这个 ComputeShader 的共享参数。本例中只有 `Gain` 用它，且两步之间不改值，设一次即可。
3. 第一次调度把结果写入 `Intermediate`。第二次把同一张 `Intermediate` 作为输入，把结果写入 `Output`。
4. `Preview()` 根据当前选项把三张纹理中的一张交给界面。切换预览不重新调度。

再展开一次 `RunPass`。这里的“一个 Pass”就是一次资源绑定和调度。

```csharp
private void RunPass(int kernel, Texture source, RenderTexture destination)
{
    // 每个入口分别绑定。第二次调度直接读第一次写好的 GPU 纹理。
    shader.SetTexture(kernel, "_Source", source);
    shader.SetTexture(kernel, "_Result", destination);
    Dispatch2D(kernel, destination);
}
```

参数 `source` 用 `Texture`，所以能接收初始的 Texture2D，也能接收第一步写出的 RenderTexture。`destination` 必须适合随机写入。两次都要调用 [SetTexture](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetTexture.html)，因为纹理按具体 Kernel 绑定。即使名字相同，也要重新指定第二步的资源。

### 第二步要等到下一帧吗

本例在同一个常规 Unity 命令流里按顺序提交两次调度，第二次读取第一次的结果，Unity 负责处理这条 GPU 资源依赖。无需把中间像素复制回 CPU，也不用等待下一帧。C# 从 `Dispatch` 返回时，不能据此认定 CPU 已经拿到了结果。

这里的先后关系来自两次调度及资源依赖。一次调度内不同线程组的执行次序不能这样假定。后续讲线程同步和异步队列时会再区分这些情况。

## 5　做一次有意的接线错误

在练习场景中复制 `PipelineLab.cs` 为 `PipelineProbe.cs`，同步修改类名，用新组件替换原组件并绑定原着色器。临时把第二次 `RunPass` 的输入由 `Intermediate` 改成 `Source`。

```csharp
RunPass(order == 0 ? invert : gain, Source, Output);
```

选 **亮度 → 反色**。把倍率从 0.5 调到 2。第一步正常变化，但第二步只反转原图，所以无论倍率怎么调整，最终结果都一样。看完把输入改回 `Intermediate`。这个实验没有越界或编译错误，必须结合两张图才能找到原因。

| 症状 | 优先检查 |
| --- | --- |
| 第一步正常，第二步总像只做了最后一种处理 | 第二次是否误读 `Source` |
| 控制台提示某入口的纹理没有设置 | 两个 `SetTexture` 用的索引是否都与本次 `Dispatch` 一致 |
| 切换预览只看到同一张图 | 检查 `Intermediate` 和 `Output` 是否为不同对象，再看 `Preview()` 的选择 |
| 两种顺序最后看起来相同 | 先用倍率 2 的灰色块排除倍率 1 这种特殊情况 |

## 从空场景复现

1. 停止播放，创建新场景，保留一台标记为 **MainCamera** 的相机。背景可设为深蓝色 `#101929`。
2. 新建空物体，在 `Assets/ComputeShaderTutorial/01-Basics/Chapter07/` 中找到 `PipelineLab.cs` 并挂到物体上。将同目录的 `PipelineLab.compute` 拖入 **Shader** 字段。
3. 保留工程中的 `Common` 目录。基类 `ComputeLesson` 在组件启用时创建界面并调用本章的 `Setup()`，停用时释放资源。原图由 `TestPattern.Create()` 在运行时生成，无需导入图片。
4. 将练习场景另存，再按 Play 对照本章开头的画面。要改 HLSL 时，先复制一份计算着色器并把副本绑定到练习场景，方便随时切回原版。

## 6　自测与下一章

1. 把倍率设成 0.5，对灰色块手算两条路径。即便没有发生截断，顺序还重要吗？
2. 在第二步之后追加一次反色。如果希望保留原图和每个阶段供查看，需要哪些纹理？若只需保留原图和最终结果，可以复用哪一张？
3. 如果永远只看最终结果，能否把本章两步合到同一个 Kernel 里？写下亮度优先时的核心两行。思考这种方法对“读取周围像素”的处理有什么限制。

[对照参考答案](../Exercises/07.md) · [Unity 的 Dispatch](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.Dispatch.html) · [纹理和缓冲区的绑定要求](https://docs.unity3d.com/cn/2022.3/Manual/class-ComputeShader.html)

**本章小结**　给多阶段计算排错，先列出每步的入口、输入和输出，再从第一张不符合预期的图开始查。下一章的第二步会读取第一步产生的多行像素，做出真正的二维模糊。

## 验证记录

在工程临时副本中用 Unity 2022.3.62f3、URP 14.0.12、Windows Direct3D 11 和 RTX 3060 进入编辑器播放模式。两种执行顺序分别测试 0.5、1、2 三档倍率。对 6 种配置的中间纹理和最终纹理共 12 张图进行 CPU 逐像素核对，全部通过。另检查了“第一步”预览确实指向中间纹理。

用相机离屏渲染检查了 1440 × 810 横屏和 540 × 960 竖屏预览。测试脚本通过 Unity 事件或控件值变化操作界面、回读像素，检查组件停用时释放纹理和重新启用后重建。原版示例无需回读像素。

另将练习中合并亮度和反色的入口用 DXC 编译通过。练习改动只做了着色器编译检查。未验证其他图形 API、独立播放器或移动设备。

[上一章](06-纹理读取与写入.md) · [教程首页](../../README.md) · [下一章 · 阶段实践 · 图像处理器](08-高斯模糊图像处理器.md)
