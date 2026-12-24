# 第 02 章　Compute Shader 的语法结构

[教程首页](../../README.md) · [上一章](01-初识ComputeShader.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/02.md)

**同一个输入，为什么点「原色」会看到棋盘格，点「A」却得到一块纯黑？**

上一章，GPU 把 `_Color` 原样写进每个像素。这一章保留相同的纹理和调度方式，只在写入前多做一步，挑出想看的分量。学完后，你应该能看懂一份 `.compute` 文件的入口、参数和函数体，预测它会写出哪四个数，并亲手改一行 HLSL 验证预测。

如果对 `Dispatch` 的印象还比较模糊，先记住它会让许多线程执行同一个函数。本章只跟踪其中一个像素。

## 1　先点两下，观察同一个 Alpha

1. 停止第一章的播放。在 Unity 顶部菜单打开 **Tools → Compute Shader Tutorial**，点击第 02 章的 **打开场景**。也可以在 Project 中搜索 `Chapter02 t:Scene`，双击 [Chapter02.unity](../../Assets/ComputeShaderTutorial/01-Basics/Chapter02/Chapter02.unity)。
2. 按 **Play**，切到 **Game**。默认选中「珊瑚」、输入 Alpha「0.5」和输出模式「原色」。你应该看到一块半透明的珊瑚色，下面透出棋盘格。
3. 先别急着看源码。把输入 Alpha 调到 **0**，再点输出模式 **A**。观察 `_Color` 的第四个数和 `_Channel` 的变化。

![初始画面，珊瑚色以 0.5 的不透明度盖在棋盘格上](../Images/Chapter02/original.png)

| 操作 | 输入的 A | 输出模式 | 屏幕上的方块 |
| --- | --- | --- | --- |
| 开始播放 | 0.5 | 原色 | 棋盘格上有一层珊瑚色 |
| 点击上排数值中的 0 | 0 | 原色 | 只见棋盘格 |
| 再点击下排的 A | 0 | A | 纯黑，棋盘格消失 |
| 保持 A 模式，点击 1 | 1 | A | 纯白 |
| 最后点击原色 | 1 | 原色 | 完全不透明的珊瑚色 |

这两排按钮都和 Alpha 有关，却在做两件事。**上排数值改变输入的第四个数。下排模式决定着色器拿这个数做什么。** 请先记住这个区别，下一节就能算出黑色的由来。

## 2　把一个像素拆成四个数

先看 [ChannelLab.cs](../../Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.cs) 里的默认颜色。

```csharp
public static readonly Color Coral = new Color(1f, 0.25f, 0.1f, 0.5f);
```

它通过 `SetVector` 传给 HLSL 中的 `float4 _Color`。`float` 是一个浮点数，`float4` 是把四个浮点数放在一起的向量。这里按红、绿、蓝、不透明度的顺序使用它们。

| 位置 | 颜色写法 | 坐标写法 | 初始值 |
| --- | --- | --- | --- |
| 第 1 个 | `_Color.r` | `_Color.x` | 1.00 |
| 第 2 个 | `_Color.g` | `_Color.y` | 0.25 |
| 第 3 个 | `_Color.b` | `_Color.z` | 0.10 |
| 第 4 个 | `_Color.a` | `_Color.w` | 0.50 |

把 Alpha 调到 0 后，传进去的值是 `(1, 0.25, 0.10, 0)`。现在跟踪像素 `(13, 7)`，只比较它在两种模式下写入的数值。

```text
输入 _Color               (1, 0.25, 0.10, 0)
                              │
             ┌────────────────┴───────────────┐
        原色，保留四个数                  A，取第 4 个数
             │                                │
             ▼                                ▼
写入  (1, 0.25, 0.10, 0)                (0, 0, 0, 1)
             │                                │
         完全透明                          不透明的黑色
```

| 原色模式，输入 A = 0 | A 模式，输入 A = 0 |
| --- | --- |
| ![原色模式下只看到棋盘格](../Images/Chapter02/transparent.png) | ![查看 A 分量时得到不透明黑色](../Images/Chapter02/alpha-zero.png) |

