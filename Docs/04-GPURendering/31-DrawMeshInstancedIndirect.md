# 第 31 章　DrawMeshInstancedIndirect 网格间接绘制

[教程首页](../../README.md) · [上一章](30-间接绘制参数.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/31.md)

**面板显示 1024 个实例，为什么预览里一个立方体也没有？** 准备好网格、实例数据和绘制参数后，Unity 还需要一个能包住整批几何体的世界空间包围盒。本章故意把盒子移到别处，让你在不改动任何实例数据的情况下重现并修复这个问题。

先看[第 27 章的立方体实例化](27-GPUInstancing.md)和[第 30 章的四个参数](30-间接绘制参数.md)。这次要分清索引数和顶点数，把一个单位立方体放到不同位置，最后根据全部实例的尺寸算出正确的绘制边界。

## 1　先运行，让整片方阵消失再恢复

停止播放，打开 **Tools → Compute Shader Tutorial**，在第 31 章点击 **打开场景**，载入 [Chapter31.unity](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter31/Chapter31.unity)。也可以在 Project 里搜索 `Chapter31 t:Scene` 并双击。按 **Play**，切到 **Game**。

默认 **32 × 32 → 圆环 → 覆盖方阵**。每一格由同一份立方体网格拉伸而来，深蓝表示低柱，青色表示中间高度，金色表示高柱。观察右下方的五个参数，记住实例数和索引数。

![默认 1024 个立方体组成一圈高柱，每个实例使用 36 个索引](../Images/Chapter31/start.png)

1. 只点 **移出视野**。预览中的整片方阵会消失。检查五个数字有没有变化，再看每帧提交次数。
2. 点 **覆盖方阵** 恢复，再点 **放大四倍**。仔细比较柱子本身的尺寸和位置。扩大绘制边界会把网格一起放大吗？
3. 保持 **放大四倍**，切换到 **16 × 16 → 双峰**。索引数保持 36，实例数降为 256，柱子变粗。
4. 试试 **64 × 64 → 山峰**，把包围盒移出视野再恢复。4096 根柱子都由一次脚本调用提交。

![16 × 16 双峰方阵，放大的是包围盒，几何仍在原来的六乘六范围内](../Images/Chapter31/change.png)

