using CadModeling.Core;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

internal sealed partial class SolidWorksComExecutor
{
    private sealed class SheetInfo
    {
        public Dictionary<string,string> Title { get; } = new();
        public List<string> Warnings { get; } = [];
        public List<string> Notes { get; } = [];
        public int BomRows;
        public int Balloons;
        public string[] Bill = [];
    }

    // Plan in millimetres using native outlines. Move the outline centre, not the model origin.
    private static void ComposeSheet(SldWorks app,IModelDoc2 doc,IDrawingDoc drawing,ISheet sheet,
        Dictionary<string,IView> views,EngineeringSheet options,string input,bool assembly,SheetInfo info)
    {
        var large=options.Paper=="A0";
        var withBill=assembly && options.IncludeBom;
        var front=views["Front"]; var top=views["Top"]; var side=views["Left"]; var iso=views["Isometric"];
        if(options.HideInOrthographic.Length>0)
        {
            if(!assembly)throw new IOException("零件视图无法按装配组件隐藏。");
            foreach(var view in new[]{front,top,side})
            {
                if(!drawing.ActivateView(view.GetName2()))throw new IOException("无法激活正投影视图。");
                var children=(view.RootDrawingComponent.GetChildren() as object[]??[]).Cast<IDrawingComponent>().ToList();
                foreach(var target in options.HideInOrthographic)
                {
                    var matches=children.Where(c=>target.Equals(c.Component.Name2,StringComparison.OrdinalIgnoreCase) ||
                        target.Equals(Path.GetFileName(c.Component.GetPathName()),StringComparison.OrdinalIgnoreCase)).ToArray();
                    if(matches.Length==0)throw new IOException("未找到需隐藏的顶层组件 "+target);
                    foreach(var child in matches)
                    {
                        child.Visible=false;
                        if(child.Visible)throw new IOException("无法在正投影隐藏 "+target);
                    }
                }
            }
            drawing.ActivateView("");
            doc.ForceRebuild3(false);
        }
        double left=large?55:44, right=large?847:withBill?288:400;
        double low=large?49:85, high=large?786:272, gap=large?34:16;
        static double[] Box(IView v)=>(double[])v.GetOutline();
        double border=large?33.64:11.88;
        double Size(IView v,int axis)
        {
            var b=Box(v);
            return Math.Max(.001,(b[axis+2]-b[axis])*1000-border)/v.ScaleDecimal;
        }
        var mainWidth=Math.Max(Size(front,0),Size(top,0));
        var mainHeight=Math.Max(Size(front,1),Size(side,1));
        var sideWidth=Size(side,0);
        var topHeight=Size(top,1);
        var width=right-left-gap-2*border;
        var height=high-low-gap-2*border;
        var col=Math.Clamp(width*mainWidth/(mainWidth+sideWidth),width*.32,width*.77);
        var row=Math.Clamp(height*mainHeight/(mainHeight+topHeight),height*.35,height*.68);
        var common=SheetScale(Math.Min(Math.Min(col/mainWidth,(width-col)/sideWidth),
            Math.Min(row/mainHeight,(height-row)/topHeight)));
        var isoScale=SheetScale(Math.Min((width-col+(large?25:7))/Size(iso,0),(height-row+4)/Size(iso,1)));
        if(!sheet.SetScale(common.N,common.D,false,false)) throw new IOException("无法设置工程图比例。");
        void Place(IView v,double x,double y,(double N,double D) ratio)
        {
            v.UseSheetScale=0;
            v.ScaleDecimal=ratio.N/ratio.D;
            var p=(double[])v.Position;
            var b=Box(v);
            v.Position=new[]{p[0]+x/1000-(b[0]+b[2])/2,p[1]+y/1000-(b[1]+b[3])/2};
        }
        var x1=left+(col+border)/2;var x2=right-(width-col+border)/2;
        var y1=high-(row+border)/2;var y2=low+(height-row+border)/2;
        Place(front,x1,y1,common);Place(side,x2,y1,common);
        Place(top,x1,y2,common);Place(iso,x2,y2,isoScale);
        doc.ForceRebuild3(false);
        // Re-evaluate after rebuilding. Large assemblies may initially return a cached box.
        Place(front,x1,y1,common);Place(side,x2,y1,common);
        Place(top,x1,y2,common);Place(iso,x2,y2,isoScale);
        var bounds=views.Values.Select(Box).ToArray();
        for(int i=0;i<bounds.Length;i++)
        {
            var b=bounds[i];
            if(!b.All(double.IsFinite)||b[2]<=b[0]||b[3]<=b[1]||b[0]*1000<left-5||b[1]*1000<low-5||
                b[2]*1000>right+5||b[3]*1000>high+5||bounds.Take(i).Any(a=>a[0]<b[2]&&a[2]>b[0]&&a[1]<b[3]&&a[3]>b[1]))
                throw new IOException("视图超出图框或相互重叠，请检查模板与模型。"+string.Join(" / ",bounds.Select(q=>string.Join(",",q.Select(x=>Math.Round(x*1000,1))))));
        }
        doc.ClearSelection2(true);drawing.ActivateView("");
        FillTitleBlock(drawing,input,assembly,options,info);
        double billTop=withBill?InsertAssemblyBill(app,front,options,info):0;
        doc.ClearSelection2(true);drawing.ActivateView("");
        var font=large?15:9;
        void Note(string text,double x,double y,int points)
        {
            AddDrawingNote(doc,text,x/1000,y/1000,points);
            info.Notes.Add(text);
        }
        Note(FormattableString.Invariant($"整体轴测图   {isoScale.N}:{isoScale.D}"),x2-(large?34:20),low-(large?10:4),font);

        var requirements=options.TechnicalRequirements;
        if(requirements.Length==0) requirements=assembly?
            ["装配前核对零部件名称、规格和数量。","装配后检查各连接部位及运动件的配合情况。"]:
            ["尺寸单位为毫米，按标注尺寸读图。","未注公差和表面处理要求应在加工前确认。"];
        var blocks=new List<(string Heading,string[] Lines)>();
        if(options.TechnicalParameters.Length!=0)blocks.Add(("主要技术参数",options.TechnicalParameters));
        blocks.Add((assembly?"装配技术要求":"技术要求",requirements));
        if(options.HideInOrthographic.Length>0)
            blocks.Add(("视图说明",["正投影视图省略指定组件，整体轴测图保留完整装配。"]));
        double y=large?778:64, step=large?15:7;
        foreach(var (heading,lines) in blocks)
        {
            Note(heading,large?878:37,y,large?21:12);
            y-=large?23:10;
            int i=0;
            foreach(var line in lines)
            {
                foreach(var part in SheetLines($"{++i}. {line}",large?80:83))
                {
                    if(y<(large?Math.Max(billTop+15,84):14))
                        throw new IOException("技术文字超过预留空间，请缩短说明或改用 A0。");
                    Note(part,large?878:37,y,font);
                    y-=step;
                }
            }
            y-=large?26:2;
        }
        if(options.OverallDimensions)
        {
            AddSheetDimensions(doc,front,true,large,info);
            AddSheetDimensions(doc,side,false,large,info);
            if(!assembly) AddDiameter(doc,front,large,false);
            else if(!large) AddDiameter(doc,side,large,true);
        }
        if(withBill && options.Balloons)
        {
            doc.ClearSelection2(true);drawing.ActivateView("");
            if(doc.Extension.SelectByID2(front.GetName2(),"DRAWINGVIEW",0,0,0,false,0,null,0))
            {
                var balloons=drawing.AutoBalloon3(1,true,1,2,1,"",0,"","") as object[]??[];
                info.Balloons=balloons.Length;
                if(info.Balloons<info.BomRows)info.Warnings.Add("主视图中部分明细项不可见或未标序号。");
            }
            else info.Warnings.Add("无法选择主视图自动标序号。");
        }
        doc.ClearSelection2(true);drawing.ActivateView("");
        doc.ForceRebuild3(false);
        doc.ViewZoomtofit2();
    }

