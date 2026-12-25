# 第 26 章　计算与渲染 Shader 协作

[教程首页](../../README.md) · [上一章](../03-ParallelProgramming/25-空间哈希.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/26.md)

**GPU 算出了 1,089 个位置，怎样把它们连成一片会动的海面？** 先给计算着色器一块可写的缓冲区，再把同一块缓冲区交给顶点着色器读取。整个过程不需要把 1,089 个位置搬回 C#。

先回顾[第 10 章](../02-Buffer/10-只读与可写缓冲区.md)的读写权限和[第 15 章](../02-Buffer/15-GraphicsBuffer与原始数据访问.md)的顶点变形。第四篇从一次完整的绘制开始。读完本章，你应该能从屏幕上的一个波峰，反向找到对应的顶点、缓冲区下标和计算线程。

## 1　先运行，再预测

停止播放，在 **Tools → Compute Shader Tutorial** 中打开第 26 章的 [Chapter26.unity](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter26/Chapter26.unity)。也可以在 Project 中搜索 `Chapter26 t:Scene`。按 **Play**，切到 **Game**。

默认是 **环形波、振幅 1.6、相位 0°**，画面停在一个固定时刻。找出网格正中心，记住它的高度和颜色。

![环形波面由 33 × 33 个格点构成，中央为波峰](../Images/Chapter26/start.png)

1. 点 **180°**。中心从波峰变为波谷。再点 **90°**，中心正好经过中间高度。
2. 点 **播放**，再把振幅改成 **0**。相位还在变化，画面却变平了。观察格线有没有消失。
3. 选 **斜向波 → 0.8 → 90°**。最后这个按钮会把相位固定在 90°。此刻和环形波的中心高度一样，但周围的格点不再沿圆周对称。

![改成斜向波，振幅减半，固定在 90 度](../Images/Chapter26/change.png)

