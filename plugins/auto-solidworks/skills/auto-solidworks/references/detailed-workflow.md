# 完整工作流与专题说明

当前任务同时遵循 [集中澄清与必要审核](batch-clarification-workflow.md)：先完成首次全图核对，当前已知阻塞问题去重集中询问；仅为新增反证或新缺失项补问。两次内部汇总保留全部来源绑定、保存重开与原生有效性门禁，不增加用户计划审批。

对于新的工程图建模，先读 [独立识图与建模的默认流程](integrated-fast-workflow.md)。在来源解释、覆盖、保存重开和原生有效性要求完整保留的前提下，优先使用待审工作清单、`candidate_ids` 批量评审、存储输入与增量修改；在首次原生执行前核对方向和所有圆角范围。识图的主体仍是当前代理对原图的独立视觉分析。

## 默认中文输出

除非用户明确要求其他语言，所有面向用户的新增文本均使用简体中文：回复、模型名称、设计树特征和辅助草图／基准面名称、装配零部件和配合名称、工程图页名和视图名、标题、注释、参数表、验证结果与错误说明。

生成 typed draft 时，`name` 使用中文机械术语（例如“安装板”“定位孔”“外边圆角”“边界曲面”）。模型和操作的 `name` 可省略以使用编译器中文默认名；装配零部件的 `name` 可省略以使用“零部件_序号”。操作 `id`、`depends_on`、枚举、字段、错误码、原生参数路径和 STEP/STL/PDF 等格式标识属于接口标识，保持原值。用户明确提供的名称、文件路径、型号、螺纹规格以及从输入文件读取的原文按原样保留；不得翻译后再用于特征选择或尺寸编辑。

导出工程图默认采用中文页名、中文标准视图名称、中文标题／参数表说明及中文字体。源模型中已有英文参数路径保留在结构化返回值中，图面使用中文显示标签；不得为了改显示文字而修改源模型。旧模型和已导出的文件不会被升级安装自动改写，重新生成或重新导出时应用中文默认值。



Complete the user's modeling request through the bundled MCP tools. Keep the plan and tool details internal; normally return only the final model, requested exports and a brief creation status.

## coding-tools bridge prerequisite

If coding-tools is also selected or requested, or this skill is active but the Auto SolidWorks `cad_*` tools are not directly exposed in the current tool list, first read [coding-tools → Auto SolidWorks bridge](../../coding-tools-auto-solidworks-bridge/SKILL.md) and use it to establish the MCP connection. Do not declare the local plugin unavailable before checking that bridge path. The bridge is connection-only; after the MCP tools are reachable, continue with this skill.

## 来源解释与验收加固（26.10.12 本地候选）

图纸新建任务必须先读 [报告问题修复合同](report-issue-hardening.md)。设置 `drawing_context.require_interpretation_review=true`，先记录关键特征的解释假设、各原图视图的定位观察、备选解释的反证和尺寸基准，再编排操作与数值检查。已选解释存在反证时必须重推，不能以显示或颜色歧义继续执行。来源视觉复核不能用同一解释生成的模型、预期、库存自洽代替。

实际编译前检查方向轨迹、引用范围、非等距倒角面次序和零厚度风险。任何尺寸偏差保留 `nominal_value`、执行 `value`、`deviation_reason`、`deviation_authorization` 和推导；现有授权继续有效，未经授权不改变源尺寸。读取实际原生尺寸名称，不叠加自动圆径与手工半径/直径约束。

锥面截断或相交的孔只能选明确的 `TrimmedAxisAndDiameter` 解析轴线/孔径/数量合同，并补独立孔底与孔壁点/法向/面积或连接性检查；它不证明完整孔壁。整件验收另需完整模型库存。预览写出不代表未裁边，最终逐页核对完整 PDF/视图；裁切、来源歧义和未验证范围继续保留。回执保存失败或 outcome_unknown 时按 request_id 恢复，不能重放修改。

## Modeling flow

