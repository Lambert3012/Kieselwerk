using System.Collections.Generic;
using System.IO;
using System.Linq;
using KW.Presentation;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Design pass 03.12.: renders every machine/station model as a cut-out 3/4 portrait for the fleet cards
/// (Assets/_Game/Resources/Fleet/<id>.png). Play Mode; the models stand far outside the hall for the shot.
/// </summary>
public static class FleetPortraits
{
    public static string Go(float yaw, float pitch)
    {
        var g = GameRoot.Instance;
        var mats = new Dictionary<string, Material>();
        foreach (var m in g.MachineMaterials) if (m != null) mats[m.name.Replace("M_", "")] = m;
        var dir = "Assets/_Game/Resources/Fleet";
        Directory.CreateDirectory(dir);
        var all = g.MachinePrefabs.Select(p => (p, p.name.Replace("Machine_", "")))
            .Concat(g.StationPrefabs.Select(p => (p, "st_" + p.name.Replace("Station_", "")))).ToList();
        var camGo = new GameObject("PortraitCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.fieldOfView = 24f;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 500f;
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = false;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        const int W = 640, H = 400;
        var rt = new RenderTexture(W * 2, H * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        cam.targetTexture = rt;
        var origin = new Vector3(3000, 400, 3000);
        string log = "";
        foreach (var (prefab, id) in all)
        {
            var go = Object.Instantiate(prefab, origin, Quaternion.identity);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    var key = arr[i] == null ? "" : arr[i].name.Replace(" (Instance)", "");
                    arr[i] = mats.TryGetValue(key, out var mm) ? mm : (mats.TryGetValue("Metal_Grey", out var gg) ? gg : arr[i]);
                }
                r.sharedMaterials = arr;
            }
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float radius = b.extents.magnitude;
            var rot = Quaternion.Euler(pitch, yaw, 0);
            float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.0f;   // roomy; tools/textures/fleet_crop.py fits the cut-out afterwards
            cam.transform.rotation = rot;
            cam.transform.position = b.center - rot * Vector3.forward * dist;
            cam.Render();
            RenderTexture.active = rt;
            var big = new Texture2D(W * 2, H * 2, TextureFormat.RGBA32, false);
            big.ReadPixels(new Rect(0, 0, W * 2, H * 2), 0, 0);
            big.Apply();
            RenderTexture.active = null;
            // 2x2 box downsample (soft edges), un-premultiply nothing: URP writes straight alpha for opaque geometry
            var outTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var src = big.GetPixels32();
            var dst = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int r = 0, gg2 = 0, bb = 0, a = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        var c = src[(y * 2 + (k >> 1)) * W * 2 + x * 2 + (k & 1)];
                        r += c.r * c.a; gg2 += c.g * c.a; bb += c.b * c.a; a += c.a;
                    }
                    dst[y * W + x] = a == 0 ? new Color32(0, 0, 0, 0) : new Color32((byte)(r / a), (byte)(gg2 / a), (byte)(bb / a), (byte)(a / 4));
                }
            outTex.SetPixels32(dst);
            File.WriteAllBytes($"{dir}/{id}.png", outTex.EncodeToPNG());
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(big);
            Object.DestroyImmediate(outTex);
            log += id + " ";
        }
        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        rt.Release();
        return log;
    }
}