    private static IEnumerable<string> SheetLines(string text,int capacity)
    {
        var width=0;int start=0;
        for(int i=0;i<text.Length;i++)
        {
            int units=text[i]<128?1:2;
            if(width+units>capacity){yield return text[start..i];start=i;width=0;}
            width+=units;
        }
        yield return text[start..];
    }

    private static (double N,double D) SheetScale(double fit)
    {
        if(!double.IsFinite(fit)||fit<=0)throw new IOException("视图缺少有效轮廓。");
        double[] ratios=[1,1.25,1.5,2,2.5,3,4,5,6,8,10,12,15,20,25,30,40,50,75,100,200,500,1000];
        if(fit>=1)return (ratios.Last(x=>x<=Math.Min(fit,100)),1);
        return (1,ratios.FirstOrDefault(x=>1/x<=fit,Math.Ceiling(1/fit)));
    }

    private static void FillTitleBlock(IDrawingDoc drawing,string input,bool assembly,EngineeringSheet options,SheetInfo info)
    {
        var stem=Path.GetFileNameWithoutExtension(input);
        var pieces=stem.Split(' ',2,StringSplitOptions.RemoveEmptyEntries);
        var fields=info.Title;
        fields["名称"]=pieces.Length==2&&pieces[0].Any(char.IsDigit)?pieces[1]:stem;
        if(pieces.Length==2&&pieces[0].Any(char.IsDigit))fields["代号"]=pieces[0];
        fields["共X张"]="1";fields["第X张"]="1";
        if(assembly)fields["材料"]=options.Paper=="A0"?"总装配":"部件装配";
        foreach(var kv in options.TitleBlock)fields[kv.Key]=kv.Value;
        var found=new HashSet<string>();
        drawing.EditTemplate();
        try
        {
            foreach(var n in (((IView)drawing.GetFirstView()).GetNotes() as object[]??[]).Cast<INote>())
            {
                var link=n.PropertyLinkedText??"";
                if(!link.StartsWith("$PRPSHEET:\"",StringComparison.OrdinalIgnoreCase))continue;
                var key=link.Split('"')[1];
                if(!fields.TryGetValue(key,out var value)) continue;
                if(!n.SetText(value))throw new IOException("无法写入标题栏字段 "+key);
                found.Add(key);
                var ann=(IAnnotation)n.GetAnnotation();
                if(key=="代号"&&Math.Abs(n.Angle)>3)
                {
                    n.Angle=0;
                    ann.SetPosition2(.055,options.Paper=="A0"?.8275:.2885,0);
                }
                double allowed=key switch {"名称" or "代号" or "材料"=>45,"版本" or "零件号"=>15,"共X张" or "第X张"=>5,_=>10};
                double size=value.Sum(c=>c<128?.62:1.0);
                var fmt=(ITextFormat)ann.GetTextFormat(0);
                if(fmt.CharHeight*1000*size>allowed)
                {
                    fmt.CharHeight=Math.Max(1.8,allowed/size)/1000;
                    fmt.WidthFactor=Math.Min(1,allowed/(size*fmt.CharHeight*1000));
                    if(fmt.WidthFactor<.45)throw new IOException("标题栏文字过长，请缩短 "+key);
                    ann.SetTextFormat(0,false,fmt);
                }
            }
        }
        finally {drawing.EditSheet();}
        var missing=fields.Keys.Except(found).ToArray();
        if(missing.Length>0) throw new IOException("GB 模板缺少标题栏字段 "+string.Join("、",missing));
    }