1. Read `cad_get_capabilities` to see the executable geometry operations.
2. For an image or PDF, call `cad_read_drawing` and inspect its source/page images and observations. Read [drawing omission review](drawing-omission-review.md). Retain the returned immutable `omission_inventory_path` and hash, inspect the raw overview and every nonblank detail, and account for annotations, geometry and residual ink through `cad_review_drawing_coverage`. Interpret geometry from the actual source; candidate detection never establishes complete understanding. A text-only request skips this step.
3. Read [typed geometry](modeling-operations.md). For drawing-based modeling, also read [source requirements and recovery](source-requirements-and-recovery.md): retain the source feature inventory, bind critical dimensions and declare independent measured checks. Include `drawing_context.omission_review`, resolved candidate explanations, crop findings and cross-view checks. Query remaining gaps before compiling. For large or repeatedly revised drawing contexts, read [local input reuse](input-reuse.md). Save the complete `drawing_context` once with `cad_store_model_input(kind="drawing_context", input=...)`; use its `input_id` as `drawingContextId` for omission review and compilation. Save a geometry/verification draft without embedded `drawing_context` using `kind="draft"`, and compile with `draftId` plus `drawingContextId`. Do not repeat the full inputs for each review or correction. Simple one-shot drafts can keep the existing direct route. Then call `cad_create_model_plan` with a typed `draft` or stored `draftId` and an absolute `nativeOutputPath`. Simple plate/cylinder descriptions can use `text` instead. Supply exactly one of `draft` and `text`. Optional `exportPaths` select STEP/STP/STL outputs.
4. Pass the returned `plan_id` as `planId` to `cad_build_model`. Its default `dryRun=false` builds immediately. Compilation stores the complete plan locally and returns a compact summary; do not read or repeat the complete IR merely to build. There is no approval, run registration, fingerprint authorization or required dry-run step. Use `dryRun=true` only when checking a draft without creating a model is useful. `responseDetail="full"` retains the legacy `plan`/`ir_json` return and `irJson` execution path when actually needed.
5. The builder checks declared `verification` requirements before saving and repeats them on the reopened native file. Read the build receipt and its complete required verification evidence with `cad_read_result`. If it already proves the final file was reopened, rebuilt, passed body validity and all declared checks, reuse that evidence for the same unchanged output. Call `cad_inspect_model` when additional checks are needed, evidence is incomplete, or the file changed; do not repeat identical native inspection solely to retrieve details already in the receipt. Build, read-drawing and inspection tools default to summary results. Keep `artifact_id` and use `cad_read_result` with JSON Pointer sections and pagination for required details (for example `/verification/checks`, `/features`, `/pages/0/observation/observations`); follow `next_offset` until the required evidence is read. Never treat a truncated or incomplete summary as complete acceptance. Inspect requested STEP/STP exports separately with the geometric subset of checks (native parameter names do not survive STEP), and compare bodies, dimensions and volume. Inspect the generated views, then return the final files and a brief status. Successful declared checks do not certify complete drawing equivalence.

Read [compact tools and local plan handles](token-economy.md). Default `compact` tools preserve common part/assembly/drawing/Gordon workflows. Complete typed JSON contracts are available on demand through `cad_get_contract`; server-side validation is unchanged and unknown structured input fields are rejected. Specialized projection/section capture and T17–T19 verification tools remain in the `full` profile (`AUTO_SOLIDWORKS_TOOL_PROFILE=full` at MCP startup). When such tools are required but absent, establish a separate full-profile MCP session through the existing coding-tools bridge; do not silently omit the required verification. Capabilities include historical evidence boundaries; read the relevant full capability section when needed.

For multi-view parts with repeated holes or several feature families, read [drawing-to-model execution notes](drawing-modeling-playbook.md). It covers bounded image inspection, coordinate/feature tables, saved base/detail stages, explicit thread representation, targeted recovery and final read-back. Keep full source inventories and intermediate plans internal; avoid repeating unchanged work after one feature fails.

For intentional half/intersecting holes, stepped bores, countersinks or drill tips, read [local geometry verification](local-geometry-verification.md). Declare source-derived trimmed-surface samples with outward normals and diameter/cone angle; add boundary-clearance samples where a wall must be absent. These are finite local checks, not whole-feature or thread certification. Retain complete-cylinder checks wherever the source requires a full wall; never weaken a failed expectation to obtain a pass.

