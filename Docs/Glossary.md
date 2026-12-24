# 术语表

[教程首页](../README.md) · [第 01 章](01-Basics/01-初识ComputeShader.md) · [第 02 章](01-Basics/02-ComputeShader的语法结构.md)

## 第 01 章　初识 Compute Shader

按第一次看懂示例的顺序查阅。括号中的代码名能在本章源码中搜索到。

| 术语 | 在本章中做什么 |
| --- | --- |
| CPU | 执行 C#，准备资源和参数，提交计算任务。 |
| GPU | 让许多线程执行同一个入口函数，各自写一个像素。 |
| Compute Shader · 计算着色器 | 在 GPU 上运行的计算程序。在 Unity 中，源文件扩展名为 `.compute`。 |
| HLSL | 本教程用来写 GPU 程序的语言。 |
| Kernel · 内核 | C# 可以指定并调度的 GPU 函数入口。本章入口名为 `Fill`。 |
| RenderTexture · 渲染纹理 | Unity 管理的纹理资源。本章用它保存 GPU 计算出的颜色。 |
| RWTexture2D | HLSL 中可按二维坐标读取和写入纹理的声明类型。本章只写入。 |
| 绑定 | 将某个实际资源交给着色器中具名的参数。这里把 `Output` 交给 `_Result`。 |
| Thread · 线程 | 本次计算中的一个逻辑执行实例。执行时有自己的坐标。 |
| Thread Group · 线程组 | 一组线程，本章用 `numthreads(8, 8, 1)` 指定每组 64 个线程。 |
| Dispatch · 调度 | C# 提交一次计算工作，参数指定各方向的线程组数量。 |
| SV_DispatchThreadID | GPU 提供的本次调度内的全局线程坐标，本章取其 `xy` 作为像素地址。 |
| RGBA | 红、绿、蓝、Alpha 四个分量。第一章令 Alpha 为 1，表示完全不透明。 |

## 第 02 章　Compute Shader 的语法结构

| 术语 | 在本章中做什么 |
| --- | --- |
| 标量 · Scalar | 一个数。例如 `int _Channel` 保存模式编号，`_Color.g` 是一个浮点数。 |
| 向量 · Vector | 多个相同类型的分量组合成的值。例如 `float4` 存四个浮点数，`uint3` 存三个无符号整数。 |
| 分量 · Component | 向量中的一个位置。`.g` 和 `.y` 都读第二个位置。 |
| 分量重排 · Swizzle | 选择、重复或交换分量。例如 `.ggg` 重复读绿色分量，`.bgra` 交换红蓝并保留 Alpha。 |
| Alpha | 本章预览用它表示不透明度。原色模式保留输入 Alpha，单通道模式将输出 Alpha 设为 1。 |
| 系统语义 · System-value semantic | 描述由系统提供的值。例如 `SV_DispatchThreadID` 为入口参数提供当前线程的全局坐标。 |
| 局部变量 | 函数内声明的临时值。每个线程先计算自己的 `pixel`，再把它写入 `_Result`。 |
