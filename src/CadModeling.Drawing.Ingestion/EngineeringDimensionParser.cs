using System.Globalization;
using System.Text.RegularExpressions;
using CadModeling.Drawing.Contracts;

namespace CadModeling.Drawing.Ingestion;

public static partial class EngineeringDimensionParser
{
    // Preserve OCR text and its source location. Proximity supplies candidates, not an asserted attachment.
    public static IReadOnlyList<DimensionObservation> Extract(IReadOnlyList<ObservationEntity> observations)
    {
        var result=new List<DimensionObservation>();
        foreach(var text in observations.Where(o=>o.Kind==ObservationKind.Text))
        {
            if(text.RawLiteral.Length>256)continue;
            var literal=string.Concat(text.RawLiteral.Trim().Select(c=>c is >= '！' and <= '～'?(char)(c-0xfee0):c))
                .Replace('×','x').Replace('*','x').Replace('ϕ','Φ').Replace('−','-').Replace('–','-');
            // Accept decimal commas only within a single number. Preserve the exact original in the receipt.
            literal=DecimalComma().Replace(literal,".");
            var match=Dimension().Match(literal);
            if(!match.Success) continue;
            var symbol=match.Groups["symbol"].Value.ToUpperInvariant();
            var hasAngle=match.Groups["angle"].Success;
            if(!double.TryParse(match.Groups["value"].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var value)||!double.IsFinite(value)) continue;
            double? secondary=null;
            if(match.Groups["secondary"].Success)
            {
                if(!double.TryParse(match.Groups["secondary"].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var parsedSecondary)||!double.IsFinite(parsedSecondary)) continue;
                secondary=parsedSecondary;
            }
            if(hasAngle && symbol.Length>0 || match.Groups["fit"].Success && symbol is not ("Ø" or "⌀" or "Φ" or "∅")
                || match.Groups["through"].Success && symbol is not ("Ø" or "⌀" or "Φ" or "∅" or "M")
                || symbol is "C" or "R" && secondary.HasValue || hasAngle && match.Groups["mm"].Success
                || symbol.Length==0 && secondary.HasValue && !hasAngle) continue;
            var kind=symbol switch { "R"=>"radius","M"=>"thread","C"=>"chamfer","Ø" or "⌀" or "Φ" or "∅"=>"diameter", _=>hasAngle?(secondary.HasValue?"chamfer":"angle"):"linear" };
            var count=1;
            if(match.Groups["count"].Success&&(!int.TryParse(match.Groups["count"].Value,NumberStyles.None,CultureInfo.InvariantCulture,out count)||count<1)) continue;
            var nearby=Array.Empty<string>();
            if(text.Geometry.Count>0)
            {
                var x=text.Geometry.Average(p=>p.X);var y=text.Geometry.Average(p=>p.Y);
                var scale=Math.Max(12,Math.Max(text.Geometry.Max(p=>p.X)-text.Geometry.Min(p=>p.X),text.Geometry.Max(p=>p.Y)-text.Geometry.Min(p=>p.Y)));
                var frame=text.Geometry[0].CoordinateFrameId;
                var limit=scale*scale*16;
                var best=new List<(double Distance,string Id)>(5);
                foreach(var item in observations)
                {
                    var points=item.Geometry;
                    if(item.Kind==ObservationKind.Text || points.Count==0 || points[0].CoordinateFrameId!=frame)continue;
                    var distance=DistanceSquared(item,x,y);
                    if(!(distance<=limit))continue;
                    var i=0;
                    while(i<best.Count && best[i].Distance<=distance)i++;
                    if(i>=4)continue;
                    best.Insert(i,(distance,item.ObservationId));
                    if(best.Count>4)best.RemoveAt(4);
                    if(best.Count==4)limit=best[3].Distance;
                }
                nearby=best.Select(c=>c.Id).ToArray();
            }
            result.Add(new() { DimensionObservationId="dimension-"+text.ObservationId,SourceObservationId=text.ObservationId,
                SourceRegionId=text.SourceRegionId,RawLiteral=text.RawLiteral,CandidateNumericValue=value,CandidateSymbol=symbol,
                DimensionKind=kind,Count=count,SecondaryValue=secondary,NearbyGeometryObservationIds=nearby,
                Confidence=Math.Min(text.Confidence,0.85),EvidenceStatus=text.EvidenceStatus==EvidenceStatus.Conflict?EvidenceStatus.Conflict:EvidenceStatus.Candidate });
        }
        return result;
    }

    private static double DistanceSquared(ObservationEntity item,double x,double y)
    {
        static double Square(double n)=>n*n;
        var p=item.Geometry;
        if(p.Count==2 && item.Kind is ObservationKind.VisibleLine or ObservationKind.HiddenLine or
            ObservationKind.CenterLine or ObservationKind.ExtensionLine or ObservationKind.DimensionLine or ObservationKind.Leader)
        {
            var dx=p[1].X-p[0].X;var dy=p[1].Y-p[0].Y;
            var length2=dx*dx+dy*dy;
            var t=length2==0?0:Math.Clamp(((x-p[0].X)*dx+(y-p[0].Y)*dy)/length2,0,1);
            return Square(x-p[0].X-t*dx)+Square(y-p[0].Y-t*dy);
        }
        if(item.Kind==ObservationKind.Circle && p.Count==4)
        {
            var cx=(p[0].X+p[2].X)/2;var cy=(p[0].Y+p[2].Y)/2;
            var r=(Math.Abs(p[2].X-p[0].X)+Math.Abs(p[2].Y-p[0].Y))/4;
            return Square(Math.Sqrt(Square(x-cx)+Square(y-cy))-r);
        }
        var min=double.PositiveInfinity;
        for(int i=0;i<p.Count;i++)min=Math.Min(min,Square(x-p[i].X)+Square(y-p[i].Y));
        return min;
    }

    [GeneratedRegex(@"(?<=[0-9]),(?=[0-9])")]
    private static partial Regex DecimalComma();

    [GeneratedRegex(@"^(?:(?<count>[0-9]+)\s*[-x]\s*(?=[Ø⌀φΦ∅RMC]))?(?<symbol>[Ø⌀φΦ∅RMC])?\s*(?<value>[0-9]+(?:\.[0-9]+)?)(?:\s*x\s*(?<secondary>[0-9]+(?:\.[0-9]+)?))?\s*(?<angle>[°º])?\s*(?:(?<fit>[HhGgFfKkMmPp](?:[1-9]|1[0-8]))|±\s*[0-9]+(?:\.[0-9]+)?)?\s*(?<mm>mm|毫米)?\s*(?:(?<through>THRU|THROUGH|通孔|贯通)|倒圆角|圆角|倒角)?$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)]
    private static partial Regex Dimension();
}
