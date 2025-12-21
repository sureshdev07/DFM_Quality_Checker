namespace DFM.MCP.Models
{
    public class PromptSession
    {
        public PromptIntent Intent { get; set; } = PromptIntent.None;
        public PromptStage Stage { get; set; } = PromptStage.None;

        // For WALL_THICKNESS conversation
        public double? MinThicknessMm { get; set; }
        public double? WarningThicknessMm { get; set; }

        // Helper
        public void Reset()
        {
            Intent = PromptIntent.None;
            Stage = PromptStage.None;
            MinThicknessMm = null;
            WarningThicknessMm = null;
        }
    }

    public enum PromptIntent
    {
        None,
        WallThickness
        // Later: HoleDiameter, HoleLdRatio
    }

    public enum PromptStage
    {
        None,

        // MAIN MENU
        Menu_SelectAnalysis,

        // WALL_THICKNESS flow
        Wall_AskDefaultsConfirm,
        Wall_AskMinThickness,
        Wall_AskWarningThickness,
        Wall_ReadyToExecute
    }

}
