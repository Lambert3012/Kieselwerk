using UnityEngine;
public static class TopView
{
    /// <summary>Renders a straight-down view of the hall into a PNG (temporary camera, nothing changes).</summary>
    public static string Go(string path, float cx, float cz, float size)
    {
        var go = new GameObject("TopCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = size * 0.5f;
        cam.transform.position = new Vector3(cx, 16f, cz);   // below the eaves and crane runway (17.8 m); the mountain top is cut off
        cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        cam.nearClipPlane = 0.5f; cam.farClipPlane = 120f;
        var rt = new RenderTexture(1600, 1600, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(1600, 1600, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 1600, 1600), 0, 0);
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(path, t.EncodeToJPG(85));
        Object.DestroyImmediate(go); rt.Release();
        return "ok";
    }
}
