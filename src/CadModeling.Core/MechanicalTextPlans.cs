using System.Globalization;
using System.Text.RegularExpressions;
using CadModeling.Ir;

namespace CadModeling.Core;

internal static class MechanicalTextPlans
{
    // Anchored grammars consume every dimension and qualifier. No fallback geometry on a partial match.
    private const string Number = @"[0-9]+(?:\.[0-9]+)?";
    private const string Unit = @"\s*(?:mm|毫米)?";
    private const string Sep = @"[\s,，;；]*";
    private const string Prefix = @"^\s*(?:(?:创建|生成|制作|做)\s*)?(?:一[个块]\s*)?";
    private const string Dia = @"(?:直径|[φΦϕ∅ø⌀])";
    private static string Length(string id) => @"\s*(?<"+id+">"+Number+")"+Unit;
    private static Regex Grammar(string body) => new(Prefix+body+@"[\s。]*$",
        RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.NonBacktracking);
    private static readonly Regex Sleeve = Grammar(@"(?<flange>带法兰|法兰|带肩)?轴套"+Sep+
        @"外径\s*"+Dia+"?"+Length("outer")+Sep+@"内径\s*"+Dia+"?"+Length("inner")+Sep+
        @"(?:总长(?:度)?|长度?)"+Length("length")+
        "(?:"+Sep+@"法兰外径\s*"+Dia+"?"+Length("rim")+Sep+"法兰厚(?:度)?"+Length("lip")+")?");
    private const string Times = @"\s*[×x*]";
    private static readonly Regex Grid = Grammar(Length("w")+Times+Length("h")+Times+Length("t")+
        @"\s*(?:矩形)?(?:安装板|孔板|板)"+Sep+
        @"(?:四角\s*(?:4\s*[-×x]?\s*)?"+Dia+Length("d")+@"\s*通孔"+Sep+"孔距"+Length("dx")+Times+Length("dy")+
        @"|(?<cols>[0-9]{1,3})\s*列\s*(?<rows>[0-9]{1,3})\s*行\s*"+Dia+Length("d")+@"\s*通孔"+Sep+
        "列距"+Length("dx")+Sep+"行距"+Length("dy")+Sep+"居中)");
    private static double Read(Match m,string key) => double.Parse(m.Groups[key].Value,CultureInfo.InvariantCulture);
    private static CompilationResult Error(string message) => new(null,[new("NL_MECHANICAL",DiagnosticSeverity.Error,message,"text")]);

    public static CompilationResult? Compile(string text,string? path)
    {
        if(text.Length>2000)return null;
        var m=Sleeve.Match(text);
        if(m.Success)return CompileSleeve(text,path,m);
        m=Grid.Match(text);
        if(!m.Success)return null;
        var cols=m.Groups["cols"].Success?(int)Read(m,"cols"):2;
        var rows=m.Groups["rows"].Success?(int)Read(m,"rows"):2;
        var dx=Read(m,"dx");var dy=Read(m,"dy");
        if(cols<2||rows<2||cols*rows>200||!double.IsFinite(dx+dy)||dx<=0||dy<=0)
            return Error("行列数均需至少为 2，总孔数不超过 200，孔距必须是有限正数。");
        var centers=(from j in Enumerable.Range(0,rows) from i in Enumerable.Range(0,cols)
            select new ProfilePoint((i-(cols-1)/2d)*dx,(j-(rows-1)/2d)*dy)).ToArray();
        return new GenericPlanCompiler().Compile(new(){
            SourceText=text,Name="居中通孔板",Operations=[],
            Assumptions=["长度按毫米。孔阵列关于板心对称，列沿 X，行沿 Y，孔距为相邻孔中心距。"],
            Recipe=new(){Kind=MechanicalRecipeKind.HolePlate,WidthMm=Read(m,"w"),HeightMm=Read(m,"h"),
                ThicknessMm=Read(m,"t"),HoleCenters=centers,HoleDiameterMm=Read(m,"d")}
        },path);
    }

