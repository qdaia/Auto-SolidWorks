namespace CadModeling.Core;

public sealed record DrawingExportRequest(string InputPath, string NativePath, string PdfPath, string? TemplatePath = null, DrawingLayoutOptions? Layout = null, EngineeringSheet? Sheet = null)
{
    // An explicit layout retains the earlier, paginated reference export.
    public DrawingLayoutPlan Plan()
    {
        if(Layout != null && Sheet != null) throw new ArgumentException("工程图 sheet 与参考参数表 layout 不能同时指定。");
        if(Layout != null) return DrawingLayoutPlanner.Create(Layout);
        var options=Sheet??new();
        options.Validate();
        return DrawingLayoutPlanner.Create(options.Paper=="A0" ? new() { SheetWidthMm=1189,SheetHeightMm=841 } : null);
    }
}

public sealed record EngineeringSheet
{
    public string Paper { get; init; } = "A3";
    public Dictionary<string,string> TitleBlock { get; init; } = [];
    public string[] TechnicalRequirements { get; init; } = [];
    public string[] TechnicalParameters { get; init; } = [];
    public string[] HideInOrthographic { get; init; } = [];
    public bool Balloons { get; init; } = true;
    public bool IncludeBom { get; init; } = true;
    public string? BomTemplatePath { get; init; }
    public bool OverallDimensions { get; init; } = true;

    public void Validate()
    {
        if(Paper is not ("A0" or "A3")) throw new ArgumentException("工程图幅面请选择 A0 或 A3。");
        static bool Bad(string s) => string.IsNullOrWhiteSpace(s) || s.Any(char.IsControl) || s.Contains('$') || s.Contains('<');
        if(TitleBlock==null || TitleBlock.Any(kv=>Bad(kv.Key)||Bad(kv.Value)||kv.Value.Length>60))
            throw new ArgumentException("标题栏需要简短、非空的单行文字。");
        if(TechnicalRequirements==null || TechnicalParameters==null ||
            TechnicalRequirements.Concat(TechnicalParameters).Any(s=>Bad(s)||s.Length>120))
            throw new ArgumentException("技术参数和要求须为单行纯文本。");
        if(HideInOrthographic==null||HideInOrthographic.Any(Bad))
            throw new ArgumentException("隐藏组件列表须填写顶层实例名或文件名。");
        if(BomTemplatePath!=null && (!IncludeBom || !Path.IsPathFullyQualified(BomTemplatePath) ||
            !BomTemplatePath.EndsWith(".sldbomtbt",StringComparison.OrdinalIgnoreCase) || !File.Exists(BomTemplatePath)))
            throw new ArgumentException("请提供有效的 SolidWorks 明细表模板绝对路径。");
    }
}
public static class DrawingExportValidation
{
    public static DrawingExportRequest ForAssembly(string nativePath, EngineeringSheet? sheet = null) =>
        new(nativePath,Path.ChangeExtension(nativePath,".SLDDRW"),Path.ChangeExtension(nativePath,".pdf"),Sheet:sheet);

    public static void ValidateOutputs(DrawingExportRequest request)
    {
        request.Plan();
        foreach(var path in new[]{request.InputPath,request.NativePath,request.PdfPath})
            if(!Path.IsPathFullyQualified(path)) throw new ArgumentException("路径必须是绝对路径。");
        if(!Path.GetExtension(request.NativePath).Equals(".slddrw",StringComparison.OrdinalIgnoreCase)||
           !Path.GetExtension(request.PdfPath).Equals(".pdf",StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("输出必须使用 .SLDDRW 和 .PDF 扩展名。");
        foreach(var path in new[]{request.NativePath,request.PdfPath})
            if(File.Exists(path)||Directory.Exists(path)) throw new IOException($"绘制导出不会覆盖现有的输出：{path}");
    }
}
public sealed record ExportedDrawingView(string Name, string Orientation, double Scale, IReadOnlyList<double> OutlineMeters);
public sealed record DrawingViewDimension(string ViewName,ModelDimension Dimension);
public sealed record DrawingExportResult(bool Success, string Message)
{
    public string? SheetFormat { get; init; }
    public Dictionary<string,string>? TitleBlock { get; init; }
    public int Balloons { get; init; }
    public int BomRows { get; init; }
    public string[] Notes { get; init; } = [];
    public string[] Warnings { get; init; } = [];
    public string? RequestId { get; init; }
    public bool OutcomeUnknown { get; init; }
    public string? NativePath { get; init; }
    public string? PdfPath { get; init; }
    public string? SourceSha256 { get; init; }
    public string DrawingOrigin { get; init; } = "generated_from_reference_model";
    public string Projection { get; init; } = "FirstAngle";
    public IReadOnlyList<ExportedDrawingView> Views { get; init; } = [];
    public IReadOnlyList<string> ImportedDimensionNames { get; init; } = [];
    public IReadOnlyList<DrawingViewDimension> ViewDimensions { get; init; } = [];
    public bool DimensionsReopened { get; init; }
    public IReadOnlyList<ModelDimension> SourceDimensions { get; init; } = [];
    public IReadOnlyList<string> UnplacedDimensionNames { get; init; } = [];
    public bool CompleteManufacturingDefinition { get; init; }
    public bool Reopened { get; init; }
    public IReadOnlyList<string> Sheets { get; init; } = [];
    public int ScheduleEntryCount { get; init; }
    public bool ScheduleReopened { get; init; }
}
