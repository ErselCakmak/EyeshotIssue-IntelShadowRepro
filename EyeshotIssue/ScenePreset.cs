namespace EyeshotIssue;

internal enum ScenePreset
{
    DenseBrepInserts,
    SingleBrepInsert,
    ExplodedBreps
}

internal static class ScenePresetExtensions
{
    public static string ToDisplayName(this ScenePreset preset) =>
        preset switch
        {
            ScenePreset.DenseBrepInserts => "Dense BRep Inserts",
            ScenePreset.SingleBrepInsert => "Single BRep Insert",
            ScenePreset.ExplodedBreps => "Exploded BReps",
            _ => preset.ToString()
        };
}
