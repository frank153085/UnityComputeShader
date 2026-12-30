# 第 38 章　Hi-Z 深度金字塔

[教程首页](../../README.md) · [上一章](37-GPULOD选择.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/38.md)

**四个格子里，三个被墙挡住，一个露出天空。能把整个区域后面的物体都剔除吗？** 不能。物体可能从没有墙的那格露出来。要快速判断一片区域有没有这样的空隙，可以先把深度数据分层汇总。这就是本章要做的 Hi-Z（Hierarchical Z，分层深度）。

先回顾[第 21 章的并行归约](../03-ParallelProgramming/21-并行归约.md)和[第 03 章的线程组覆盖范围](../01-Basics/03-线程与线程组.md)。读完后，你应该能手算金字塔的一格，推导它要读的四个下标，并根据深度方向选择正确的归约规则。

## 1　先运行，跟着金框看四个数字

停止播放，从 **Tools → Compute Shader Tutorial** 打开第 38 章的 [Chapter38.unity](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter38/Chapter38.unity)。也可以在 Project 中搜索 `Chapter38 t:Scene`。按 **Play**，切到 **Game**。

默认 **L1 → 正向 → 居中**。数值放大了 100 倍，画面上写着 50 代表缓冲区里的 0.50。格子从左下角开始编号，向右是 x 正方向，向上是 y 正方向。金框始终跟踪原图中的格子 (4, 6) 所属的区域。

![正向深度的 L1 包含 8 × 8 格，金框内是 50](../Images/Chapter38/start.png)

1. 点 **L0**，找到金框内的 25。看看它右边、上边、右上角三个格子，都是 50。
2. 点 **L1**，四格合并后显示 50。再点 **L2**，这里仍是 50。点 **L3**，数字为什么会突然变成 100？
3. 回到 **L2**，点 **反向**。先别动墙，留意颜色和数字各有什么变化。只有 50 这个数在反转后恰好等于自己。
4. 现在点 **右移**。金框变成了 0。试着在 L0 找到金框所代表的 4 × 4 区域中没有墙的格子。

![反向深度，墙向右移，L2 金框里出现了代表远端背景的 0](../Images/Chapter38/change.png)

