# 第 47 章　GPU 光线追踪

[教程首页](../../README.md) · [另一项选修 · Boids 鸟群](42-Boids鸟群.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/47.md)

**画面明明静止，为什么从 1 次采样加到 64 次，阴影边缘会变柔和，球体轮廓也会更平滑？** 本章从一个像素出发，追踪相机、物体表面和光源之间的路径，再把多条路径的结果累积到同一个像素。

这是独立选修项目，可从[第 06 章纹理读写](../01-Basics/06-纹理读取与写入.md)和[第 09 章计算缓冲区](../02-Buffer/09-初识ComputeBuffer.md)直接进入。场景中的四个球、一张地面和一个矩形光源全部由数学参数描述。求交、照明、阴影和一次镜面反射都由普通 Compute Shader 完成，无需导入模型、启用 DXR 或配置硬件光追管线。

## 1　先运行，选三个位置观察

停止播放，在 **Tools → Compute Shader Tutorial** 中打开第 47 章的 [Chapter47.unity](../../Assets/ComputeShaderTutorial/06-Applications/Chapter47/Chapter47.unity)。也可以搜索 `Chapter47 t:Scene`。按 **Play**，切到 **Game**。

默认 **正面、再加反射、1 次**。先观察球落在地面的阴影，再看前方金色小球的圆弧和银色球中的倒影。放大 Game 窗口更容易辨认细节。

![正面视角，每个像素只追踪一条主光线，半影和高光处有明显颗粒](../Images/Chapter47/start.png)

1. 保持镜头不动，点 **16 次 → 64 次**。观察哪些区域变化大，哪些区域几乎不变。右侧主光线数从 262,144 增至 16,777,216。
2. 保持 **64 次**，依次点 **直接照明 → 加入阴影 → 再加反射**。地上的投影出现在哪一步？银色球什么时候能映出环境？直接照明也有高光，高光和倒影可以分别观察。
3. 选 **左转 → 右转 → 正面**。正面视角里，后方青绿色小球几乎全被银色球挡住，右侧只露出一条细边。换个角度找出这只球，再看倒影。回到正面时不应残留侧面轮廓。
4. 回到 **1 次**。本例用可重复的采样序列，相同配置会回到相同的单次图案，停着不动不会自动增加样本。

![相同相机和光照，累积到每像素 64 次采样后，轮廓和阴影更平滑](../Images/Chapter47/change.png)

