using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;
public static class SlotSpinCheck
{
    /// <summary>Spins once on the container page, waits until done, returns the page's result symbols.</summary>
    public static async Task<string> Spin()
    {
        var g = GameRoot.Instance;
        g.Session.State.money = 500;
        g.Shop.Open();
        g.Shop.Show(KW.Presentation.UI.ShopPanel.Tab.Slots);
        KW.Core.Economy.SlotSpin res = default;
        System.Action<KW.Core.Economy.SlotSpin> h = s => res = s;
        g.Shop.Slots.Started += h;
        g.Shop.Slots.TrySpin();
        float t0 = Time.realtimeSinceStartup;
        while (g.Shop.Slots.Busy && Time.realtimeSinceStartup - t0 < 30f) await Task.Delay(100);
        g.Shop.Slots.Started -= h;
        await Task.Delay(2500);   // the drums run on to the result
        g.Shop.Close();
        g.Player.Teleport(new Vector3(-18.7f, 0.05f, -15.75f), 90f, 14f);
        var syms = g.Session.Config.slots.symbols;
        return $"{syms[res.A].id} {syms[res.B].id} {syms[res.C].id} win {res.Win}";
    }
}
