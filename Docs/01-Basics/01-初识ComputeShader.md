# 第 01 章　初识 Compute Shader

[教程首页](../../README.md) · [全书计划](../StudyPlan.md) · [术语表](../Glossary.md) · [本章练习答案](../Exercises/01.md)

**本章要解决的问题**　点击一次「珊瑚」，为什么整张图的 262,144 个像素都会换色？如果手一直不点，颜色为什么还能留在屏幕上？

只要能读懂 C# 的变量、方法和 `if`，就可以开始。第一次读到 HLSL 时，先找那行真正写颜色的代码，其他语法可以回头查。

## 1　先让方块换一次颜色

1. 打开当前 Unity 工程，等待导入和脚本编译完成。当前版本是 **Unity 2022.3.62f3，URP 14.0.12**。
2. 在 Unity 顶部菜单选择 **Tools → Compute Shader Tutorial**，点击第 01 章的 **打开场景**。也可以在 Project 窗口搜索 `Chapter01 t:Scene`，双击 [Chapter01.unity](../../Assets/ComputeShaderTutorial/01-Basics/Chapter01/Chapter01.unity)。若提示保存原场景，先保存自己的修改。
3. 按 **Play**，切到 **Game** 视图。配套场景已绑定好计算着色器，无需创建材质或拖入资源。

![第一章的初始画面，青绿色方块和已提交 1 次的计数](../Images/Chapter01/initial.png)

按下表操作。每次点击前，先猜一猜计数会不会变化。

| 你的操作 | 方块颜色 | 界面上的 Dispatch 计数 |
| --- | --- | --- |
| 刚进入播放模式 | 青绿 | 1 |
| 什么都不做，观察几帧 | 青绿 | 1 |
| 点击一次「珊瑚」 | 珊瑚 | 2 |
| 再点击一次「珊瑚」 | 珊瑚 | 3 |
| 点击「蓝紫」 | 蓝紫 | 4 |

第二次点「珊瑚」时，颜色看起来没变，数字却变了。**这个数字记录脚本提交计算的次数**。它既不表示当前帧数，也无法证明 GPU 已经完成计算。可以对照[第一次点「珊瑚」后的实际画面](../Images/Chapter01/coral.png)。

## 2　一次点击经过了哪些文件

在 Project 窗口找到 `Assets/ComputeShaderTutorial/01-Basics/Chapter01/`。三个文件承担不同的工作。

| 文件 | 阅读入口 | 负责什么 |
| --- | --- | --- |
| [FirstCompute.cs](../../Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.cs) | `OnEnable` 和 `Fill(Color color)` | C# 创建纹理、指定颜色并提交计算 |
| [FirstCompute.compute](../../Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.compute) | `void Fill(uint3 id …)` | HLSL 定义一个线程如何写一个像素 |
| [FirstComputePreview.cs](../../Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstComputePreview.cs) | `AddButton` 和 `LateUpdate` | 接收按钮点击，显示纹理和提交次数。第一次可以跳过 |

**Compute Shader（计算着色器）** 是在 GPU 上执行计算的程序。Unity 用扩展名 `.compute` 保存它，里面的代码用 HLSL 编写。本章让它写一张纹理，这份计算结果也可以留给后续 GPU 任务使用。

```text
点击「珊瑚」
    │
    ▼
C#  的 Fill(color)       选定纹理 Output，传入新颜色
    │
    │ Dispatch          提交这一批工作
    ▼
GPU 的 Fill(id)          每个有效线程负责一个坐标
    │
    │ _Result[id.xy] = _Color
    ▼
同一张 RenderTexture     保存所有像素的结果
    │
    ▼
RawImage                每帧显示这张图
```

注意这里有两个叫 `Fill` 的函数。它们分别写在 C# 和 HLSL 中。C# 方法叫什么可以自己定，真正把它们连起来的是 `FindKernel("Fill")` 找到的 GPU 入口和随后的 `Dispatch`。

## 3　先读 GPU 端，找出“写在哪里”和“写什么”

用 C# 逐个填充像素时，最直接的想法是写两层循环。

```csharp
// 思路对照，pixels 是假想的二维数组。无需把这段代码粘进工程。
for (int y = 0; y < 512; y++)
    for (int x = 0; x < 512; x++)
        pixels[x, y] = color;
```

