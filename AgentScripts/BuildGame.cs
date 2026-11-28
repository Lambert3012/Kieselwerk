public static class BuildGame
{
    /// <summary>Edit Mode only: Windows build into Builds/Windows (same as tools\unity.ps1 build, without closing the editor).</summary>
    public static string Go()
    {
        KW.EditorTools.BuildScript.BuildWindows();
        var exe = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "Builds", "Windows", "Kieselwerk.exe"));
        return System.IO.File.Exists(exe) ? "built " + exe : "build failed";
    }
}
