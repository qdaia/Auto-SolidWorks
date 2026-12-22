# Reference drawing export

<!-- AUTO-SOLIDWORKS-CONTRACT:BEGIN -->
Local version: `1222`; revision: `source-four-stage-2`. Four default stages: recognition, dimension binding, compile, model. Retains real parameter/unit/source endpoint checks and native save. Removes mandatory review ledgers, material probes, previews and separate delivery review. Explicit legacy revisions retain their original rules. No full drawing/BREP/GDT equivalence claim. See [capability manifest](capability-manifest.json).
<!-- Capability manifest SHA256: 0996e56759e5911ede4dce36611971951d165b7bf02ec79b91a07768b14c07b5 -->
<!-- AUTO-SOLIDWORKS-CONTRACT:END -->

## 原生工程图

读取已保存的 SLDPRT 或 SLDASM，使用本机 SolidWorks 创建原生关联视图，保存 SLDDRW，再由 SolidWorks 输出同页 PDF。输入、输出均使用不同的绝对路径，已有输出不会被覆盖。若源模型有未保存修改，请先处理源模型。装配的活动组件须能完整解析。

调用 `cad_export_drawing` 时，示例中的路径和技术文字应换成实际项目内容。

```json
{
  "inputPath": "D:/CAD/组件.SLDASM",
  "nativePath": "D:/CAD/图纸/组件.SLDDRW",
  "pdfPath": "D:/CAD/图纸/组件.pdf",
  "sheet": {
    "paper": "A3",
    "title_block": {"名称":"传动组件","代号":"EX-02","材料":"部件装配"},
    "technical_requirements": ["按零件明细表核对零件名称及数量。","装配后复核轴向定位。"],
    "include_bom": true,
    "balloons": true,
    "overall_dimensions": true
  }
}
```

- 默认使用 A3 横向第一角投影。整机选 `paper` 为 `A0`。本机需要匹配的 GB 图框模板 gb_a3.drwdot 或 gb_a0.drwdot。也可用顶层 `templatePath` 指定同幅面、同字段的模板。三视图共用图纸比例，整体轴测图单独适配并标明比例。
- 标题栏使用图框中的中文字段，包括名称、代号、材料、质量、版本、设计、设计日期、校核、审核、批准、共X张、第X张等。未填写的属性保留模板链接，优先读模型。名称默认来自文件名。可分别指定 `technical_parameters` 与 `technical_requirements` 字符串数组，每项一行，系统自动编号。缺少技术要求时仅给出一般复核提示。
- 装配默认插入关联的顶层材料明细表，按主视图可见组件添加序号。可用 `bom_template_path` 指定本机四列表格模板。设 `include_bom` 为 false 可省去表和序号。仅需省去序号时设 `balloons` 为 false。用 `hide_in_orthographic` 数组指定正投影要隐藏的顶层组件完整文件名或实例名。按文件名匹配所有同名实例。轴测图保持源装配可见状态。
- `cad_build_assembly` 默认只出装配。启用 `export_drawing` 后用 `drawing_sheet` 传同样的字段。需要分图时按每个模型分别生成独立文件，核对总页数和图号。
- 工程图使用可附着的原生几何尺寸。请查看 `warnings` 及实际 PDF，不保证标全孔、尺寸、公差、剖视图或所有隐藏件序号。要交付可制造图还需逐项复核。源模型哈希、视图、图框文字、技术文字、明细及已标尺寸经重开检查。
- 如明确需要原有的分页参考参数表，传顶层 `layout` 对象并省略 `sheet`。仅此模式使用旧的模型尺寸导入与参数表流程。可用 `cad_get_contract` 查询 `drawing_layout`。