在本章的界面里，`RawImage` 按输出 Alpha 把纹理叠在棋盘格上。原色模式的最后一个数为 0，因此下面的棋盘格全部露出来。A 模式则把输入 Alpha 复制到红、绿、蓝三个位置，再把输出 Alpha 设为 1。这样，**输入 Alpha 为零也能被看见**。

棋盘格由 [ChannelPreview.cs](../../Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelPreview.cs) 在另一张纹理上绘制。`_Result` 里只保存这一轮计算写出的颜色。界面上的 `_Color` 显示提交给 GPU 的输入，不能把它当成 GPU 输出的读数。

## 3　读完整的计算着色器

打开 [ChannelLab.compute](../../Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.compute)。第一次只沿着 **入口名 → 输入参数 → 最后一行赋值** 读一遍。

```hlsl
#pragma kernel ShowChannel

RWTexture2D<float4> _Result;
float4 _Color;
int _Channel; // 0 原色，1 红，2 绿，3 蓝，4 Alpha

[numthreads(8, 8, 1)]
void ShowChannel(uint3 id : SV_DispatchThreadID)
{
    uint width, height;
    _Result.GetDimensions(width, height);
    if (id.x >= width || id.y >= height)
        return;

    // 原色保留输入 Alpha。查看单个通道时，用不透明的灰度显示它的数值。
    float4 pixel = _Color;
    if (_Channel == 1)
        pixel = float4(_Color.rrr, 1.0);
    else if (_Channel == 2)
        pixel = float4(_Color.ggg, 1.0);
    else if (_Channel == 3)
        pixel = float4(_Color.bbb, 1.0);
    else if (_Channel == 4)
        pixel = float4(_Color.aaa, 1.0);

    _Result[id.xy] = pixel;
}
```

### 3.1　第一行指定入口

`#pragma kernel ShowChannel` 告诉 Unity 把名为 `ShowChannel` 的函数编译成一个可以调度的入口。它是一条编译指令，行末不用分号。C# 通过 `shader.FindKernel("ShowChannel")` 得到该入口的编号。

注意区分两个概念。**Kernel 是要执行的函数，通道是传给这个函数的选项。** 切换五种模式时，程序始终调用同一个 Kernel。

### 3.2　函数外的三行声明输入和输出

| HLSL 声明 | C# 中对应的调用 | 含义 |
| --- | --- | --- |
| `RWTexture2D<float4> _Result;` | `SetTexture(kernel, "_Result", Output)` | 绑定可读写的二维纹理，每个像素含四个浮点分量 |
| `float4 _Color;` | `SetVector("_Color", color)` | 传入一组 RGBA 数值 |
| `int _Channel;` | `SetInt("_Channel", channel)` | 传入一个整数，选择 0 到 4 中的一种输出模式 |

`_Color`、`_Channel` 等名字由作者选择。开头的下划线是一种命名习惯。Unity 绑定参数时，需要 C# 字符串与 HLSL 声明逐字相同，包括大小写。

### 3.3　函数头说明每个线程接收什么

```hlsl
[numthreads(8, 8, 1)]
void ShowChannel(uint3 id : SV_DispatchThreadID)
```

- `[numthreads(8, 8, 1)]` 指定一组线程的形状。先沿用第一章的设置，第 03 章再改变它。
- `void` 表示函数不向调用者返回一个值。最终结果通过写入 `_Result` 留在 GPU 上。
- `uint3` 表示三个无符号整数。`id` 是参数名，`SV_DispatchThreadID` 是系统语义，它让 GPU 为每个线程提供全局坐标。
- `id.xy` 取该坐标的前两个分量，正好用作二维纹理的像素地址。

进入函数后，`GetDimensions` 取得宽和高。如果任意一维越界，`return;` 只让当前线程结束。其他有效线程仍然可以写自己的像素。

### 3.4　局部变量、条件和写入

