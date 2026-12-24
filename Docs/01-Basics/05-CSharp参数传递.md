# 第 05 章　C# 参数传递

[教程首页](../../README.md) · [上一章](04-四种线程索引.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/05.md)

**拖动半径滑块时，GPU 怎么知道圆变大了？** 第 04 章让每个线程知道自己负责哪个像素。这次给所有线程同一组圆心、半径和颜色，让它们各自判断要填哪种颜色。

读到这里，应该已经能用 `id.xy` 定位像素、用 `Dispatch` 覆盖整张纹理。本章要学会从 C# 传入标量和向量，区分像素索引与像素中心，并用距离做出平滑的圆边。

## 1　先运行，再预测

停止上一章的播放，在 **Tools → Compute Shader Tutorial** 里点击第 05 章的 **打开场景**。也可以在 Project 窗口搜索 `Chapter05 t:Scene`，打开 [Chapter05.unity](../../Assets/ComputeShaderTutorial/01-Basics/Chapter05/Chapter05.unity)。按 **Play**，切到 **Game**。

初始纹理为 256 × 256。圆心在 `(128, 128)`，半径为 72 像素，中间是珊瑚色的实心圆。下面三个操作都可以直接在 Game 窗口完成。

![半径 72 的珊瑚色圆位于正中央，面板显示圆心和直径](../Images/Chapter05/start.png)

