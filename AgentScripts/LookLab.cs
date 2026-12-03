using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Design pass: try light/grade presets live in Play Mode (nothing is saved).</summary>
public static class LookLab
{
    static float F(string[] a, int i) => float.Parse(a[i], CultureInfo.InvariantCulture);

    /// <summary>"key=value" pairs separated by ';' e.g. "exp=0.1;con=20;sat=8;dens=0.002;floor=1"</summary>
    public static string Set(string spec)
    {
        var vol = Object.FindFirstObjectByType<Volume>();
        var p = vol.profile;   // instance copy in play mode
        p.TryGet(out ColorAdjustments ca);
        p.TryGet(out Bloom bloom);
        p.TryGet(out ShadowsMidtonesHighlights smh);
        p.TryGet(out WhiteBalance wb);
        p.TryGet(out Vignette vig);
        p.TryGet(out Tonemapping tone);
        var sun = RenderSettings.sun;
        var volGo = GameObject.Find("VolumetricLight");
        var vm = volGo != null ? volGo.GetComponent<MeshRenderer>().sharedMaterial : null;
        string log = "";
        foreach (var kv in spec.Split(';'))
        {
            if (string.IsNullOrWhiteSpace(kv)) continue;
            var parts = kv.Split('=');
            string k = parts[0].Trim();
            var v = parts[1].Split(',');
            switch (k)
            {
                case "exp": ca.postExposure.Override(F(v, 0)); break;
                case "con": ca.contrast.Override(F(v, 0)); break;
                case "sat": ca.saturation.Override(F(v, 0)); break;
                case "filter": ca.colorFilter.Override(new Color(F(v, 0), F(v, 1), F(v, 2))); break;
                case "temp": wb.temperature.Override(F(v, 0)); break;
                case "tint": wb.tint.Override(F(v, 0)); break;
                case "bloom": bloom.intensity.Override(F(v, 0)); break;
                case "bthr": bloom.threshold.Override(F(v, 0)); break;
                case "vig": vig.intensity.Override(F(v, 0)); break;
                case "aces": tone.mode.Override(F(v, 0) > 0 ? TonemappingMode.ACES : TonemappingMode.Neutral); break;
                case "sh": smh.shadows.Override(new Vector4(F(v, 0), F(v, 1), F(v, 2), F(v, 3))); break;
                case "mid": smh.midtones.Override(new Vector4(F(v, 0), F(v, 1), F(v, 2), F(v, 3))); break;
                case "hi": smh.highlights.Override(new Vector4(F(v, 0), F(v, 1), F(v, 2), F(v, 3))); break;
                case "sun": sun.intensity = F(v, 0); break;
                case "suncol": sun.color = new Color(F(v, 0), F(v, 1), F(v, 2)); break;
                case "sunrot": sun.transform.rotation = Quaternion.Euler(F(v, 0), F(v, 1), 0); break;
                case "amb":
                    RenderSettings.ambientSkyColor = new Color(F(v, 0), F(v, 1), F(v, 2));
                    RenderSettings.ambientEquatorColor = new Color(F(v, 3), F(v, 4), F(v, 5));
                    RenderSettings.ambientGroundColor = new Color(F(v, 6), F(v, 7), F(v, 8));
                    break;
                case "fogcol": RenderSettings.fogColor = new Color(F(v, 0), F(v, 1), F(v, 2)); break;
                case "fog": RenderSettings.fogStartDistance = F(v, 0); RenderSettings.fogEndDistance = F(v, 1); break;
                case "dens": if (vm) vm.SetFloat("_Density", F(v, 0)); break;
                case "floor": if (vm) vm.SetFloat("_FloorBoost", F(v, 0)); break;
                case "vstr": if (vm) vm.SetFloat("_Strength", F(v, 0)); break;
                case "vtint": if (vm) vm.SetColor("_Tint", new Color(F(v, 0), F(v, 1), F(v, 2))); break;
                default: log += " ?" + k; break;
            }
        }
        DynamicGI.UpdateEnvironment();
        return "ok" + log + (vm ? $" dens={vm.GetFloat("_Density")} str={vm.GetFloat("_Strength")}" : " novol") + $" sunrot={sun.transform.eulerAngles}";
    }
}