    private static string[] BillCells(ITableAnnotation t)
    {
        var cells=new List<string>();
        for(int i=0;i<t.RowCount;i++)
            for(int j=0;j<t.ColumnCount;j++)cells.Add(t.get_DisplayedText2(i,j,true)??"");
        return cells.ToArray();
    }

    private static double InsertAssemblyBill(SldWorks app,IView front,EngineeringSheet options,SheetInfo info)
    {
        var large=options.Paper=="A0";
        var folder=app.GetExecutablePath();
        if(!Directory.Exists(folder))folder=Path.GetDirectoryName(folder)!;
        var template=options.BomTemplatePath??new[]{"chinese-simplified","english"}
            .Select(lang=>Path.Combine(folder,"lang",lang,"bom-standard.sldbomtbt")).FirstOrDefault(File.Exists)
            ??throw new IOException("未找到标准明细表模板，请指定 bom_template_path。");
        var bill=front.InsertBomTable4(false,large?1.176:.414,large?.067:.062,
            (int)swBOMConfigurationAnchorType_e.swBOMConfigurationAnchor_BottomRight,
            (int)swBomType_e.swBomType_TopLevelOnly,front.ReferencedConfiguration,template,false,0,false)
            ??throw new IOException("无法从主视图插入装配明细表。");
        var table=(ITableAnnotation)bill;
        if(table.ColumnCount!=4 || table.RowCount<2)throw new IOException("明细表需要四列标准模板及至少一个有效组件。");
        double[] widths=large?[24,114,38,20]:[14,66,23,14];
        for(int i=0;i<4;i++)table.SetColumnWidth(i,widths[i]/1000,0);
        double height=large?67:62;
        for(int i=0;i<table.RowCount;i++)
        {
            table.SetRowHeight(i,large?.008:.0065,0);
            height+=table.GetRowHeight(i)*1000;
        }
        if(height>(large?690:282)||Enumerable.Range(0,4).Sum(i=>table.GetColumnWidth(i))*1000>(large?280:123))
            throw new IOException("明细表超过预留空间，请改用较大图幅或分总成出图。");
        info.BomRows=table.RowCount-1;
        info.Bill=BillCells(table);
        return height;
    }