**本章源码**　[C# · CircleLab.cs](../../Assets/ComputeShaderTutorial/01-Basics/Chapter05/CircleLab.cs) · [HLSL · CircleLab.compute](../../Assets/ComputeShaderTutorial/01-Basics/Chapter05/CircleLab.compute) · [纹理生命周期与调度](../../Assets/ComputeShaderTutorial/Common/ComputeLesson.cs) · [界面代码](../../Assets/ComputeShaderTutorial/Common/LessonView.cs)

先猜一猜，把 X 从 128 减到 64，圆会变小还是向左移动？

1. 只改 **圆心 X**。圆向左移动，面板里的直径仍为 144。
2. 把 **圆心 Y** 设成 168，**半径** 设成 98。圆会从哪几条边伸出去？算一下 `64 − 98` 和 `168 + 98`。
3. 点 **青绿**。圆的颜色变了，左侧和上侧被裁掉的位置保持不变。

![圆心移到左上方，半径 98 的青绿色圆被上边和左边裁切](../Images/Chapter05/change.png)

## 2　沿着一次拖动读 C#

打开 `CircleLab.cs`，从半径滑块开始读。它的范围是 8 到 120，回调里的 `v` 是当前选中的整数。

```csharp
view.Slider(2, "半径   /   px", 8, 120, (int)radius, v => { radius = v; Draw(); });
```

`radius = v` 只更新 C# 对象的字段。继续进到 `Draw()`，下面六行把本次绘制所需的信息交给 GPU。

```csharp
int kernel = shader.FindKernel("DrawCircle");
shader.SetTexture(kernel, "_Result", Output);
shader.SetVector("_Center", new Vector4(center.x, center.y, 0, 0));
shader.SetFloat("_Radius", radius);
shader.SetVector("_Color", colors[colorIndex]);
Dispatch2D(kernel, Output);
```

| 调用 | HLSL 里的接收方 | 这里传入了什么 |
| --- | --- | --- |
| `FindKernel` | `#pragma kernel DrawCircle` | 找到这次要执行的入口 |
| `SetTexture` | `RWTexture2D<float4> _Result` | 绑定已经创建好的 256 × 256 输出 |
| 第一次 `SetVector` | `float4 _Center` | 前两项是圆心的像素坐标，后两项填 0 |
| `SetFloat` | `float _Radius` | 一个以像素为单位的半径 |
| 第二次 `SetVector` | `float4 _Color` | Unity 的 Color 隐式转为 Vector4，依次是 R、G、B、A |
| `Dispatch2D` | `[numthreads(8, 8, 1)]` | 每轴调度 32 组，共 65,536 个线程 |

注意哪些调用带 `kernel`。纹理要绑定到具体入口。这里的标量和向量在同一个 ComputeShader 对象的各入口间共享。名字要与 HLSL 完全一致，包括下划线和大小写。可查 [Unity 的 SetFloat 说明](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetFloat.html) 和 [SetVector 说明](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetVector.html)。

`Setup()` 最后主动调一次 `Draw()`，因此刚按 Play 就有圆。之后滑块或颜色发生变化才重新计算。没有操作时，界面继续显示上次写好的纹理。把 C# 字段改掉却漏掉调度，画面会停留在上一次的结果。

## 3　一个线程只回答一个问题

想象自己负责左下角的像素。你知道圆心，也知道自己的坐标。只要算出两点间的距离，就能判断自己位于圆内、圆外还是边缘。所有线程都运行相同的代码。

```hlsl
#pragma kernel DrawCircle

RWTexture2D<float4> _Result;
float4 _Center;
float _Radius;
float4 _Color;

[numthreads(8, 8, 1)]
void DrawCircle(uint3 id : SV_DispatchThreadID)
{
    uint width, height;
    _Result.GetDimensions(width, height);
    if (id.x >= width || id.y >= height)
        return;

    // 坐标使用像素单位。取像素中心，边缘留一个像素宽的过渡。
    float2 p = float2(id.xy) + 0.5;
    float d = length(p - _Center.xy);
    float coverage = saturate(_Radius + 0.5 - d);
    float3 background = float3(0.018, 0.043, 0.092);
    _Result[id.xy] = float4(lerp(background, _Color.rgb, coverage), 1.0);
}
```

先忽略边缘过渡，你可以把后三行理解为 `d <= _Radius` 时填圆的颜色，否则填背景色。这里有三个值得停下来算一算的地方。

### 为什么坐标要加 0.5

索引 `(0, 0)` 对应的像素占据了从 0 到 1 的小方格，中心在 `(0.5, 0.5)`。最右一列的中心是 255.5。把圆心设为 128 时，第 127 列和第 128 列的中心到这条中线都差 0.5。

所以滑块能选 256，它表示纹理的右边界或上边界。把圆心移到边界是合法的，实际写入纹理的索引仍然只到 255。

### 距离如何变成颜色

`length(p - _Center.xy)` 计算欧氏距离。下一行把距离换成权重，`saturate(x)` 把数值限制在 0 到 1。以半径 72 为例，取几个假想的距离。

| 像素中心距离 d | 72.5 − d | coverage | 写入颜色 |
| --- | --- | --- | --- |
| 71 | 1.5 | 1 | 圆的颜色 |
| 71.75 | 0.75 | 0.75 | 25% 背景加 75% 圆色 |
| 72 | 0.5 | 0.5 | 各一半 |
| 72.5 或更远 | ≤ 0 | 0 | 背景 |

`lerp(a, b, t)` 等价于 `a * (1 - t) + b * t`。从 71.5 到 72.5 的一像素宽度内做线性过渡，可以缓和锯齿。这是对覆盖程度的近似。最终 Alpha 固定为 1，边缘颜色已经与背景混合。

### 圆移走后，旧位置为什么没有残影

看最后一句赋值。即使 `coverage` 等于 0，线程也会把背景写回去。每次调度都完整地重画这张纹理，因此复用同一个 `Output` 就够了。

## 4　做一次可恢复的修改

在下面的练习场景副本中，把权重一行暂时换成 `float coverage = d <= _Radius ? 1.0 : 0.0;`。把半径调到 8，放大 Game 预览，观察斜向轮廓的台阶。再换回原来的公式，比较边缘过渡像素。

| 现象 | 先检查哪里 |
| --- | --- |
| 界面数值变了，圆没动 | 给 `Draw()` 加断点，确认传值发生在本次调度之前 |
| 圆一直挤在角落 | 检查是否把 0 到 1 的比例直接当作 0 到 256 的像素坐标 |
| 拖动后留下旧圆 | 检查圆外的线程是否提前返回，漏写了背景 |
| 改了颜色的 A 分量，画面没有变化 | 本例只取 `_Color.rgb`，写入的 A 由最后一行固定为 1 |

## 从空场景复现

1. 停止播放，创建新场景，保留一台标记为 **MainCamera** 的相机。背景可设为深蓝色 `#101929`。
2. 新建空物体，在 `Assets/ComputeShaderTutorial/01-Basics/Chapter05/` 中找到 `CircleLab.cs` 并挂到物体上。将同目录的 `CircleLab.compute` 拖入 **Shader** 字段。
3. 保留工程中的 `Common` 目录。基类 `ComputeLesson` 在组件启用时创建界面并调用本章的 `Setup()`，停用时释放资源。界面由运行时脚本生成，无需手工创建 Canvas。
4. 将练习场景另存，再按 Play 对照本章开头的画面。要改 HLSL 时，先复制一份计算着色器并把副本绑定到练习场景，方便随时切回原版。

## 5　自测与下一章

1. 圆心在 `(128, 128)`，半径 72。线程 `(127, 127)` 和 `(200, 128)` 分别写什么？试着算到小数点后两位。
2. 如何让用户用 0 到 1 表示圆心位置，同时继续用像素表示半径？把 `(0.25, 0.75)` 换算到一张 320 × 180 的纹理。
3. 在副本里添加一个可调的环宽参数。怎样用同一个距离画出外半径 72、宽 6 的空心圆，同时保留内外边缘过渡？

[对照参考答案](../Exercises/05.md) · [补充讲解 · 用两个实心圆画出圆环](05.1-圆环算法.md) · [查阅 HLSL 的 saturate](https://learn.microsoft.com/zh-cn/windows/win32/direct3dhlsl/dx-graphics-hlsl-saturate)

**本章小结**　C# 决定这一批线程共用哪些值，线程用自己的坐标把这些值变成像素颜色。下一章会再绑定一张纹理，让每个线程读取一份已有的颜色。

## 验证记录

在工程临时副本中用 Unity 2022.3.62f3、URP 14.0.12、Windows Direct3D 11 和 RTX 3060 进入编辑器播放模式。对圆心与半径组合 `(128,128,72)`、`(0,256,120)`、`(256,0,8)`、`(64,168,98)` 分别切换三种颜色。12 次输出与 CPU 距离公式逐像素核对通过，包含两处边界和最小、最大半径。

用相机离屏渲染检查了 1440 × 810 横屏和 540 × 960 竖屏预览。测试脚本通过 Unity 事件或控件值变化操作界面、回读像素，检查组件停用时释放纹理和重新启用后重建。原版示例无需回读像素。

另将实验中的硬边圆和练习中的圆环着色器用 DXC 编译通过。练习改动只做了着色器编译检查。未验证其他图形 API、独立播放器或移动设备。

[上一章](04-四种线程索引.md) · [教程首页](../../README.md) · [下一章 · 纹理读取与写入](06-纹理读取与写入.md)
