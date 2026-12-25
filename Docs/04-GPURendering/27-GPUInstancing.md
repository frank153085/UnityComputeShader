# 第 27 章　GPU Instancing

[教程首页](../../README.md) · [上一章](26-计算与渲染Shader协作.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/27.md)

**同样是 256 个立方体，能否只在 C# 中提交 4 次，而且保持每个方块的位置和颜色不变？** 每个立方体都使用同一份网格和材质，只需告诉 GPU 各自放在哪里、缩放多少。这就是本章要做的 GPU 实例化。

建议先运行[第 26 章](26-计算与渲染Shader协作.md)，理解计算着色器和渲染材质怎样共享一个缓冲区。本章要学会区分实例数量、矩阵数量和绘制提交次数，并能从一次不完整的尾批中找出漏绘原因。

## 1　先看画面，再看数字

停止播放，在 **Tools → Compute Shader Tutorial** 中打开第 27 章的 [Chapter27.unity](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter27/Chapter27.unity)。也可以在 Project 中搜索 `Chapter27 t:Scene`。按 **Play**，切到 **Game**。

默认是 **16 × 16、实例化、64 个**。画面里有 256 个立方体，外圈是蓝色，顶部有四个金色方块。右下角显示每帧提交 4 次，最后一次绘制 64 个。

![相同网格组成 16 × 16 的台阶，每批 64 个，共调用四次绘制接口](../Images/Chapter27/start.png)

1. 点 **逐个提交**。图案应保持不变，提交次数变成 256。切到 **256 个**，次数为什么仍然是 256？
2. 保持 **256 个**，点 **实例化**。现在 256 个方块只需提交一次。
3. 点 **17 × 17**。边长只多 1，实例数却多了 33。先计算第二批应交给 GPU 多少个矩阵，再看面板。
4. 维持 17 × 17，切到 **64 个**。观察最后一次绘制的数量有没有变化。

![17 × 17 共 289 个方块，以 256 为上限提交两批，尾批 33 个](../Images/Chapter27/change.png)

