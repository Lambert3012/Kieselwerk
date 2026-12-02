using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;
/// <summary>Pebble book: stand at the mountain foot, pick stones by hand (TestScoopAt) for a while, open the book.</summary>
public static class AlbumCheck
{
    public static async Task<string> Pick(int scoops)
    {
        var g = GameRoot.Instance;
        var s = g.Session;
        s.State.SetLevel("bin", 4);
        var f = s.Field;
        float foot = 5f;
        while (f.SampleHeight(2, foot) < 1.0f && foot < 80f) foot += 0.5f;
        g.Player.Teleport(new Vector3(2f, f.SampleHeight(2, foot - 2.5f) + 0.05f, foot - 2.5f), 0f, 35f);
        await Task.Delay(400);
        var cam = Camera.main.transform;
        for (int i = 0; i < scoops; i++)
        {
            if (s.Economy.BagFull) s.State.bag = 0;
            var ray = new Ray(cam.position, Quaternion.AngleAxis((i % 7 - 3) * 6f, Vector3.up) * cam.forward);
            if (g.Terrain.Raycast(ray, 6f, out var hit)) g.TestScoopAt(hit);
            await Task.Delay(60);
        }
        return $"found {KW.Core.Economy.Album.Found(s.State)} of 10, total {s.State.meta.album.Count} pages";
    }

    public static string Open()
    {
        var g = GameRoot.Instance;
        g.Shop.Open();
        g.Hud.Visible = false;
        g.Shop.Show(KW.Presentation.UI.ShopPanel.Tab.Album);
        return "open";
    }
}
