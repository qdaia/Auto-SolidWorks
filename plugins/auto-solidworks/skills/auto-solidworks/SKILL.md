---
name: auto-solidworks
description: 按尺寸或工程图在本机 SolidWorks 创建零件和装配体，保存 SLDPRT、SLDASM，按需导出 STEP、STL，或使用 SolidWorks 原生工程图工具生成带图框的 SLDDRW 和 PDF。
---

# Auto SolidWorks

<!-- AUTO-SOLIDWORKS-CONTRACT:BEGIN -->
Local version: `1222`; revision: `source-four-stage-2`. Four default stages: recognition, dimension binding, compile, model. Retains real parameter/unit/source endpoint checks and native save. Removes mandatory review ledgers, material probes, previews and separate delivery review. Explicit legacy revisions retain their original rules. No full drawing/BREP/GDT equivalence claim. See [capability manifest](references/capability-manifest.json).
<!-- Capability manifest SHA256: 0996e56759e5911ede4dce36611971951d165b7bf02ec79b91a07768b14c07b5 -->
<!-- AUTO-SOLIDWORKS-CONTRACT:END -->

默认使用毫米和度。把新模型保存到独立目录，传绝对路径，避免覆盖现有文件。

- **按尺寸建零件**。轴套、带法兰轴套、居中规则通孔板及四角圆角板见基础示例。简单尺寸可直接传 `cad_create_model_plan(text=..., nativeOutputPath=...)`。有多个特征时提交 `draft`，按需用 `cad_get_contract` 查对应字段。拿到 `plan_id` 后调用 `cad_build_model`。需要 STEP 或 STL 时在编译时传入 `exportPaths`。
- **按图建零件**。用 `cad_read_drawing` 准备原图和局部图。优先用返回的 drawing_hints 定位候选标注和圆形，文字框 bounds_px 依次为左、上、右、下。圆形可能来自符号，不能直接当作孔。查看原图，确定视图、基准和特征，绑定尺寸原文、端点及实际参数。按原图填写 `drawing_context` 和 `draft`。调用 `cad_create_model_plan`，必要时传 `workspaceId`，按诊断修正草案，然后调用 `cad_build_model`。图示缺少必要尺寸时集中向用户确认。
- **装配**。按 `assembly` 合同声明现有零件或子装配体、初始位姿和配合。需要辨认配合面、边或基准时用 `cad_inspect_model`。用 `cad_build_assembly` 保存 SLDASM，检查配合及干涉结果。
- **制作或导出工程图**。已有原生模型时直接调用 `cad_export_drawing`，传入 `inputPath`、`nativePath`、`pdfPath` 三个绝对路径。需要先建模时先保存模型。默认使用本机 GB 模板和原生 PDF 导出，禁止用截图、重画投影或 PDF 叠字代替。默认零件和部件选 A3，整机总图传 `sheet.paper="A0"`。查看 [原生工程图](references/reference-drawing-export.md) 和 `cad_get_contract(contract="engineering_sheet")`。技术要求、主要技术参数和标题栏按用户或图纸提供的信息填写，禁止编造签字、材料、重量、公差或批准日期。需要显示内部结构时，先核对顶层组件文件名，再用 `hide_in_orthographic` 指定要隐藏的外罩，整体轴测保留完整装配。装配时仅在需要出图时设 `export_drawing=true`，并将设置传入 `drawing_sheet`。
- **工程图交付**。核对 `success`、`reopened`、`views`、`view_dimensions`、`warnings`、明细行及序号。逐页查看 PDF，检查主俯侧视图、整体轴测、技术文字、尺寸值与位置、右下标题栏和装配明细。指出未标尺寸和不可见件。未核对完整尺寸链、配合、公差、材料、签审和剖面要求时只作为参考图。
- **查询**。返回 `artifact_id` 时可用 `cad_read_result` 分页读取。后台任务返回 `request_id` 时用 `cad_execution_status` 查询。同一请求仍在执行或结果未知时继续查询原请求。

[建模示例与图纸尺寸绑定](basic-examples.md)