`float4 pixel = _Color;` 创建一个当前线程自己的局部变量，先把输入颜色作为默认结果。此时纹理还没有改变。

`else if (_Channel == 2)` 用 `==` 比较两个整数是否相等。条件成立时，`pixel = float4(_Color.ggg, 1.0);` 用 `=` 把新值赋给 `pixel`。`else if` 让后面的模式只在前面没有匹配时继续判断。模式 0 不会进入任何分支，因而保留默认结果。

最后的 `_Result[id.xy] = pixel;` 才把四个数写到纹理上。第一章直接写入 `_Color`，这一章先用 `pixel` 组织结果。这样所有模式共用同一处纹理写入。

## 4　为什么 G 通道看起来是灰色？

选中「珊瑚」，把输入 Alpha 设回 0.5，点击 **G**。先读这条表达式，再看画面。

```hlsl
pixel = float4(_Color.ggg, 1.0);
```

| 表达式 | 类型 | 求值结果 |
| --- | --- | --- |
| `_Color.g` | `float` | `0.25` |
| `_Color.ggg` | `float3` | `(0.25, 0.25, 0.25)` |
| `float4(_Color.ggg, 1.0)` | `float4` | `(0.25, 0.25, 0.25, 1)` |

这种按顺序挑选、重复或交换分量的写法叫 **Swizzle（分量重排）**。三个颜色分量相等，所以看到灰色。最后补上的 `1.0` 让这块灰色完全不透明。

![珊瑚色的 G 通道被复制到 RGB，得到不透明灰色](../Images/Chapter02/green.png)

如果想看“只保留绿色”的结果，要把另两个位置设为零。第 6 节会亲手试一次。这里再记住两条语法规则。

- 同一次取分量可以写 `.rgb` 或 `.xyz`，不能混写成 `.xgb`。
- 读取时可以多次选中同一分量，例如 `.ggg`。赋值左侧不能重复指定同一个位置，例如 `pixel.rr = ...` 不能通过编译。

> **关于亮度**　本工程使用 Linear 色彩空间。表格里的 0.25 是写入纹理的线性数值。显示时会进行颜色空间转换，所以不要用屏幕取色器读到的 8 位数值直接反推代码是否正确。

## 5　跟着一次点击回到 C#

保持「珊瑚」和 Alpha 0.5，点击 G。三个脚本各做了一件事。

1. [ChannelPreview.cs](../../Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelPreview.cs) 中的模式按钮按「原色、R、G、B、A」排列，编号从 0 开始。点击 G 时，调用 `lab.Render(lab.InputColor, 2)`。
2. [ChannelLab.cs](../../Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.cs) 中的 `Render` 接收颜色和整数，将它们传给 GPU 并提交计算。
3. [ChannelLab.compute](../../Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.compute) 中的 `ShowChannel` 选择 G 分支，写出灰色。预览控件继续显示同一张输出纹理。

这是 `Render` 的核心部分。初次学习时，可以先跳过界面布局代码。

```csharp
shader.SetTexture(kernel, "_Result", Output);
shader.SetVector("_Color", color);
shader.SetInt("_Channel", channel);

shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
int groupsX = Mathf.CeilToInt(Output.width / (float)x);
int groupsY = Mathf.CeilToInt(Output.height / (float)y);
shader.Dispatch(kernel, groupsX, groupsY, 1);
```

和第一章相比，关键变化是第三行 `SetInt`。它把一个整数交给 HLSL 的 `int _Channel`，供接下来的计算使用。若只调用它而不提交新的 `Dispatch`，上一次写好的纹理仍然保留原来的颜色。

把下面这张表当成一次手算检查。假设输入始终是默认的珊瑚色，Alpha 为 0.5。先遮住最后一列，自己推算再逐个点击。

| 按钮 | `_Channel` | 写入前取了什么 | 纹理中的 RGBA |
| --- | --- | --- | --- |
| 原色 | 0 | 完整输入 | `(1, 0.25, 0.10, 0.5)` |
| R | 1 | 红色分量 | `(1, 1, 1, 1)` |
| G | 2 | 绿色分量 | `(0.25, 0.25, 0.25, 1)` |
| B | 3 | 蓝色分量 | `(0.10, 0.10, 0.10, 1)` |
| A | 4 | 输入 Alpha | `(0.5, 0.5, 0.5, 1)` |

