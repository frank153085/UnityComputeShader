# 第 29 章　DrawProcedural

[教程首页](../../README.md) · [上一章](28-顶点与实例编号.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/29.md)

**一条分成 8 段的彩带，为什么只生成 18 个顶点，却要提交 48 个索引？** 想象两排钉子沿螺旋线排开。计算着色器决定每颗钉子钉在哪里，索引缓冲区记录每次选哪三颗钉子围成一个三角形。相邻三角形可以反复用到同一颗钉子。

沿用[第 28 章](28-顶点与实例编号.md)的顶点编号和[第 15 章](../02-Buffer/15-GraphicsBuffer与原始数据访问.md)的缓冲区知识。本章要能独立写出两段彩带的索引、手算提交数量，并解释索引绘制时的 `SV_VertexID` 到底从哪里来。

## 1　先运行，再把三角形找出来

停止播放，通过 **Tools → Compute Shader Tutorial → 第 29 章 → 打开场景** 载入 [Chapter29.unity](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter29/Chapter29.unity)。也可以在 Project 中搜索 `Chapter29 t:Scene`。按 **Play**，切到 **Game**。

默认 **128 段 → 2 圈 → 全部 → 彩带**。从中心的暖色端沿彩带向外走，看看这条曲线在哪里转了两圈。面板显示生成 258 个顶点，提交 768 个索引，绘制 256 个三角形。

![128 段的双圈螺旋彩带，颜色从中心的暖色逐渐过渡到外端的青绿色](../Images/Chapter29/start.png)

1. 点 **一半**。先预测彩带会变短还是变粗。观察面板，顶点生成数量和索引提交数量哪一个发生了变化？
2. 恢复 **全部**，点 **8 段 → 1 圈 → 叠加三角网格**。从内端开始数，每个四边形有一条对角线，整圈共 16 个三角形。
3. 保持 8 段，点 **四分之一**。现在看得到几段？其中有多少个不同的角？先写出答案，再看下一节。

![单圈螺旋的八个四边形显示白色分割线，每段均由两个三角形组成](../Images/Chapter29/change.png)