现在只盯着最里面的赋值。假设有人已经把 `x` 和 `y` 给了你，剩下的事情就是向这个坐标写颜色。打开 [FirstCompute.compute](../../Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.compute)，下面是完整内容。

```hlsl
#pragma kernel Fill

// C# 用 SetTexture 绑定目标纹理，用 SetVector 传入颜色。
RWTexture2D<float4> _Result;
float4 _Color;

// 每组 8 × 8 个线程，每个有效线程负责一个像素。
[numthreads(8, 8, 1)]
void Fill(uint3 id : SV_DispatchThreadID)
{
    uint width, height;
    _Result.GetDimensions(width, height);
    if (id.x >= width || id.y >= height)
        return;

    _Result[id.xy] = _Color;
}
```

从最后一行赋值倒着读。

- **写什么**　`_Color` 是一个 `float4`，包含红、绿、蓝、透明度四个浮点数。本章所有有效线程都收到同一种颜色。
- **写在哪里**　`_Result` 是一张可读写的二维纹理。`id.xy` 取出坐标的前两个分量。若某个线程的 `id` 为 `(13, 7, 0)`，它只写 `(13, 7)` 这一个像素。
- **谁给出坐标**　`uint3` 表示三个无符号整数。`SV_DispatchThreadID` 告诉 GPU 把这个线程在整次调度中的坐标交给参数 `id`。这里的 z 恒为 0。
- **为什么先判断范围**　`GetDimensions` 取出实际宽高。宽度为 512 时，合法的 x 从 0 到 511。越过任意一条边就 `return`，避免访问纹理之外的内存。
- **一组执行多少次**　`[numthreads(8, 8, 1)]` 指定每组 8 × 8 × 1 个逻辑线程。
- **从哪个函数开始**　`#pragma kernel Fill` 将 `Fill` 声明为可从 Unity 调度的内核（Kernel）。

同一个函数会由许多逻辑线程执行。它们拥有不同的 `id`，而 `_Color` 相同，所以整张图像呈现纯色。GPU 根据硬件资源分批执行这些线程，程序无需依赖某个像素先写完。

## 4　再读 C# 端，找到谁发起了计算

打开 [完整的 FirstCompute.cs](../../Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.cs)。下面按执行顺序摘出关键语句。实际文件还包含设备检查和错误提示，跟做时请使用完整文件。

### 4.1　启用组件时准备一张可写的纹理

场景物体 `Chapter 01 - First Compute` 上的 **First Compute** 组件有一个 **Shader** 引用，它指向同目录的 `FirstCompute.compute`。Unity 启用该组件时调用 `OnEnable()`。

```csharp
kernel = shader.FindKernel("Fill");
Output = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGBFloat);
Output.enableRandomWrite = true;
```

| 代码 | 这一步发生了什么 |
| --- | --- |
| `FindKernel("Fill")` | 按名称找到 HLSL 入口，保存它的编号。这里还没有提交计算。 |
| `new RenderTexture(512, 512, 0, …)` | 指定宽和高，第三个参数 0 代表不需要深度缓冲。选用四通道浮点格式，与 HLSL 的 `float4` 对应。 |
| `enableRandomWrite = true` | 允许计算着色器按任意有效像素坐标写入。“随机写入”说的是地址可以自由选择，和颜色是否随机无关。 |

然后调用 `Output.Create()`，让 Unity 按设置创建 GPU 资源。**允许写入的标记必须在 Create 之前设置。** 源码用 `if (!Output.Create())` 处理失败情况。创建成功后，`Fill(Teal)` 提交第一次填色，这就解释了为什么刚播放时计数已经是 1。

### 4.2　每次调用 Fill 时指定“哪张图”和“什么颜色”

```csharp
shader.SetTexture(kernel, "_Result", Output);
shader.SetVector("_Color", color);
```

| C# 交给 GPU 的内容 | HLSL 如何接收 |
| --- | --- |
| `Output` 指向的实际纹理 | `RWTexture2D<float4> _Result` |
| `color` 中的四个数值 | `float4 _Color` |

`Output` 与 `_Result` 指向同一份纹理数据。绑定纹理时还要指定 Kernel。两个字符串的拼写和大小写都要与 HLSL 声明一致，包括开头的下划线。

### 4.3　用 Dispatch 提交这批工作

