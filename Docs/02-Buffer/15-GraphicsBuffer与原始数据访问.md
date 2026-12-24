# 第 15 章　GraphicsBuffer 与原始数据访问

[教程首页](../../README.md) · [上一章](14-Append与Consume.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/15.md)

**能不能让 GPU 修改一张已有的网格，然后直接画出来？** 第 11 章用步长和偏移定位结构体字段，本章把同一个公式用在 Unity 的 Mesh 上。线程先找到自己的顶点，再按原始的 x、z 计算新高度。

读完应该能解释 `GraphicsBuffer` 与网格的关系，手算顶点地址，区分“把比特解释成浮点数”和“把整数数值转成浮点数”。只需了解顶点和三角形的基本含义。

## 1　先运行，再预测

停止播放，通过 **Tools → Compute Shader Tutorial → 第 15 章 → 打开场景** 载入 [Chapter15.unity](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter15/Chapter15.unity)。也可以在 Project 里搜索 `Chapter15 t:Scene`。按 **Play**，切到 **Game**。

默认振幅为 **0.6**、波数为 **2 道**。上方是作为参照的平面，下方是起伏的网格。蓝色表示低处，黄色表示高处。先看两张网格的四个角，它们的位置会受振幅影响吗？

![原始平面与两个波峰的网格对照，顶点步长为 12 字节](../Images/Chapter15/start.png)

1. 将振幅设为 **0**，观察两张网格的外轮廓。颜色仍不同，先只比较形状。
2. 选 **1 → 仅结果**，保持波数为 **2 道**。反复点 **1**，波峰不会继续升高。
3. 改成 **4 道**，再切回 **上下对照**。起伏更密，顶点总数和步长保持不变。

![振幅 1 的单独网格预览，高度由计算着色器写入](../Images/Chapter15/change.png)

