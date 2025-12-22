namespace DFM.MCP.Models
{
    public class PromptSession
    {
        public PromptIntent Intent { get; set; } = PromptIntent.None;
        public PromptStage Stage { get; set; } = PromptStage.None;

        // =========================
        // WALL_THICKNESS conversation
        // =========================
        public double? MinThicknessMm { get; set; }
        public double? WarningThicknessMm { get; set; }

        // =========================
        // HOLE_DIAMETER conversation
        // =========================
        public HoleManufacturingProcess? HoleProcess { get; set; }
        public double? MinHoleDiameterMm { get; set; }
        public double? WarningHoleDiameterMm { get; set; }

        // Helper
        public void Reset()
        {
            Intent = PromptIntent.None;
            Stage = PromptStage.None;

            // Wall
            MinThicknessMm = null;
            WarningThicknessMm = null;

            // Hole Diameter
            HoleProcess = null;
            MinHoleDiameterMm = null;
            WarningHoleDiameterMm = null;
        }
    }

    public enum PromptIntent
    {
        None,
        WallThickness,
        HoleDiameter,
        HoleLdRatio
    }

    public enum PromptStage
    {
        None,

        // NEW: waiting for Yes after welcome
        Welcome_WaitForConfirmation,

        // MAIN MENU
        Menu_SelectAnalysis,

        // WALL_THICKNESS flow
        Wall_AskDefaultsConfirm,
        Wall_AskMinThickness,
        Wall_AskWarningThickness,
        Wall_ReadyToExecute,

        // HOLE_DIAMETER flow
        HoleDia_SelectProcess,
        HoleDia_AskDefaultsConfirm,
        HoleDia_AskMinDiameter,
        HoleDia_AskWarningDiameter,
        HoleDia_ReadyToExecute
    }


    public enum HoleManufacturingProcess
    {
        ConventionalDrilling, // ~2.5–3.0 mm
        CncProduction,        // ≥3 mm
        ManualDrilling,       // ≥4–5 mm
        MicroDrilling         // <1 mm (special & costly)
    }

}
