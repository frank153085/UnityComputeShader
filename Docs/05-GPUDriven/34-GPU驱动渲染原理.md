# 第 34 章　GPU 驱动渲染原理

[教程首页](../../README.md) · [回顾第 32 章](../04-GPURendering/32-DispatchIndirect.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/34.md)

**要画 169 颗晶体，CPU 需要逐个告诉 GPU 画哪一颗吗？** 这次 CPU 只指定网格、规模和波形。计算着色器生成位置和一张原下标列表，绘制阶段按列表取数据。先让全部晶体都进列表，接下来三章再改变选择规则。

先回顾[第 30 章的计数复制](../04-GPURendering/30-间接绘制参数.md)和[第 31 章的五个参数](../04-GPURendering/31-DrawMeshInstancedIndirect.md)。学完第 32 章即可进入本章，后续再做第 33 章粒子实践。读完要能记录一份全量绘制基线，并判断数据错在生成位置、选择下标还是填写数量。

## 1　先运行，记下三个数字

停止播放，在 **Tools → Compute Shader Tutorial** 中选择第 34 章的 **打开场景**，载入 [Chapter34.unity](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter34/Chapter34.unity)。也可以在 Project 中搜索 `Chapter34 t:Scene`。按 **Play**，切到 **Game**。

默认 **13 × 13 → 波峰 → 斜视**。从中心向外看，晶体沿同心圆起伏。金色标记波峰，蓝色标记波谷。读右下方的候选数、绘制数和三角形数。

![13 × 13 的晶体组成同心波纹，169 个实例全部提交](../Images/Chapter34/start.png)

1. 点 **平面**。高低落差消失，颜色统一。看看实例和三角形有没有减少。
2. 点 **波峰** 恢复输入。重复运行应该得到相同的图案和统计。猜一下列表中下标的排列顺序是否也要完全相同。
3. 切换到 **17 × 17 → 波谷 → 俯视**。中心变成低点。相机扩大了观察范围，每颗晶体的世界空间大小保持不变。

![17 × 17 的俯视方阵，中心为波谷，289 个实例共 4624 个三角形](../Images/Chapter34/change.png)