    private static void VerifySheet(IDrawingDoc drawing,SheetInfo info)
    {
        var root=(IView)drawing.GetFirstView();
        var notes=(root.GetNotes() as object[]??[]).Cast<INote>().Select(n=>n.GetText()).ToList();
        foreach(var line in info.Notes)
            if(!notes.Remove(line))throw new IOException("技术文字未保存 "+line);
        if(info.BomRows>0 && !(root.GetTableAnnotations() as object[]??[]).Cast<ITableAnnotation>().Any(t=>
            t.Type==(int)swTableAnnotationType_e.swTableAnnotation_BillOfMaterials && t.RowCount==info.BomRows+1 &&
            BillCells(t).SequenceEqual(info.Bill)))throw new IOException("明细表保存前后不一致。");
        drawing.EditTemplate();
        try
        {
            var title=(((IView)drawing.GetFirstView()).GetNotes() as object[]??[]).Cast<INote>().Select(n=>n.GetText()).ToList();
            foreach(var (key,value) in info.Title)
                if(!title.Remove(value))throw new IOException("未读回标题栏 "+key);
        }
        finally{drawing.EditSheet();}
    }

    private static void AddDiameter(IModelDoc2 doc,IView view,bool large,bool assembly)
    {
        // Diameter annotations remain attached to real circular edges, including split rims.
        var b=(double[])view.GetOutline();
        var m=(double[])view.ModelToViewTransform.ArrayData;
        var circles=new List<(IEdge Edge,double Radius)>();
        foreach(var component in (view.GetVisibleComponents() as object[]??[]).Cast<Component2>())
        foreach(var edge in (view.GetVisibleEntities2(component,(int)swViewEntityType_e.swViewEntityType_Edge) as object[]??[]).Cast<IEdge>())
        {
            if(edge.GetCurve() is not ICurve curve || !curve.IsCircle())continue;
            var c=(double[])curve.CircleParams;
            double[] normal=c[3..6];
            if(assembly && component.Transform2?.ArrayData is double[] rotation)
            {
                double Rotate(int i)=>rotation[i]*c[3]+rotation[i+3]*c[4]+rotation[i+6]*c[5];
                normal=[Rotate(0),Rotate(1),Rotate(2)];
            }
            if(Math.Abs(normal[0]*m[2]+normal[1]*m[5]+normal[2]*m[8])<.99999)continue;
            if(assembly && Math.Abs(2*c[6]*view.ScaleDecimal-(b[2]-b[0]-.01188))>.000005)continue;
            circles.Add((edge,c[6]));
        }
        var gap=large?.012:.005;
        foreach(var (edge,radius) in circles.OrderBy(c=>c.Radius))
        {
            doc.ClearSelection2(true);
            if(!view.SelectEntity(edge,false))continue;
            if(doc.AddDiameterDimension2(b[2]+gap,b[3]-gap,0) is not IDisplayDimension dd)continue;
            if(Math.Abs(((IDimension)dd.GetDimension2(0)).SystemValue-2*radius)>.000001)
                throw new IOException("圆边直径回读与模型不符。");
            break;
        }
        doc.ClearSelection2(true);
    }