如果点 R 时得到白色，你已经看到本章设计的效果。输入的红色分量达到 1，把它同时写入三个颜色分量就得到了白色。

## 6　动手做两个实验

### 实验 A　不改代码，辨认哪几个分量真正影响结果

**先猜**　选中「蓝紫」和 B 模式，随后把 Alpha 从 1 调到 0，方块会不会消失？

1. 选「蓝紫」，把 Alpha 设为 1，点 B，观察方块和输入值。
2. 保持 B 模式，依次点击 Alpha 的 0.5、0.25、0。第四个输入数在变，方块仍是白色。
3. 保持 Alpha 为 0，点「原色」，再点「A」。依次看到棋盘格和纯黑色。

蓝紫色的 B 为 1。B 模式使用 `_Color.bbb` 和常量 1，整个表达式没有读取 `_Color.a`。因此调整输入 Alpha 不会改变该模式的输出。

### 实验 B　只改一行，让 G 模式显示绿色

**先猜**　如果保留原来的 G 强度，把 R 和 B 设为 0，会得到什么颜色？

1. 停止播放。打开 [ChannelLab.compute](../../Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.compute)，定位到 `_Channel == 2` 下面的赋值。
2. 将 `pixel = float4(_Color.ggg, 1.0);` 临时换成下面这一行。

```hlsl
pixel = float4(0.0, _Color.g, 0.0, 1.0);
```

3. 保存，回到 Unity，等编译完成再播放。点击 G。默认珊瑚色写出 `(0, 0.25, 0, 1)`，方块变绿。
4. 保持 G 模式，改选「青绿」。输入 G 从 0.25 变为 0.75，绿色变亮。再切换到 R 和 B，其他分支仍按原来的方式显示灰度。
5. 停止播放，恢复 `pixel = float4(_Color.ggg, 1.0);`。保存并重新播放，确认 G 模式恢复灰色。

两种写法读取的都是同一个 G。差别在于你把这个值放进了哪些输出位置。

## 7　从空场景复现

想亲手搭建时，可以直接复用本章源码。以下操作请在新场景中完成，保留原来的教学场景。

1. 用 **File → New Scene** 新建带相机的场景。若选择空场景，用 **GameObject → Camera** 创建相机。确认相机标签为 **MainCamera**。
2. 在相机的 **Environment** 下把背景设为 **Solid Color**，可选深蓝色 `#101929`。
3. 用 **Create Empty** 新建物体，命名为 `My Channel Lab`。在 Project 窗口打开 `Assets/ComputeShaderTutorial/01-Basics/Chapter02/`。
4. 把 `ChannelLab.cs` 拖到空物体上。在 **Channel Lab → Shader** 中拖入同目录的 `ChannelLab.compute`。
5. 将 `ChannelPreview.cs` 挂到同一个物体上。播放时它会创建 Canvas、棋盘格、RawImage 和按钮，并在需要时创建 EventSystem。无需手工搭建界面。
6. 另存为自己的练习场景，按 Play。重复第 1 节的测试，确认原色和 A 模式在 Alpha 为 0 时表现不同。

如果要自己重写计算着色器，在 Project 窗口的另一个文件夹中右键打开 **Create** 菜单，新建 **Compute Shader** 资源。将模板完整替换成第 3 节的 HLSL，保存后把自己的资源拖给练习场景中的 **Shader** 字段。这样修改练习文件时不会影响原示例。

## 8　遇到问题时按现象检查

