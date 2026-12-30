# 第 37 章　GPU LOD 选择

[教程首页](../../README.md) · [上一章](36-视锥剔除.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/37.md)

**169 颗晶体一颗都不删，怎样把 2,704 个三角形减到 1,512 个？** 把同一物体做成几种精细程度不同的网格，再按观察条件选择其中一种。这些精细程度称为细节层级（Level of Detail，简称 LOD）。

先回顾[第 35 章的平方距离](35-距离剔除.md)和[第 31 章的网格绘制命令](../04-GPURendering/31-DrawMeshInstancedIndirect.md)。本章把一张追加列表扩展为三张。读完应该能检查每个原下标恰好进入一张列表，并按实际使用的网格算出总三角形数。

## 1　先运行，放大观察边缘轮廓

停止播放，在 **Tools → Compute Shader Tutorial** 中选择第 37 章的 **打开场景**，载入 [Chapter37.unity](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/Chapter37.unity)。也可以在 Project 中搜索 `Chapter37 t:Scene`。按 **Play**，切到 **Game**。

默认 **3 和 5 → X 为 0 → 按距离**。中心是金色八边形，中间一圈是青色五边形，外围是蓝色三角形。颜色方便识别，注意各个轮廓确实有不同的边数。

![默认高精度 29 个，中精度 52 个，低精度 88 个，共 1512 个三角形](../Images/Chapter37/start.png)

1. 点 **全部高精度**。现在每个位置都用同样的八边形轮廓，三角形回到第 34 章的 2,704 个。观察实例总数有没有改变。
2. 切回 **按距离**，再点 **2 和 4**。金色区域缩小，蓝色区域扩大。先预测几何量会增加还是减少。
3. 把 X 改为 **−3**。中间一圈有一部分超出候选范围。把三个数量相加，检查是否仍为 169。

![中心移到左侧，两条阈值改为 2 和 4，三类分别有 13、35、121 个实例](../Images/Chapter37/change.png)