    // A full horizontal edge is a second usable datum on covers and frames.
    private static bool DimensionFullEdge(IModelDoc2 doc,IView view,double[] b,double[] m)
    {
        var length=(b[2]-b[0]-.03364)/view.ScaleDecimal;
        foreach(var comp in (view.GetVisibleComponents() as object[]??[]).Cast<Component2>())
        foreach(var edge in (view.GetVisibleEntities2(comp,(int)swViewEntityType_e.swViewEntityType_Edge) as object[]??[]).Cast<IEdge>())
        {
            if(edge.GetCurve() is not ICurve curve || !curve.IsLine() ||
                edge.GetStartVertex() is not IVertex a || edge.GetEndVertex() is not IVertex z)continue;
            var p=(double[])a.GetPoint();var q=(double[])z.GetPoint();
            var delta=Enumerable.Range(0,3).Select(i=>q[i]-p[i]).ToArray();
            if(Math.Abs(Math.Sqrt(delta.Sum(t=>t*t))-length)>.000001)continue;
            if(comp.Transform2?.ArrayData is double[] rot)
                delta=Enumerable.Range(0,3).Select(i=>rot[i]*delta[0]+rot[3+i]*delta[1]+rot[6+i]*delta[2]).ToArray();
            if(Math.Abs(Math.Abs(delta[0]*m[0]+delta[1]*m[3]+delta[2]*m[6])-length)>.000001)continue;
            doc.ClearSelection2(true);
            if(!view.SelectEntity(edge,false))continue;
            double x=(b[0]+b[2])/2,y=b[1]-.023;
            if(doc.AddHorizontalDimension2(x,y,0) is not IDisplayDimension dd)continue;
            if(Math.Abs(((IDimension)dd.GetDimension2(0)).SystemValue-length)>.000001)
                throw new IOException("水平边尺寸回读与模型不符。");
            ((IAnnotation)dd.GetAnnotation()).SetPosition2(x,y,0);
            return true;
        }
        return false;
    }

    private static void AddSheetDimensions(IModelDoc2 doc,IView view,bool vertical,bool large,SheetInfo info)
    {
        // Only attach native reference dimensions to selectable, visible geometry.
        var vertices=new List<(IVertex Ref,double X,double Y)>();
        var m=(double[])view.ModelToViewTransform.ArrayData;
        var b=(double[])view.GetOutline();
        foreach(var comp in (view.GetVisibleComponents() as object[]??[]).Cast<Component2>())
        {
            var transform=comp.Transform2?.ArrayData as double[];
            var entities=view.GetVisibleEntities2(comp,(int)swViewEntityType_e.swViewEntityType_Vertex) as object[]??[];
            foreach(var vertex in entities.Cast<IVertex>())
            {
                var p=(double[])vertex.GetPoint();
                if(transform!=null)
                {
                    double ToAssembly(int j)=>transform[9+j]+transform[12]*(transform[j]*p[0]+transform[j+3]*p[1]+transform[j+6]*p[2]);
                    p=[ToAssembly(0),ToAssembly(1),ToAssembly(2)];
                }
                double Map(int i)=>m[9+i]+m[12]*(m[i]*p[0]+m[i+3]*p[1]+m[i+6]*p[2]);
                vertices.Add((vertex,Map(0),Map(1)));
            }
        }
        void Dimension(bool horizontal)
        {
            var label=view.GetName2()+(horizontal?"宽度":"高度");
            var set=horizontal?vertices.OrderBy(p=>p.X).ThenBy(p=>p.Y):vertices.OrderBy(p=>p.Y).ThenBy(p=>p.X);
            var a=set.FirstOrDefault();
            var z=horizontal?vertices.OrderByDescending(p=>p.X).ThenBy(p=>p.Y).FirstOrDefault():
                vertices.OrderByDescending(p=>p.Y).ThenBy(p=>p.X).FirstOrDefault();
            var span=horizontal?z.X-a.X:z.Y-a.Y;
            int axis=horizontal?0:1;
            var padding=large?.01682:.00594;
            doc.ClearSelection2(true);
            if(span<.001 || Math.Abs(b[axis+2]-b[axis]-span-2*padding)>.000005 ||
                !view.SelectEntity(a.Ref,false) || !view.SelectEntity(z.Ref,true))
            {
                if(horizontal && large && !vertical && DimensionFullEdge(doc,view,b,m))return;
                info.Warnings.Add(label+"缺少可确认的外轮廓顶点，未标注。");
                return;
            }
            var gap=large?.023:.005;
            double x=horizontal?(b[0]+b[2])/2:b[0]-gap, y=horizontal?b[1]-gap:(b[1]+b[3])/2;
            var dim=(IDisplayDimension?)(horizontal?
                doc.AddHorizontalDimension2(x,y,0):
                doc.AddVerticalDimension2(x,y,0));
            if(dim==null){info.Warnings.Add(label+"无法附着原生尺寸。");return;}
            ((IAnnotation)dim.GetAnnotation()).SetPosition2(x,y,0);
            var measured=((IDimension)dim.GetDimension2(0)).SystemValue;
            if(Math.Abs(measured-span/view.ScaleDecimal)>1e-6)
                throw new IOException("视图尺寸回读不一致 "+label);
        }
        Dimension(true);
        if(vertical)Dimension(false);
        doc.ClearSelection2(true);
    }
}
