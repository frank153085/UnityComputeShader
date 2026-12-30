# 第 40 章　URP Renderer Feature 集成

[教程首页](../../README.md) · [上一章](39-遮挡剔除.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/40.md)

**明明执行了着色，为什么截图还是灰的？** 如果拍照时还没上色，这两件事就能同时成立。我们要把「生成高度」「上色」「拍照」放进同一帧的三个渲染阶段，让你只移动其中一步就能看到差异。

[上一章](39-遮挡剔除.md)用自己生成的深度挑出圆片。换成相机提供的深度，就得先回答一个问题，等我读取它时，写入工作完成了吗？本章先用一张容易辨认的等高线图练习判断顺序。它使用真实的 URP 14 渲染通道，输入是自己生成的高度图，**没有读取相机的深度或颜色**。

## 1　先动一个按钮

停止播放，打开 **Tools → Compute Shader Tutorial**，在第 40 章点 **打开场景**。也可以在 Project 搜索 `Chapter40 t:Scene`，打开 [Chapter40.unity](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/Chapter40.unity)。按 **Play**，看 **Game** 视图。

> 本章已经配好专用的 URP 管线。运行时临时切换当前画质级别的管线，这段时间同画质下的其他相机也会使用它。请单独打开场景，实验期间保持画质级别不变，无需改项目的 Graphics 或 Quality 设置。

默认选中 **不透明物前 → 阶段快照 → 海岛**。记住山顶的浅黄色和山腰的等高线。先猜一下，着色推迟到透明物前，哪一张图会变化？

![着色早于快照，能看到蓝绿海岛和浅色等高线](../Images/Chapter40/start.png)

1. 只点 **透明物前**。快照变成灰度图，山的位置和轮廓还在。
2. 保持 **阶段快照**，改用 **熔岩**。画面仍是灰的。先别去改 HLSL。
3. 点 **最终纹理**。现在能看到红色山体。着色成功了，拍照更早。
4. 点 **不着色**，在两张图间切换。如果它们都回到灰度，说明上一帧的红色没有残留。

![着色晚于快照，选中熔岩配色后快照仍为灰度](../Images/Chapter40/change.png)

**对照源码**　[渲染调度 · MapFeature.cs](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/MapFeature.cs) · [资源与面板 · FeatureLab.cs](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/FeatureLab.cs) · [计算 · FeatureLab.compute](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/FeatureLab.compute)

## 2　先分清三张纹理

假设只看山腰的一个像素，生成的高度是 0.4。生成阶段把它写成 `(0.4, 0.4, 0.4, 1)`，再复制到工作图。上色阶段根据 0.4 查找颜色，并覆盖工作图。拍照只做一次复制。下面这张表可以当作调试时的检查清单。

| C# 对象 | 谁写 | 谁读 | 帧内能否变化 |
|---|---|---|---|
| `heightMap` | Generate 写入 `_Height` | 首次复制、Colorize 的 `_Source` | 本帧生成后保持灰度 |
| `working` | 首次复制、可选的 Colorize 写入 `_Result` | Capture 或面板的最终纹理 | 可能从灰度变成彩色 |
| `snapshot` | Capture 复制当时的 working | 面板的阶段快照 | 拍完就保留当时的值 |

如果只写 `snapshot = working`，两个变量就指向同一张纹理。后来的着色会同时改变你从两个变量读到的画面。`cmd.CopyTexture(working, snapshot)` 才会把那一刻的内容复制到独立存储。

三张图都是 512 × 512 的线性 ARGBHalf，每个通道 16 位。一张基础层占 `512 × 512 × 4 × 2 = 2,097,152` 字节，三张合计 6 MiB，未计平台分配开销。教学上多用一张快照，是为了能同时检查两个时刻的值。

## 3　谁决定哪一步先执行

把 [Lesson40Pipeline.asset](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/Lesson40Pipeline.asset) 的 Renderer List 展开，找到 [Lesson40Renderer.asset](../../Assets/ComputeShaderTutorial/05-GPUDriven/Chapter40/Lesson40Renderer.asset)。它的 Renderer Features 列表中有 **MapFeature**。打开脚本，顺着三个方法读。

**第一步，Create 定义每个 Pass 的时机。** 一个 Renderer Feature 可以持有多个 Pass。这里提前建好两个可供选择的着色 Pass，每帧最多启用其中一个。