```csharp
shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
int groupsX = Mathf.CeilToInt(Output.width / (float)x);
int groupsY = Mathf.CeilToInt(Output.height / (float)y);
shader.Dispatch(kernel, groupsX, groupsY, 1);
DispatchCount++;
```

1. 第一行直接查询 `numthreads`，得到 x 和 y 都是 8。本章只使用单层二维纹理，忽略查询到的 z 分量。
2. 每组覆盖 8 列，512 列就需要 64 组，纵向同理。`(float)` 保留除法的小数部分，`CeilToInt` 再向上取整。
3. `Dispatch` 收到 **64 × 64 × 1 组**。每组 64 个线程，共 4,096 组，覆盖 262,144 个像素。
4. `DispatchCount++` 是本章自己写的普通 C# 计数器。一次提交只加 1。

可以把这三个数写在纸上，检查自己有没有把“提交次数”“组数”“线程数”混在一起。

```text
1 次 Dispatch
└─ 64 × 64 个线程组
   └─ 每组 8 × 8 个线程
      └─ 每个有效线程写 1 个像素
```

### 4.4　计算完成后，为什么颜色会一直保留？

在预览脚本中，`image.texture = output;` 把这张纹理交给 Unity 的 `RawImage` 控件显示。只要纹理仍然有效，下一帧可以继续显示它。按钮用 `button.onClick.AddListener(() => lesson.Fill(color))` 绑定一个动作，等你点击时才再次提交计算。这里无需从 GPU 把像素逐个读回 C#。

停用组件时，`OnDisable()` 通过 `Output.Release()` 释放纹理的 GPU 资源，再用 `Destroy(Output)` 销毁 Unity 对象，并清空属性。重新启用会创建新纹理，从青绿色重新开始。

## 5　做两个小实验

### 实验 A　只关掉显示，纹理还在吗？

**先猜**　重新打开预览后，会看到上一次的颜色，还是初始的青绿色？

1. 在播放中点击「珊瑚」，记下提交次数。
2. 在 Hierarchy 选中 `Chapter 01 - First Compute`。在 Inspector 中只取消勾选 **First Compute Preview**，别关掉整个物体。
3. 画面上只剩相机背景。重新勾选 **First Compute Preview**，你会看到珊瑚色和原来的计数。
4. 保持预览开启，这次停用再启用 **First Compute**。方块回到青绿色，计数回到 1。

这两个组件分别负责显示和管理资源。关掉显示不会销毁纹理，停用管理它的组件才会触发第 4.4 节的释放逻辑。

### 实验 B　让按钮继续工作，却无法改变颜色

**先猜**　如果 GPU 每次都写固定的黄色，点击「蓝紫」时，方块和计数各会怎样？

1. 停止播放，备份或记下 [FirstCompute.compute](../../Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.compute) 的最后一行赋值。
2. 只将 `_Result[id.xy] = _Color;` 改为 `_Result[id.xy] = float4(1, 1, 0, 1);`。保留原有的坐标和边界判断。
3. 保存文件，切回 Unity，等导入完成再按 Play。依次点击几个按钮。
4. 计数仍会增加，方块始终为黄色。C# 依然提交任务，GPU 写入的值已固定。
5. 停止播放，**恢复** `_Result[id.xy] = _Color;`，再播放一次，确认按钮能正常换色。

能用自己的话解释两个实验的区别，就已经理解了计算、数据和显示的分工。

## 6　想从空场景复现时

第一次阅读可以略过本节。下面用已有脚本重新搭建场景，不必复制源码，也不会覆盖示例。

1. 停止播放。用 **File → New Scene** 建一个带 Main Camera 的普通场景。若选了空场景，先用 **GameObject → Camera** 添加相机。
2. 选中相机，确认 **Tag** 为 **MainCamera**，将 **Environment → Background Type** 设为 **Solid Color**，背景可以选深蓝色 `#101929`。预览脚本会在主相机上显示界面，本章无需另外添加灯光、模型或材质。
3. 在 Hierarchy 右键选择 **Create Empty**，给空物体取名 `My First Compute`。
4. 将已有的 `FirstCompute.cs` 拖到这个物体上。在 **First Compute → Shader** 字段中拖入 `FirstCompute.compute`。注意这里接收的是计算着色器资源。
5. 将 `FirstComputePreview.cs` 拖到同一个物体上。预览脚本通过 `GetComponent<FirstCompute>()` 找到它需要的组件。
6. 用 **Save As** 另存为自己的练习场景。按 Play，重复第 1 节的四次观察，检查结果一致。