**对照源码**　[C# · DepthPyramid.cs](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter38/DepthPyramid.cs) · [计算入口](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter38/DepthPyramid.compute) · [HiZLevels.cs](../../Assets/ComputeShaderTutorial/05-GPUDriven/HiZLevels.cs) · [DepthCommon.hlsl](../../Assets/ComputeShaderTutorial/05-GPUDriven/DepthCommon.hlsl) · [数据面板](../../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)

## 2　先把一条视线和一片区域分开

本章在正交投影下放了三堵矩形墙，每堵墙都不透明，边界恰好落在格线上。计算着色器根据矩形范围生成 16 × 16 的基础深度。这样可以直接逐格验算，无需提前接入 URP 的相机深度纹理。

| 物体 | 颜色 | 默认覆盖的 x | 覆盖的 y | 距离 d | 正向存储 d | 反向存储 1 − d |
| --- | --- | --- | --- | ---: | ---: | ---: |
| 近墙 | 青绿 | 1 到 4 | 1 到 6 | 0.25 | 0.25 | 0.75 |
| 中墙 | 蓝 | 4 到 11 | 3 到 12 | 0.50 | 0.50 | 0.50 |
| 远墙 | 紫 | 11 到 14 | 10 到 14 | 0.75 | 0.75 | 0.25 |
| 无墙背景 | 深蓝 | 未被覆盖的格子 | 同左 | 1.00 | 1.00 | 0.00 |

距离 d 是这个教学场景自定义的归一化数值。移动中墙时，只有它的 x 范围发生变化。左移覆盖 1 到 8，右移覆盖 7 到 14。颜色始终按物理远近选择，换存储方向不会移动墙。

### 一条视线上，保留最先遇到的墙

L0 的 (4, 6) 同时在近墙和居中的中墙范围内。沿视线先碰到近墙，正向深度取 0.25。看看 [DepthCommon.hlsl](../../Assets/ComputeShaderTutorial/05-GPUDriven/DepthCommon.hlsl) 中产生这个值的代码。

```hlsl
float FirstSurface(int2 cell)
{
    float nearest = 1.0;
    [unroll]
    for (int i = 0; i < 3; i++)
    {
        int4 r = WallRect(i);
        if (all(cell >= r.xy) && all(cell < r.zw))
            nearest = min(nearest, WallDistance(i));
    }
    return _Reversed != 0 ? 1.0 - nearest : nearest;
}
```

`WallRect` 返回左下界和右上界。比较时下界用 `>=`，上界用 `<`，所以 `(1, 1, 5, 7)` 的最右一列编号为 4。变量 `nearest` 先假设整条视线空着，再取所有覆盖这格的墙中最小的距离。确定最先遇到的表面后，才按开关选择编码。

### 合并一片区域，保留这些表面里最远的一个

考虑一个正好覆盖 L0 的 x = 4、5 和 y = 6、7 的物体。它的深度是 0.40，四格中每格都可能画出一部分。

```text
             x=4    x=5
y=7          0.50   0.50
y=6          0.25   0.50
```

0.40 比 0.25 远，左下角被近墙挡住。其余三格的墙在 0.50，物体反而在墙前。若用最小值 0.25 代表整片区域，就可能把可见部分误删。保留最远的 0.50，才知道还不能断定物体被完全挡住。

```hlsl
float Farthest(float a, float b)
{
    return _Reversed != 0 ? min(a, b) : max(a, b);
}
```

| 深度方向 | 近端 → 远端 | 这四格保存的数 | 归约 | 能确定完全遮挡的条件 |
| --- | --- | --- | --- | --- |
| 正向 | 0 → 1 | 0.25、0.50、0.50、0.50 | max 取 0.50 | 物体最近点的编码值 > 0.50 |
| 反向 | 1 → 0 | 0.75、0.50、0.50、0.50 | min 取 0.50 | 物体最近点的编码值 < 0.50 |

条件必须在**整个投影范围**上成立。相等时保留物体。若区域里包含一个背景格，最远表面就会落到远端，合并结果无法证明整片被挡住。

这里选取最远值是为了证明完全遮挡。不同用途的分层深度也可能保存最近值或者一对极值。接入真实相机时，先确认纹理是原始深度、经过线性化的深度，还是自己写出的距离，再让候选物体和遮挡物使用同一套表示。Unity 可用 [SystemInfo.usesReversedZBuffer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/SystemInfo-usesReversedZBuffer.html) 检查设备深度方向，着色器可参考 [UNITY_REVERSED_Z 的说明](https://docs.unity3d.com/2022.3/Documentation/Manual/SL-PlatformDifferences.html)。不要对已经转换好的距离重复反转。

## 3　五层深度怎样装进一个数组

[HiZLevels.cs](../../Assets/ComputeShaderTutorial/05-GPUDriven/HiZLevels.cs) 在一块 `ComputeBuffer` 中连续存放五级数据。每级内部先沿 x 增长，再换行。下表中的起点和下标都以 **float 元素** 为单位。

| 层级 | 宽 × 高 | 项数 | 起点 | 金框坐标 | 金框下标 | 居中正向深度 |
| --- | ---: | ---: | ---: | --- | ---: | ---: |
| L0 | 16 × 16 | 256 | 0 | (4, 6) | 100 | 0.25 |
| L1 | 8 × 8 | 64 | 256 | (2, 3) | 282 | 0.50 |
| L2 | 4 × 4 | 16 | 320 | (1, 1) | 325 | 0.50 |
| L3 | 2 × 2 | 4 | 336 | (0, 0) | 336 | 1.00 |
| L4 | 1 × 1 | 1 | 340 | (0, 0) | 340 | 1.00 |

总共 `256 + 64 + 16 + 4 + 1 = 341` 项，合计 1,364 字节。`Offset(2)` 跳过前两层，得到 320。`Offset(LevelCount)` 跳过全部五层，返回的正好是申请缓冲区所需的项数。

原图坐标 `(x, y)` 到第 L 级变成 `(x >> L, y >> L)`，对这里的非负整数相当于除以 2 的 L 次方并向下取整。L2 的金框覆盖原图的 x = 4 到 7、y = 4 到 7。中墙居中时，这 16 格的最远深度为 0.50。右移后，(5, 4) 等格子露出背景。因此正向得到 1，反向得到 0。

L3 的金框覆盖 x、y 各 0 到 7。无论中墙如何移动，(0, 0) 都是背景。这就解释了开头观察到的跳变。

## 4　一个入口怎样从下一级的坐标找到四个子格

打开 [DepthPyramid.compute](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter38/DepthPyramid.compute)。文件只有三行，计算函数在两章共用的 HLSL 文件中。

```hlsl
#pragma kernel BuildDepth
#define BUILD_HIZ
#include "../DepthCommon.hlsl"
```

`#pragma kernel` 给 Unity 注册入口。`BUILD_HIZ` 开启共享文件中的计算部分。下一章的渲染着色器也会包含这个文件，但只使用墙的位置和距离。

```hlsl
[numthreads(8, 8, 1)]
void BuildDepth(uint3 id : SV_DispatchThreadID)
{
    if (any(id.xy >= (uint)_Width)) return;
    int2 p = int2(id.xy);
    int dst = _DstOffset + p.y * _Width + p.x;
    if (_DstOffset == 0)
    {
        _Depth[dst] = FirstSurface(p);
        return;
    }

    // 上一级边长是本级的两倍。取四个子格中离相机最远的第一层表面。
    int stride = _Width * 2;
    int a = _SrcOffset + (2 * p.y) * stride + 2 * p.x;
    float lo = Farthest(_Depth[a], _Depth[a + 1]);
    float hi = Farthest(_Depth[a + stride], _Depth[a + stride + 1]);
    _Depth[dst] = Farthest(lo, hi);
}
```

1. `id.xy` 是待写入层的坐标。先按本层的宽度检查边界，防止末尾线程写到下一层。
2. `_DstOffset == 0` 表示只需生成基础深度。其他层都要读取上一级。
3. 上一级的行宽是本层的两倍，所以 `stride = 2 × _Width`。这里的行宽以格子为单位，与每个元素的字节数无关。
4. 待写入格子 `(x, y)` 对应上一级的左下角 `(2x, 2y)`。右边下标加 1，上一行下标加 `stride`，最后再合并两行。

试算 L1 的金框。子格左下角下标是 `0 + 6 × 16 + 4 = 100`。读 100、101、116、117，写到 `256 + 3 × 8 + 2 = 282`。用上节的表核对写入位置。

## 5　每级单独调度一次

```csharp
public void Build(ComputeShader shader, int wallX, bool reversed)
{
    int kernel = shader.FindKernel("BuildDepth");
    shader.SetBuffer(kernel, "_Depth", Depth);
    shader.SetInt("_WallX", wallX);
    shader.SetInt("_Reversed", reversed ? 1 : 0);
    for (int level = 0; level < LevelCount; level++)
    {
        int width = Side >> level;
        shader.SetInt("_Width", width);
        shader.SetInt("_DstOffset", Offset(level));
        shader.SetInt("_SrcOffset", level == 0 ? 0 : Offset(level - 1));
        int groups = (width + 7) / 8;
        shader.Dispatch(kernel, groups, groups, 1);
    }
}
```

`SetBuffer` 只需要绑定同一块缓冲区。每次 [Dispatch](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.Dispatch.html) 前，C# 设置当前层宽度、写入起点和读取起点。L0 派出 2 × 2 组，后续四层各一组。每个线程只写自己的目标格，同一次调度读写的区间互不重叠。

后一层需要前一层所有相关线程的结果。[第 20 章](../03-ParallelProgramming/20-内存屏障与线程同步.md)讲过，组内屏障只能让同一组会合。本例将相邻层拆成前后两次调度，在同一命令流按顺序提交，中间没有 CPU 回读。

`DepthPyramid.Build()` 在五次调度都提交后才调用一次 `GetData` 供教学面板显示。切换 L0 到 L4 时，`Show()` 只改变显示范围。下一章会让另一个 GPU 入口直接读取这块缓冲区。

**适用范围**　16 连续减半能整除到 1。若原图宽度为 15，直接右移得到 7，按本章的四格公式会漏掉最右列。扩展时需重新确定每级尺寸和覆盖区间，并处理边缘。用普通颜色纹理的平均值降采样也无法保证保存最远值。

## 6　让错误的归约暴露出来

先在 Chapter38 目录复制 `DepthPyramid.compute`，再把上一级的 `DepthCommon.hlsl` 复制到该目录并命名为 `DepthExercise.hlsl`。在练习用 compute 中把包含路径改成 `#include "DepthExercise.hlsl"`，将练习 compute 绑定到练习场景。这样可以只改本章的实验版本。

在练习文件的 `Farthest` 中，将正向分支的 `max(a, b)` 改为 `min(a, b)`。选 **正向 → 居中**。L0 仍然正确，L1 金框却会从 50 变为 25，L4 也会把全图汇总成 25。回想深度 0.40 的例子，你已经可以预测下一章中可能有物体错误消失。测试后恢复原始 compute 引用。

| 现象 | 检查位置 |
| --- | --- |
| L0 不对，后面每层都错 | 核对矩形边界是否左闭右开、是否先挑最近墙再编码 |
| L0 正确，后面逐层错位 | 区分上一层的行宽和本层的行宽，检查每层起点 |
| 正向正确，反向遮挡异常 | 同时核对深度编码、最远值归约和最终比较方向 |
| L4 正向只剩 100 | 只要场景中仍有背景格，整张图就无法证明完全遮挡 |

## 从空场景复现

1. 新建场景，保留标签为 **MainCamera** 的相机。可选纯色背景 `#101929`。
2. 给空物体挂 `DepthPyramid.cs`，把同目录的 `DepthPyramid.compute` 拖入 **Shader**。
3. 保留工程的 `Common/` 目录及 `05-GPUDriven/` 下的 `HiZLevels.cs` 和 `DepthCommon.hlsl`。本章用面板显示数据，无需单独绑定渲染 Shader。
4. 另存场景，按 Play。切换深度方向和层级，停用并重新启用组件，观察是否恢复为默认 L1。

## 自测与下一章

1. L2 的格子 (2, 1) 要读 L1 的哪些数组下标？写到整块缓冲区的哪里？覆盖 L0 的哪些列和行？
2. 四条视线最先遇到的表面距离为 0.25、0.50、0.50、1.00。正向与反向归约分别得到什么？能断定距离 0.80 的物体被完全遮挡吗？
3. 改成 32 × 32 的基础深度，仍使用 8 × 8 线程组，一直到 1 × 1。需要多少项存储、多少次调度和多少个线程组？需要一起调整哪些代码？

[对照参考答案](../Exercises/38.md) · [Unity 的平台深度差异](https://docs.unity3d.com/2022.3/Documentation/Manual/SL-PlatformDifferences.html) · [Mike Turitzin 的分层深度与非二次幂处理](https://miketuritzin.com/post/hierarchical-depth-buffers/)

**本章小结**　先在每条视线上找最近的表面，再用区域内最远的表面判断有没有可能露出候选物体。下一章将把这条规则变成 GPU 上的可见列表，直接控制间接绘制。

## 验证记录

在临时工程副本中使用 Unity 2022.3.62f3、URP 14.0.12 进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。在两种深度方向和三个墙位下，直接从底层区域重算最远深度，对照全部五级，共核对 2,046 个值。正向深度误用 min 后，居中时 L1 的 (2, 3) 从 0.5 变成 0.25，L4 从 1 变成 0.25。

验证脚本触发场景控件，检查资源释放和组件重新启用，并以 1440 × 810 和 540 × 960 离屏渲染界面。正文截图来自原版场景。测试覆盖原版和上述改码实验，未覆盖其余改动、独立播放器、移动设备或其他图形 API。

[上一章](37-GPULOD选择.md) · [教程首页](../../README.md) · [下一章 · 遮挡剔除](39-遮挡剔除.md)