**对照源码**　[C# · MeshWave.cs](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter15/MeshWave.cs) · [HLSL · MeshWave.compute](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter15/MeshWave.compute) · [网格预览着色器](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter15/WavePreview.shader) · [共用启停与调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs)

## 2　先看哪些数据在哪一侧

```text
CPU 生成 65 × 33 个位置和三角形索引
               ↓ Unity 建立 Mesh
GPU 顶点缓冲区 ← Wave 按字节地址改写位置
               ↓ 绘制同一个 Mesh
预览着色器 → RenderTexture → Game 窗口
```

`CreateGrid()` 一共生成 2,145 个顶点，相邻四点拼成一格。横向 64 格、纵向 32 格，每格两个三角形，一共 4,096 个三角形。索引决定哪些顶点组成一张面，变形只改位置，索引始终不变。

在 x、z 方向上，网格都从 −1 延伸到 1，初始高度 y 为 0。网格只设置了 Position 属性。预览中的细线由显示着色器根据 x、z 绘制，不能用可见线条数代替顶点数。

## 3　取得实际的顶点缓冲区

在创建网格后、填写顶点之前，先指定允许原始访问。

```csharp
mesh.vertexBufferTarget |= GraphicsBuffer.Target.Raw;
```

`|=` 保留原有的目标标记，同时增加 Raw。第 10 章按 `float4` 记录访问。这次需要按字节访问已有的顶点流，Raw 也适合 Direct3D 11 上的顶点缓冲区访问。网格设置完后再执行以下查询。

```csharp
int stream = mesh.GetVertexAttributeStream(VertexAttribute.Position);
stride = mesh.GetVertexBufferStride(stream);
offset = mesh.GetVertexAttributeOffset(VertexAttribute.Position);
vertices = mesh.GetVertexBuffer(stream);
```

1. `GetVertexAttributeStream` 找出 Position 存放在哪条顶点流。有些网格会把位置、法线、UV 分散到多条流。
2. `GetVertexBufferStride` 查询该流中相邻两条记录的字节距离。
3. `GetVertexAttributeOffset` 查询每条记录里 Position 相对起点的字节偏移。
4. `GetVertexBuffer` 取得指向该 GPU 顶点缓冲区的可释放句柄。这里无需创建另一份顶点数组来回拷贝。

本章网格明确用 `Vector3[]` 设置位置，格式是三个 32 位浮点数。实测步长 12、偏移 0。遇到外部模型，应另外检查属性格式和分量数量。仅知道偏移和步长，不能证明接下来的 12 字节就是 `float3`。

## 4　第 1,064 号顶点从哪里读

以列 24、行 16 为例，每行有 65 个顶点。下标为 `16 × 65 + 24 = 1064`，x = −0.25，z = 0。

| 地址计算 | 本例结果 |
| --- | --- |
| 起点 `id.x × stride + offset` | 1064 × 12 + 0 = 12,768 |
| x 的四个字节 | 12,768 到 12,771 |
| y 的四个字节 | 12,772 到 12,775 |
| z 的四个字节 | 12,776 到 12,779 |

第 11 章的公式仍然适用。换成带法线、UV 的网格时，下一条记录可能远在 12 字节之外。别把当前网格的 12 写死到通用代码里。

```csharp
private void Deform()
{
    int kernel = shader.FindKernel("Wave");
    shader.SetBuffer(kernel, "_Vertices", vertices);
    shader.SetInt("_Stride", stride);
    shader.SetInt("_Offset", offset);
    shader.SetFloat("_Amplitude", amplitude);
    shader.SetInt("_Waves", waves);
    Dispatch1D(kernel, mesh.vertexCount);
    Draw();
}
```

这里 `SetBuffer` 绑定的是 Mesh 的 GraphicsBuffer。其余参数给出字节布局和波形。2,145 个顶点按每组 64 个线程调度 34 组，共 2,176 个位置，末尾 31 个线程返回。

## 5　把原始字节解释成坐标

```hlsl
#pragma kernel Wave

RWByteAddressBuffer _Vertices;
int _Stride, _Offset, _Count, _Waves;
float _Amplitude;

[numthreads(64, 1, 1)]
void Wave(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)_Count) return;
    uint address = id.x * (uint)_Stride + (uint)_Offset;
    float3 p = asfloat(_Vertices.Load3(address));
    // x、z 始终保留初始值，每次重新求高度，避免误差叠加。
    p.y = _Amplitude * sin(3.14159265 * _Waves * (p.x + 0.35 * p.z))
                     * cos(1.57079633 * p.z);
    _Vertices.Store3(address, asuint(p));
}
```

- `RWByteAddressBuffer` 使用**字节偏移**。地址要按 4 字节对齐。本例的步长、偏移和三个分量均满足这一点。
- `Load3(address)` 从起点读取连续三个 32 位值。`asfloat` 保留比特模式，按照三个浮点数解释。例如比特模式 `0x3F800000` 对应浮点数 1.0。普通数值转换会得到一个很大的数。
- `sin` 决定起伏，`0.35 × z` 使波峰随行错开。`cos(πz/2)` 让 z 接近 ±1 的两条边逐渐回到零高度，四角也就基本不动。
- `asuint` 把三个浮点数的比特交给 `Store3` 写回。其他属性不在这 12 字节的写入范围内。

对上面选中的顶点，默认波数为 2，所以 `sin(π × 2 × −0.25) = −1`，`cos(0) = 1`。振幅 0.6 时，它的新高度是 **−0.6**。下一次仍从没有改变的 x、z 重新求 y，因此点击同一个配置不会叠加高度。

这里可以原地更新，因为每个线程只读写自己顶点的独立位置。若算法还要读取相邻顶点的旧高度，就要重新考虑写入顺序。下一章会给出一种做法。

## 6　为什么 CPU 看见的坐标还是平的

`mesh.vertices` 通常读取 Unity 保存的 CPU 副本。本章改动的是 GPU 上的顶点数据，不能用 CPU 数组没变来判断变形失败。脚本用命令缓冲区绘制同一个 Mesh。上面的参照图在预览顶点着色器里临时把高度乘以 0，下面的结果保留真实高度。两次绘制都没有回读顶点。

| 现象 | 怎么检查 |
| --- | --- |
| 整个结果像散开的碎片 | 核对流、步长、偏移、Position 的格式，以及是否使用 `asfloat` |
| CPU 重新赋值网格后变形消失 | CPU 端改动可能重建 GPU 缓冲区，应释放旧句柄并重新查询 |
| 换成场景中的受光模型后光照没跟着变 | 这里只更新位置，预览用高度着色。实际受光模型还要处理法线、切线和包围盒 |
| 组件停用后仍持有资源 | 检查顶点句柄的 `Dispose`、预览纹理的释放以及运行时创建的 Mesh 和材质的销毁 |

在练习副本中把 `0.35 * p.z` 改为 `0.0 * p.z`，比较波峰是否还沿 z 方向错开。只改公式，保留实际字节地址。观察完恢复 0.35。

## 从空场景复现

1. 停止播放，新建场景并保留一台标签为 **MainCamera** 的相机。要与截图一致，可以用纯色背景 `#101929`。
2. 在空物体上挂 `MeshWave.cs`，将同目录的 `MeshWave.compute` 拖到 **Shader** 字段。再把 `WavePreview.shader` 拖到 **Preview Shader** 字段。网格由代码生成，无需导入模型。
3. 保留工程的 `Common/` 目录。基类 [BufferLesson](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) 在启用时创建[界面](../../Assets/ComputeShaderTutorial/Common/LessonView.cs)并调用本章的 `Setup()`，停用时调用 `ReleaseResources()`。无需手动添加 Canvas。
4. 另存练习场景，按 Play 对照首图。做代码实验时先复制着色器并重新绑定。若修改 C#，把脚本副本和类改为同一个新名字，在练习场景里替换原组件。

## 自测与下一章

1. 假设 Position 仍是 Float32 × 3，所在流的步长为 32，偏移为 8。第 7 号顶点的位置和 y 分量从哪里开始？
2. 同一个网格，行 16、列 40，波数 2、振幅 1。计算下标和更新后的高度。
3. 若将 p.y = 改为 p.y +=，再连续点击相同配置两次会发生什么？为什么把振幅调到 0 也无法复原？

[对照参考答案](../Exercises/15.md) · [GetVertexBuffer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh.GetVertexBuffer.html) · [顶点流步长](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh.GetVertexBufferStride.html) · [属性偏移](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mesh.GetVertexAttributeOffset.html) · [HLSL Store3](https://learn.microsoft.com/en-us/windows/win32/direct3dhlsl/sm5-object-rwbyteaddressbuffer-store3)

**本章小结**　当输入和输出都只涉及本线程独占的字节时，可以直接改写 GPU 顶点。下一章把任务换成必须读取邻居旧值的模拟，对照两种读写方式。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。对 3 档振幅 × 3 档波数，逐个读回每轮 2,145 个顶点，与 CPU 三角函数结果对照，检查步长 12、偏移 0 和对照预览。原版场景的绘制过程不回读网格。

测试脚本触发 Unity 按钮事件，检查组件停用和重新启用，使用相机离屏渲染 1440 × 810 和 540 × 960 两种布局。截图来自本次运行。另用 DXC 检查过“去掉沿 z 的相位变化”的着色器改法。播放验证覆盖随章原版场景，未覆盖练习改动、独立播放器、移动设备或其他图形 API。

[上一章](14-Append与Consume.md) · [教程首页](../../README.md) · [下一章 · Ping-Pong 双缓冲](16-Ping-Pong双缓冲.md)