**对照源码**　[C# · FullDraw.cs](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter34/FullDraw.cs) · [计算 · FullDraw.compute](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter34/FullDraw.compute) · [渲染 · FullDraw.shader](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter34/FullDraw.shader) · [共用网格与绘制](../../Assets/ComputeShaderTutorial/05-GPUDriven/DrivenCommon.cs) · [预览相机与绘制循环](../../Assets/ComputeShaderTutorial/Common/RenderLesson.cs) · [一维调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)

## 2　为什么先画全部

做完距离剔除，假设面板显示绘制了 49 颗晶体。单凭这个数字，无法判断减少了多少，也不知道留下的是否恰好是离参考点最近的 49 颗。先保存同一组输入下的全量结果，才能找出漏掉或误留的实例。

| 量 | 统计对象 | 默认值 |
| --- | --- | ---: |
| 候选数 | 参与位置计算的晶体数 | 169 |
| 绘制实例数 | 列表中的有效下标数，复制到命令第二项 | 169 |
| 几何三角形数 | 每实例索引数 ÷ 3 × 实例数 | 2,704 |

一颗晶体可能被另一颗遮挡，仍然占用一个实例名额。脚本每帧调用一次间接绘制，切换到更大方阵后依然是一次，单次工作量却增加了。上表描述提交的工作，不能由此读出实际可见像素数或耗时。

**GPU 决定列表内容和命令中的实例数**。CPU 仍负责选择入口、配置资源和提交命令。面板为教学保留一条回读，绘制直接使用 GPU 上的缓冲区。

## 3　算一个位置，写两份数据

```hlsl
#pragma kernel BuildAll

RWStructuredBuffer<float4> _Gems;
AppendStructuredBuffer<uint> _Visible;
int _Count, _Side, _Phase;

[numthreads(64, 1, 1)]
void BuildAll(uint3 tid : SV_DispatchThreadID)
{
    uint i = tid.x;
    if (i >= (uint)_Count) return;
    float2 p = float2(i % (uint)_Side, i / (uint)_Side) - 0.5 * (_Side - 1);
    float h = cos(length(p) * 1.10) * (1 - _Phase);
    _Gems[i] = float4(p.x, h, p.y, 0.5 + 0.5 * h);
    // 基线保留所有原下标，以后在这一行前增加不同的筛选条件。
    _Visible.Append(i);
}
```

以边长 13 为例。原下标 i = 84，整数除法与取余得到第 6 行、第 6 列。减去 `(13 − 1) / 2 = 6` 后，水平坐标就是 (0, 0)。方阵铺在世界空间的 XZ 平面，高度沿 Y 轴。

| 面板选项 | _Phase | 高度乘数 | 中心高度 h | 颜色参数 w |
| --- | ---: | ---: | ---: | ---: |
| 波峰 | 0 | 1 | 1 | 1 |
| 平面 | 1 | 0 | 0 | 0.5 |
| 波谷 | 2 | −1 | −1 | 0 |

`length(p)` 给出晶体距原点的水平距离，乘以 1.10 换成余弦的相位，单位是弧度。乘数为 −1 时波峰和波谷交换。最后把 [−1, 1] 的高度线性映射到 [0, 1]，用于着色。

- `_Gems[i]` 写固定位置的原始记录。每项 float4 占 16 字节，前三项存位置，最后一项存颜色参数。
- `_Visible.Append(i)` 只追加 4 字节的原下标。各线程先后到达的顺序不确定，但每个有效下标恰好出现一次。

两块缓冲区按最大的 17 × 17 申请，各有 289 个槽位。切回 9 × 9 后，本轮只处理 81 项。入口组宽为 64，`Dispatch1D` 启动两组，最后 47 个线程提前返回。

## 4　让列表长度进入绘制命令

在 `FullDraw.cs` 找到 `Build()`。

```csharp
private void Build()
{
    int kernel = shader.FindKernel("BuildAll");
    visible.SetCounterValue(0);
    shader.SetInt("_Side", side);
    shader.SetInt("_Phase", phase);
    shader.SetBuffer(kernel, "_Gems", gems);
    shader.SetBuffer(kernel, "_Visible", visible);
    Dispatch1D(kernel, side * side);
    ComputeBuffer.CopyCount(visible, args, sizeof(uint));
    args.GetData(fields); // 只为显示数字，绘制直接使用 args。
    RefreshView();
}
```

1. [SetCounterValue(0)](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.SetCounterValue.html) 让本轮重新从第一个槽位追加，切换规模或波形都要先做这一步。
2. `SetInt` 和 `SetBuffer` 为入口提供尺寸、波形和两张表。`Dispatch1D` 传入有效长度 `_Count` 并调度。
3. [CopyCount](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.CopyCount.html) 把追加数量写到 `args` 的字节偏移 4。它只更新第二个整数，保留其余四项。
4. `GetData` 为面板取回五个整数。绘制命令不读取 `fields` 这个 C# 数组。若改成逐帧模拟，应避免为了统计每帧同步等待。

打开共用的 `DrivenCommon.cs`，查看参数缓冲区最初的样子。

```csharp
public static ComputeBuffer Arguments(Mesh mesh)
{
    var args = new ComputeBuffer(5, sizeof(uint), ComputeBufferType.IndirectArguments);
    args.SetData(new uint[] { mesh.GetIndexCount(0), 0, mesh.GetIndexStart(0), mesh.GetBaseVertex(0), 0 });
    return args;
}
```

晶体由上下两个八棱锥拼合。各自有八个侧面，底面在内部，不生成底面三角形。每颗共 16 个三角形，使用 48 个索引。默认命令由 `[48, 0, 0, 0, 0]` 变成 `[48, 169, 0, 0, 0]`。

## 5　跟踪一个实例到屏幕

在 `FullDraw.shader` 找到顶点着色器的开头。

```hlsl
uint id = _Visible[instance];
float4 gem = _Gems[id];
float3 world = gem.xyz + pos * 0.44;
float3 tint = lerp(float3(0.035, 0.12, 0.72), float3(0.02, 0.91, 0.71), gem.w);
tint = lerp(tint, float3(1.0, 0.53, 0.075), smoothstep(0.62, 0.98, gem.w));
```

假设 `_Visible[0] = 84`，第一个绘制实例就会读取第 84 号晶体，选的是中心。网格局部顶点缩放到 0.44 倍，再平移到这个中心。颜色根据高度和表面朝向变化，晶体各面因此有明暗差别。

材质在 `Configure()` 中绑定 `_Gems` 和 `_Visible`。计算阶段写这两份数据，渲染阶段读它们。发生切换时重建数据，静止时仍由基类逐帧调用 `RenderFrame()`。最后进入 `DrivenCommon.Draw()`。

```csharp
var bounds = new Bounds(Vector3.zero, new Vector3(18, 6, 18));
Graphics.DrawMeshInstancedIndirect(mesh, 0, material, bounds, args, 0, properties,
    ShadowCastingMode.Off, false, layer, camera, LightProbeUsage.Off);
```

这里使用[第 31 章同一间接绘制接口](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstancedIndirect.html)。第 34–37 章共用世界空间包围盒。最大方阵中心的 X、Z 范围为 [−8, 8]，再加 0.44 的几何余量，仍在半宽 9 内。垂直方向的高度最多为 1，加上几何余量也小于半高 3。改变位置范围时要重新核对这个盒子。若迁移到新接口，另查 [RenderMeshIndirect](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.RenderMeshIndirect.html) 的命令格式。

## 6　做一张可复用的记录表

固定 **平面 → 俯视**，依次切换规模。接下来三章的坐标取自 13 × 13 的平面。

| 边长 | 64 线程的组数 | 候选 / 绘制 | 三角形 |
| ---: | ---: | --- | ---: |
| 9 | 2 | 81 / 81 | 1,296 |
| 13 | 3 | 169 / 169 | 2,704 |
| 17 | 5 | 289 / 289 | 4,624 |

**动手实验**　复制计算着色器并在练习场景重新绑定。把 `_Visible.Append(i);` 改成 `if (i % 2u == 0u) _Visible.Append(i);`。13 × 13 每行有奇数个格子，偶数下标交错成棋盘格。原记录仍有 169 项，命令中只剩 85 个实例和 1,360 个三角形。恢复原行后观察方阵是否填满。

| 现象 | 先检查什么 |
| --- | --- |
| 首帧正常，第二次点击数量异常 | 是否重置追加计数 |
| 改成棋盘格后只剩前几行 | 顶点着色器是否把 instance 直接当成原下标 |
| 改波形没反应 | 检查入口收到的 _Phase 和回调是否执行 Build |
| 画面整批消失 | 核对材质绑定、间接参数和世界空间包围盒 |

## 从空场景复现

1. 创建场景，保留一台带 **MainCamera** 标签的相机。想与截图一致，可以把背景设为纯色 `#101929`。
2. 新建空物体，挂上 `FullDraw.cs`，把同目录的 `FullDraw.compute` 拖入 **Shader**，`FullDraw.shader` 拖入 **Preview Shader**。
3. 保留 `Common/`、`05-GPUDriven/DrivenCommon.cs` 以及本工程的 URP 配置。需要支持计算着色器、实例化和间接参数缓冲区的设备。另存练习场景后播放。
4. 共用代码运行时生成晶体，停用组件时本章释放三块缓冲区并销毁网格。改动前复制计算着色器，确保练习场景使用副本。

## 自测与下一章

1. 17 × 17 方阵需要几组线程？多少线程提前返回？命令的五项分别是什么？
2. 在 13 × 13 平面里，原下标 84 为什么不能直接当成绘制实例编号 84？只保留奇数下标会剩多少颗？
3. 如果只想看同一方阵的斜视和俯视图，需要重新计算位置吗？如果要比较它们的 GPU 时间，记录表还缺什么？

[对照参考答案](../Exercises/34.md) · [Unity 间接绘制](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstancedIndirect.html) · [Unity 追加计数复制](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeBuffer.CopyCount.html) · [包围盒](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Bounds.html)

**本章小结**　原始记录决定画什么，列表决定画哪些，命令里的实例数决定读多长。下一章只让距离满足条件的下标进入列表。

## 验证记录

在临时工程副本中使用 Unity 2022.3.62f3、URP 14.0.12 进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。对三种方阵与三种波形逐项核对 CPU 参考位置、实例编号集合和间接参数，并切换俯视与斜视。默认 13 × 13 方阵提交 169 颗晶体。改为只追加偶数编号后，提交数变为 85。

验证脚本触发场景控件，检查资源释放和组件重新启用，并以 1440 × 810 和 540 × 960 离屏渲染界面。正文截图来自原版场景。测试覆盖原版和上述改码实验，未覆盖其余改动、独立播放器、移动设备或其他图形 API。

[回顾第 32 章](../04-GPURendering/32-DispatchIndirect.md) · [教程首页](../../README.md) · [下一章 · 距离剔除](35-距离剔除.md)