**对照源码**　[C# · ChooseLod.cs](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/ChooseLod.cs) · [计算 · ChooseLod.compute](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/ChooseLod.compute) · [渲染 · ChooseLod.shader](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter37/ChooseLod.shader) · [共用网格与绘制](../../Assets/ComputeShaderTutorial/05-GPUDriven/DrivenCommon.cs) · [预览相机与绘制循环](../../Assets/ComputeShaderTutorial/Common/RenderLesson.cs) · [一维调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)

本例用地面的参考点模拟玩家位置，俯视相机只负责展示。真实项目也可以依屏幕尺寸选层级。同一个物体在透视相机中越远通常越小，改变物体尺寸或视场角也会改变投影大小。Unity 的 [LOD Group](https://docs.unity3d.com/2022.3/Documentation/Manual/class-LODGroup.html) 用物体在屏幕上所占的相对高度设置切换阈值。本章选水平距离，是为了能逐格手算。

## 2　先算每种网格的代价

打开 `DrivenCommon.Gem(sides)`。赤道一圈的顶点构成一个正多边形，每条边分别连向上、下两个尖端，产生两个三角形。几何在运行时生成，所有层级使用同一个中心和相同的高度。

| 级别 | 俯视轮廓 | 每实例三角形 | 每实例索引数 | 颜色 |
| --- | --- | ---: | ---: | --- |
| 0 高 | 八边形 | 16 | 48 | 金色 |
| 1 中 | 五边形 | 10 | 30 | 青色 |
| 2 低 | 三角形 | 6 | 18 | 蓝色 |

俯视时底部可能被挡住，统计仍包括提交的上下两部分。检查实际网格可以看 `mesh.GetIndexCount(0)`，本例用三角形列表，每三个索引构成一个三角形。

## 3　从两条半径得到三段距离

默认参考点为 (0, 0)，两条切换半径为 3 和 5。任选原下标 i，先算出水平坐标 `(i % 13 − 6, i / 13 − 6)`，其中除法取整数商。令 d² 表示与参考点的水平距离平方。

| 条件 | 例子 | 进入的列表 |
| --- | --- | --- |
| d² ≤ 9 | (3, 0)，刚好为 9 | 高 |
| 9 < d² ≤ 25 | (3, 4)，刚好为 25 | 中 |
| d² > 25 | (4, 4)，为 32 | 低 |

用第 35 章逐排计数的方法，半径 3 的圆包含 29 格，半径 5 的圆包含 81 格。中间区域需要扣掉内圆。于是高、中、低数量分别为 29、52、88。

```text
总实例数 = 29 + 52 + 88 = 169
三角形数 = 29 × 16 + 52 × 10 + 88 × 6
         = 464 + 520 + 528 = 1512
相对全高精度少提交 2704 − 1512 = 1192 个三角形
```

如果直接把 81 当成中精度数量，内圈 29 颗就被算了两次。接下来在着色器里排除这个错误。

## 4　每个线程只能选择一条路

```hlsl
#pragma kernel Classify

RWStructuredBuffer<float4> _Gems;
AppendStructuredBuffer<uint> _High, _Medium, _Low;
int _Count, _Side, _CenterX, _Near2, _Far2, _ForceHigh;

[numthreads(64, 1, 1)]
void Classify(uint3 tid : SV_DispatchThreadID)
{
    uint i = tid.x;
    if (i >= (uint)_Count) return;
    float2 p = float2(i % (uint)_Side, i / (uint)_Side) - 0.5 * (_Side - 1);
    float2 delta = p - float2(_CenterX, 0);
    float d2 = dot(delta, delta);

    // 下标只进一个列表，级别另存进记录，方便按颜色复核。
    int level;
    if (_ForceHigh || d2 <= _Near2)
    {
        level = 0;
        _High.Append(i);
    }
    else if (d2 <= _Far2)
    {
        level = 1;
        _Medium.Append(i);
    }
    else
    {
        level = 2;
        _Low.Append(i);
    }
    _Gems[i] = float4(p.x, 0, p.y, level);
}
```

`_ForceHigh` 为 1 时，所有有效线程走第一个分支。否则先判断内圆，只有没进内圆的线程才去判断外圆。剩余项都进入最后的 `else`。这保证一个有效原下标只追加一次，不需要让三个列表的计数器互相等待。

每个线程还将选中的级别写入 `_Gems[i].w`，方便渲染阶段用颜色复核。颜色来自记录，轮廓来自命令选择的网格。若蓝色图形也是八边形，就应优先检查绘制时传入的是哪份网格。

## 5　列表、网格、命令要一一对应

在 `ChooseLod.Configure()` 中找下面的循环。三块追加缓冲区的容量都为 169，因为不能预先假设任一列表最多只装三分之一。点「全部高精度」就会让一张列表装下全部候选。

```csharp
int[] sides = { 8, 5, 3 };
for (int i = 0; i < 3; i++)
{
    meshes[i] = DrivenCommon.Gem(sides[i]);
    lists[i] = new ComputeBuffer(Count, sizeof(uint), ComputeBufferType.Append);
    args[i] = DrivenCommon.Arguments(meshes[i]);
    properties[i] = new MaterialPropertyBlock();
    properties[i].SetBuffer("_Visible", lists[i]);
}
```

`meshes[i]` 保存第 i 级的网格，`lists[i]` 保存它使用的原下标，`args[i]` 保存本级的五个绘制参数。材质由三次提交共用，属性块 [MaterialPropertyBlock.SetBuffer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/MaterialPropertyBlock.SetBuffer.html) 为每次绘制单独选择 `_Visible`。这样同一个渲染着色器就能在三次提交中读取不同的列表。

接着看 `Classify()`。先归零三个计数，再用一次计算调度分好三类。

```csharp
foreach (var list in lists) list.SetCounterValue(0);
int kernel = shader.FindKernel("Classify");
shader.SetInt("_Side", Side);
shader.SetInt("_CenterX", centerX);
shader.SetInt("_Near2", near * near);
shader.SetInt("_Far2", far * far);
shader.SetInt("_ForceHigh", forceHigh ? 1 : 0);
shader.SetBuffer(kernel, "_Gems", gems);
shader.SetBuffer(kernel, "_High", lists[0]);
shader.SetBuffer(kernel, "_Medium", lists[1]);
shader.SetBuffer(kernel, "_Low", lists[2]);
Dispatch1D(kernel, Count);
for (int i = 0; i < 3; i++)
    ComputeBuffer.CopyCount(lists[i], args[i], sizeof(uint));
```

每次 `CopyCount` 都写入自己那条命令的第二个字段。默认配置的命令如下。

```text
高   [48, 29, 0, 0, 0]
中   [30, 52, 0, 0, 0]
低   [18, 88, 0, 0, 0]
```

后面的 `GetData` 让面板显示各类数量和加权三角形数，绘制直接读取 GPU 上的参数。每一帧提交三个层级。

```csharp
protected override void RenderFrame()
{
    for (int i = 0; i < 3; i++)
        DrivenCommon.Draw(meshes[i], material, args[i], PreviewLayer, preview, properties[i]);
}
```

顶点着色器里，某次绘制的实例编号 0 通过该次的 `_Visible[0]` 找到原下标。于是高精度和低精度的第 0 个实例可以位于两个不同的位置。

```hlsl
uint id = _Visible[instance];
float4 gem = _Gems[id];
float3 world = gem.xyz + pos * 0.44;
float3 tint = gem.w == 0 ? float3(1.0, 0.53, 0.065) :
              gem.w == 1 ? float3(0.015, 0.92, 0.70) : float3(0.115, 0.25, 0.89);
```

切换到「全部高精度」时，三条命令的实例数为 169、0、0。即便某一级为空，本例仍然调用三次绘制接口。第 34 章只调用一次。两章可以对比几何量，不能假设每帧的提交开销相同。实际收益还要在目标设备测量。

## 6　用恰好在边界上的点查错

复制计算着色器并绑定到练习场景，保留默认配置。只把 `d2 <= _Near2` 改成 `d2 < _Near2`。半径正好为 3 的四颗晶体由高精度移到中精度，数量变为 **25、56、88**。总实例数仍正确，三角形却减少 24 个。恢复原条件再确认。

| 观察结果 | 先检查 |
| --- | --- |
| 三类数量之和大于 169 | 是否用了两个独立的 if 重复追加，是否漏清某个计数器 |
| 数量之和正确但某些位置空了 | 检查各列表的下标集合，重复与缺失可能相互抵消 |
| 三种颜色正确，轮廓却都一样 | 核对 meshes、args 和属性块是否都使用同一个层级编号 |
| 切换后旧层级仍有几颗 | 空列表的计数也必须复制到间接参数，不能沿用旧数量 |

## 从空场景复现

1. 创建场景，保留一台带 **MainCamera** 标签的相机。想与截图一致，可以把背景设为纯色 `#101929`。
2. 新建空物体，挂上 `ChooseLod.cs`，把同目录的 `ChooseLod.compute` 拖入 **Shader**，`ChooseLod.shader` 拖入 **Preview Shader**。
3. 保留 `Common/`、`05-GPUDriven/DrivenCommon.cs` 以及本工程的 URP 配置。需要支持计算着色器、实例化和间接参数缓冲区的设备。另存练习场景后播放。
4. 组件运行时创建三份网格和三份属性块，共用一块原始记录缓冲区。停用时释放这块缓冲区、三张列表、三份命令并销毁网格。做实验时把计算着色器复制一份再绑定。

## 自测与下一章

1. 参考点在中心，阈值为 2 和 4。已知两个圆分别包含 13 和 49 颗，求三组数量、命令前两项和总三角形数。
2. 如果内圈被重复分进中精度，为什么检查列表长度有帮助？长度之和等于 169 能证明每颗都只画了一次吗？
3. 若想同时剔除距离超过 6 的实例，默认阈值保持 3 和 5，参考点在中心。在哪一步增加判断？假设半径 6 内有 113 颗，算出新的三角形数。

[对照参考答案](../Exercises/37.md) · [Unity LOD Group](https://docs.unity3d.com/2022.3/Documentation/Manual/class-LODGroup.html) · [按绘制设置缓冲区](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/MaterialPropertyBlock.SetBuffer.html) · [间接网格绘制](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMeshInstancedIndirect.html)

**本章小结**　剔除解决画不画，LOD 解决画哪份网格。即使一颗晶体离相机很近且位于视锥内，也可能被挡住。下一章先构建分层深度数据，为遮挡判断做准备。

## 验证记录

在临时工程副本中使用 Unity 2022.3.62f3、URP 14.0.12 进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。核对 18 种组合下三条列表的有效编号、间接参数和三角形统计。默认高、中、低模数量为 29、52、88，第一条边界改为严格小于后变为 25、56、88。

验证脚本触发场景控件，检查资源释放和组件重新启用，并以 1440 × 810 和 540 × 960 离屏渲染界面。正文截图来自原版场景。测试覆盖原版和上述改码实验，未覆盖其余改动、独立播放器、移动设备或其他图形 API。

[上一章](36-视锥剔除.md) · [教程首页](../../README.md) · [下一章 · Hi-Z 深度金字塔](38-HiZ深度金字塔.md)