For assemblies, read [drawing and assembly workflows](drawing-and-assembly.md), inspect/create component files, then call `cad_build_assembly`. Return the saved assembly and requested exports. When `export_drawing` is enabled, check the nested `drawing` result and inspect the PDF; drawing failure makes the overall build unsuccessful while retaining the saved assembly. For existing models, use `cad_inspect_model` before referring to dimensions/features; `source_model_path` edits a separate part copy. For weldments, `cad_list_weldment_profiles` finds local SLDLFP files and inspection reads their configurations.

For engineering drawings from a saved part or assembly, use `cad_export_drawing`. See [native drawing export](reference-drawing-export.md) for sheet settings, warnings and readback. Inspect each exported PDF before delivery.

`cad_executor_health` is for diagnosing a connection problem; it may start SolidWorks. It is not a prerequisite for every build.

## Dimensions and geometry

阅读 [建模可靠性修复](engineering-reliability.md)：`SetDimension` 按原生类型处理数量、长度和角度；不要给阵列数量标 mm。每个最终零件都强制重开与实体故障检查，不能用空 `verification` 跳过。普通板／圆柱模板要求驱动尺寸和完全定义草图。攻丝孔用 `thread_depth_mm` 独立声明牙深。装配默认拒绝未允许干涉；有意过盈必须列准确组件 ID 和体积上限；用户要求装配完全约束时设 `require_fully_constrained_components:true`。

For new complex part chains, read [complex modeling controls and evidence](complex-modeling.md): native centerline lofts, guide influence, retained tangent lengths, reliable trim interior points and trim-to-thicken body membership. Only five new complex fixtures were run in this revision. The new spatial Boundary trial failed; SurfaceLoft complex controls fail validation rather than becoming unverified geometry.

For complex open curve-network patches, read [local Gordon surfaces](gordon-surface.md) and use `cad_build_gordon_surface` when neutral STEP geometry is suitable. This path actually reuses pinned CurvesWB/TiGL locally through FreeCAD/OCC; it does not launch SolidWorks. Native SolidWorks feature history still uses the typed surface workflow below. Keep Gordon output/STEP acceptance separate from native SLDPRT or G1/G2 acceptance.

For advanced part modeling, read [advanced controls and current native evidence](advanced-modeling.md). Selected variable fillet, body pattern, spatial curve/helix, sweep, loft, edge Fill and seam fixtures were run natively in this version. Curvature Fill requests failed retained-control acceptance and must not be delivered as G2. Existing Boundary evidence remains separate. When the user prohibits SolidWorks, use compile/dry-run only; that restriction takes precedence over native workflows.

- Omitted units default to mm. Text normalizes explicit mm/cm/m/in and Chinese aliases; a trailing tuple unit qualifies the tuple. Typed draft fields remain mm. Unconsumed text requirements fail; plain extrusion all-edge fillets require an explicit radius, while ambiguous or richer selections need typed drafts.
- Model inspection returns unique native parameters with `system_value`, `parameter_type`, `unit` and converted `value`. Use the returned unit: angular parameters are Degree, pattern counts are Unitless, and lengths are Millimeter. Never multiply every parameter by 1000.
- For an unlabeled, conflict-free three-view layout, use first-angle: upper-left front, lower-left top, upper-right left. Explicit source labels, symbols or the user's directions take precedence.
- Use the supplied dimensions and explain derived coordinates internally. Ask only for a missing or conflicting critical value that prevents modeling. Do not ask for approval of already supplied dimensions or a complete plan.
- You are the primary visual interpreter: inspect the actual drawing and reason about geometry, view relationships and dimension attachment. Local OCR is disabled. The connected AI reads source images and binds dimensions. Optional `viewHints` locate AI-interpreted views; legacy OCR fields do not enable recognition.
- For drawings, supply `drawing_context` with `features`, critical parameter bindings, `omission_review` and source-linked `verification`. Keep `require_complete_bindings=true`; do not disable coverage, invent an ingestion inventory, bulk-label unread candidates as noise, or remove a failed expectation to make a build pass. Only record a crop as Reviewed after actually inspecting it. Text-only modeling may omit the drawing context. New unitless counts use `Unitless`; omitted length units remain mm. Critical values must be stated or geometrically derived, never guessed.
- For a repeated hole callout, bind its count to `feature.hole_center_count` (computed from the executed hole-center list) and the independent cylinder check's `expected_count`. A decorative `feature.count` is not a hole-count binding. Historical candidate corrections retain the original evidence and actual source reading; new raster tasks use AI image interpretation without OCR. Candidate accounting is not full-drawing, topology or GD&T certification.
- When adding sketch constraints, use native driving dimensions for sizes that must remain fixed. Initial primitive coordinates can move during constraint solving.
- Build from typed geometry. Preserve arcs, holes, topology, through/blind intent and feature positions. Distinguish effective thread depth, cylindrical drill depth and drill-point geometry. Record nominal thread representation explicitly; a failed cosmetic thread is not a created annotation. If an operation is unsupported, explain the missing capability instead of silently substituting a different part.
- Fix invalid dimensions, open contours or broken feature references and recompile the affected draft. For stored inputs, use `cad_store_model_input(baseInputId=..., edits=[...])` with targeted changes; update the geometry, source dimension binding and independent verification together. Keep the returned new immutable input handle; the old one remains preserved. The runtime checks these as part of creating valid geometry.