## 7　出现问题时，从现象往回查

| 现象 | 先检查哪里 | 如何处理 |
| --- | --- | --- |
| 菜单里没有教程入口 | Console 是否有红色编译错误 | 等待导入结束，先处理第一条编译错误。也可直接搜索 `Chapter01 t:Scene` |
| 只看到相机背景 | 当前场景、播放状态、Game 标签页和预览组件 | 确认已打开 Chapter01 并按 Play，物体和 First Compute Preview 均启用 |
| 提示绑定计算着色器 | First Compute 组件的 Shader 字段 | 停止播放，拖入同目录下的 `FirstCompute.compute` |
| 找不到 Fill | Console 与 `#pragma kernel Fill` | 先修复 HLSL 编译错误，再核对入口名的大小写 |
| 点击能增加计数，颜色总一样 | HLSL 最后一行赋值与 C# 参数名 | 恢复实验 B 的改动，核对 `_Color`、`_Result`，再试两种不同颜色 |
| 提示不支持计算或纹理写入 | 设备与图形 API | 本章需要 Compute Shader 和可随机写入的 ARGBFloat 纹理。在 Windows 上可用支持这些能力的 D3D11 设备验证 |
| 自己改了尺寸后边缘缺一条 | 组数计算和越界判断 | 检查除法前是否转换为浮点数、是否分别按宽高向上取整。保留越界判断 |

## 8　自测与课后练习

先写下预测，再打开[本章参考答案](../Exercises/01.md)。

1. 初次进入播放后，不点击按钮，等待 100 帧。提交计数是多少？哪个对象保存了前一次结果？
2. `id = (13, 7, 0)` 的线程收到珊瑚色时，它会写几个像素？如果 x 等于 512 呢？
3. 只改 C# 的一行，让打开场景时方块呈红色，同时保留「青绿」按钮的原有行为。应该改哪一行？
4. **选做**　输出纹理改为 513 × 512，每组仍有 8 × 8 个线程。横向需要几组？最后一组中每行有几个线程真的写入？

## 9　带走这三句话

- C# 负责准备资源、传参数和调用 `Dispatch`。
- HLSL 入口描述单个线程怎样根据坐标写出结果。
- 纹理保存结果，预览组件负责把它显示出来。

如果你能从按钮追踪到 `_Result[id.xy] = _Color`，就可以继续下一章。第 02 章会拆开 `float4` 的四个分量，观察单独改变一个颜色通道的效果。

**扩展阅读**　[Unity 2022.3 计算着色器手册](https://docs.unity3d.com/cn/2022.3/Manual/class-ComputeShader.html) 适合复习入口与资源绑定。想对照另一个项目，可以看 [MinimalCompute 的基础场景](https://github.com/cinight/MinimalCompute/tree/2022.3/Assets/01_Compute_Texture/01_1_Basic)。[资料索引](../References.md) 按本章的问题列出了对应的 API 文档。

## 10　示例验证记录

在工程临时副本中，用 Unity 2022.3.62f3、URP 14.0.12、Windows Direct3D 11 和 NVIDIA GeForce RTX 3060 进入编辑器播放模式。配套场景和脚本与本工程一致。验证用的像素回读只在临时测试中执行。

| 检查 | 结果 |
| --- | --- |
| 资源导入、C# 编译、计算着色器和场景引用 | 成功进入播放模式，初始提交 1 次 |
| 通过 Unity 按钮事件依次点击珊瑚、珊瑚、蓝紫、青绿 | 计数依次变为 2、3、4、5，每次核对 512 × 512 个像素，颜色全部符合预期 |
| 关闭再开启预览，随后关闭再开启计算组件 | 前者保留结果，后者释放并重建纹理，恢复青绿色和计数 1 |
| 相机离屏渲染 | 检查了 1280 × 720 横屏和 540 × 960 竖屏，方块、中文标签和按钮均可见 |

本次通过事件系统触发按钮，未手动点击窗口。其他图形 API、移动设备和最终独立播放器尚未验证。

[返回教程首页](../../README.md) · [下一章 · Compute Shader 的语法结构](02-ComputeShader的语法结构.md) · [查看学习计划](../StudyPlan.md)
