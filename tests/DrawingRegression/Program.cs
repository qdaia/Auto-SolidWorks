using CadModeling.Drawing.Contracts;
using CadModeling.Drawing.Ingestion;
using CadModeling.Drawing.Providers.Abstractions;
using System.Security.Cryptography;

var count=0;
void Check(bool passed,string label) {if(!passed)throw new Exception(label);Console.WriteLine("PASS "+label);count++;}
LocatedPoint2 Point(string frame,double x,double y)=>new(){CoordinateFrameId=frame,X=x,Y=y};
var text=new ObservationEntity{ObservationId="text",Kind=ObservationKind.Text,RawLiteral="27",SourceRegionId="source",
    Confidence=.99,EvidenceStatus=EvidenceStatus.Conflict,Geometry=[Point("pdf",0,0),Point("pdf",3,9)]};
var foreign=new ObservationEntity{ObservationId="pixel-line",Kind=ObservationKind.VisibleLine,Geometry=[Point("pixel",1,1)]};
var same=new ObservationEntity{ObservationId="pdf-line",Kind=ObservationKind.VisibleLine,Geometry=[Point("pdf",2,2)]};
var parsed=EngineeringDimensionParser.Extract([text,foreign,same]).Single();
Check(parsed.EvidenceStatus==EvidenceStatus.Conflict,"dimension candidate preserves native/OCR conflict");
Check(parsed.NearbyGeometryObservationIds.SequenceEqual(new[]{"pdf-line"}),"proximity never mixes PDF points and raster pixels");
Check(EngineeringDimensionParser.Extract([text with{EvidenceStatus=EvidenceStatus.Confirmed}]).Single().EvidenceStatus==EvidenceStatus.Candidate,
    "text extraction cannot certify dimension attachment");
Check(EngineeringDimensionParser.Extract([text with{RawLiteral="90°"}]).Single().DimensionKind=="angle","angle unit preserved");
Check(EngineeringDimensionParser.Extract([text with{RawLiteral="R12.50"}]).Single().DimensionKind=="radius","radius prefix preserved");
DimensionObservation? Parse(string literal)=>EngineeringDimensionParser.Extract([text with {RawLiteral=literal}]).SingleOrDefault();
Check(Parse("４－Φ８，５通孔") is {DimensionKind:"diameter",Count:4,CandidateNumericValue:8.5,RawLiteral:"４－Φ８，５通孔"},"full-width diameter retains source and multiplicity");
Check(Parse("⌀25H7") is {DimensionKind:"diameter",CandidateNumericValue:25} && Parse("Ø10 THRU")?.CandidateNumericValue==10,"fit and through-hole nominal dimensions");
Check(Parse("M12×1,75") is {DimensionKind:"thread",SecondaryValue:1.75},"thread pitch with decimal comma");
Check(Parse("12±0.02") is {CandidateNumericValue:12,RawLiteral:"12±0.02"},"symmetric tolerance does not change nominal");
Check(Parse("4×C0.8") is {Count:4,DimensionKind:"chamfer",CandidateNumericValue:.8},"chamfer multiplicity");
var bevel=Parse("2×45°")!;
var fact=SourceFactAssembler.Assemble(new string('a',64),[new(){DimensionObservations=[bevel]}],"test","1",new string('b',64),DateTimeOffset.UnixEpoch).Facts.Single();
Check(bevel.SecondaryValue==45 && fact.Unit==MeasurementUnit.Millimeter && fact.NumericValue==null,"chamfer leg is a candidate length, not an angle");
Check(new[]{"A3","1:2","10x20","Ø8°","Ø1,2,3","0-Φ8","R5x10","Ø9H99"}.All(s=>Parse(s)==null),"reject unsupported or ambiguous single-value dimensions");
var longLine=same with {ObservationId="long",Geometry=[Point("pdf",-200,5),Point("pdf",200,5)]};
var farLine=same with {ObservationId="far",Geometry=[Point("pdf",100,5),Point("pdf",200,5)]};
Check(EngineeringDimensionParser.Extract([text,same,foreign,longLine,farLine]).Single().NearbyGeometryObservationIds.SequenceEqual(new[]{"long","pdf-line"}),"nearest segment interior, bounded endpoints and frame isolation");
if(args.Length>0)
{
    var root=Path.GetFullPath(args[0]);var provider=new PdfPigNativeObservationProvider();
    foreach(var n in Enumerable.Range(1,15).Where(n=>n!=6))
    {
        var path=Path.Combine(root,$"练习{n:00}",$"e{n:00}_delivery.pdf");
        var result=await provider.ObservePageAsync(new(){SourcePath=path,SourceSha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))),PageNumber=1,RenderDpi=200});
        var texts=result.Observations.Where(o=>o.Kind==ObservationKind.Text).ToArray();
        Check(texts.All(o=>!string.IsNullOrWhiteSpace(o.RawLiteral)&&o.Geometry.All(p=>double.IsFinite(p.X)&&double.IsFinite(p.Y))),$"exercise {n:00}: nonempty text and finite rotated bounds");
        if(n==1)
        {
            var actual=EngineeringDimensionParser.Extract(texts.Where(t=>t.Geometry.Average(p=>p.Y)>70&&t.Geometry.Average(p=>p.Y)<720).ToArray())
                .Select(d=>d.RawLiteral).Order().ToArray();
            var expected=new[]{"8","27","27","27","14","R10","23","8","6","13","8.50"}.Order().ToArray();
            Check(actual.SequenceEqual(expected),"exercise 01: all 11 drawing labels grouped exactly, including vertical 27 and 13");
            Check(texts.Any(t=>t.RawLiteral=="27"&&Math.Abs(double.Parse(t.CandidateProperties["text_rotation_degrees"],System.Globalization.CultureInfo.InvariantCulture))>45),
                "exercise 01: vertical dimension rotation retained");
        }
        if(n==9)Check(texts.Any(t=>t.RawLiteral=="45°")&&texts.Any(t=>t.RawLiteral=="8°")&&texts.Any(t=>t.RawLiteral=="R12.50"),
            "exercise 09: slanted angles and decimal radius remain whole");
        if(n==14)Check(texts.Any(t=>t.RawLiteral=="65°")&&texts.Any(t=>t.RawLiteral=="15°"),"exercise 14: angled annotations remain whole");
    }
}
Console.WriteLine($"{count} drawing checks passed.");