    private static CompilationResult CompileSleeve(string text,string? path,Match m)
    {
        var flange=m.Groups["flange"].Success;
        if(flange!=m.Groups["rim"].Success)return Error("带法兰轴套需要法兰外径和法兰厚度，普通轴套不接受法兰参数。");
        var d=Read(m,"outer");var bore=Read(m,"inner");var length=Read(m,"length");
        var rim=flange?Read(m,"rim"):d;var lip=flange?Read(m,"lip"):0;
        if(!double.IsFinite(d+bore+length+rim+lip)||bore<=0||bore>=d||length<=0||
            flange&&(rim<=d||lip<=0||lip>=length))return Error("内径须小于外径，法兰外径须大于轴套外径，法兰厚度须小于总长。各尺寸须为有限正值。");
        var operations=new List<GenericOperationDraft>();
        void RoundFeature(string id,string name,double diameter,double depth,bool cut=false)
        {
            operations.Add(new(){Id=id+"_profile",Name=name+"草图",Type=GenericOperationKind.ProfileSketch,
                Plane=ReferencePlane.Front,AutoDimensionPrimitives=true,RequireFullyDefined=true,RequireEditable=true,
                Primitives=[new(){Type=GenericPrimitiveKind.Circle,CenterXmm=0,CenterYmm=0,DiameterMm=diameter}]});
            operations.Add(new(){Id=id,Name=name,SketchId=id+"_profile",
                Type=cut?GenericOperationKind.ExtrudeCut:GenericOperationKind.ExtrudeBoss,
                EndCondition=cut?ExtrudeEndCondition.ThroughAll:ExtrudeEndCondition.Blind,DepthMm=cut?null:depth,
                ReverseDirection=false});
        }
        RoundFeature("sleeve","轴套主体",d,length);
        if(flange)RoundFeature("rim","端部法兰",rim,lip);
        RoundFeature("bore","轴向通孔",bore,length,true);
        CylinderGroupCheck Wall(string id,double diameter,double z,double span,bool inside=false)=>new(){
            Id=id,SourceLiteral=text,DiameterMm=diameter,AxisStartsMm=[new(0,0,z)],Direction=new(0,0,1),
            LengthMm=span,Interior=inside,ExactCount=true,ToleranceMm=.01,Coverage=CylinderCoverage.CompleteWall};
        var walls=new List<CylinderGroupCheck>{Wall("内孔",bore,0,length,true),Wall("轴身",d,lip,length-lip)};
        if(flange)walls.Add(Wall("法兰外圆",rim,0,lip));
        var volume=Math.PI/4*((d*d-bore*bore)*length+(rim*rim-d*d)*lip);
        var area=Math.PI*((rim*rim-bore*bore)/2+d*(length-lip)+rim*lip+bore*length);
        if(!double.IsFinite(volume+area))return Error("尺寸超过计算范围。");
        return new GenericPlanCompiler().Compile(new(){
            SourceText=text,Name=flange?"带法兰轴套":"轴套",Operations=operations,
            Assumptions=[flange?"毫米，轴向为 +Z，法兰位于 Z=0 端，法兰厚度计入总长。":"毫米，轴向为 +Z，内孔同轴贯通。"],
            ExpectedBoundingBoxMm=new(rim,rim,length),ExpectedVolumeMm3=volume,VolumeTolerancePercent=.001,
            Verification=new(){CylinderGroups=walls,RequireWholeModelInventory=true,WholeModelChecks=[new(){
                Id="轴套整体验收",SourceLiteral=text,SolidBodyCount=1,SurfaceBodyCount=0,OpenEdgeCount=0,
                FaceCount=2*walls.Count,EdgeCount=2*walls.Count,VolumeMm3=volume,SurfaceAreaMm2=area,
                AreaToleranceMm2=.2,VolumeToleranceMm3=.2,
                SurfaceFaceCounts=new Dictionary<LocalSurfaceKind,int>{{LocalSurfaceKind.Plane,walls.Count},{LocalSurfaceKind.Cylinder,walls.Count}}
            }]}
        },path);
    }
}
