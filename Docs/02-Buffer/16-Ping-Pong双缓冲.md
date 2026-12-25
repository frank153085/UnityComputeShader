# 第 16 章　Ping-Pong 双缓冲

[教程首页](../../README.md) · [上一章](15-GraphicsBuffer与原始数据访问.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/16.md)

**如果所有格子同时更新，一个格子怎样保证读到的是邻居的上一代状态？** 第 15 章只碰自己负责的顶点。这次每个线程要读周围八个格子。我们用两张纹理轮流扮演输入和输出，做一个可以逐代核对的生命游戏。

建议先复习第 07 章的两次调度和第 08 章的越界采样。完成本章后，你应该能画出任意一代的读写方向，判断哪些情况可以原地更新，哪些情况需要保留旧数据。

## 1　先运行，再预测

停止播放，通过 **Tools → Compute Shader Tutorial → 第 16 章 → 打开场景** 载入 [Chapter16.unity](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter16/Chapter16.unity)。也可以在 Project 里搜索 `Chapter16 t:Scene`。按 **Play**，切到 **Game**。

默认图案是 **脉冲星**，边界选 **视为空格**。橙色格子为活，深蓝色格子为空。预览下方写着第 0 代、纹理 A，右侧写着下一步从 A 读、向 B 写。

![脉冲星的初始图案，第 0 代保存在 A](../Images/Chapter16/start.png)

1. 点 **走一步**。先看图案，再看纹理名是否从 A 变成 B。
2. 选择 **上一代**。第 0 代的图案应当重新出现，右边的当前代数仍为 1。看旧图不会倒退模拟。
3. 选回 **当前代**，再点两次 **走一步**。图案回到起始形状，但当前显示的是哪张纹理？

![走一步后第 1 代保存在 B，下一次从 B 读向 A 写](../Images/Chapter16/change.png)

