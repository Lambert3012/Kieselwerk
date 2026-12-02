using System.Reflection;
using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;
/// <summary>Plan 18 rockslide: undercut the mountain foot in front of the player WITHOUT settling, let the game's
/// per-frame slide steps run, report whether the big-slide moment fired.</summary>
public static class SlideProbe
{
    public static async Task<string> Run(int width, int depth)
    {
        var g = GameRoot.Instance;
        var f = g.Session.Field;
        float foot = 5f;
        while (f.SampleHeight(0, foot) < 1.5f && foot < 80f) foot += 0.5f;
        g.Player.Teleport(new Vector3(0.5f, f.SampleHeight(0.5f, foot - 7f) + 0.05f, foot - 7f), 0f, 12f);
        long taken = 0;
        for (int x = -width; x <= width; x++)
            for (int z = (int)foot; z < (int)foot + depth; z++)
            {
                int q = f.CellAt(x, z);
                if (q >= 0 && f.Count(q) > 0) { taken += f.Count(q); f.Take(q, f.Count(q)); g.Terrain.MarkDug(q); g.Session.Slide.Wake(q); }
            }
        var fa = typeof(GameRoot).GetField("_avalanche", BindingFlags.NonPublic | BindingFlags.Instance);
        var fc = typeof(GameRoot).GetField("_avalancheCd", BindingFlags.NonPublic | BindingFlags.Instance);
        float maxA = 0;
        for (int i = 0; i < 30; i++) { maxA = Mathf.Max(maxA, (float)fa.GetValue(g)); await Task.Delay(50); }
        return $"foot {foot} taken {taken} max avalanche {maxA:0} cd {(float)fc.GetValue(g):0.0}";
    }
}