**对照源码**　[C# · WaveField.cs](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter26/WaveField.cs) · [计算 · WaveField.compute](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter26/WaveField.compute) · [渲染 · WaveField.shader](../../Assets/ComputeShaderTutorial/04-GPURendering/Chapter26/WaveField.shader) · [预览相机与渲染循环](../../Assets/ComputeShaderTutorial/Common/RenderLesson.cs) · [共用调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)

## 2　从计算到像素，中间还缺什么

第 10 章可以逐项读回位置，再更新场景物体。这里有固定数量的格点和一套不变的连接关系，可以直接在 GPU 上使用这些位置。

```text
C# 准备网格的格点编号和三角形索引
    │
    ├─ Dispatch ──→ Wave 计算每个格点的世界坐标 ──→ positions
    │                                                  │
    └─ DrawMesh ──→ Vert 用格点编号取出世界坐标 ←──────┘
                       ↓ 变换到裁剪空间
                  三角形光栅化，插值高度和格点坐标
                       ↓
                  Frag 计算颜色与细格线 → 预览相机 → Game 面板
```

| 阶段 | 一次执行负责什么 | 本章读写的数据 |
| --- | --- | --- |
| 计算着色器 `Wave` | 一个有效线程算一个格点 | 写入 `_Positions[i]` |
| 顶点着色器 `Vert` | 处理绘制用的一个顶点 | 按格点编号读出位置，给出裁剪空间坐标 |
| 片元着色器 `Frag` | 计算被三角形覆盖的片元颜色 | 读取插值后的高度和格点坐标 |

`Dispatch` 只提交计算工作。它没有说明相邻的三个位置怎样组成三角形。这个信息来自 C# 创建的 Mesh，随后由绘制阶段使用。**三种着色器各有自己的入口，顶点着色器无需知道之前启动了多少个线程组。**

## 3　用两个编号找到同一个位置

### 给网格准备连接关系

在 `CreateGrid()` 中，C# 为每个格点记录 `(x, 0, z)`。这里的 x、z 是从 0 到 32 的整数编号，暂时借用顶点的 POSITION 通道保存。最终画面中的坐标会在 `Vert` 中重新读取。

把每行 33 项的网格缩小到左下角一个小方格。下面的数字都是缓冲区下标。

```text
z = 1     33 ───── 34
          │   ╲    │
z = 0      0 ─────  1
          x=0      x=1
```

两个三角形分别使用 `(0, 33, 1)` 和 `(1, 33, 34)`。下一个格子只要把四个下标都加 1。最后一行和最后一列只提供边缘顶点，不再以它们为起点创建新方格。

- 顶点有 `33 × 33 = 1089` 个。
- 小方格有 `32 × 32 = 1024` 个，每格两个三角形，一共 2,048 个。
- 每个三角形引用三个顶点，一共 6,144 个索引。共享顶点可以被多个三角形引用。

### 计算着色器从一维下标恢复格点

```hlsl
#pragma kernel Wave

RWStructuredBuffer<float4> _Positions;
int _Count, _Side, _Pattern;
float _Amplitude, _Phase;

[numthreads(64, 1, 1)]
void Wave(uint3 id : SV_DispatchThreadID)
{
    uint i = id.x;
    if (i >= (uint)_Count) return;
    float2 cell = float2(i % (uint)_Side, i / (uint)_Side);
    float2 xz = (cell - 0.5 * (_Side - 1)) * 0.5;
    float distanceAlongWave = _Pattern == 0 ? length(xz) : dot(xz, float2(0.8, 0.6));
    float y = _Amplitude * cos(1.35 * distanceAlongWave - _Phase);
    _Positions[i] = float4(xz.x, y, xz.y, 1.0);
}
```

`Dispatch1D` 把 `_Count` 设置为 1089。每组 64 个线程，17 组只有 1088 个，还差一个格点。因此启动 18 组，最后一组只有第一个线程需要写入。这里没有组内屏障，多余线程可直接返回。

把 `i` 对边长取余得到列，整数除法得到行。减去 `(33 − 1) / 2 = 16` 把中心移到原点，再乘 0.5 让相邻格点相距半个世界单位。

| 下标 i | 编号 (x, z) | 世界坐标 (x, z) |
| ---: | --- | --- |
| 0 | (0, 0) | (−8, −8) |
| 544 | (16, 16) | (0, 0) |
| 545 | (17, 16) | (0.5, 0) |
| 1088 | (32, 32) | (8, 8) |

环形波用 `length(xz)`，离中心等远的点具有同样的高度。斜向波用 `dot(xz, float2(0.8, 0.6))`。展开是 `0.8x + 0.6z`。这个方向向量的长度是 1，点乘得到沿传播方向的有符号距离。

两种波在中心的距离都为 0。把距离代回公式，中心高度是 `振幅 × cos(−相位)`。角度按钮通过 `角度 × π / 180` 换成弧度，默认振幅下 0°、90°、180° 的理论结果分别是 1.6、0、−1.6。实际浮点运算在 90° 可能留下极小误差。

## 4　同一块缓冲区，为什么要绑定两次

打开 `WaveField.Configure()`，先看资源初始化。

```csharp
positions = new ComputeBuffer(Side * Side, 4 * sizeof(float));
kernel = shader.FindKernel("Wave");
material.enableInstancing = false;
material.SetBuffer("_Positions", positions);
material.SetInteger("_Side", Side);
```

一个 `float4` 占 16 字节，整块缓冲区的元素数据为 17,424 字节。前三个分量保存世界坐标，第四个位置填 1，当前绘制只读取 xyz。`material` 对应预览用的渲染 Shader。本章只有一张网格，先关闭实例化。

再看 `Calculate()`。

```csharp
private void Calculate()
{
    shader.SetInt("_Side", Side);
    shader.SetInt("_Pattern", pattern);
    shader.SetFloat("_Amplitude", amplitude);
    shader.SetFloat("_Phase", phase);
    shader.SetBuffer(kernel, "_Positions", positions);
    Dispatch1D(kernel, Side * Side);
}
```

| 调用 | 把资源交给谁 | HLSL 中的声明 |
| --- | --- | --- |
| [ComputeShader.SetBuffer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetBuffer.html) | 计算资源的指定入口 `Wave` | `RWStructuredBuffer<float4>` |
| [Material.SetBuffer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Material.SetBuffer.html) | 使用该材质绘制时的渲染着色器 | `StructuredBuffer<float4>` |

两次传入的 C# 对象都是 `positions`。参数同名只是为了方便阅读，**真正建立关联的是两次绑定指向同一份资源**。更换缓冲区时，需要让两个使用者都改用新对象。计算阶段和渲染阶段的 `_Side` 也各自设置。这里按 Unity 2022.3 的接口，给材质中的整数使用 [Material.SetInteger](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Material.SetInteger.html)。

## 5　把一个点放到画面上

打开 `WaveField.shader` 的顶点入口。

```hlsl
Surface Vert(float3 tag : POSITION)
{
    Surface output;
    uint index = (uint)tag.z * (uint)_Side + (uint)tag.x;
    float3 world = _Positions[index].xyz;
    output.clip = TransformWorldToHClip(world);
    output.cell = tag.xz;
    output.height = world.y;
    return output;
}
```

1. `tag : POSITION` 收到 Mesh 中的格点编号。将 z 乘行宽再加 x，正好反转计算入口里的取余和整除。
2. `_Positions[index].xyz` 取得计算着色器写好的世界坐标。例如中心格点读下标 544。
3. `TransformWorldToHClip` 使用当前相机的观察和投影变换，把世界坐标转成裁剪空间坐标。结果写入 `Surface` 里带 `SV_POSITION` 的字段。这里位置已经在世界空间，不需要再做一次模型变换。
4. `cell` 和 `height` 随三角形一起插值。片元阶段用 `0.5 + height / 3.2` 把高度范围 [−1.6, 1.6] 映到 [0, 1]，由蓝色过渡到青色和金色。插值后的格点编号接近整数时画浅色细线。振幅降到 0 只会让高度统一，格线仍然保留。

最后看 `RenderFrame()`。播放时先更新相位再调度计算。静止时继续使用缓冲区里的上一份结果。两种情况下都执行以下绘制。

```csharp
Graphics.DrawMesh(grid, Matrix4x4.identity, material, PreviewLayer, preview,
    0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
```

[Graphics.DrawMesh](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawMesh.html) 为当前帧提交网格。单位矩阵让网格的局部包围盒与本例的世界范围一致。`PreviewLayer` 和 `preview` 限制显示目标，后面的参数选择子网格 0，关闭阴影与光照探针。预览相机写入一张 768 × 768 纹理，[LessonView](../../Assets/ComputeShaderTutorial/Common/LessonView.cs) 把它放到界面中。

再打开 [RenderLesson.cs](../../Assets/ComputeShaderTutorial/Common/RenderLesson.cs) 找到 `Update()`。它先调用本章的 `RenderFrame()` 提交绘制，再用 [Camera.Render](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Camera.Render.html) 手动渲染一次预览相机。这台相机关掉了自动渲染，只看第 30 层，结果写入 `picture`。主相机负责显示 UI。若波面没有出现，可以按顺序检查位置缓冲区、绘制目标相机和 UI 引用的纹理。

本章和下一章使用同一套 DrawMesh 系列接口，方便逐行比较参数。Unity 2022.3 的文档将 DrawMesh 标为旧接口，建议新代码使用 [Graphics.RenderMesh](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.RenderMesh.html)。两者都是向当前帧提交绘制，预览相机渲染之后才会得到图像。

**为什么还要手动设置 [Mesh.bounds](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh-bounds.html)？** Unity 从 Mesh 顶点读到的编号是 0 到 32，y 全为零。渲染时真实位置却是 x、z 落在 [−8, 8]，y 落在 [−1.6, 1.6]。示例设置原点居中、总尺寸为 (16.2, 3.4, 16.2) 的包围盒，留出少量余量。否则引擎可能在执行顶点着色器之前就判定整张网格不可见。

## 6　只改写入处，观察下游变化

在练习副本里把 `Wave` 的最后一次写入改成 `_Positions[i] = float4(xz.x, y * 0.5, xz.y, 1.0);`。重新运行，保留默认设置。中心应降到 0.8，峰顶颜色也会改变。渲染着色器没有修改，它仍然从同一位置读取 y。恢复原写法后再继续。

| 现象 | 先检查 |
| --- | --- |
| 网格一闪就消失 | 是否把绘制调用也放进了只在启动或点击时执行的函数 |
| 顶点挤在一起或出现长三角形 | 两个阶段的边长是否都是 33，展平时 x、z 是否写反 |
| 波形变化但颜色不跟随高度 | `height` 是否来自世界坐标 y，是否误用了格点编号中的 0 |
| 扩大振幅后某些视角整片消失 | 手工包围盒能否覆盖实际最大高度，同时检查相机裁剪范围 |

## 从空场景复现

1. 停止播放，使用本工程的 URP 设置新建场景。保留标签为 **MainCamera** 的相机，可以设置纯色背景 `#101929`。
2. 将 `WaveField.cs` 挂到空物体。把 `WaveField.compute` 拖入 **Shader**，把 `WaveField.shader` 拖入 **Preview Shader**。两个槽位分别绑定计算与渲染资源。
3. 保留工程的 `Common/` 目录。基类创建预览相机、材质和界面，本章负责创建并释放网格与位置缓冲区，无需另建平面或材质球。
4. 另存练习场景后播放。修改前复制待改的着色器并将副本重新绑定，避免同时改变原版场景。

## 自测与下一章

1. 下标 560 对应哪一行、哪一列和哪个世界平面坐标？在两种波形中，公式使用的距离分别是多少？
2. 如果把 `Calculate()` 和 `Graphics.DrawMesh` 都移入 `if (playing)`，固定相位时还能看到波面吗？位置缓冲区的数据还在吗？
3. 想让相邻点距离改成 1，振幅上限改成 3，除了波形和 UI，还要检查哪几处？顶点数和调度组数会改变吗？

[对照参考答案](../Exercises/26.md) · [URP 14 的空间变换](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/use-built-in-shader-methods-transformations.html) · [Unity 的材质缓冲区绑定](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Material.SetBuffer.html) · [Unity 网格包围盒](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh-bounds.html)

**本章小结**　计算着色器写入位置，固定索引决定连接方式，顶点着色器取出位置，片元着色器用高度着色。下一章把一张网格重复放到许多位置，比较逐个提交与按批提交。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。在两种波形、三档振幅和三个固定相位的 18 种组合下，逐一核对 1,089 个位置与 CPU 公式，另检查网格含 6,144 个索引、连续播放和切回固定相位。

**播放模式下的排错实验**　将计算着色器写入的高度减半后，默认参数下第 544 号顶点的高度从 1.6 降为 0.8。

通过 Unity 按钮事件验证交互，检查资源释放和组件重新启用。以 1440 × 810 和 540 × 960 两种布局离屏渲染，截图来自原版场景。播放验证覆盖原版及上述改码实验，未覆盖其他练习、独立播放器、移动设备或其他图形 API。

[上一章](../03-ParallelProgramming/25-空间哈希.md) · [教程首页](../../README.md) · [下一章 · GPU Instancing](27-GPUInstancing.md)