**对照源码**　[C# · MeshBounds.cs](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter31/MeshBounds.cs) · [计算 · MeshBounds.compute](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter31/MeshBounds.compute) · [渲染 · MeshBounds.shader](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter31/MeshBounds.shader) · [预览相机与逐帧绘制](../../Assets/ComputeShaderTutorial/Common/RenderLesson.cs) · [一维调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)

## 2　一次绘制需要准备哪几类数据

先把默认场景拆开看。一条命令里只有五个整数，显然装不下 1024 根柱子的高度。

| 对象 | 里面有什么 | 哪个阶段使用 |
| --- | --- | --- |
| `mesh` | 单位立方体的顶点、法线和三角形索引 | 输入装配与顶点着色器 |
| `columns` | 每根柱子的水平位置、高度和宽度 | 计算入口写，顶点着色器按实例号读 |
| `args` | 每实例索引数、实例数、起始索引、基顶点、起始实例 | 间接绘制命令读取 |
| `bounds` | 包住整片方阵的世界空间中心和尺寸 | Unity 判断整批绘制是否可能可见 |

第 30 章只有筛选完成后才知道实例数，所以用 `CopyCount` 填第二个字段。本章方阵没有空格，点击按钮时 C# 就知道边长，可以直接计算 `side × side`。这仍是间接绘制，因为绘制接口接收的是指向命令数据的缓冲区。**谁写入命令**和**绘制如何取得参数**是两个独立问题。

## 3　从下标生成柱子

`Configure()` 通过基类的 `Cube` 取得 Unity 内置单位立方体。把柱子数据按最大规模 `64 × 64` 分配，每条记录为四个 float，总容量为 `4096 × 16 = 65536` 字节。切换边长时继续复用这块存储。

```hlsl
#pragma kernel BuildColumns

RWStructuredBuffer<float4> _Columns;
int _Side, _Profile, _Count;

[numthreads(64, 1, 1)]
void BuildColumns(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)_Count) return;
    uint2 cell = uint2(id.x % (uint)_Side, id.x / (uint)_Side);
    float stepSize = 6.0 / _Side;
    float2 p = (float2(cell) + 0.5) * stepSize - 3.0;
    float r = length(p);
    float t = saturate(1.0 - abs(r - 1.9) / 1.25);
    if (_Profile == 1) t = saturate(1.0 - r / 3.0);
    if (_Profile == 2) t = saturate(1.0 - length(float2(abs(p.x) - 1.45, p.y)) / 1.85);

    float height = 0.16 + 2.1 * t;
    // 世界空间水平中心 x、z，柱高，柱宽。柱底都位于 y = 0。
    _Columns[id.x] = float4(p, height, stepSize * 0.91);
}
```

先忽略高度，跟踪一根柱子的位置。选 **16 × 16**，要找全局下标 136 这一项。

1. 列号为 `136 % 16 = 8`，行号为 `136 / 16 = 8`。这里的除法取整数商。
2. 方阵宽 6，每格宽 `6 / 16 = 0.375`。用 `8 + 0.5` 取格子中心，减去 3 让方阵居中。得到 `x = z = 0.1875`。
3. 中心到原点的水平距离约为 0.265。圆环模式下它离半径 1.9 的高柱带较远，`t` 被限制为 0，柱高为 0.16。
4. 宽度为 `0.375 × 0.91 = 0.34125`，相邻格之间留 9% 的缝。因此这条记录是 `(0.1875, 0.1875, 0.16, 0.34125)`。

三种高度分布只改变 `t` 的计算。圆环看当前半径和 1.9 相差多少，山峰看离原点有多远，双峰用 `abs(p.x)` 在水平轴两侧各产生一个峰。三种情况下 `saturate` 都将 `t` 限在 0 到 1，所以高度始终在 0.16 到 2.26 之间。这条上限稍后会用来证明包围盒足够大。

## 4　为什么绘制命令多了第五个数

```csharp
private void Build()
{
    int kernel = shader.FindKernel("BuildColumns");
    shader.SetInt("_Side", side);
    shader.SetInt("_Profile", profile);
    shader.SetBuffer(kernel, "_Columns", columns);
    Dispatch1D(kernel, side * side);

    // 网格有索引。每个实例使用子网格 0 的完整索引范围。
    fields[0] = mesh.GetIndexCount(0);
    fields[1] = (uint)(side * side);
    fields[2] = mesh.GetIndexStart(0);
    fields[3] = mesh.GetBaseVertex(0);
    fields[4] = 0;
    args.SetData(fields);
    SetBounds();
}
```

`Build()` 先提交一维调度生成柱子，再从子网格 0 查询几何范围并上传命令。默认 1024 项，每组 64 个线程，正好 16 组。材质在初始化时已绑定同一块 `columns`，绘制前不用把位置读回 CPU。

| 下标 | 字节偏移 | 默认值 | 怎样读 |
| --- | ---: | ---: | --- |
| 0 | 0 | 36 | [GetIndexCount](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh.GetIndexCount.html) 给出每个实例使用的索引个数 |
| 1 | 4 | 1024 | 这一批要画的实例数 |
| 2 | 8 | 0 | [GetIndexStart](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh.GetIndexStart.html) 给出子网格在索引缓冲区中的起始位置 |
| 3 | 12 | 0 | [GetBaseVertex](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh.GetBaseVertex.html) 给出加到索引值上的基顶点偏移 |
| 4 | 16 | 0 | 从起始实例 0 开始，直接用实例号查表 |

立方体有六个面，每面两个三角形，每个三角形有三个索引，所以第一个字段是 `6 × 2 × 3 = 36`。别把它填成八个几何角点，也别用 `mesh.vertexCount`。一个网格可以有不同的索引复用方式，命令要描述的是**索引序列中的有效范围**。

想象另一份网格，子网格从第 12 个索引位置开始，索引值依次为 0、2、1，基顶点为 40。那么这个三角形实际访问顶点 40、42、41。起始索引决定从哪里取值，基顶点决定取出的值再加多少。本章这两项恰好都为零，仍然从网格查询，便于看清来源。

## 5　让一个立方体变成不同高度的柱子

打开 `MeshBounds.shader`。网格提供局部坐标和法线，`SV_InstanceID` 提供记录下标。先只关注位置计算。

```hlsl
Varyings Vert(float3 pos : POSITION, float3 normalOS : NORMAL, uint instance : SV_InstanceID)
{
    float4 col = _Columns[instance];
    float3 size = float3(col.w, col.z, col.w);
    float3 center = float3(col.x, col.z * 0.5, col.y);
    float3 world = pos * size + center;
```

记录的顺序是 `(水平 x, 水平 z, 高度, 宽度)`。世界位置的分量顺序是 `(x, y, z)`，所以要显式拆开。单位立方体的局部 y 从 −0.5 到 0.5。乘柱高 h 后，再将中心上移 h / 2。

```text
底面 y = −0.5 × h + h / 2 = 0
顶面 y =  0.5 × h + h / 2 = h
```

继续看第 136 根柱子。中心应为 `(0.1875, 0.08, 0.1875)`，缩放为 `(0.34125, 0.16, 0.34125)`。这样无论柱高怎样变化，底面都贴着同一平面。最后将已经算好的世界位置传入 `TransformWorldToHClip`。

色彩来自高度，面明暗来自法线和固定光照方向的点积。这里的立方体与坐标轴对齐，只做平移和沿各轴的缩放，缩放系数都为正。即使高度和宽度不同，面法线也仍然指向原来的坐标轴方向。换成带斜面的模型或加入旋转后，需要按实际变换正确处理法线。

## 6　整批边界怎样推导

```csharp
// 方阵宽、深均为 6，高度在 0 到 2.4 范围内。这里的 size 是全长。
bounds = new Bounds(new Vector3(0, 1.2f, 0), new Vector3(6, 2.4f, 6));
if (mode == 1) bounds.size *= 4;
if (mode == 2) bounds.center += preview.transform.right * 12;
```

[Bounds.size](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Bounds-size.html) 表示全长。这里中心为 `(0, 1.2, 0)`，尺寸为 `(6, 2.4, 6)`，因此世界空间范围为 x、z 各 `[−3, 3]`，y 为 `[0, 2.4]`。

- **水平范围**　首尾格中心距外边界各半格。每根柱子只占 0.91 格，向两侧各伸出 0.455 格，仍留有余量。
- **高度范围**　柱底为 0，顶面最高 2.26，盒顶为 2.4。山峰、双峰和圆环共用这个上限。
- **放大四倍**　中心保持不变，三个方向的全长都乘以 4。它仍能覆盖整个方阵，但更容易与视野相交，可能提交本可剔除的工作。
- **移出视野**　只把盒子的中心沿预览相机右方平移 12 个单位。相机是宽高各 10 的正交视图，包围盒在该方向的半宽最多为 `3√2 ≈ 4.24`，移走后离视野中心至少 7.76，超过可见半宽 5。柱子本身没有移动。

```csharp
protected override void RenderFrame()
{
    Graphics.DrawMeshInstancedIndirect(mesh, 0, material, bounds, args, 0, null,
        ShadowCastingMode.Off, false, PreviewLayer, preview, LightProbeUsage.Off);
}
```

`mesh, 0` 指定网格和子网格。紧跟 `bounds` 的 `args, 0` 表示从命令缓冲区第 0 字节开始读。后面关闭阴影和光照探针，限定预览层与预览相机。

[DrawMeshInstancedIndirect](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstancedIndirect.html) 以整批为单位接受边界检查。边界完全离开视野时，Unity 可能丢弃整批。通过检查后，该接口也不会替你逐根柱子做视锥剔除。面板中的「每帧提交 1 次」统计脚本发出的调用，无法证明 GPU 最终画出了多少像素。将来若要只保留可见的实例，需要另行筛选实例列表并同步更新命令中的实例数。

## 7　区分几何数据和边界错误

在练习着色器副本里，把 `float height = 0.16 + 2.1 * t;` 改成 `float height = 0.16;`。保留 **32 × 32 → 圆环 → 覆盖方阵**。这次预览应该变成平坦的深蓝方阵，参数仍为 `[36, 1024, 0, 0, 0]`。试着放大边界，圆环会回来吗？恢复高度表达式，再比较结果。

| 现象 | 先检查什么 |
| --- | --- |
| 柱子随视角整批消失 | 先放大正确位置的盒子排查，再核对世界空间中心、全长和最大变形 |
| 只有部分三角形或网格破碎 | 查询子网格的索引数、起始索引、基顶点，核对五字段顺序 |
| 所有立方体叠成一个 | 检查是否每个实例都误读了 `_Columns[0]`，确认材质已绑定缓冲区 |
| 数量正确却只剩平地 | 查看高度写入公式、记录的 z 分量和顶点着色器的 y 缩放 |
| 预览报错或材质异常 | 检查实例化、间接参数支持、两个着色器的绑定和 Console 编译信息 |

## 从空场景复现

1. 新建场景并保留带 **MainCamera** 标签的相机。主相机可使用纯色背景 `#101929`。
2. 在空物体上挂 `MeshBounds.cs`。将同目录的 `MeshBounds.compute` 拖到 **Shader**，将 `MeshBounds.shader` 拖到 **Preview Shader**。
3. 保留 `Common/`。基类自动创建启用实例化的材质并取得内置立方体，脚本调整预览相机朝向。无需摆放立方体、创建灯光或安装素材包。
4. 另存场景，按 Play。若 `SystemInfo.supportsIndirectArgumentsBuffer` 检查失败，先查当前平台及图形 API。停用时脚本释放两块缓冲区，内置网格仍由 Unity 管理。做实验前请复制计算着色器并在练习场景绑定副本。

## 自测与下一章

1. 切到 64 × 64。每组 64 个线程，要提交多少组？列出五个参数，计算提交给绘制命令的三角形总数。
2. 现在柱底固定在 −1，最大高度为 4，水平范围仍为 `[−3, 3]`。给出一个合适的世界空间包围盒。若又增加每根柱子沿 x 方向最多 ±0.5 的摆动呢？
3. 若每根柱子都可能被筛掉，怎样让 GPU 决定最终实例数？只把第二个字段从 1024 改成 200，能保证选出的恰好是目标 200 根吗？

[对照参考答案](../Exercises/31.md) · [Unity 间接网格绘制](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstancedIndirect.html) · [Bounds 的完整尺寸](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Bounds-size.html)

**版本提示**　学习计划选用 `DrawMeshInstancedIndirect` 来看清五字段布局。Unity 2022.3 文档已推荐 [Graphics.RenderMeshIndirect](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.RenderMeshIndirect.html)，迁移时请一并查阅其命令结构、着色器和 `RenderParams` 要求。

**本章小结**　绘制数量、实例变换和整批边界各有独立职责。下一章让 GPU 决定后续计算要启动多少个线程组，练习把有效实例数量换算为调度规模。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。逐项核对三档边长和三种柱高分布的几何数据、五个参数与方阵覆盖范围。检查放大前后的包围盒和移出视野后的视锥关系。16 × 16 双峰方阵的包围盒移出后，预览只剩背景，恢复正确边界后方阵重新出现。

**播放模式下的排错实验**　把高度写成常量 0.16，默认方阵的 1,024 根柱子都变为同高，五个绘制参数仍为 `[36, 1024, 0, 0, 0]`。

通过 Unity 按钮事件验证交互，检查资源释放和组件重新启用。以 1440 × 810 和 540 × 960 两种布局离屏渲染，截图来自原版场景。播放验证覆盖原版及上述改码实验，未覆盖其他练习、独立播放器、移动设备或其他图形 API。

[上一章](30-间接绘制参数.md) · [教程首页](../../README.md) · [下一章 · DispatchIndirect](32-DispatchIndirect.md)
