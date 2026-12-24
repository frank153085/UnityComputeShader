# Unity Compute Shader 从入门到进阶

第一次学 Compute Shader，先试着回答一个问题。**点击一次按钮后，谁给一张 512 × 512 纹理上的每个像素换了颜色？**

[从第 01 章开始](Docs/01-Basics/01-初识ComputeShader.md) · [第 02 章 · 观察 RGBA 通道](Docs/01-Basics/02-ComputeShader的语法结构.md) · [54 章学习计划与编写进度](Docs/StudyPlan.md) · [术语表](Docs/Glossary.md) · [学习资料与项目](Docs/References.md)

## 先运行，再读源码

1. 用 Unity **2022.3.62f3** 打开本工程，等待脚本编译完成。工程使用 **URP 14.0.12**。
2. 打开 **Tools → Compute Shader Tutorial**，在第 01 章点击 **打开场景**。也可以在 Project 窗口搜索 `Chapter01 t:Scene` 并双击。
3. 按 **Play**，切到 **Game**。先看到青绿色方块和「已提交 1 次」，再点一次「珊瑚」，观察方块和数字。
4. 回到[第一章](Docs/01-Basics/01-初识ComputeShader.md)，跟着一次点击读完 C# 和 HLSL。初次学习不需要安装额外插件。

## 可运行章节

| 章节 | 动手做什么 | 场景 | 核心源码 |
| --- | --- | --- | --- |
| [01　初识 Compute Shader](Docs/01-Basics/01-初识ComputeShader.md) | 让 GPU 给纹理填色，观察提交次数 | [Chapter01.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter01/Chapter01.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter01/FirstCompute.compute) |
| [02　Compute Shader 的语法结构](Docs/01-Basics/02-ComputeShader的语法结构.md) | 调整 Alpha、切换 RGBA 通道，预测写入的四个数 | [Chapter02.unity](Assets/ComputeShaderTutorial/01-Basics/Chapter02/Chapter02.unity) | [C#](Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.cs) · [HLSL](Assets/ComputeShaderTutorial/01-Basics/Chapter02/ChannelLab.compute) |

计算着色器需要图形设备支持。前两章还用到可随机写入的 `ARGBFloat` 纹理。若运行异常，先看 Game 窗口提示和 Console，再按正文中的排查表定位。

后续章节按[教学计划](Docs/StudyPlan.md)更新。原有 `SampleScene` 与构建场景列表保留，教学场景请从上面的入口单独打开。