**对照源码**　[C# · LifeLab.cs](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter16/LifeLab.cs) · [HLSL · LifeLab.compute](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter16/LifeLab.compute) · [共用启停与调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)

## 2　用三个格子手推一代

切换到 **闪烁器**。一个格子的邻居是上下左右及四个斜角，中心自己不算。所有状态都以同一代为依据。生命游戏的基本规则通常写作 [B3/S23](https://mail.conwaylife.com/wiki/GoL)。

| 活邻居数 | 原来为空 | 原来为活 |
| --- | --- | --- |
| 0 或 1 | 空 | 变空 |
| 2 | 空 | 保持活 |
| 3 | 变活 | 保持活 |
| 4 到 8 | 空 | 变空 |

下面取中心附近 5 × 5 的窗口，实心方块表示活格。

```text
第 0 代 / A       第 1 代 / B       第 2 代 / A
· · · · ·         · · · · ·         · · · · ·
· · · · ·         · · ■ · ·         · · · · ·
· ■ ■ ■ ·         · · ■ · ·         · ■ ■ ■ ·
· · · · ·         · · ■ · ·         · · · · ·
· · · · ·         · · · · ·         · · · · ·
```

- 中间的活格有两个活邻居，保留。
- 左右两端各只有一个活邻居，变空。
- 正上和正下的空格各有三个活邻居，变活。

如果左端先把自己清空，上方格子再来读，就可能只数到两个活邻居。即使每个格子只由一个线程写，其他线程仍要读它，这就是这里的读写冲突。

## 3　只创建两张纹理

打开 `LifeLab.Setup()`。两张纹理都是 23 × 23，创建前允许随机写入，使用点过滤，让单独的格子保持清晰。变量有两组名字。

| 变量 | 负责什么 |
| --- | --- |
| `a`、`b` | 始终引用实际分配的两张纹理，供重置和释放 |
| `front`、`back` | 当前读哪张、下一步写哪张，每次调度后交换 |


```csharp
private void Restart()
{
    front = a;
    back = b;
    generation = 0;
    int kernel = shader.FindKernel("Seed");
    shader.SetInt("_Pattern", pattern);
    shader.SetTexture(kernel, "_Next", front);
    DispatchGrid(kernel);
    Show();
}
```

`Seed` 入口只写入 A，定义初始状态。B 的旧内容没有意义，所以在第 0 代点 **上一代** 仍然显示 A。第一轮 Step 会完整写满 B，之后才能安全地显示它。

`DispatchGrid` 查询每组的宽高，23 × 23 的纹理需要 3 × 3 组，每组 8 × 8。覆盖 24 × 24 个位置，`576 − 529 = 47` 个线程在读取邻居前退出。

## 4　读写角色怎样交换

```csharp
private void Advance(int steps)
{
    int kernel = shader.FindKernel("Step");
    shader.SetInt("_Wrap", wrap ? 1 : 0);
    for (int i = 0; i < steps; i++)
    {
        shader.SetTexture(kernel, "_Current", front);
        shader.SetTexture(kernel, "_Next", back);
        DispatchGrid(kernel);
        // 只交换角色，不复制像素。旧的输入恰好保留上一代。
        (front, back) = (back, front);
        generation++;
    }
    Show();
}
```

循环体里最重要的顺序是**重新绑定、调度、交换**。`SetTexture` 将此时的纹理传给 Step。提交后交换两个 C# 引用，下一次迭代按新角色再次绑定。交换引用不需要把 529 个像素复制一遍，也无需 CPU 把它们读回来。

| 调度 | 读取 | 写入 | 结束后的当前代 | 可查看的上一代 |
| --- | --- | --- | --- | --- |
| 初始化 Seed | 无 | A | A，第 0 代 | 无 |
| 第一步 | A | B | B，第 1 代 | A，第 0 代 |
| 第二步 | B | A | A，第 2 代 | B，第 1 代 |
| 第三步 | A | B | B，第 3 代 | A，第 2 代 |
| 第四步 | B | A | A，第 4 代 | B，第 3 代 |

这就是常说的 Ping-Pong 双缓冲。点一次 **走四步** 会提交四次调度，每次调度都把完整上一代交给下一代。把四轮循环直接移到同一个线程内部，其他线程组的中间结果就不再有同样的保证。

## 5　逐行看一个格子怎样出生

`Paint` 用红通道精确保存 0 或 1，绿蓝通道用于显示颜色。用 `Load` 按整数坐标读取红通道就能知道格子的状态。下面摘出更新用的两个函数。

```hlsl
int ReadCell(int2 p, int2 size)
{
    // 偏移最多一格，先加尺寸确保非负，再用无符号整数取余。
    if (_Wrap != 0) p = int2(uint2(p + size) % uint2(size));
    else if (any(p < 0) || any(p >= size)) return 0;
    return (int)_Current.Load(int3(p, 0)).r;
}

[numthreads(8, 8, 1)]
void Step(uint3 id : SV_DispatchThreadID)
{
    uint w, h;
    _Next.GetDimensions(w, h);
    if (id.x >= w || id.y >= h) return;
    int2 p = int2(id.xy), size = int2(w, h);
    int neighbors = 0;
    for (int y = -1; y <= 1; y++)
    for (int x = -1; x <= 1; x++)
    {
        if (x == 0 && y == 0) continue;
        neighbors += ReadCell(p + int2(x, y), size);
    }
    bool alive = ReadCell(p, size) != 0;
    _Next[p] = Paint(neighbors == 3 || (alive && neighbors == 2));
}
```

1. `ReadCell` 把边界处理集中在一处。默认越界返回 0。循环模式把左侧邻居接到最右列，其他方向同理。偏移只有 −1 到 1，加一次尺寸后就能保证取余前非负。
2. `Step` 用嵌套循环枚举周围的 3 × 3 区域，跳过 `(0, 0)`。得到的 `neighbors` 在 0 到 8 之间。
3. 当前格的旧状态另外读取。三个邻居时一定为活，两个邻居时只有原本活着才能保留。
4. 每个有效线程都调用 `Paint` 写入新状态，包括本轮变空的格子。若只写活格，目标纹理里两代以前的活格可能残留。

## 6　用四个图案定位问题

每轮实验都先选 **当前代**。切换图案或边界规则会重置到第 0 代。

| 图案 | 操作 | 正确现象 | 若不符合，先查 |
| --- | --- | --- | --- |
| 方块 | 连点单步 | 四个活格不动，A、B 仍轮换 | 是否误把中心算成邻居 |
| 闪烁器 | 走两步 | 横排、竖排、横排 | 绑定后是否交换，空格是否也写出 |
| 脉冲星 | 走三步 | 图案复原，纹理名与第 0 代不同 | 是否真的按步数重复调度 |
| 滑翔机 | 两种边界各走四步 | 循环时从右侧越过边界的部分出现在左侧，空边界时图案受损 | 越界检查是否早于 `Load` |

可恢复的小实验是在着色器副本中临时注释掉跳过中心的 `continue` 那一整行。先预测方块会怎样变，再走一步。每个原本有三个活邻居的格子现在都数到了四个，方块会消失。恢复代码后，重置并重新试一次。

## 从空场景复现

1. 停止播放，新建场景并保留一台标签为 **MainCamera** 的相机。要与截图一致，可以用纯色背景 `#101929`。
2. 在空物体上挂 `LifeLab.cs`，将同目录的 `LifeLab.compute` 拖到 **Shader** 字段。
3. 保留工程的 `Common/` 目录。基类 [BufferLesson](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) 在启用时创建[界面](../../Assets/ComputeShaderTutorial/Common/LessonView.cs)并调用本章的 `Setup()`，停用时调用 `ReleaseResources()`。无需手动添加 Canvas。
4. 另存练习场景，按 Play 对照首图。做代码实验时先复制着色器并重新绑定。若修改 C#，把脚本副本和类改为同一个新名字，在练习场景里替换原组件。

## 自测与下一章

1. 第 0 代在 A。连续执行一次“走一步”和两次“走四步”之后，现在和上一代各在什么纹理？下一轮向哪张写？
2. 23 × 23 的网格中，左下角 (0, 0) 左下方的邻居在两种边界下分别怎么处理？第 0 代先看上一代有没有风险？
3. 想同时保留当前代、上一代和上两代，最少要准备几张纹理？怎样在不复制像素的情况下轮换？

[对照参考答案](../Exercises/16.md) · [Unity 纹理绑定](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ComputeShader.SetTexture.html) · [生命游戏的规则与图案](https://mail.conwaylife.com/wiki/GoL)

**本章小结**　第二篇从一维数组开始，最后完成了能跨代保留状态的模拟。第三篇从第 17 章的 GPU 执行模型继续，研究线程如何分组、何时需要协作，以及如何验证性能。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。对四种图案和两种边界分别验证初始状态与第 1、2、3、4、8 代，检查当前和上一代、纹理轮换与预览。共比较 46,552 个像素，全部与独立的 CPU 邻居计数一致。

测试脚本触发 Unity 按钮事件，检查组件停用和重新启用，使用相机离屏渲染 1440 × 810 和 540 × 960 两种布局。截图来自本次运行。另用 DXC 检查过“让中心格也参与计数”的着色器改法。播放验证覆盖随章原版场景，未覆盖练习改动、独立播放器、移动设备或其他图形 API。

[上一章](15-GraphicsBuffer与原始数据访问.md) · [教程首页](../../README.md) · [下一章 · GPU 硬件与执行模型](../03-ParallelProgramming/17-GPU硬件与执行模型.md)
