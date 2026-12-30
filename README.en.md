# Auto SolidWorks

**Version 1230 · 2026-12-30 · Windows x64 · Codex / MCP**

Turn drawings and dimensions into parametric models in local SolidWorks. Four default stages: **recognition → dimension binding → compile → model**, ending with a saved native file.

[简体中文](README.md) | **English**

[Download the unified Windows package](docs/download.en.md) · [Release notes and test coverage](docs/release-1230.en.md) · [GitHub Release](https://github.com/qdaia/Auto-SolidWorks/releases/tag/v1230)

**Version 1230 improves repeated inspections of multi-body parts.** When inspecting a fillet, the plugin queries its edges and skips unrelated sketch and cosmetic thread interfaces. Dimensions share one equation snapshot per read-only traversal, reducing repeated calls to SolidWorks. See [PR #2](https://github.com/qdaia/Auto-SolidWorks/pull/2).

The unified Windows package provides nine tools, including [native drawing and PDF export](plugins/auto-solidworks/skills/auto-solidworks/references/reference-drawing-export.md). The installer selects a matching executor for SolidWorks 2018–2026. We tested native inspection on SolidWorks 2025 SP0.

## Three-lug bracket

**From drawing recognition to a finished three-lug bracket in under 5 minutes**

The images below show the three modeling stages from the original example. We used the dimensions from the original draft to rebuild the hub, all three lugs and the central through bore in SolidWorks 2025 SP0.

| ① Hub and stepped openings | ② Three lugs and holes | ③ Ø20 through bore |
| :---: | :---: | :---: |
| ![Hub](docs/examples/three-lug-bracket/01-hub.png) | ![Lugs](docs/examples/three-lug-bracket/02-lugs.png) | ![Finished bracket](docs/examples/three-lug-bracket/03-bore.png) |

## From input to deliverable

Provide an engineering image, PDF or explicit dimensions. The plugin turns the input into an inspectable modeling plan and executes it through local SolidWorks. Continue by editing driving dimensions, checking geometry and assembly relationships, and saving editable native files.

| Workflow | Capabilities and outputs |
| --- | --- |
| Parametric parts | Sketches and constraints, extrudes, revolves, holes, fillets/chamfers, sweeps, lofts, patterns, multi-body parts, sheet metal and weldments; SLDPRT / STEP / STL |
| Design parameters | Global variables, dimension equations, configuration expressions, unit checks, feature suppression and saved readback |
| Existing models | Copy-based edits, persistent references, local/whole-model geometry checks, bounded topology history and repair receipts |
| Assemblies | Components, mates, interference checks and bounded spatial-tree mobility checks; SLDASM |
| Execution management | Execution status and results. The executor keeps its timeout, lease and recovery checks. |

## Examples

### Arched support: Modeling process

The three-view drawing and dimensions are used to create the arched base, upright wall, cylindrical boss, through hole, semicircular notch, and R3 fillets.

<p>
<a href="docs/examples/arch-support/modeling-process.gif"><img src="docs/examples/arch-support/modeling-process.gif" width="800" alt="Arched support native SolidWorks modeling process"></a>
</p>

### Hollow shaft

The images below show an earlier example.

<picture><img src="docs/examples/hollow-shaft/model-preview.png" width="480" alt="Hollow shaft, isometric view"></picture>

<picture><source srcset="docs/examples/hollow-shaft/drawing-preview.svg" type="image/svg+xml"><img src="docs/examples/hollow-shaft/drawing-preview.png" width="1200" alt="Hollow shaft engineering drawing, vector PDF preview"></picture>

## Quick start

1. Prepare Windows x64, an activated local SolidWorks installation, [.NET 9 Windows Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/9.0), and Codex with plugin support.
2. Download and extract the [1230 Windows package](https://github.com/qdaia/Auto-SolidWorks/releases/download/v1230/auto-solidworks-1230-windows-x64.zip). Run this command in the extracted directory:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```

3. Open a new Codex chat, enable **Auto SolidWorks**, and provide dimensions or a drawing:

   > Create an 80 × 50 × 10 mm mounting plate with a centered 10 mm through hole and R2 corner fillets. Save SLDPRT and STEP.

The installer prefers the CLI bundled with the Codex desktop app and prepares Interop from your local SolidWorks installation. See the [English download and installation guide](docs/download.en.md) for detailed steps and custom paths.

## Local execution and capability queries

CAD execution, native files and geometry checks run locally. Users install and license SolidWorks. The selected model interprets images and PDF pages. PDF rasterization dependencies can be configured as needed.

<!-- AUTO-SOLIDWORKS-CONTRACT:BEGIN -->
Local version `1230` · Revision `source-four-stage-2`. The default workflow covers drawing recognition, dimension binding, compilation and modeling. The plugin checks model parameters, units and endpoints in the source drawing, then saves the native model. See the [capability manifest](plugins/auto-solidworks/skills/auto-solidworks/references/capability-manifest.json).
<!-- Capability manifest SHA256: 7968f7ed50940ad163531dfc6c68acc753d44fb95745216324293bd7802480de -->
<!-- AUTO-SOLIDWORKS-CONTRACT:END -->

[Basic examples](plugins/auto-solidworks/skills/auto-solidworks/basic-examples.md)

## Development and feedback

[Build and test](docs/development.en.md) · [Architecture](docs/architecture.en.md) · [Third-party notices](THIRD_PARTY_NOTICES.md) · [Report an issue](https://github.com/qdaia/Auto-SolidWorks/issues)

This project uses the MIT license; see [LICENSE](LICENSE). SolidWorks and other third-party components retain their own licenses.