```csharp
generate = new MapPass(Step.Generate, RenderPassEvent.BeforeRenderingPrePasses);
early = new MapPass(Step.Colorize, RenderPassEvent.BeforeRenderingOpaques);
capture = new MapPass(Step.Capture, RenderPassEvent.AfterRenderingOpaques);
late = new MapPass(Step.Colorize, RenderPassEvent.BeforeRenderingTransparents);
```

**第二步，AddRenderPasses 为当前相机选出需要的 Pass。** 只有相机上有已准备好的 `FeatureLab`，才会继续入队。这样打开 Scene 视图也不会让场景相机多写一次教学纹理。

```csharp
renderer.EnqueuePass(generate);
if (lesson.Timing == 0) renderer.EnqueuePass(early);
if (lesson.Timing == 1) renderer.EnqueuePass(late);
renderer.EnqueuePass(capture);
```

注意最后一行。选择「透明物前」时，`late` 比 `capture` 先入队。URP 按 `renderPassEvent` 排序后，`AfterRenderingOpaques` 比 `BeforeRenderingTransparents` 更早。于是先拍照，再上色。这里给不同步骤选了不同的事件，避免依赖同一事件内的先后关系。

| 着色时机 | 本帧按事件排序后的操作 | 阶段快照 | 最终纹理 |
|---|---|---|---|
| 不透明物前 | 生成 → 着色 → 快照 | 彩色 | 彩色 |
| 透明物前 | 生成 → 快照 → 着色 | 灰度 | 彩色 |
| 不着色 | 生成 → 快照 | 灰度 | 灰度 |

**第三步，Execute 交给渲染上下文执行。** 每次从池中取出命令缓冲区，调用 `Record` 录入本步命令，传给上下文，再归还缓冲区。用 `finally` 可以在录制异常时也归还对象。

```csharp
var cmd = CommandBufferPool.Get(label);
try
{
    lesson.Record(cmd, step);
    context.ExecuteCommandBuffer(cmd);
}
finally
{
    CommandBufferPool.Release(cmd);
}
```

面板上的顺序是根据按钮推算的。想独立检查时，打开 **Window → Analysis → Frame Debugger**，启用抓帧，在教学相机下查找 `Chapter 40 / Generate`、`Colorize`、`Capture` 对应事件或命令组。比较前两种模式下复制和着色的位置。部分后端会合并显示命令，仍可用两张图的差异验证先后。

## 4　把 Dispatch 放进命令缓冲区

以前我们在脚本里立即调用 `shader.Dispatch`。这里把资源绑定、调度、复制都记入相同的命令缓冲区。打开 `FeatureLab.Record`，先看 Capture 分支，再往下读。

```csharp
if (step == MapFeature.Step.Capture)
{
    cmd.CopyTexture(working, snapshot);
    return;
}
bool first = step == MapFeature.Step.Generate;
int kernel = first ? generate : colorize;
cmd.SetComputeIntParam(shader, "_Size", Size);
cmd.SetComputeIntParam(shader, "_Palette", palette);
cmd.SetComputeTextureParam(shader, kernel, first ? "_Height" : "_Source", heightMap);
if (!first) cmd.SetComputeTextureParam(shader, kernel, "_Result", working);
shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
cmd.DispatchCompute(shader, kernel, 1 + (Size - 1) / (int)x, 1 + (Size - 1) / (int)y, 1);
if (first) cmd.CopyTexture(heightMap, working);
```

- `first` 为真时，绑定可写的 `_Height`。Dispatch 后立即排入一次复制，让工作图每帧都有干净的起点。否则切换到晚着色时，就可能把上一帧的颜色拍进去。
- `first` 为假且不是 Capture 时，绑定只读的 `_Source` 和独立的 `_Result`。同一张高度图在两个 kernel 中的名字和访问方式不同。
- 两个入口都是 8 × 8。每次计算要调度 64 × 64 组。Capture 只复制，不需要第三个 kernel。提交命令也不要求 CPU 等 GPU 写完再读回像素。

回到第 39 章。如果想用当前帧不透明物的深度筛掉某一批实例，先确定深度何时可采样，再安排金字塔构建和筛选，最后安排消费列表的绘制。已经画完的物体无法靠之后的剔除节省这次绘制。真正接入相机深度还需要处理深度输入声明、相机投影、深度方向与尺寸变化，本实验只验证调度顺序。

