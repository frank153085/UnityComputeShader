# 第 42 章　Boids 鸟群

[教程首页](../../README.md) · [上一章 · GPU 草地](../05-GPUDriven/41-GPU草地.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/42.md)

**没有给鸟群规定航线，为什么相邻的鸟会逐渐转向同一方向？** 本章让每只鸟只根据身边的同伴调整速度。你可以分别关掉三条规则，沿着白色的 0 号鸟追踪一次转弯。

这是第六篇的独立选修项目。先回顾[双缓冲](../02-Buffer/16-Ping-Pong双缓冲.md)、[实例编号](../04-GPURendering/28-顶点与实例编号.md)和[程序化绘制](../04-GPURendering/29-DrawProcedural.md)。读完后，你应该能找出哪些邻居参与计算，手算三种建议合成的转向力，并解释为什么更新完成后要交换两块缓冲区。

## 1　先运行，数一数 0 号鸟的邻居

停止播放，在 **Tools → Compute Shader Tutorial** 中打开第 42 章的 [Chapter42.unity](../../Assets/ComputeShaderTutorial/06-Applications/Chapter42/Chapter42.unity)。也可以搜索 `Chapter42 t:Scene`。按 **Play**，切到 **Game**。

默认状态停在第 0 步。三条滑杆依次是 **分离 3、对齐 2、聚集 1**。画面中心的白鸟编号为 0，朝向右侧。两个圆跟随它移动。

![第 0 步，白色 0 号鸟周围有 12 个邻居，其中两只在内圈](../Images/Chapter42/start.png)

| 颜色 | 相对 0 号鸟的位置 | 参与的规则 |
| --- | --- | --- |
| 白色 | 自己 | 跳过自己 |
| 橙色 | 距离小于 0.7 | 分离、对齐、聚集 |
| 金色 | 距离大于等于 0.7 且小于等于 1.5 | 对齐、聚集 |
| 蓝绿 | 距离大于 1.5 | 对 0 号鸟没有直接贡献，仍会影响其他鸟 |

1. 保持默认权重，点一次 **60 步**。看白鸟移动到哪里，方向怎样改变。最初的两只橙色邻居现在仍在内圈吗？下图里 0 号鸟有 9 个邻居，其中 1 个在内圈。
2. 点 **播放**，观察附近小群体的方向变化，再点 **暂停**。连续运行时只在 GPU 上更新分类，暂停后才把数字读回，避免每帧都等 GPU。
3. 点 **重置**，将三条滑杆都拖到 0，再点一次 **60 步**。白鸟从原点沿直线向右飞到 `(1, 0)`。其他鸟靠近场地边界时仍会转弯，第 5 节解释原因。
4. 重置只还原位置和速度，保留当前权重。回到默认状态需要把数值调回 3、2、1。**滑杆影响下一步**，处于静止状态时要再点单步或播放。

![以默认权重推进 60 步，观察圈随 0 号鸟离开初始位置](../Images/Chapter42/change.png)