**对照源码**　[C# · RibbonDraw.cs](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter29/RibbonDraw.cs) · [计算着色器](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter29/RibbonDraw.compute) · [渲染着色器](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter29/RibbonDraw.shader) · [一维调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) · [预览相机与材质](../../Assets/ComputeShaderTutorial/Common/RenderLesson.cs)

## 2　先在纸上连两段

把刚才看到的两段临时拉直。沿彩带每走一步，在同一个截面上放两个顶点。偶数编号在内侧，奇数编号在外侧。

```text
截面      0          1          2
外侧      1──────────3──────────5
          │╲         │╲         │
          │   ╲      │   ╲      │
          │      ╲   │      ╲   │
          │         ╲│         ╲│
内侧      0──────────2──────────4
               段 0       段 1
```

| 段号 | 第一个三角形 | 第二个三角形 | 两个三角形的公共边 |
| ---: | --- | --- | --- |
| 0 | 0、1、2 | 2、1、3 | 1 和 2 |
| 1 | 2、3、4 | 4、3、5 | 3 和 4 |

两段只需要 6 个不同的顶点，却需要给 4 个三角形提供 12 个角。顶点 2 同时出现在三个三角形里。把表里两列三角形从左到右、逐行写入一维数组，就得到索引序列 `[0, 1, 2, 2, 1, 3, 2, 3, 4, 4, 3, 5]`。

换成 N 段，只要第一段有起点，之后每多一段就多一个截面。于是有下面四个数量。

| 问题 | 公式 | 8 段 | 128 段 |
| --- | ---: | ---: | ---: |
| 计算着色器要生成多少个截面？ | N + 1 | 9 | 129 |
| 一共有多少条顶点记录？ | 2 × (N + 1) | 18 | 258 |
| 完整显示多少个三角形？ | 2 × N | 16 | 256 |
| 完整绘制提交多少个索引？ | 6 × N | 48 | 768 |

## 3　C# 一次性生成连接顺序

打开 `RibbonDraw.cs`。不同分段数使用相同的局部连接规则。程序直接为最大 128 段分配一张索引表。每次绘制只取前面需要的部分。

```csharp
private void CreateIndices()
{
    // 相邻两段共用同一对接缝顶点。连接顺序只需生成一次。
    var data = new uint[6 * MaxSegments];
    for (int s = 0; s < MaxSegments; s++)
    {
        uint a = 2u * (uint)s;
        int k = 6 * s;
        data[k]     = a;
        data[k + 1] = a + 1u;
        data[k + 2] = a + 2u;
        data[k + 3] = a + 2u;
        data[k + 4] = a + 1u;
        data[k + 5] = a + 3u;
    }
    indices = new GraphicsBuffer(GraphicsBuffer.Target.Index, data.Length, sizeof(uint));
    indices.SetData(data);
}
```

`a = 2s` 是第 s 段内侧起点的**顶点下标**。同一段依次用到 `a`、`a+1`、`a+2`、`a+3`。另一个数 `k = 6s` 是这段第一个索引在**索引数组中的位置**。例如段 1 的第一个索引写在 `data[6]`，写进去的值却是 2。

[GraphicsBuffer.Target.Index](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/GraphicsBuffer.Target.Index.html) 告诉 Unity 要把这块缓冲区用于索引绘制。`data.Length` 表示索引项数，`sizeof(uint)` 是单项 4 字节。完整索引表占 `768 × 4 = 3072` 字节。调用一次 `SetData` 上传，停用时调用 `Dispose()`。

位置记录放在另一块 `ComputeBuffer`，每项 4 个 float，最大容量为 258 项。把两种用途分开后，计算着色器只需写位置，不必改动索引表。Direct3D 11 对同一缓冲区兼作 Index 和 Structured 有限制，详见上面的 Unity 说明。

## 4　GPU 决定每个截面的位置

```csharp
private void BuildVertices()
{
    int kernel = shader.FindKernel("BuildRibbon");
    shader.SetInt("_Segments", segments);
    shader.SetInt("_Turns", turns);
    shader.SetBuffer(kernel, "_Vertices", vertices);
    Dispatch1D(kernel, segments + 1);
    material.SetBuffer("_Vertices", vertices);
    material.SetInteger("_Segments", segments);
    RefreshDraw();
}
```

`_Segments` 决定曲线采样密度，`_Turns` 决定绕几圈。C# 调用 `Dispatch1D(kernel, segments + 1)`，每个有效线程负责一个截面，同时写出内外两个顶点。计算入口和预览材质都绑定同一块 `vertices`。材质还要单独接收 `_Segments` 来显示网格线。

```hlsl
#pragma kernel BuildRibbon

RWStructuredBuffer<float4> _Vertices;
int _Count, _Segments, _Turns;

[numthreads(32, 1, 1)]
void BuildRibbon(uint3 id : SV_DispatchThreadID)
{
    uint s = id.x;
    if (s >= (uint)_Count) return;

    float t = s / (float)_Segments;
    float angle = 6.2831853 * _Turns * t;
    float2 dir = float2(cos(angle), sin(angle));
    float radius = lerp(0.75, 4.15, t);

    // xy 是世界平面坐标，z 沿长度从 0 增至 1，w 区分内外侧。
    _Vertices[2u * s]      = float4(dir * (radius - 0.45), t, 0);
    _Vertices[2u * s + 1u] = float4(dir * (radius + 0.45), t, 1);
}
```

把 `s` 除以分段数得到沿彩带的进度 `t`。第一个截面取 0，最后一个截面正好取 1。若除以 `_Count`，终点就到不了 1。

- **方向**由角度决定。圆周一圈是 2π 弧度，`(cos(angle), sin(angle))` 是从原点指向圆周的单位向量。
- **半径**从 0.75 线性增长到 4.15。同一个方向上各减、加 0.45，得到内外两个端点，两者沿半径相距 0.90。
- **附加数据**保存在 z、w 中。z 表示进度，w 表示内侧 0、外侧 1。只有 xy 用来确定世界空间位置。

手算 **8 段、1 圈** 时的截面 2。`t = 2 / 8 = 0.25`，角度是 90°，方向约为 `(0, 1)`。中心半径为 `0.75 + (4.15 − 0.75) × 0.25 = 1.60`。顶点 4 约为 `(0, 1.15, 0.25, 0)`，顶点 5 约为 `(0, 2.05, 0.25, 1)`。这就是只画四分之一时的末端。

## 5　索引怎样到达顶点着色器

```csharp
protected override void RenderFrame()
{
    Graphics.DrawProcedural(material, bounds, MeshTopology.Triangles,
        indices, indexCount, 1, preview, null, ShadowCastingMode.Off, false, PreviewLayer);
}
```

把这几行和上一章并排看。`MeshTopology.Triangles` 后面多了一块 `indices`，紧接着的整数表示**本次使用的索引项数**，最后的 `1` 表示只画一个实例。预览相机每帧需要一次提交，位置和索引表可以跨帧复用。

这里使用 Unity 2022.3 [Graphics.DrawProcedural 的索引重载](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawProcedural.html)，便于和上一章的非索引重载直接对照。Unity 文档已将这组接口标为旧接口。新项目还可以对照 [RenderPrimitivesIndexed](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.RenderPrimitivesIndexed.html) 和 [RenderPrimitives](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.RenderPrimitives.html) 阅读，分别处理索引和非索引绘制。

```hlsl
Varyings Vert(uint vertexID : SV_VertexID)
{
    // 索引绘制时，vertexID 就是这一次要取的顶点下标。
    float4 data = _Vertices[vertexID];
    Varyings o;
    o.positionCS = TransformWorldToHClip(float3(data.xy, 0));
    o.uv = data.zw;
    return o;
}
```

在本例中，绘制管线按顺序取出索引值，将这个值作为 [SV_VertexID](https://learn.microsoft.com/en-us/windows/win32/direct3d11/d3d10-graphics-programming-guide-input-assembler-stage-using) 提供给顶点着色器。前六个索引可以这样追踪。

```text
索引数组中的位置       0   1   2   3   4   5
读取的索引值           0   1   2   2   1   3
选择的顶点记录         0   1   2   2   1   3
```

例如第 3 项的值为 2，直接读 `_Vertices[2]`。不需要自己再查一次索引表。表中记录的是每个三角形的取数关系，GPU 可能缓存并复用相同顶点的变换结果，不能把索引项数当成顶点着色器实际执行次数。

顶点着色器把 `data.xy` 放到 z 为 0 的世界平面，再变换到裁剪空间。它还把 `data.zw` 作为 `uv` 传给片元着色器。整条彩带都由这些缓冲区描述，场景中不需要 MeshFilter。

## 6　揭开网格，缩短彩带

勾勒三角网格时，片元着色器需要知道像素靠近哪条边。沿长度的进度乘以分段数，再取小数部分，得到段内的 u。横向的 v 来自插值后的内外标记。看第 2 节的图，左上是 `(0, 1)`，右下是 `(1, 0)`。连接这两个点的对角线满足 `u + v = 1`。

所以 `abs(u + v - 1)` 越接近 0，就越靠近两个三角形的公共边。四周边缘再分别检查 u 和 v 到 0 或 1 的距离。代码用 [fwidth](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/dx-graphics-hlsl-fwidth) 估计每个像素对应的坐标变化量，让不同段上的线条粗细接近。网格由片元着色器根据当前连接规则画出，若修改了对角线方向，也要调整这条公式。

范围按钮做的是另一件事。`RefreshDraw()` 里有两步整数运算。

```csharp
int visible = segments * quarters / 4;
indexCount = visible * 6;
```

四分之一、一半、全部对应 `quarters = 1、2、4`。选择 **8 段 → 四分之一** 时，预览只显示 2 段，提交 12 个索引，引用前 6 条顶点记录。面板仍显示生成 18 个顶点，因为完整的 9 个截面已经生成。改变范围不重新派发计算。

## 7　动手改变一次宽度

在练习用的计算着色器副本里，只把第二次写入的 `radius + 0.45` 改为 `radius + 0.15`。使用 **1 圈 → 全部**。观察彩带哪一侧移动。内侧顶点应该保持原位，外侧终点的 x 从 4.60 变为 4.30，宽度从 0.90 变为 0.60。索引表和面板上的数量都不变。恢复原值后继续。

| 现象 | 优先检查 |
| --- | --- |
| 最后一段飞向远处 | 检查有无生成第 N 个截面，容量是否至少有 `2 × (N + 1)` 条 |
| 只能看到部分曲线 | 检查范围选择和 `indexCount` 的单位，完整绘制需要 6N 项 |
| 三角形交叉或连接到错误位置 | 分清 `a = 2s` 和 `k = 6s`，先核对前 12 项索引 |
| 8 段时转角明显 | 粗采样只会连出直线段，增加分段数后再观察，避免误判成索引错误 |
| 改变圈数后没有变化 | 确认调用了 `BuildVertices()`，计算入口收到新值，渲染材质仍然读取同一块缓冲区 |

## 从空场景复现

1. 保留标签为 **MainCamera** 的主相机，背景可设为纯色 `#101929`。
2. 新建空物体，挂上 `RibbonDraw.cs`。把同目录的 `RibbonDraw.compute` 绑定到 **Shader**，把 `RibbonDraw.shader` 绑定到 **Preview Shader**。
3. 保留工程的 URP 配置和 `Common/`。基类负责创建预览相机、材质和纹理，脚本会生成两块缓冲区。停用组件时会释放这两块资源。
4. 另存练习场景，按 Play。改动前先给练习场景绑定着色器副本，避免影响原始示例。

## 自测与下一章

1. 选择 32 段、2 圈，只显示一半。应生成多少条顶点记录？需要多少组计算线程？提交多少个索引？实际引用的最大顶点下标是多少？
2. 从 0 开始编号，段 5 的六个索引分别是什么？它们放在索引数组的哪些位置？索引数组第 33 项对应哪个顶点？
3. 把段 0 的公共边从 1–2 换成 0–3，六个索引可以怎样写？叠加网格的对角线公式要怎么改？

[对照参考答案](../Exercises/29.md) · [Unity 的索引缓冲区要求](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/GraphicsBuffer.Target.Index.html) · [Unity 索引程序化绘制](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.RenderPrimitivesIndexed.html)

**本章小结**　顶点记录保存属性，索引表决定连接关系，提交范围决定绘制其中多少项。这里的数量由 C# 算好。下一章把决定数量的工作交给 GPU，观察一次筛选如何直接改变后面的绘制。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。核对索引表中的 768 个索引，按三种分段数和两种圈数重新计算每个内外侧顶点。分别切换显示比例和网格开关，36 种组合的提交索引数均符合预期。

**播放模式下的排错实验**　把外侧偏移从 0.45 改为 0.15，默认双圈曲线最后一个外侧顶点的 x 从 4.60 减到 4.30。

通过 Unity 按钮事件验证交互，检查资源释放和组件重新启用。以 1440 × 810 和 540 × 960 两种布局离屏渲染，截图来自原版场景。播放验证覆盖原版及上述改码实验，未覆盖其他练习、独立播放器、移动设备或其他图形 API。

[上一章](28-顶点与实例编号.md) · [教程首页](../../README.md) · [下一章 · 间接绘制参数](30-间接绘制参数.md)
