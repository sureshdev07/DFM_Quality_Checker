# WARP.md

This file provides guidance to WARP (warp.dev) when working with code in this repository.

## Build and run

This is a .NET Framework 4.8 solution (`DFM.MCP.sln`) with multiple C# projects.

### Build the entire solution

From the repository root, using a Developer Command Prompt with MSBuild available:

- Debug build:
  - `msbuild .\DFM.MCP.sln /p:Configuration=Debug`
- Release build:
  - `msbuild .\DFM.MCP.sln /p:Configuration=Release`

To build only the WPF UI project:

- `msbuild .\DFM.MCP.UI\DFM.MCP.UI.csproj /p:Configuration=Debug`

You can also build via Visual Studio by opening `DFM.MCP.sln` and using the standard Build commands.

### Run the application

After a successful Debug build, the main executable is:

- `DFM.MCP.UI\\bin\\Debug\\DFM.MCP.UI.exe`

For a Release build:

- `DFM.MCP.UI\\bin\\Release\\DFM.MCP.UI.exe`

The UI expects CATIA to be already running on the same machine (see CATIA assumptions below).

### Tests and linting

- There are currently no dedicated test projects in this solution (no `*Test*.csproj` or `*.Tests.csproj`).
- There is no separate CLI linting/analysis configuration checked into the repo; rely on the C# compiler and any IDE analyzers.

If you add test projects later, follow standard .NET practices (e.g., `dotnet test` on the test project/solution) and document any custom commands here.

## Solution structure and responsibilities

The solution contains five main projects; the WPF UI depends on the others to drive CATIA-based DFM checks and insights.

- **`DFM.MCP.UI` (WPF desktop app)**
  - Implements the user interface (`MainWindow.xaml`/`MainWindow.xaml.cs`).
  - Owns the `McpCommandRouter` instance and wires up concrete command handlers from other projects.
  - Maintains in-memory lists of `DfmResultItem` for each rule family (wall thickness, hole diameter, hole L/D) and a current index per family for navigation.
  - Uses `DfmInsightEngine` to transform raw DFM issues into an aggregated `DfmInsightReport` (score, risk level, rule counts, insights, and suggestions) and renders this as text.
  - Uses `PromptToCommandPlanner` to map a free-text prompt into a sequence of command types (e.g., `RUN_WALL_THICKNESS`, `RUN_HOLE_DIAMETER`, `RUN_HOLE_LD_RATIO`) and executes them via the router.
  - Never talks to CATIA directly; instead, it always goes through the MCP command abstraction.

- **`DFM.MCP.Core` (MCP command routing)**
  - Defines the `IMcpCommandHandler` interface: each handler exposes a `CommandType` string and an `Execute(McpCommand)` method returning `McpResult`.
  - Implements `McpCommandRouter`, which takes an `IEnumerable<IMcpCommandHandler>` and builds a dictionary from `CommandType` to handler (case-insensitive).
    - `Route(McpCommand)` validates the command, looks up the handler by `CommandType`, and returns a failure `McpResult` if unknown or invalid.
  - Includes a simple `PingCommandHandler` (`CommandType = "PING"`) used by the UI to verify the MCP pipeline is alive.

- **`DFM.MCP.Models` (shared DTOs and DFM result model)**
  - `McpCommand` encapsulates a high-level command:
    - `CommandType`: the string key consumed by `McpCommandRouter`.
    - `Parameters`: free-form key/value pairs for additional arguments.
    - `Payload`: an opaque object used to pass richer data between layers (e.g., a `DfmResultItem` from UI back into a CATIA command handler for highlighting).
  - `McpResult` is the standardized response from all command handlers:
    - `Success` (bool), `Message` (string), `Data` (object) for handler-specific payloads (e.g., lists of `DfmResultItem`).
  - `DfmResultItem` represents a single DFM rule violation or issue:
    - `RuleName` (e.g., `WallThickness`, `HoleDiameter`, `HoleLdRatio`).
    - `Severity` (e.g., `Error` vs `Warning`).
    - `Message`: human-readable description.
    - `TargetType` / `TargetName`: the CATIA feature type/name (e.g., `Pad`, `Hole`, `"Pad.8"`) used later to re-locate and highlight the feature.