**对照源码**　[C# · InstanceGrid.cs](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter27/InstanceGrid.cs) · [计算 · InstanceGrid.compute](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter27/InstanceGrid.compute) · [渲染 · InstanceGrid.shader](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter27/InstanceGrid.shader) · [预览相机与渲染循环](../../Assets/ComputeShaderTutorial/Common/RenderLesson.cs) · [共用调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)

## 2　画一个立方体，需要准备什么

先想象把内建立方体摆在三个不同位置。三个方块的顶点连接关系完全一样。只要提供三份变换，渲染阶段就可以让同一组顶点出现在三个位置。每个这样画出来的对象叫作一个**实例**。

| 数据 | 谁准备 | 什么时候变化 |
| --- | --- | --- |
| 单位立方体 Mesh | Unity 内建资源，基类提供 `Cube` | 始终复用同一份 |
| 每个格子的变换矩阵 | C# 的 `BuildGrid()` | 改变网格大小 |
| 每个格子的颜色 | 计算着色器 `Paint` | 改变网格大小 |
| 哪些矩阵放在同一批 | C# 的 `SplitBatches()` | 改变网格大小或每批上限 |
| 这一帧使用哪种提交方式 | `RenderFrame()` | 由「逐个提交」或「实例化」决定 |

本例的 CPU 知道全部矩阵和实例总数。GPU 负责计算颜色、变换顶点并着色。切换提交方式不会重算颜色，也不会在场景中创建 256 个 GameObject。后续第 30、31 章再把绘制数量交给 GPU 决定。

### 从一个下标算出变换矩阵

```csharp
int count = side * side;
float center = (side - 1) * 0.5f;
matrices = new Matrix4x4[count];
for (int i = 0; i < count; i++)
{
    float x = i % side - center, z = i / side - center;
    float ring = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
    float y = (center - ring) * 0.32f - side * 0.06f;
    matrices[i] = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.identity,
        Vector3.one * 0.86f);
}
```

[Matrix4x4.TRS](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Matrix4x4.TRS.html) 根据位置、旋转和缩放构造矩阵。这里不旋转，三个方向都缩到 0.86，格子中心间距为 1，相邻立方体之间留下 0.14 的间隙。

默认边长 16，`center = 7.5`。计算 `ring` 时取离中心较远的那条轴，因此同一层台阶呈正方形。距离中心越近，`center − ring` 就越大，方块越高。

| 格子编号 (列, 行) | 下标 | 世界 x、z | ring | 世界 y |
| --- | ---: | --- | ---: | ---: |
| (0, 0) | 0 | (−7.5, −7.5) | 7.5 | −0.96 |
| (1, 1) | 17 | (−6.5, −6.5) | 6.5 | −0.64 |
| (7, 7) | 119 | (−0.5, −0.5) | 0.5 | 1.28 |
| (8, 8) | 136 | (0.5, 0.5) | 0.5 | 1.28 |

## 3　两种提交方式究竟差在哪一行

打开 `InstanceGrid.RenderFrame()`。先从下半段的 `else` 读起，再看上面的分批路径。

```csharp
material.enableInstancing = instanced;
int calls = 0;
if (instanced)
{
    foreach (var batch in batches)
    {
        Graphics.DrawMeshInstanced(cube, 0, material, batch, batch.Length, null,
            ShadowCastingMode.Off, false, PreviewLayer, preview, LightProbeUsage.Off);
        calls++;
    }
}
else
{
    foreach (var matrix in matrices)
    {
        Graphics.DrawMesh(cube, matrix, material, PreviewLayer, preview,
            0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        calls++;
    }
}
```

- **逐个提交**遍历 `matrices`。每拿到一个矩阵就调用一次 [Graphics.DrawMesh](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMesh.html)，传入该实例的变换。
- **实例化**遍历 `batches`。每次调用 [Graphics.DrawMeshInstanced](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstanced.html) 传入一整个矩阵数组和有效数量 `batch.Length`。参数 0 选择第一个子网格，预览相机、图层和阴影设置与逐个路径一致。
- [material.enableInstancing](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Material-enableInstancing.html) 决定材质是否启用实例化。使用实例化接口时，设备也必须[支持实例化](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/SystemInfo-supportsInstancing.html)。本工程的预览基类在启动时会检查支持情况。
- 每调用一次绘制接口就执行一次 `calls++`。这个计数器只统计当前示例从 C# 提交绘制的次数。它不包括计算调度、UI、其他相机或渲染管线的额外工作。

这两个接口与许多已有 Unity 工程中的写法一致。[Unity 2022.3 的接口说明](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstanced.html) 已将这条实例化接口标为旧接口，并推荐 [Graphics.RenderMeshInstanced](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.RenderMeshInstanced.html)。迁移时继续沿用「网格、材质、每个实例的变换」这三个概念，再按所用版本检查参数和限制。

### 为什么提交少了，画面里的物体没有减少

```text
逐个提交      M0       M1       M2       M3
             ↓        ↓        ↓        ↓
             画一个   画一个    画一个   画一个

实例化       [ M0, M1, M2, M3 ]
                       ↓
                一次提交，画四个
```

M0 到 M3 是四个实例的变换矩阵。CPU 少调用了三次绘制接口，GPU 仍需要处理四个实例的几何体。屏幕上要覆盖的区域也没有因为合批而缩小。

## 4　最后一批的长度从哪里来

本章用 64 和 256 作为教学用的每批上限，方便观察刚好整除与只多一项的差异。[DrawMeshInstanced 文档](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstanced.html) 给出的单次调用上限为 1,023 个实例。本例无需把数组填满这个上限。

```csharp
private void SplitBatches()
{
    // 每批只保留有效矩阵，最后一批不补零。每帧直接复用这些数组。
    int count = matrices.Length;
    batches = new Matrix4x4[(count + limit - 1) / limit][];
    for (int b = 0; b < batches.Length; b++)
    {
        int start = b * limit;
        int length = Mathf.Min(limit, count - start);
        batches[b] = new Matrix4x4[length];
        Array.Copy(matrices, start, batches[b], 0, length);
    }
    submissions = -1;
}
```

对于正整数数量 N 和每批上限 B，`(N + B - 1) / B` 使用整数除法，等价于 `ceil(N / B)`。第 b 批从 `b × B` 开始，长度为上限和剩余数量之间的较小值。这里预先切好矩阵数组，逐帧复用。代价是矩阵同时保存在原数组和批次数组里。

| 网格 | 实例数 | 每批上限 | 实例化提交次数 | 最后一批 |
| --- | ---: | ---: | ---: | ---: |
| 8 × 8 | 64 | 64 | 1 | 64 |
| 16 × 16 | 256 | 64 | 4 | 64 |
| 16 × 16 | 256 | 256 | 1 | 256 |
| 17 × 17 | 289 | 256 | 2 | 33 |
| 17 × 17 | 289 | 64 | 5 | 33 |

最后两行丢给尾批的起始下标都是 256。按 64 分批，前四批用掉 `4 × 64 = 256` 项。按 256 分批，一批就用掉 256 项。**整除时最后一批是满的**，直接把余数当作最后一批长度会把满批误当作 0。

注意两个独立的数字。计算着色器的每组线程数固定为 64，「每批上限」改变的是单次绘制允许提交的实例数。即使选择 256 个一批，计算 289 个颜色时仍然调度 5 个线程组。仅改变批次上限时不会触发新一轮颜色计算。

## 5　渲染 Shader 怎样选中当前实例

在 `InstanceGrid.shader` 中找到 `#pragma multi_compile_instancing`。这条指令让 Unity 编译支持实例化的着色器变体。接着在顶点输入结构中找到 `UNITY_VERTEX_INPUT_INSTANCE_ID`，它为实例化路径准备实例编号。

```hlsl
Surface Vert(Attributes input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    Surface output;
    output.clip = TransformObjectToHClip(input.positionOS);

    // 从当前矩阵的平移反推格子，避免换批时从零开始取色。
    float3 center = TransformObjectToWorld(float3(0, 0, 0));
    int2 cell = (int2)round(center.xz + 0.5 * (_Side - 1));
    int index = cell.y * _Side + cell.x;
    float light = 0.36 + 0.64 * saturate(dot(input.normalOS, float3(0.48, 0.86, -0.18)));
    output.color = _Colors[index].rgb * light;
    return output;
}
```

**第一步先选变换。** `UNITY_SETUP_INSTANCE_ID(input)` 放在顶点函数开头，后续变换函数才能使用当前实例对应的矩阵。`TransformObjectToHClip` 把单位立方体的局部顶点变换到裁剪空间。第 26 章已经在缓冲区中给出了世界坐标，这里还需要应用实例矩阵。

**第二步再找颜色。** 对立方体的局部原点调用 `TransformObjectToWorld` 得到当前实例的世界中心。由于所有中心按固定间距排列，给 x、z 加回半边长偏移并取整，就能恢复列号和行号。这种做法依赖规则网格。若方块会自由移动，可以另外保存每个实例的原始编号。

例如默认大小下，第 119 项属于第二批，批内下标是 55。它的中心为 (−0.5, 1.28, −0.5)。把两个水平分量加回 7.5，得到列 7、行 7，查色下标为 `7 × 16 + 7 = 119`。换成 256 个一批，它的查色下标依然是 119。

颜色来自 `InstanceGrid.compute` 中的 `Paint`。

```hlsl
float2 cell = float2(i % (uint)_Side, i / (uint)_Side);
float center = 0.5 * (_Side - 1);
float2 delta = abs(cell - center);
float ring = max(delta.x, delta.y);
float t = 1.0 - ring / center;
float3 color = lerp(float3(0.04, 0.16, 0.62), float3(0.04, 0.91, 0.65), t);
if (ring <= 1.0) color = float3(1.0, 0.55, 0.08);
_Colors[i] = float4(color, 1.0);
```

试着从最外圈走向中心。最外圈 `t = 0`，显示蓝色。越往内颜色越接近青绿色。`ring <= 1.0` 时单独改成金色。渲染阶段用局部法线与固定方向点乘，给三个可见面不同明暗。所有立方体都没有旋转，所以本例可以直接用局部法线。若要让方块各自旋转并保持光照方向不变，应先把法线变换到相同的坐标空间。

## 6　做一次颜色实验，再检查提交次数

在练习用的 `InstanceGrid.compute` 中把 `if (ring <= 1.0)` 暂改为 `if (ring <= 2.0)`。回到 **16 × 16、实例化、64 个**。金色区域应从 2 × 2 变成 4 × 4，而每帧依旧提交 4 次。切到逐个提交，金色方块仍有 16 个。恢复原条件再继续。

想确认实际渲染事件时，可以打开 **Window → Analysis → Frame Debugger**，选取预览相机 `Lesson Camera` 的立方体绘制事件，分别观察两种模式。面板的数字只回答脚本调用了几次绘制接口。整帧事件数、GPU 实际绘制命令数和每帧耗时要分别检查。实例化时 Unity 按整批的包围盒剔除与排序，大范围场景还需权衡批次数和剔除粒度。

| 现象 | 先检查 |
| --- | --- |
| 切到实例化就报错 | 设备支持、材质的实例化开关和 Shader 的实例化变体 |
| 逐个正常，实例化时许多方块重叠 | 顶点入口是否在使用变换矩阵前执行实例编号初始化 |
| 17 × 17 时漏掉一片 | 是否向上取整批次数，尾批是否复制剩余的 33 项 |
| 位置正确，图案每批重复 | 取色用的是全局格子编号，还是从零开始的批内编号 |
| 改上限后调用次数不变 | 当前是否处于逐个提交模式，或者两种上限都能一次装下全部实例 |

## 从空场景复现

1. 在本工程的 URP 环境中新建场景，保留标签为 **MainCamera** 的相机，可用纯色背景 `#101929`。
2. 给空物体挂 `InstanceGrid.cs`，把 `InstanceGrid.compute` 拖入 **Shader**，把 `InstanceGrid.shader` 拖入 **Preview Shader**。
3. 保留 `Common/` 目录。基类取得内建立方体并创建预览材质和相机。无需往层级面板添加 256 个物体。本章释放自己申请的颜色缓冲区，内建网格仍由 Unity 管理。
4. 另存练习场景后播放。修改前先复制着色器并重新绑定。若要改脚本，请一并修改副本的文件名和类名，再替换练习场景中的组件。

## 自测与下一章

1. 17 × 17、每批 64 个。列出每批的起始下标、末尾下标和长度。若复制时总从原数组的第 0 项开始，调用次数还正确吗？画面会怎样？
2. 默认的 16 × 16 改为 17 × 17，`ring <= 1.0` 时有多少个金色方块？中心下标是多少？使用每批 64 个时它在哪一批？
3. 假设将来扩展到 32 × 32，脚本准备了足够大的数组。每批 256 个时，计算组数、实例化提交次数和最后一批数量分别是多少？能否据此推出比逐个绘制快 256 倍？

[对照参考答案](../Exercises/27.md) · [Unity GPU Instancing 概览](https://docs.unity3d.com/2022.3/Documentation/Manual/GPUInstancing.html) · [实例化 Shader 宏](https://docs.unity3d.com/2022.3/Documentation/Manual/gpu-instancing-shader.html) · [Frame Debugger](https://docs.unity3d.com/2022.3/Documentation/Manual/FrameDebugger.html)

**本章小结**　矩阵描述每个实例放在哪里，分批决定 C# 要提交几次，顶点入口按当前实例选择矩阵。下一章把顶点编号和实例编号分别画成颜色，直接观察两种编号怎样变化。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。分别检查矩阵、颜色和分批后的矩阵顺序。三种网格尺寸、两种绘制方式和两档批量上限共 12 种组合，提交次数均符合预期。同一尺寸的 768 × 768 预览逐像素相同。17 × 17 时逐个提交 289 次，每批上限 256 时提交 2 次，尾批 33 个。

**播放模式下的排错实验**　将金色区域的判断改为 `ring <= 2.0`，默认 16 × 16 方阵里金色实例从 4 个变为 16 个，每帧仍提交 4 次。

通过 Unity 按钮事件验证交互，检查资源释放和组件重新启用。以 1440 × 810 和 540 × 960 两种布局离屏渲染，截图来自原版场景。播放验证覆盖原版及上述改码实验，未覆盖其他练习、独立播放器、移动设备或其他图形 API。

[上一章](26-计算与渲染Shader协作.md) · [教程首页](../../README.md) · [下一章 · 顶点与实例编号](28-顶点与实例编号.md)
