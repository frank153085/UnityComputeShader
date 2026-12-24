# Unity Compute Shader 从入门到进阶

第一次学 Compute Shader，先试着回答一个问题。**点击一次按钮后，谁给一张 512 × 512 纹理上的每个像素换了颜色？**

[从第 01 章开始](Docs/01-Basics/01-初识ComputeShader.md) · [第一篇实践 · 高斯模糊](Docs/01-Basics/08-高斯模糊图像处理器.md) · [54 章学习计划与编写进度](Docs/StudyPlan.md) · [术语表](Docs/Glossary.md) · [学习资料与项目](Docs/References.md)

## 先运行，再读源码

1. 用 Unity **2022.3.62f3** 打开本工程，等待脚本编译完成。工程使用 **URP 14.0.12**。
2. 打开 **Tools → Compute Shader Tutorial**，在第 01 章点击 **打开场景**。也可以在 Project 窗口搜索 `Chapter01 t:Scene` 并双击。
3. 按 **Play**，切到 **Game**。先看到青绿色方块和「已提交 1 次」，再点一次「珊瑚」，观察方块和数字。
4. 回到[第一章](Docs/01-Basics/01-初识ComputeShader.md)，跟着一次点击读完 C# 和 HLSL。初次学习不需要安装额外插件。

## 可运行章节

第一篇 01–08 章已完成。每章都有独立场景、运行截图、练习和参考答案。切换章节前先停止播放。学完第 02 章后，可以从[第 03 章的最后一列像素](Docs/01-Basics/03-线程与线程组.md)继续。

| 章节 | 动手做什么 | 场景 | 核心源码 |
| --- | --- | --- | --- |
| [01　初识 Compute Shader](Docs/01-Basics/01-初识ComputeShader.md) | 让 GPU 给纹理填色，观察提交次数 | [Chapter01.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter01/Chapter01.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.compute) |
| [02　Compute Shader 的语法结构](Docs/01-Basics/02-ComputeShader的语法结构.md) | 调整 Alpha、切换 RGBA 通道，预测写入的四个数 | [Chapter02.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter02/Chapter02.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.compute) |
| [03　线程、线程组与 Dispatch](Docs/01-Basics/03-线程与线程组.md) | 切换组尺寸，把宽度从 512 改为 513，检查最后一列 | [Chapter03.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter03/Chapter03.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter03/GroupGrid.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter03/GroupGrid.compute) |
| [04　四种线程索引](Docs/01-Basics/04-四种线程索引.md) | 用同一个像素对照全局、组号、组内和展平索引 | [Chapter04.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter04/Chapter04.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter04/ThreadIds.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter04/ThreadIds.compute) |
| [05　C# 参数传递](Docs/01-Basics/05-CSharp参数传递.md) | 拖动圆心和半径，观察参数如何影响圆的轮廓 | [Chapter05.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter05/Chapter05.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter05/CircleLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter05/CircleLab.compute) |
| [06　纹理读取与写入](Docs/01-Basics/06-纹理读取与写入.md) | 从原图读像素，核对灰度、反色和亮度倍率 | [Chapter06.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter06/Chapter06.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter06/TextureLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter06/TextureLab.compute) |
| [07　多 Kernel 与计算流程](Docs/01-Basics/07-多Kernel与计算流程.md) | 交换亮度和反色的顺序，逐步检查中间结果 | [Chapter07.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter07/Chapter07.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter07/PipelineLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter07/PipelineLab.compute) |
| [08　阶段实践 · 图像处理器](Docs/01-Basics/08-高斯模糊图像处理器.md) | 分两次完成高斯模糊，比较复制边缘和补黑 | [Chapter08.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter08/Chapter08.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter08/GaussianLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter08/GaussianLab.compute) |

第一篇要求图形设备支持计算着色器和可随机写入的 `ARGBFloat` 纹理。第 06–08 章还用到 `RGBAFloat` 输入图，由[测试图脚本](Assets/ComputeShaderTutorial/Common/TestPattern.cs)在运行时生成。若运行异常，先看 Game 窗口提示和 Console，再按正文中的排查表定位。

后续章节按[教学计划](Docs/StudyPlan.md)更新。原有 `SampleScene` 与构建场景列表保留，教学场景请从上面的入口单独打开。