| 现象 | 先查哪一处 |
| --- | --- |
| 找不到 `ShowChannel` | 核对 `#pragma kernel ShowChannel`、函数名、`HasKernel` 和 `FindKernel`。检查是否误绑了第一章的资源。 |
| 切换通道，输入数字变化，画面却一直是原色 | 对照 `SetInt("_Channel", channel)` 和 `int _Channel;`，确认最后写入的是 `pixel`。 |
| 点击 R、G、B 只看到灰色 | 默认分支把同一个分量复制到 RGB。若希望单色显示，按实验 B 调整赋值。 |
| 输入 Alpha 为 0，查看 A 时仍露出棋盘格 | 检查 A 分支最后一个分量是否为 `1.0`。写成 `_Color.a` 会把用来观察数值的灰色也变透明。 |
| 编译器报告向量分量错误 | 检查是否混用了 `.xyzw` 与 `.rgba`，以及构造 `float4` 时分量是否配齐。 |
| 自己搭的场景没有方块或按钮无法点击 | 检查两个组件是否在同一物体、主相机标签和 EventSystem。工程原有配置使用旧版输入管理器。 |
| 提示不支持计算或纹理随机写入 | 设备需要支持 Compute Shader 和可随机写入的 ARGBFloat 纹理，先查看 Console 的第一条错误。 |

## 9　自测与练习

1. 青绿的 RGB 为 `(0.05, 0.75, 0.50)`。若输入 Alpha 为 0.25，原色、G、A 模式分别会写出哪四个数？哪个模式会露出棋盘格？
2. `_Color.zyx` 和 `_Color.bgr` 是否相同？`_Color.xgb` 呢？
3. 只修改声明局部变量的那一行，交换原色的红、蓝分量，保留绿色和 Alpha，同时让四个通道按钮仍然显示原输入分量。
4. 如果将最后一行误写成 `_Result[id.xy] = _Color;`，界面上的 `_Channel` 值仍会变化吗？如何通过一次点击发现问题？

[做完再对照参考答案](../Exercises/02.md)

## 10　小结与下一章

以后读一个新的 `.compute` 文件，先从 `#pragma kernel` 找入口，再对照 C# 里的绑定名，最后从资源写入那一行往前追踪值是如何得到的。要判断颜色是否透明，记得区分**输入 Alpha、输出 Alpha、显示时的背景**。

第 03 章将保持每个有效线程写一个像素的规则，改变线程组尺寸和纹理宽高，观察为什么有时边缘会少一列。

**扩展阅读**　[Microsoft Learn 的向量分量读写](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/dx-graphics-hlsl-per-component-math)介绍了分量别名、重排和写入限制。[Unity 2022.3 的 SetInt 文档](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetInt.html)可用来核对整数参数的传递方式。更多资料见[本书资料索引](../References.md)。

## 11　示例验证记录

在工程临时副本中使用 Unity 2022.3.62f3、URP 14.0.12、Windows Direct3D 11 和 NVIDIA GeForce RTX 3060 进入编辑器播放模式。测试脚本通过 Unity 的按钮点击事件操作界面并回读 GPU 纹理，正式示例无需回读。

| 检查项 | 结果 |
| --- | --- |
| 导入、编译、场景引用 | 成功进入播放模式，初始状态为珊瑚、Alpha 0.5、原色 |
| 输出正确性 | 3 种颜色 × 5 档 Alpha × 5 种模式，共 75 种组合。每种均逐一核对 262,144 个像素的 RGBA，全部通过 |
| 组件启停 | 重启预览后输入不变。停用计算组件会释放旧纹理，重新启用会恢复初始值并重新绑定预览 |
| 界面布局 | 通过相机离屏渲染检查 1440 × 810 横屏和 540 × 960 竖屏。正文为本次运行截图 |
| 练习代码 | 实验 B 的绿色输出和练习 3 的红蓝交换分别用 DXC 编译通过。这两种修改只做了编译检查 |

测试覆盖随章提供的原版场景。没有手动用鼠标逐项点击，也没有验证独立播放器、移动平台和其他图形 API。

[上一章 · 初识 Compute Shader](01-初识ComputeShader.md) · [教程首页](../../README.md) · [下一章 · 线程、线程组与 Dispatch](03-线程与线程组.md)
