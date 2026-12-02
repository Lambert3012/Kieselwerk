using System.Reflection;
public static class ReelAngles
{
    public static string Get()
    {
        var f = typeof(KW.Presentation.GameRoot).GetField("_reelAngle", BindingFlags.NonPublic | BindingFlags.Instance);
        var a = (float[])f.GetValue(KW.Presentation.GameRoot.Instance);
        return a[0] + " " + a[1] + " " + a[2];
    }
}