- **`DFM.MCP.Catia` (CATIA integration, analyzers, and command handlers)
  - Provides the only direct integration with CATIA via COM interop (`INFITF`, `MECMOD`, `PARTITF`, etc.).
  - `CatiaConnector` encapsulates discovery of a running CATIA instance using `Marshal.GetActiveObject("CATIA.Application")` and throws if CATIA is not running.
  - `CatiaHighlighter` centralizes selection/highlighting logic in the active document (e.g., clearing selection, adding an `AnyObject`, and setting its visual color).
  - Analyzer classes encapsulate deterministic DFM rules over the active `CATPart` document, returning `List<DfmResultItem>`:
    - `WallThicknessAnalyzer` inspects `Pad` features in the first body, computes an effective thickness from pad limits, and flags thin regions as `Warning` or `Error` depending on thresholds.
    - `HoleDiameterAnalyzer` scans `Hole` features, reads their diameters, and flags holes below a minimum diameter.
    - `HoleLdRatioAnalyzer` computes L/D (depth/diameter) for `Hole` features where depth can be determined, and flags holes exceeding a maximum ratio.
  - Command handler classes implement `IMcpCommandHandler` and form the bridge between the MCP command model and analyzers/highlighting:
    - `ConnectCatiaCommandHandler` (`CONNECT_CATIA`) ensures CATIA and an active document are available.
    - `RunWallThicknessCommandHandler`, `RunHoleDiameterCommandHandler`, `RunHoleLdRatioCommandHandler` run the corresponding analyzers and wrap results into `McpResult.Data` as `List<DfmResultItem>`.
    - `HighlightIssueCommandHandler` (`HIGHLIGHT_ISSUE`) accepts a `DfmResultItem` as `McpCommand.Payload`, locates the corresponding CATIA `Shape` in the first body by `TargetName`, selects it, and applies a visual highlight.

- **`DFM.MCP.Analysis` (DFM insight and prompt planning)**
  - `DfmInsightReport` is the high-level summary model used by the UI, consisting of a numeric score, coarse `RiskLevel` (Low/Medium/High), collections of textual `Insights` and `Suggestions`, and per-rule occurrence counts (`RuleCounts`).
  - `DfmInsightEngine` transforms a flat list of `DfmResultItem` into a `DfmInsightReport` by:
    - Aggregating counts per `RuleName`.
    - Computing a score starting from 100 and subtracting penalties derived from `Severity` and `RuleName`, then clamping to `[0, 100]`.
    - Mapping the final score into a `RiskLevel` and generating a small set of rule- and severity-specific insights/suggestions.
  - `PromptToCommandPlanner` maps a free-text prompt into an ordered list of MCP command type strings using keyword heuristics (e.g., prompt mentions of "hole" or "drill" trigger hole-related commands; generic "dfm"/"check"/"analyze" prompts run all supported checks).

## End-to-end flow

1. The WPF UI constructs a `McpCommandRouter` with concrete command handlers from `DFM.MCP.Core` and `DFM.MCP.Catia`.
2. User actions in the UI (buttons or prompt-based workflows) create `McpCommand` instances with appropriate `CommandType` and optional payload and send them to the router.
3. The router looks up the corresponding handler and calls `Execute`, which may talk to CATIA (for analysis/highlighting) and returns an `McpResult` with a `List<DfmResultItem>` in `Data`.
4. The UI stores these issues per rule family, uses `DfmInsightEngine` to derive a `DfmInsightReport`, and renders score, risk level, rule counts, insights, and suggestions.
5. Navigation controls in the UI compute the "current" issue; a `HIGHLIGHT_ISSUE` command is sent with that `DfmResultItem` as payload, allowing the CATIA integration layer to locate and highlight the corresponding feature.

This separation keeps the UI free of CATIA-specific logic while centralizing all CATIA access and DFM rules in `DFM.MCP.Catia`, with `DFM.MCP.Analysis` providing higher-level insight on top of raw rule violations.