**对照源码**　[C# · BoidLab.cs](../../Assets/ComputeShaderTutorial/06-Applications/Chapter42/BoidLab.cs) · [计算 · BoidLab.compute](../../Assets/ComputeShaderTutorial/06-Applications/Chapter42/BoidLab.compute) · [渲染 · BoidLab.shader](../../Assets/ComputeShaderTutorial/06-Applications/Chapter42/BoidLab.shader) · [预览与绘制循环](../../Assets/ComputeShaderTutorial/Common/RenderLesson.cs) · [一维调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)

## 2　用 16 字节描述一只鸟

在 [Craig Reynolds 的 Boids 模型](https://www.red3d.com/cwr//boids/)中，个体根据本地邻居调整运动。这里采用二维俯视图，邻居靠圆形距离判断，每只鸟每秒飞行一个世界单位。分离、对齐、聚集的具体权重和边界处理是本例的选择。

| 一条记录 | C# | HLSL | 含义 |
| --- | --- | --- | --- |
| 前两个分量 | `Vector4.x, y` | `self.xy` | 平面位置 p |
| 后两个分量 | `Vector4.z, w` | `self.zw` | 速度 v，长度固定为 1 |

`front` 和 `back` 都是 96 条记录，步长 16 字节，合计 3,072 字节。`labels` 另用 96 个 int 表示画面分类。外观和运动可以分开调试。先看 `Control(4)` 中的初始条件。

```csharp
var seed = new Vector4[Count];
seed[0] = new Vector4(0, 0, 1, 0);
for (int i = 1; i < Count; i++)
{
    // 黄金角排布方便重复实验，初始速度沿切线。
    float a = i * 2.399963f, r = 0.42f * Mathf.Sqrt(i);
    float c = Mathf.Cos(a), s = Mathf.Sin(a);
    seed[i] = new Vector4(r * c, r * s, -s, c);
}
front.SetData(seed);
```

第 0 只单独放在原点。后续鸟的半径是 `0.42 × √i`，每新增一只，角度增加约 137.5 度。每次重置得到相同布局，方便在两次实验中只改一条规则。

可以不看截图就算出最初的邻居数。第 12 只离原点约 1.455，第 13 只约 1.514，所以外圈内是 1 到 12 号，共 12 只。第 2 只约 0.594，第 3 只约 0.727，因此其中 2 只属于近邻。外圈总数已经包括内圈。

## 3　把一次更新分成「找谁」与「怎么转」

打开 `BoidLab.compute`。入口 `Step` 每组 64 个线程，`Dispatch1D(stepKernel, 96)` 启动两组。全局编号 96 到 127 提前退出，剩下的每个线程负责**一只鸟的新状态**。

```hlsl
[numthreads(64, 1, 1)]
void Step(uint3 id : SV_DispatchThreadID)
{
    uint i = id.x;
    if (i >= (uint)_Count) return;
    float4 self = _Read[i];
    float2 p = self.xy, v = self.zw;
    float2 push = 0, velocitySum = 0, offsetSum = 0;
    int neighbors = 0;
    for (uint j = 0; j < (uint)_Count; j++)
    {
        if (j == i) continue;
        float4 other = _Read[j];
        float2 delta = other.xy - p;
        float d2 = dot(delta, delta);
        if (d2 > _Radius * _Radius) continue;

        neighbors++;
        velocitySum += other.zw;
        offsetSum += delta;
        if (d2 < _Personal * _Personal)
            push -= delta / max(d2, 0.01) * (1.0 - sqrt(d2) / _Personal);
    }
```

按 0 号鸟的视角读这个循环。

1. 排除自己。另 95 只都是候选者。下标 1 也是一只完整的鸟，它有自己的线程做同样的事。
2. 计算 `delta = 邻居位置 − 自己位置`。向量指向邻居，取负号才朝外。用 `dot(delta, delta)` 和半径平方比较，外圈之外可以跳过，内圈的距离衰减才需要开平方。
3. 外圈内累加速度和相对位置，同时增加 `neighbors`。内圈还会累加向外的推力。距离越接近内圈边缘，系数 `1 − d / 0.7` 越小。
4. 分母设下限 0.01，防止很小的距离放大力。完全重合时 `delta` 为零，两只鸟单靠这条分离公式无法分开。扩展时可给重合对增加方向相反的微小偏移。

### 只看一个邻居，手算三条建议

假设本鸟在 `(0, 0)`，速度 `(1, 0)`。唯一的邻居在 `(0, 0.5)`，速度 `(0, 1)`。它同时在两圈内。

| 规则 | 计算 | 建议向量 |
| --- | --- | --- |
| 分离 | `−(0, 0.5) / 0.25 × (1 − 0.5 / 0.7)` | 约 `(0, −0.5714)` |
| 对齐 | 平均邻居速度减自己的速度 | `(−1, 1)` |
| 聚集 | 邻居平均位置减自己的位置 | `(0, 0.5)` |

```hlsl
float2 force = 0;
if (neighbors > 0)
{
    float2 align = velocitySum / neighbors - v;
    float2 gather = offsetSum / neighbors;
    force = _Weights.x * push + _Weights.y * align + _Weights.z * gather;
}
```

默认加权结果约为 `3 × (0, −0.5714) + 2 × (−1, 1) + (0, 0.5) = (−2, 0.7857)`。这个例子里邻居虽近，向上的两项合起来仍比向下的分离更强。**力的方向决定速度怎样改变，速度的方向才决定下一步飞向哪里。**

没有邻居时保留零群体力。对齐和聚集使用平均值，分离则保留多只近邻的共同推力。把 `offsetSum` 除以邻居数就得到了朝向邻居中心的位移，不需要再减一次自己的位置。

## 4　每条规则单独打开会怎样

每做一次对照，先调滑杆，再点 **重置 → 60 步**。需要更长的观察窗口可以再点几次 60 步。重点比较初始布局中间的鸟，尽量避开边界影响。

| 分离 / 对齐 / 聚集 | 先预测，再观察 |
| --- | --- |
| 0 / 0 / 0 | 中心附近的鸟沿原方向前进，靠得很近也不会主动分开 |
| 6 / 0 / 0 | 距离小于 0.7 的个体会尝试分散，刚好对称的推力可能相互抵消 |
| 0 / 6 / 0 | 相邻鸟的朝向逐步接近，仍可能挤到一起 |
| 0 / 0 / 6 | 每只鸟倾向于飞向局部邻居中心，群体可能过度集中 |

0 号鸟只担任观察对象。其他 95 个线程都以自己为圆心寻找邻居。调试用的圆和颜色没有参与 `Step` 的计算。

## 5　固定时间步，交换新旧状态

```hlsl
    // 圆形场地的软边界和转向上限不属于三条群体规则。
    force -= p * max(0.0, length(p) - 3.4);
    force *= min(1.0, 6.0 / max(length(force), 0.0001));
    v = normalize(v + force * _Dt);
    p += v * _Dt;
    if (length(p) > 4.55)
    {
        float2 n = normalize(p);
        p = n * 4.55;
        if (dot(v, n) > 0) v = reflect(v, n);
    }
    _Write[i] = float4(p, v);
}
```

位置半径超过 3.4 后增加朝向场地中心的力。合力的长度上限是 6，乘以固定步长 `1/60` 后，单步写入速度的增量最长为 0.1。因此原来长度为 1 的速度不可能在这一步被抵消为零，可以安全归一化。

新速度确定后再推进位置。如果越过半径 4.55 的边界，把位置压回圆周，并用 [reflect](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/dx-graphics-hlsl-reflect) 翻转朝外的速度分量。即使三个滑杆都为 0，边界规则仍在。

在 C# 里找到 `Advance()`。思考第 0 只正在更新位置时，第 1 只应该读哪一份位置。

```csharp
private void Advance(int count)
{
    shader.SetVector("_Weights", new Vector4(separation, alignment, cohesion, 0));
    for (int i = 0; i < count; i++)
    {
        shader.SetBuffer(stepKernel, "_Read", front);
        shader.SetBuffer(stepKernel, "_Write", back);
        Dispatch1D(stepKernel, Count);
        (front, back) = (back, front);
        steps++;
    }
}
```

- 每次调度都从 `front` 读整群旧状态，写入 `back[i]`。不同线程写入不同位置，任何一只鸟都不会提前读到下一步的邻居。
- 交换 C# 引用后，下一次调度要重新绑定两块缓冲区。一次 60 步实际提交 60 次更新。线程组之间的依赖按[第 20 章](../03-ParallelProgramming/20-内存屏障与线程同步.md)的思路分开处理。
- 播放时按帧时长累计待模拟时间，每帧最多推进 4 步。过长的一帧会舍去多余时间，所以在慢设备上，模拟时间可能落后于墙钟。做可重复比较时优先使用单步按钮。

## 6　从邻居表画出一群鸟

`Step` 负责更新。要在屏幕上显示刚更新后的邻居，必须在最后一次交换后读新快照。若在更新过程中顺便记录旧邻居，画面中的标记会落后一步。

```hlsl
[numthreads(64, 1, 1)]
void Inspect(uint3 id : SV_DispatchThreadID)
{
    uint i = id.x;
    if (i >= (uint)_Count) return;
    float2 delta = _Read[i].xy - _Read[0].xy;
    float d2 = dot(delta, delta);
    _Classes[i] = i == 0 ? 3 : d2 < _Personal * _Personal ? 2
        : d2 <= _Radius * _Radius ? 1 : 0;
}
```

第 i 个线程只判断第 i 只鸟相对 0 号鸟的位置。颜色分类只需 96 次判断，完整运动更新则每步需要 `96 × 95 = 9,120` 次有方向的候选检查。总工作量随数量近似按平方增长。更大规模可参考[第 25 章的空间哈希](../03-ParallelProgramming/25-空间哈希.md)，每步先为旧位置建立网格，再只检查相关格子。

打开 `BoidLab.shader`。绘制调用向 [DrawProcedural](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Graphics.DrawProcedural.html) 提交 97 个实例，每实例 18 个顶点。实例 0 的前两个三角形铺满画面，片元着色器按像素与白鸟的距离画出两个圆。其余实例把 `instance - 1` 当鸟的下标。

```hlsl
uint i = instance - 1;
float4 bird = _Birds[i];
int kind = _Labels[i];
float2 local = Wing[vertex % 9];
float spread = 0.90 + 0.16 * sin(_TimeStep * 9 + 2.4 * i);
if (local.y > 0.5) local.y *= spread;
if (vertex >= 9) local.y *= -1;
float2 forward = bird.zw, side = float2(-forward.y, forward.x);
float2 pos = bird.xy + (forward * local.x + side * local.y) * (i == 0 ? 0.225 : 0.167);
o.clip = TransformWorldToHClip(float3(pos, i == 0 ? -0.3 : 0));
```

`forward` 指向鸟头，`side = (−vy, vx)` 和它垂直。局部点按这两个方向展开，再整体平移到鸟的位置。翅尖的摆动只改变绘制形状。把振动系数设为零，邻居和飞行轨迹都不会改变。

## 7　排错实验与检查表

在计算着色器的练习副本中，**只改 Inspect**。将外圈条件 `d2 <= _Radius * _Radius` 换成 `d2 <= 0.25 * _Radius * _Radius`。重置后看橙色和金色的数量。新分类半径是 0.75，外圈标记应只剩 3 只，仍有 2 只橙色。画面里的圆和实际运动规则仍按原半径计算。恢复条件后数字回到 12 和 2。

| 现象 | 优先检查 |
| --- | --- |
| 0 号鸟也被计入邻居 | `Step` 的自排除和 `Inspect` 的类别 3 是否都保留 |
| 圆心、颜色和鸟错开一步 | `Inspect` 与材质读取的是否都是最后交换后的 front |
| 只有部分鸟更新 | 是否向上取整提交两组，缓冲区步长是否为 16 字节 |
| 越靠近别的鸟越往里飞 | 检查 delta 的方向和 push 前的负号 |
| 改权重后没动 | 暂停只保留当前快照，点单步或 60 步推进 |

## 从空场景复现

1. 停止播放，新建场景，保留标签为 **MainCamera** 的相机，可设纯色背景 `#101929`。
2. 给空物体挂 `BoidLab.cs`，将 `BoidLab.compute` 拖入 **Shader**，`BoidLab.shader` 拖入 **Preview Shader**。保留本工程的 `Common/` 和 URP 配置。
3. 另存练习场景并按 Play。鸟形由顶点着色器生成，无需模型或贴图。停用时，脚本释放三块计算缓冲区，基类清理相机、预览纹理和材质。
4. 做排错实验时，复制计算着色器并绑定副本。仅另存场景仍会引用相同的源文件。

## 自测与选修衔接

1. 把鸟群增到 130 只，组宽仍为 64。每步需几组，启动和退出各多少线程？每个有效线程排除自己后，全群检查多少对有方向的候选？
2. 本鸟位于原点，速度 `(1, 0)`。两只邻居分别位于 `(0, 0.5)`、`(0, −0.5)`，速度都是 `(0, 1)`。用默认权重算出群体合力。假如没有邻居呢？
3. 初始 front 为 A，依次点单步和 60 步，最后应该读取哪块缓冲区？若要用网格降低搜索量，每步先建表还是先更新，为什么？

[对照参考答案](../Exercises/42.md) · [Reynolds 的群体运动论文（PDF）](https://www.red3d.com/cwr/papers/1987/SIGGRAPH87.pdf) · [Sebastian Lague 的 BoidCompute.compute](https://github.com/SebLague/Boids/blob/master/Assets/Scripts/BoidCompute.compute)

**源码选读**　打开上面的开源示例，先找累计邻居朝向、邻居位置与分离向量的地方，再比较它与本章分别在哪一步选择速度、更新位置。两套实现可以采用不同权重和运动约束。

**本章小结**　让每只鸟从同一份旧快照读邻居，再把更新后的快照交给观察和绘制阶段。另一项独立选修是第 47 章，那里每个线程追踪一个像素的光线，历史数据的读写条件也会不同。

## 验证记录

在临时工程副本中使用 Unity 2022.3.62f3、URP 14.0.12 进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。核对初始邻居分类，用 CPU 对照五套权重下全部 96 只鸟的单步状态，并检查单双步缓冲区交换、60 步推进、播放、暂停与重置。默认初始 12 个邻居中有 2 个近邻，只将 Inspect 的外圈半径减半后为 3 个邻居、2 个近邻。

验证脚本触发场景控件，检查资源释放和组件重新启用，并以 1440 × 810 和 540 × 960 离屏渲染界面。正文截图来自原版场景。测试覆盖原版和上述改码实验，未覆盖其余改动、独立播放器、移动设备或其他图形 API。

[上一章 · GPU 草地](../05-GPUDriven/41-GPU草地.md) · [教程首页](../../README.md) · [另一项选修 · GPU 光线追踪](47-GPU光线追踪.md)
