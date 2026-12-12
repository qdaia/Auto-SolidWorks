using CadModeling.Core;
using CadModeling.Ir;
void Check(bool condition,string name) { if(!condition)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name); }
var draft=new GenericModelDraft{SourceText="plate with through hole",Operations=[
    new(){Id="base",Type=GenericOperationKind.ProfileSketch,Plane=ReferencePlane.Front,Primitives=[new(){Type=GenericPrimitiveKind.CenteredRectangle,CenterXmm=0,CenterYmm=0,WidthMm=80,HeightMm=60}]},
    new(){Id="boss",Type=GenericOperationKind.ExtrudeBoss,SketchId="base",DepthMm=12,EndCondition=ExtrudeEndCondition.Blind},
    new(){Id="hole",Type=GenericOperationKind.ProfileSketch,Plane=ReferencePlane.Front,Primitives=[new(){Type=GenericPrimitiveKind.Circle,CenterXmm=0,CenterYmm=0,DiameterMm=9}]},
    new(){Id="cut",Type=GenericOperationKind.ExtrudeCut,SketchId="hole",EndCondition=ExtrudeEndCondition.ThroughAll}]};
var result=new GenericPlanCompiler().Compile(draft,Path.Combine(Path.GetTempPath(),"optimization-regression.sldprt"));
foreach(var diagnostic in result.Diagnostics.Where(x=>x.Severity==DiagnosticSeverity.Error))Console.WriteLine(diagnostic);
Check(result.Success,"ThroughAll compiles without a fictitious depth");
Check(result.Diagnostics.Count(d=>d.Code=="EXTRUDE_DIRECTION_TRACE")==2,"standard Front plane reports both extrude directions");
var recipeJson="""{"source_text":"120/60/12 flange, six 9mm holes PCD90 start0","operations":[],"recipe":{"kind":"Flange","outer_diameter_mm":120,"inner_diameter_mm":60,"thickness_mm":12,"hole_diameter_mm":9,"pitch_circle_diameter_mm":90,"hole_count":6,"start_angle_degrees":0}}""";
var recipeDraft=System.Text.Json.JsonSerializer.Deserialize<GenericModelDraft>(recipeJson,ModelingIrJson.Options)!;
var recipeResult=new GenericPlanCompiler().Compile(recipeDraft,Path.Combine(Path.GetTempPath(),"recipe-regression.sldprt"));
Check(recipeResult.Success&&recipeResult.Plan!.Operations.Count>=4,"mechanical flange recipe compiles through public draft contract");
var policyNode=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(draft,ModelingIrJson.Options))!;
policyNode["preview_views"]=new System.Text.Json.Nodes.JsonArray("isometric","front");
policyNode["preview_scope_reason"]="All source dimensions and complete hole walls checked; front and isometric cover this simple part.";
var policyDraft=System.Text.Json.JsonSerializer.Deserialize<GenericModelDraft>(policyNode.ToJsonString(),ModelingIrJson.Options)!;
var policyResult=new GenericPlanCompiler().Compile(policyDraft,Path.Combine(Path.GetTempPath(),"policy-regression.sldprt"));
var policyOutput=System.Text.Json.Nodes.JsonNode.Parse(ModelingIrJson.Serialize(policyResult.Plan!))!["output"]!;
Check(policyOutput["preview_views"]?.AsArray().Count==2,"explicit preview scope survives compilation");
var checkpointNode=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(draft,ModelingIrJson.Options))!;
checkpointNode["recovery"]=System.Text.Json.Nodes.JsonNode.Parse("""{"enabled":true,"checkpoint_mode":"Explicit","after_operation_ids":[]}""");
var checkpointDraft=System.Text.Json.JsonSerializer.Deserialize<GenericModelDraft>(checkpointNode.ToJsonString(),ModelingIrJson.Options)!;
var checkpointPlan=new GenericPlanCompiler().Compile(checkpointDraft,Path.Combine(Path.GetTempPath(),"checkpoint-regression.sldprt")).Plan!;
Check(ModelingRecovery.CheckpointAfter(checkpointPlan).Count==0,"explicit empty checkpoint scope does not silently add a body checkpoint");
Check(new RuleBasedTextCompiler().Compile("法兰 外径120 中心孔60 厚度12 安装孔径9 孔数6 分度圆90 起始角0",Path.Combine(Path.GetTempPath(),"text-recipe.sldprt")).Success,"complete Chinese flange recipe compiles");
var missing=new RuleBasedTextCompiler().Compile("法兰 外径120 中心孔60 厚度12 安装孔径9",Path.Combine(Path.GetTempPath(),"missing-recipe.sldprt"));
Check(!missing.Success&&missing.Diagnostics.Count(d=>d.Code=="RECIPE_REQUIREMENT")==3,"missing count PCD and angle are grouped without guessing");
Check(!new RuleBasedTextCompiler().Compile("法兰 外径120 中心孔60 厚度12 安装孔径9 孔数6 分度圆90 起始角0 加倒角",Path.Combine(Path.GetTempPath(),"extra-recipe.sldprt")).Success,"unconsumed recipe requirement is rejected");
Check(new SketchQualityObservation{Complete=true,ConstraintStatus=3,DrivingDimensionCount=3,ConsumedBy=["cut"],FixedEntities=[new("fixed_design_point",new(45,0,0))]}.Status=="review_required","fully constrained frozen hole center does not pass editability");
Check(new SketchQualityObservation{Complete=true,ConstraintStatus=3,DrivingDimensionCount=3,ConsumedBy=["cut"],FixedEntities=[new("reference_origin",new(0,0,0))]}.Status=="passed","explicit origin reference is distinguished from a frozen variable hole");
Check(new SketchQualityObservation{Complete=false}.Status=="unverifiable","missing native constraint evidence remains unverifiable");
var noEvidenceRoot=Path.Combine(Path.GetTempPath(),"evidence-regression-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(noEvidenceRoot);
Check(CapabilityEvidence.Read(noEvidenceRoot,"new-version")["status"]!.GetValue<string>()=="not_run","missing native evidence does not inherit upstream certification");
var unscopedDeps=new[]{new ArtifactDependency("model.sha256",new string('A',64)),new("feature_tree.fingerprint","tree"),new("executor.version","executor"),new("solidworks.version","33.0.0"),new("model.reopened","true")};
var unscoped=new CachedArtifact{ArtifactId="edit",Kind=CacheArtifactKind.NativeEditability,SourceRevisionId="source",Dependencies=unscopedDeps};
Check(!ArtifactFreshness.Evaluate(unscoped,new(){SourceRevisionId="source",Dependencies=unscopedDeps}).CacheHit,"editability cache must declare exact probe scope and validator identity");
var blindRecipe = new GenericModelDraft { SourceText="80x60x12 plate,9mm blind hole depth7 at(15,-10)",Operations=[],Recipe=new(){Kind=MechanicalRecipeKind.HoleFamily,
    WidthMm=80,HeightMm=60,ThicknessMm=12,HoleDiameterMm=9,HoleKind=RecipeHoleKind.Blind,DepthMm=7,HoleCenters=[new(15,-10)]}};
var blindPlan = new GenericPlanCompiler().Compile(blindRecipe,Path.Combine(Path.GetTempPath(),"blind-preview.sldprt"));
Check(blindPlan.Success && blindPlan.Plan!.Output.PreviewViews.Contains("back"),"blind-hole recipe includes the opening-side back preview");
var evidenceDirectory=Path.Combine(noEvidenceRoot,"skills","auto-solidworks","references");
Directory.CreateDirectory(evidenceDirectory);
File.WriteAllText(Path.Combine(evidenceDirectory,"current-native-evidence.json"),"""{"schema_version":1,"runtime_version":"older-version"}""");
Check(CapabilityEvidence.Read(noEvidenceRoot,"new-version")["status"]!.GetValue<string>()=="stale_or_unverifiable","wrong native evidence version is a structured stale result, not a tool exception");

CompilationResult TextPart(string value)=>new RuleBasedTextCompiler().Compile(value,Path.Combine(Path.GetTempPath(),"mechanical-text.sldprt"));
var sleeve=TextPart("带法兰轴套 外径40 内径24 总长60 法兰外径60 法兰厚度8").Plan!;
Check(sleeve.Verification.CylinderGroups.Count==3 && sleeve.Operations.Count==6 &&
    Math.Abs(sleeve.Acceptance.Geometry.ExpectedVolumeMm3!.Value-Math.PI*19360)<1e-7,"flanged sleeve, three walls and annular volume");
Check(TextPart("轴套 外径Φ40 内径Φ24 长60").Plan!.Verification.CylinderGroups.Count==2,"sleeve wall checks");
var grid=TextPart("120×80×12 孔板，3列2行 Φ6通孔，列距40 行距50，居中").Plan!;
var axes=grid.Verification.CylinderGroups.Single().AxisStartsMm;
Check(axes.Count==6 && axes.Any(a=>a.X==0 && a.Y==25) && axes.Any(a=>a.X==-40 && a.Y==-25),"grid centering for odd and even counts");
Check(TextPart("100×70×10 mm 安装板，四角4-Φ8通孔，孔距80×50").Plan!.Verification.CylinderGroups.Single().AxisStartsMm.Count==4,"explicit corner pitch");
var rounded=TextPart("创建一个 80 × 50 × 10 mm 的矩形安装板，中心有直径 10 mm 的通孔，四角做 R2 圆角。").Plan!;
Check(rounded.Operations.OfType<NativeFeatureOperation>().Single().Options.Selections.Count==4 &&
    rounded.Verification.CylinderGroups.Single().DiameterMm==10 &&
    Math.Abs(rounded.Acceptance.Geometry.ExpectedVolumeMm3!.Value-(40000-250*Math.PI-40*(4-Math.PI)))<1e-7,"README plate, center bore and four vertical fillet edges");
foreach(var invalid in new[]{"轴套 外径40 内径40 长60","带法兰轴套 外径40 内径24 总长60 法兰外径60 法兰厚度60",
    "轴套 外径40 内径24 长度60 键槽宽5","100×70×10板，四角4-Φ8通孔，孔距92×50","100×70×10板，四角4-Φ8通孔，孔距8×50",
    "100×70×10板，四角4-Φ8通孔","100×70×10板，3列2行Φ8通孔，列距20 行距25",
    "100×70×10板，中心Φ10通孔，四角R35圆角","100×70×10板，中心Φ10通孔，四角R5圆角，所有边圆角"})
    Check(!TextPart(invalid).Success,"reject incomplete or inconsistent dimensions "+invalid);