**对照源码**　[C# · RayLab.cs](../../Assets/ComputeShaderTutorial/06-Applications/Chapter47/RayLab.cs) · [计算 · RayLab.compute](../../Assets/ComputeShaderTutorial/06-Applications/Chapter47/RayLab.compute) · [启停与界面](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) · [显示纹理](../../Assets/ComputeShaderTutorial/Common/LessonView.cs)

## 2　先把一条光线走完

在纸上画一个像素，写下它的五个问题。

```text
这个像素朝哪里看？           由相机和像素内采样位置决定主光线
最近碰到什么？               求交，选出最近的正距离，没有命中就取天空色
光源能照到这里吗？           向矩形光源上的一个采样点发出阴影光线
这里会映出什么？             沿镜面反射方向再查询一次场景
已经算过同一像素吗？         把本次线性颜色并入历史平均值
```

在第 26 章，输入是顶点，绘制管线按几何覆盖关系产生片元。这里直接为输出纹理上的每个像素安排一个线程，再由线程询问场景里哪个物体挡在最前面。主相机只负责把这张纹理显示到界面中。

`Setup()` 分配两份资源。分辨率是 512 × 512。

| 资源 | 每项内容 | 用途 |
| --- | --- | --- |
| `history` | `float4`，RGB 是线性均值，w 是已计入的样本数 | 下一次采样继续使用 |
| `picture` | ARGBFloat 的四个分量，RGB 经过色调映射，透明度固定为 1 | 在 Game 窗口显示 |

每份有效载荷是 `512 × 512 × 16 = 4,194,304` 字节，即 4 MiB。两份合计 8 MiB，未计入底层分配与对齐开销。每个入口组为 8 × 8，完整一轮需要 64 × 64 个线程组。一次调度增加每像素一个样本。

## 3　用相机方向生成主光线

在 `RayLab.Rebuild()` 里找到 `eye`、`forward`、`right` 和 `up`。相机在半径 7.6、高度 2.65 的圆弧上移动，始终朝向 `(0, 1.08, 0)`。

```csharp
float angle = orbit * Mathf.Deg2Rad;
Vector3 eye = new Vector3(7.6f * Mathf.Sin(angle), 2.65f, -7.6f * Mathf.Cos(angle));
Vector3 forward = (new Vector3(0, 1.08f, 0) - eye).normalized;
Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
Vector3 up = Vector3.Cross(forward, right);
shader.SetVector("_Eye", eye);
shader.SetVector("_Forward", forward);
shader.SetVector("_Right", right);
shader.SetVector("_Up", up);
shader.SetInt("_Mode", mode);
```

`forward` 指向画面中心，`right` 和 `up` 沿画面横向和纵向。叉乘得到与两个输入都垂直的方向。交换叉乘顺序会把方向翻转。本例相机不会看向正上方或正下方，因而世界上方向与 forward 不平行。改成自由相机时，要为接近平行的情况选择另一条参考轴。

打开 `Trace`。把线程下标和像素内偏移相加，再映射到约 −1 到 1 的范围。

```hlsl
float2 screen = (id.xy + jitter) * (2.0 / _Side) - 1.0;
float3 dir = normalize(_Forward + 0.4 * (screen.x * _Right + screen.y * _Up));
float3 lightPoint = float3(-3.2, 5.8, -3.0) + float3(lightUV.x - 0.5, 0, lightUV.y - 0.5) * 2.3;
```

- 相机前方一个单位处的假想成像平面，半宽和半高都是 0.4。正方形输出对应的视场角是 `2 × atan(0.4) ≈ 43.6°`。以后改宽屏时应把横向偏移乘宽高比。
- 固定像素中心 `(0.5, 0.5)` 时，每个像素看到一个固定方向。现在 `jitter` 在像素内改变光线起点对应的采样位置，使球的轮廓可以按覆盖比例逐渐平滑。
- 光源中心在 `(−3.2, 5.8, −3.0)`，边长 2.3，平行于地面。`lightUV` 让样本访问矩形上的不同位置，产生部分可见的半影。
- `Offset` 用像素坐标打散初值，再随样本编号改变两个二维偏移。它是可复现的教学采样序列，样本较少时可能出现规律纹理。

## 4　手算球的两个交点

一条光线写成 `P(t) = O + tD`。O 是起点，D 已归一化，t 是沿光线前进的距离。球心为 C，半径为 r。球面条件是 `|P(t) − C|² = r²`。把光线方程代入，令 `oc = O − C`。

```text
dot(oc + tD, oc + tD) = r²
t² + 2 × dot(oc, D) × t + dot(oc, oc) − r² = 0
b = dot(oc, D)
c = dot(oc, oc) − r²
t = −b ± √(b² − c)
```

这里 `b` 只是一阶项系数的一半，第一项系数为 1 来自 `dot(D, D) = 1`。因此不能在别处把方向改成任意长度，却仍沿用同一份求交代码。也可以对照 [PBRT 的球面求交推导](https://pbr-book.org/4ed/Shapes/Spheres)。

```hlsl
float SphereHit(float3 origin, float3 dir, float4 sphere)
{
    float3 oc = origin - sphere.xyz;
    float b = dot(oc, dir);
    float c = dot(oc, oc) - sphere.w * sphere.w;
    float h = b * b - c;
    if (h < 0) return Far;
    float s = sqrt(h);
    if (-b - s > Epsilon) return -b - s;
    if (-b + s > Epsilon) return -b + s;
    return Far;
}
```

用源码里第一个橙色球做一次独立计算。球心是 `(−1.15, 1.18, 0.18)`，半径 1.18。把测试光线起点放到 `(−1.15, 1.18, −3)`，方向取 `(0, 0, 1)`。这条用于手算的光线正好穿过球心。

1. `oc = (0, 0, −3.18)`，于是 `b = −3.18`，`c = 3.18² − 1.18² = 8.72`。
2. `√h = 1.18`，两个根为 2.00 和 4.36。第一个根是入射点，第二个是穿出点。
3. 从球内出发时，较小根可能为负数，这时要看另一个根。若两根都在起点后方或距离过近，函数返回本例约定的远距离 `Far = 1000`。

接着看 `Closest`。地面为 `y = 0`。从地面上方向下看时，令 `O.y + tD.y = 0`，得到 `t = −O.y / D.y`。接近平行时跳过除法。先把合格的地面交点存作候选，再逐球比较，每次只保留更近的正距离。

| `objectId` | 含义 |
| --- | --- |
| −1 | 在有效范围内没打到物体，取 `Sky(dir)` |
| 0 到 3 | 命中对应的球，法线是从球心指向表面点的单位向量 |
| 4 | 命中地面，法线固定为 `(0, 1, 0)` |

## 5　阴影只检查到光源，反射只再走一段

### 阴影光线

从交点向某个光源采样点连一条线。若有物体落在两者之间，这份直射光就被挡住。**光源后面的物体不能投下这份阴影**，因此需要比较命中距离和到光源的距离。

```hlsl
float Visibility(float3 start, float3 lightPoint)
{
    float3 ray = lightPoint - start;
    float limit = length(ray);
    float3 dir = ray / limit;
    [unroll]
    for (int i = 0; i < 4; i++)
        if (SphereHit(start, dir, Spheres[i]) < limit) return 0;
    return 1;
}
```

`start` 是表面点沿法线稍微外移后的位置。浮点误差可能让新光线立刻又碰到出发的表面，形成黑点。外移和交点最小距离一起减轻这种自相交。偏移相对于场景尺寸过大时，也会让细小物体的投影脱离表面。

一个样本的 `Visibility` 只有 0 和 1。一个点若只能看见光源的一部分，多次采样便可能有时被挡、有时照到。平均后就出现软阴影。这里光源位于地面以上，场景中只有球会挡住通往它的线段，因此阴影查询只检查四个球。

### 反射光线

`Radiance` 先累加环境项和近似直接照明。正面受光程度由法线与光线方向的点积决定，再叠加高光。镜面方向由 [reflect](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/dx-graphics-hlsl-reflect) 计算，等价于 `D − 2 × dot(D, N) × N`，这里的 D 是射向表面的方向。

```hlsl
float mirror = _Mode == 2 && bounce == 0 ? surface.a : 0;
result += weight * (1 - mirror) * shaded;
if (mirror <= 0) break;
weight *= mirror;
origin = start;
dir = reflected;
```

循环最多两轮。第一轮从相机出发，第二轮从命中表面沿反射方向出发。假如第一轮打到银色球，镜面权重为 0.88，本地照明占 0.12，下一轮取到的颜色占 0.88。如果第二轮打到天空，就直接加入相应权重的天空色。第二轮不会再生成第三条反射路径。

这是便于拆解的直接光照与单次镜面反射模型。矩形光源用点样本近似，没有完整的面积光源辐射度积分，环境项也采用经验颜色。它可以演示遮挡、反射与采样，尚未实现漫反射多次反弹、折射或复杂网格的加速结构。

## 6　为什么不需要每轮交换两块历史缓冲区

设之前已有 n 个样本，均值是 A，本次采样是 C。直接重新求和要保留历史或维护总和。把平均式展开即可只存均值。

```text
新均值 = (n × A + C) / (n + 1)
       = A + (C − A) / (n + 1)
```

```hlsl
float3 mean = sampleColor;
if (_Sample > 0)
{
    float3 previous = _History[index].rgb;
    mean = previous + (sampleColor - previous) / (_Sample + 1.0);
}
_History[index] = float4(mean, _Sample + 1.0);
// 在线性空间保留均值，只对显示副本做色调映射。
_Picture[id.xy] = float4(mean / (1.0 + mean), 1);
```

`_Sample` 从 0 开始，正好等于当前样本加入前的历史长度。第一次写入直接覆盖旧值，不读未初始化的数据。之后每个线程只读写自己像素对应的 `_History[index]`，没有其他线程读取这个位置，所以可以原地更新。对比[第 42 章的鸟群](42-Boids鸟群.md)，若积分时还要读取周围像素的上一轮结果，就需要重新分析这条前提。

`_Picture` 只服务于显示。`x / (1 + x)` 将高亮值压到 1 以下，属于非线性变换。若先压缩每条样本颜色再平均，高亮贡献就会改变。历史中的 RGB 始终以未压缩的线性值保存，w 仅用于核对样本数。

### 什么情况下必须丢掉旧均值

```csharp
while (samples < target)
{
    shader.SetInt("_Sample", samples);
    shader.Dispatch(kernel, groupsX, groupsY, 1);
    samples++;
}
```

| 操作 | C# 怎样处理 |
| --- | --- |
| 1 次调到 16 次 | 从已有的 1 个样本继续，追加 15 次调度 |
| 16 次调到 64 次 | 追加 48 次调度 |
| 64 次退回 16 次 | 清零计数，再算前 16 个样本。只存均值无法拆出较早的子集 |
| 转动相机，或切换阴影与反射 | `Rebuild()` 更新参数，令 `samples = 0`，从头重算到当前目标 |
| 重复点相同采样目标 | 已到目标时不会追加调度 |

这里一次按钮操作会连续提交到目标数量，方便截取确定的结果，计算量高时可能出现短暂停顿。64 次时的 16,777,216 仅是主光线数。阴影和反射查询要另外算。实际做渐进预览，可以每帧只增加少量样本，每当相机、材质、几何或光照改变就先重置。

## 7　演示一次「计数增加但画面不收敛」

复制一份 `RayLab.compute` 绑定给练习场景。把历史更新行 `mean = previous + (sampleColor - previous) / (_Sample + 1.0);` 临时换成 `mean = previous;`。先选 1 次，再选 64 次。计数增加了，RGB 仍是第一份样本，阴影边缘没有改善。恢复原句，再做同样的比较。

| 现象 | 先核对 |
| --- | --- |
| 视角切换后有旧球的残影 | 是否重置 samples，且第 0 个样本跳过历史读取 |
| 球后面的物体挡到前景 | 是否只保留小于当前最近距离的有效根 |
| 球面布满黑斑 | 新光线是否从表面稍外出发，最小命中距离是否合理 |
| 累积越多，画面越接近黑色 | 输入均值是否误用了已经压缩的显示纹理 |
| 轮廓改善但阴影没有改善 | 光源采样点是否也随样本编号变化 |

## 从空场景复现

1. 停止播放，新建场景并保留带 **MainCamera** 标签的相机，可用纯色背景 `#101929`。
2. 在空物体上挂 `RayLab.cs`，将同目录的 `RayLab.compute` 拖到 **Shader** 字段。保留 `Common/`。相机、光源、球和地面由计算参数描述，移动 Unity 场景里的相机不会改变光追视角。
3. 确认设备能使用计算着色器和支持[随机写入](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/RenderTexture-enableRandomWrite.html)的 ARGBFloat 纹理。脚本在启动时分配历史和显示纹理，停用时释放。
4. 另存练习场景并按 Play。修改着色器前复制文件并绑定副本。

## 自测与扩展阅读

1. 一条光线从半径 2 的球心沿单位方向发出。两个根是多少，取哪一个？若某个阴影查询到光源的距离是 3，球的最近交点在 4，还会构成遮挡吗？
2. 已有三个样本，某通道的均值是 2，第四个样本是 6。新均值与显示值分别是多少？若前三个样本都等于 2，先压缩再平均会得到多少？
3. 从 1 次开始，依次点 16 次、64 次、左转、16 次。从程序启动算起共提交多少次完整图像调度？最后的历史里还保留几个样本？

[对照参考答案](../Exercises/47.md) · [Ray Tracing in One Weekend](https://raytracing.github.io/books/RayTracingInOneWeekend.html) · [PBRT 的采样与积分](https://pbr-book.org/4ed/Sampling_and_Reconstruction/Sampling_and_Integration) · [进一步阅读路径追踪器](https://pbr-book.org/4ed/Light_Transport_I_Surface_Reflection/A_Better_Path_Tracer)

**本章小结**　先把相机光线和最近交点算对，再分别增加阴影、反射和多次采样。检查累积时，把像素历史、样本编号和显示结果分开看。后续调试篇可以继续用这张图练习捕获某次调度、核对缓冲区和测量 GPU 时间。

## 验证记录

在临时工程副本中使用 Unity 2022.3.62f3、URP 14.0.12 进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。逐像素检查 1、16、64 次采样的历史计数和颜色范围，并切换光照与视角。以本次 64 次采样为参照，1 次与 16 次的线性红通道平均绝对差分别约为 0.02444 和 0.00345。回到正面可复现原结果。改为保留旧均值后，计数到 64，显示仍与第 1 次相同。

验证脚本触发场景控件，检查资源释放和组件重新启用，并以 1440 × 810 和 540 × 960 离屏渲染界面。正文截图来自原版场景。测试覆盖原版和上述改码实验，未覆盖其余改动、独立播放器、移动设备或其他图形 API。

[另一项选修 · Boids 鸟群](42-Boids鸟群.md) · [教程首页](../../README.md) · [后续计划](../StudyPlan.md)
