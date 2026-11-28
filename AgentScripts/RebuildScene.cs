public static class RebuildScene
{
    /// <summary>Edit Mode only: regenerates materials + the slice scene (same as Kieselwerk/Build Slice Scene).</summary>
    public static string Go()
    {
        KW.EditorTools.SliceBuilder.Build();
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
    }
}