## Outputs

Use the user's requested output directory. Otherwise choose a new descriptive directory under `Documents/AutoSolidWorks/Models`, with a timestamp when needed. Use absolute file paths. `overwriteAllowed` defaults to false; ordinary modeling creates a new file and leaves existing models intact.

Set `recovery.directory` to the task working directory. Multifeature builds automatically checkpoint the first supported solid-producing operation; use `after_operation_ids` to choose additional stable boundaries after major geometry. When a feature fails, preserve the returned `recovery` data. Recompile the full corrected draft with `recovery.resume_manifest_path` to reuse its unchanged prefix; only the remaining suffix executes. If source requirements or prefix operations change, use an earlier compatible checkpoint or rebuild. Do not repeat an identical failed plan, weaken expectations, or keep retrying an unresolved reference. Do not deliver a copied source, checkpoint or failed output. Use a unique native filename when another document with that filename is open. The runtime hides construction geometry in previews without suppressing it and saves an isometric opening view.

Checkpoint hash readback permits native write-capable file handles while retaining before/after identity guards. Each checkpoint attempt saves `readback.json` with before/after geometry, including rejected attempts. Only a successfully verified `checkpoint.json` is reusable; a saved SLDPRT alone is insufficient. A boolean-intersection fixture currently shows small numerical mass-property drift and fails the unchanged strict gate; choose a later verified checkpoint rather than raising tolerance.

Recompilation creates a fresh plan request ID. Native prefix identity ignores that request ID and output paths while retaining source identity, executed operations and parameters. The installed mouse fixture verified corrected-suffix recovery from its R4 checkpoint. A changed prefix or source revision still invalidates reuse.

Sphere inspection supports source-bound radius/center checks and finite trimmed-face probes, including inward normals on spherical recesses. Use the actual native sphere parameters, not just points that resemble a sphere. See [local geometry verification](local-geometry-verification.md).

This edition uses typed drafts and local plan handles by default, with returned IR as an explicit compatibility option. Older run-id/plan-fingerprint authorization requests belong to the preserved development source, not this tool interface.

See [native features](native-features.md) for parameters and selection marks. Helix paths and solid helical sweeps are available; automatic standards-compliant threads, runouts and general GD&T interpretation are outside this version. Native drawing export supports configurable paper geometry and first/third-angle standard views, with paginated source parameters and saved schedule readback. A parameter schedule is not a complete manufacturing definition. [Whole-model inventory and execution deadlines](root-hardening.md) supplement finite local probes and require independent source expectations. On deadline/outcome_unknown, retain the request ID, query `cad_execution_status`, and do not replay a mutation while pending. Existing geometric variants still need valid profiles and intersections; an API family does not imply every SolidWorks option is exposed.