## 5　改码实验　让等高线变稀

停止播放，在同目录复制 `FeatureLab.compute`，把副本拖到 Main Camera 上的 **Feature Lab → Shader**。找到 Colorize 中的这一行。

```hlsl
float band = abs(frac(h * 16.0 + 0.5) - 0.5);
```

`frac` 只保留小数部分。先加 0.5 再减 0.5，最后取绝对值，就能得到与最近整数的距离。高度为 0.25 时，乘 16 得 4，距离为 0。高度为 0.28125 时，乘 16 得 4.5，距离为 0.5。后续的 `smoothstep` 把小距离变成亮线，同时在低海拔处淡出。

将 `16.0` 改成 `8.0`。相邻亮线在高度轴上的间隔从 1/16 变成 1/8。用 **不透明物前** 检查密度，再切换到 **透明物前**，确认此时只有最终纹理显示更稀的等高线。做完重新绑定原文件。

## 6　从空场景复现

1. 在本工程中新建一个带 Main Camera 的 URP 场景，保留 `Common` 目录。在**相机本身**添加 `FeatureLab`。
2. 把本章的 `FeatureLab.compute` 拖到 **Shader**，把 `Lesson40Pipeline.asset` 拖到 **Lesson Pipeline**。相机的 Renderer 保持使用默认项。
3. 确认专用管线指向带有 MapFeature 的专用 Renderer。若想自己配，先复制管线和 Renderer Data 两个资源，在复制的管线中替换默认 Renderer，再给复制的 Renderer 添加 Map Feature。不要在原项目的共享 Renderer 上重复添加。
4. 另存场景，播放并做第 1 节测试。停用组件时，若当前画质仍指向本章管线，脚本就恢复之前的覆盖值并释放三张纹理。之前的覆盖值可以为空，此时会回到项目默认管线。

| 现象 | 先查哪一步 |
|---|---|
| 两张图都是黑的 | 检查相机组件、Renderer 的 Feature 开关和 Console 中 ARGBHalf 随机写入支持 |
| 迟着色下两张图都变彩色 | 检查是否把两张纹理指向同一个对象，或把 Capture 移到了更晚的事件 |
| 切到不着色仍有上次的颜色 | 检查 Generate 后复制到 working 的命令是否每帧执行 |
| 另一个相机也用了教学管线 | 画质覆盖影响当前画质下的相机，组件筛选只限制本章的 Pass |

## 自测与下一章

1. 保持晚着色，如果把 Capture 改到 `AfterRenderingTransparents`，两张图各是什么颜色？修改后按钮提示还准确吗？
2. 如果省掉 `heightMap → working` 的复制，先运行早着色，再切到不着色，快照可能显示什么？为什么清空 snapshot 不能解决？
3. 把边长改成 513，线程组仍为 8 × 8。单次调度要几组？有多少线程提前退出？为什么 Capture 不需要同样的计算？

[对照参考答案](../Exercises/40.md) · [URP 14 自定义 Renderer Feature](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/renderer-features/create-custom-renderer-feature.html) · [渲染事件顺序](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/api/UnityEngine.Rendering.Universal.RenderPassEvent.html) · [命令缓冲区调度](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Rendering.CommandBuffer.DispatchCompute.html) · [画质级管线覆盖](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/QualitySettings-renderPipeline.html)

**本章小结**　先明确每张纹理何时被写入、谁会读，再决定把计算放在哪个渲染事件里。下一章把实例分组、可见性与动态顶点组合成一片草地。

## 验证记录

在临时工程副本中使用 Unity 2022.3.62f3、URP 14.0.12 进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。检查三种时机、两种读取方式和两套配色共 12 种组合，核对高度图、工作图、快照的像素与面板绑定，并检查管线切换和恢复。默认配色下将等高线频率从 16 改到 8，快照中有 29,649 个像素变化。

验证脚本触发场景控件，检查资源释放和组件重新启用，并以 1440 × 810 和 540 × 960 离屏渲染界面。正文截图来自原版场景。测试覆盖原版和上述改码实验，未覆盖其余改动、独立播放器、移动设备或其他图形 API。

[上一章](39-遮挡剔除.md) · [教程首页](../../README.md) · [下一章 · GPU 草地](41-GPU草地.md)
