# 第 11 章　C# 与 HLSL 内存布局

[教程首页](../../README.md) · [上一章](10-只读与可写缓冲区.md) · [学习计划](../StudyPlan.md) · [练习答案](../Exercises/11.md)

**两边都说一条记录占 32 字节，为什么位置和速度还能读反？** 第 10 章用一个 `float4` 放四个数。这一章改成两个字段，把它们按字节展开，先检查布局再允许 GPU 读取。

本章需要掌握三个量，分别是单条记录的大小、相邻记录的步长和字段相对记录起点的偏移。读完能算出第 1 条记录里速度字段的地址。

## 1　先运行，再预测

停止播放，通过 **Tools → Compute Shader Tutorial → 第 11 章 → 打开场景** 载入 [Chapter11.unity](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter11/Chapter11.unity)。也可以在 Project 里搜索 `Chapter11 t:Scene`。按 **Play**，切到 **Game**。

默认选中 **正确、记录 0**。每条横条左边是 position，右边是 velocity。两条横条各自从本条记录的起点画起，具体字节地址请读色块里的数字。下方显示 GPU 算出的 (11, 22)。

![C# 与 HLSL 中两段字段的地址完全对应](../Images/Chapter11/start.png)

1. 选 **记录 1**。两个起点一起移到 32，结果变成 (27, 44)。
2. 选 **步长 28**。预测从哪个字节开始发生重叠。观察下方色块的橙色短线和“已拦截”提示。
3. 再选 **字段对调**。这次每条记录仍有 32 字节。比较 position 所在的颜色与地址，最后切回 **正确**。

![候选记录从 28 开始，在 56 处遇到下一条记录，尾部四字节发生重叠](../Images/Chapter11/change.png)

**对照源码**　[C# · LayoutLab.cs](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter11/LayoutLab.cs) · [HLSL · LayoutLab.compute](../../Assets/ComputeShaderTutorial/02-Buffer/Chapter11/LayoutLab.compute) · [共用启停与调度](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) · [数据面板](../../Assets/ComputeShaderTutorial/Common/LessonBoard.cs)

## 2　把下标换成字节地址

设缓冲区开头是相对地址 0。每个字段的起始地址都可以用同一个式子计算。

```text
字段起点 = 记录下标 × stride + 字段偏移
记录 0     [ position 0…15  ][ velocity 16…31 ]
记录 1     [ position 32…47 ][ velocity 48…63 ]
```

一个 `float` 占 4 字节，一个 `float4` 占 16 字节。本例的 `position` 在每条记录的偏移 0，`velocity` 在偏移 16。下标 1 的 velocity 从 `1 × 32 + 16 = 48` 开始，它的 y 分量再往后 4 字节，从 52 开始。

**步长和偏移回答不同的问题。** 步长决定下一条记录从哪里开始，偏移决定走到某一条记录后，还要前进多少字节才能找到字段。两者的单位都是字节。

## 3　在 C# 一侧量一量

```csharp
[StructLayout(LayoutKind.Sequential)]
private struct Item
{
    public Vector4 position;
    public Vector4 velocity;
}

[StructLayout(LayoutKind.Sequential)]
private struct Reversed
{
    public Vector4 velocity;
    public Vector4 position;
}
```

`LayoutKind.Sequential` 要求按声明顺序安排字段，具体布局还受字段类型和对齐影响。这里采用两个成组的 `Vector4`，将它们与 HLSL 的两个 `float4` 对齐。交换顺序后，两个类型的大小仍然一样。

```csharp
var type = mode == 2 ? typeof(Reversed) : typeof(Item);
int size = Marshal.SizeOf(type);
int pos = Marshal.OffsetOf(type, "position").ToInt32();
int vel = Marshal.OffsetOf(type, "velocity").ToInt32();
int stride = mode == 1 ? 28 : size;
// 与 LayoutLab.compute 的两段 float4 逐项对照。错误配置仅用于演示。
bool valid = stride == size && size == 32 && pos == 0 && vel == 16;
```

按代码逐项核对。

| 表达式 | 测量或判断什么 | 本例合法值 |
| --- | --- | ---: |
| `Marshal.SizeOf(type)` | 该类型在非托管布局中的大小 | 32 |
| `Marshal.OffsetOf(type, "position")` | 位置字段离记录起点的字节数 | 0 |
| `Marshal.OffsetOf(type, "velocity")` | 速度字段离记录起点的字节数 | 16 |
| `stride` | 计划传给缓冲区构造函数的步长 | 32 |

`OffsetOf` 返回的是 `IntPtr`，本例用 `ToInt32()` 转成小整数便于计算。这里的字段都是可直接复制的浮点向量。换成字符串、托管引用或布尔字段时，不能依靠这两次测量推断 GPU 布局。开关可以约定为两侧一致的 32 位整数。

**检查依据来自我们写下的 HLSL 定义。** 代码中的 32、0、16 是这份定义的预期值。C# 没有自动读取着色器的字段。如果改动 HLSL，需要同步更新约定。常量缓冲区的打包规则也不能直接套到这里的结构化缓冲区。

## 4　通过检查之后才提交

```hlsl
#pragma kernel Inspect

struct Item
{
    float4 position;
    float4 velocity;
};

StructuredBuffer<Item> _Items;
RWStructuredBuffer<float4> _Result;
int _Count;

[numthreads(8, 1, 1)]
void Inspect(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)_Count) return;
    Item item = _Items[id.x];
    _Result[id.x] = item.position + item.velocity;
}
```

`valid ? Run(stride) : ...` 只在检查通过时创建缓冲区和调度。两个错误选项不会把不匹配的数据交给 GPU。

| 配置 | 记录 1 的起点 | position 起点 | velocity 起点 | 结果 |
| --- | ---: | ---: | ---: | --- |
| 正确 | 32 | 32 | 48 | 调度两条记录 |
| 步长 28 | 28 | 28 | 44 | 每条要放 32 字节，下一条却提前 4 字节开始 |
| 字段对调 | 32 | 48 | 32 | 长度正确，字段地址相反 |

正确时，记录 1 的输入是 `(30, 40, 0, 1)` 和 `(-3, 4, 0, 0)`。两项相加得 `(27, 44, 0, 1)`。输出缓冲区只存一条 `float4` 作为每项结果，因此步长是 16。

有个容易漏掉的细节。两个向量相加满足交换律，单看和可能发现不了字段互换。要独立验证两个字段，可在副本里把最后一行改成 `_Result[id.x] = item.position;`，两条记录应显示 (10, 20) 和 (30, 40)。再单独输出 velocity，最后恢复加法。整个实验都用 **正确** 布局。

## 5　怎样定位错位

- 记录 0 看起来正确、记录 1 开始错位，先查步长。下标 0 乘任意步长都是 0。
- 每条记录的字段都读反，先查字段顺序、类型和偏移。字段名相同不会自动重排字节。
- 修改了结构体却仍显示旧结果，先看是否“已拦截”。不要为观察错误结果而绕过检查。
- 不同图形后端上混合宽度的字段可能产生布局差异。优先用含义明确的 `float4` 等类型组织记录，并在目标设备上验证。

## 从空场景复现

1. 停止播放，新建场景并保留一台标签为 **MainCamera** 的相机。要与截图一致，可以用纯色背景 `#101929`。
2. 在空物体上挂 `LayoutLab.cs`，将同目录的 `LayoutLab.compute` 拖到 **Shader** 字段。
3. 保留工程的 `Common/` 目录。基类 [BufferLesson](../../Assets/ComputeShaderTutorial/Common/BufferLesson.cs) 在启用时创建[界面](../../Assets/ComputeShaderTutorial/Common/LessonView.cs)并调用本章的 `Setup()`，停用时调用 `ReleaseResources()`。无需手动添加 Canvas。
4. 另存练习场景，按 Play 对照首图。做代码实验时先复制着色器并重新绑定。若修改 C#，把脚本副本和类改为同一个新名字，在练习场景里替换原组件。

## 自测与下一章

1. 按正确布局，下标 3 的 velocity.z 从第几个字节开始？至少需要几条记录才能实际读取它？
2. 为何仅检查 size 和 stride 相等不能发现字段对调？怎样改运算让它对顺序敏感？
3. 如果在末尾再加一段 float4 color，计算新步长和下标 1 的 color 起点。哪些位置需要同步修改？

[对照参考答案](../Exercises/11.md) · [Marshal.OffsetOf](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.marshal.offsetof?view=net-8.0) · [Unity 结构化缓冲区布局建议](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/GraphicsBuffer.Target.Structured.html)

**本章小结**　先对齐字段与步长，再谈每个元素的数值。下一章在步长固定的前提下改变元素数量，观察哪些操作真的需要重新分配。

## 验证记录

用 Unity 2022.3.62f3、URP 14.0.12 在临时工程副本中进入编辑器播放模式，环境为 Windows、Direct3D 11、RTX 3060。对两个下标分别选择三种候选布局。正确时核对 (11, 22) 和 (27, 44)，另四种情况均在调度前被拦截。

测试脚本触发 Unity 按钮事件，检查组件停用和重新启用，使用相机离屏渲染 1440 × 810 和 540 × 960 两种布局。截图来自本次运行。另用 DXC 检查过“分别输出位置和速度”的着色器改法。播放验证覆盖随章原版场景，未覆盖练习改动、独立播放器、移动设备或其他图形 API。

[上一章](10-只读与可写缓冲区.md) · [教程首页](../../README.md) · [下一章 · GPU 资源生命周期](12-GPU资源生命周期.md)
