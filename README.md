# Auto SolidWorks

**版本 1222 · 2026-12-22 · Windows x64 · Codex / MCP**

把工程图与尺寸描述转成本机 SolidWorks 参数化模型。默认按 **识图 → 尺寸绑定 → 编译 → 建模** 四步执行，保存原生文件。

**简体中文** | [English](README.en.md)

[下载 Windows 统一包](docs/download.zh-CN.md) · [更新说明与验证范围](docs/release-1222.zh-CN.md) · [GitHub Release](https://github.com/qdaia/Auto-SolidWorks/releases/tag/v1222)

Auto SolidWorks 1222 提供 9 个工具，新增 [SolidWorks 原生工程图与 PDF 导出](plugins/auto-solidworks/skills/auto-solidworks/references/reference-drawing-export.md)。统一 Windows 包沿用 2018–2026 的 11 个执行器构建。各年度的验证范围见[发布说明](docs/release-1222.zh-CN.md)。

## 三耳支座建模示例

**建模速度｜5 分钟内完成三耳支座(从识别到建模)**

下图展示原案例的三个建模阶段。沿用原案例的尺寸草案，在 SolidWorks 2025 SP0 中复建了主筒、三处耳板和中心通孔。

| ① 主筒与分层开口 | ② 三个耳板与耳孔 | ③ Ø20 中心通孔 |
| :---: | :---: | :---: |
| ![主筒和分层开口](docs/examples/three-lug-bracket/01-hub.png) | ![三个方向的耳板和耳孔](docs/examples/three-lug-bracket/02-lugs.png) | ![切出中心通孔的三耳支座](docs/examples/three-lug-bracket/03-bore.png) |

[查看建模步骤与尺寸](docs/examples/three-lug-bracket/README.md)

## 原生工程图

> 将已保存的三耳支座导出为 A3 工程图，图号 EX-03。保留三视图和整体轴测图，填写技术要求和标题栏，保存 SLDDRW 和 PDF。

![三耳支座 A3 原生工程图](docs/examples/three-lug-bracket/04-drawing-a3.png)

整机总图可选 A0。装配图支持顶层明细表、可见组件序号和按视图隐藏外罩。出图使用本机 GB 模板，自动尺寸只覆盖可关联的部分几何，制造前需补齐并核对尺寸和公差。

## 从输入到交付

提供工程图片、PDF 或明确尺寸，插件将输入整理为可检查的建模计划，再通过本机 SolidWorks 执行。你可以继续修改驱动尺寸，检查几何与装配关系，并保存可编辑的原生文件。

| 工作内容 | 提供的能力与输出 |
| --- | --- |
| 参数化零件 | 草图与约束、拉伸、旋转、孔、圆角倒角、扫描、放样、阵列、多实体、钣金和焊件；SLDPRT / STEP / STL |
| 设计参数 | 全局变量、尺寸方程、配置表达式、单位检查、特征抑制及保存后的读回 |
| 既有模型 | 副本修改、持久引用、局部及整件几何检查、限定范围的拓扑历史与修复回执 |
| 装配体 | 组件、配合、干涉检查、限定空间树机构自由度检查；SLDASM |
| 执行管理 | 请求状态与结果查询，执行器保留超时、租约和恢复检查 |

## 测试案例

### 拱形支座：建模过程

根据三视图与尺寸创建拱形底座、立板、圆柱凸台、通孔、半圆槽和 R3 圆角。

<p>
<a href="docs/examples/arch-support/modeling-process.gif"><img src="docs/examples/arch-support/modeling-process.gif" width="800" alt="拱形支座的 SolidWorks 原生建模过程"></a>
</p>

### 空心轴

下图为历史示例。

<picture><img src="docs/examples/hollow-shaft/model-preview.png" width="480" alt="空心轴等轴视图"></picture>

<picture><source srcset="docs/examples/hollow-shaft/drawing-preview.svg" type="image/svg+xml"><img src="docs/examples/hollow-shaft/drawing-preview.png" width="1200" alt="空心轴工程图 PDF 矢量预览"></picture>

工程图 PDF：`docs/examples/hollow-shaft/drawing.pdf`

## 快速开始

1. 准备 Windows x64、已激活的本机 SolidWorks、[.NET 9 Windows Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/9.0)，以及支持插件的 Codex。
2. 下载并解压 [1222 Windows 安装包](https://github.com/qdaia/Auto-SolidWorks/releases/download/v1222/auto-solidworks-1222-windows-x64.zip)，在解压目录运行：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```

3. 打开新的 Codex 聊天，启用 **Auto SolidWorks**，给出尺寸或工程图：

   > 创建一个 80 × 50 × 10 mm 的矩形安装板，中心有直径 10 mm 的通孔，四角做 R2 圆角，保存 SLDPRT 和 STEP。

安装器优先使用 Codex 桌面版自带 CLI，并从本机 SolidWorks 安装目录准备 Interop。详细步骤及自定义目录见[中文下载与安装说明](docs/download.zh-CN.md)。

## 本地运行与能力查询

CAD 执行、原生文件和几何检查在本机完成。SolidWorks 由使用者安装并授权。图片和 PDF 由模型判读。PDF 栅格化依赖可按需配置。

<!-- AUTO-SOLIDWORKS-CONTRACT:BEGIN -->
本地版本：`1222`；修订：`source-four-stage-2`。默认识图、尺寸绑定、编译、建模四步；保留真实参数/单位/源图端点检查和建模保存，详见[能力清单](plugins/auto-solidworks/skills/auto-solidworks/references/capability-manifest.json)。
<!-- Capability manifest SHA256: 0996e56759e5911ede4dce36611971951d165b7bf02ec79b91a07768b14c07b5 -->
<!-- AUTO-SOLIDWORKS-CONTRACT:END -->

[基础示例](plugins/auto-solidworks/skills/auto-solidworks/basic-examples.md)

## 开发与反馈

[源码构建与测试](docs/development.md) · [架构说明](docs/architecture.md) · [第三方声明](THIRD_PARTY_NOTICES.md) · [提交问题](https://github.com/qdaia/Auto-SolidWorks/issues)

项目使用 MIT 许可证，见 [LICENSE](LICENSE)。SolidWorks 及其他第三方组件遵循各自的授权与许可。
