using UnityEngine;

/// <summary>A debug camera beside the player's head, to see the first-person tools from outside.</summary>
public static class SideCam
{
    public static string Place(float right, float fwd, float up)
    {
        var cam = Camera.main.transform;
        var go = GameObject.Find("DbgCam");
        if (go == null) go = new GameObject("DbgCam");
        var c = go.GetComponent<Camera>();
        if (c == null) c = go.AddComponent<Camera>();
        c.enabled = false;
        c.nearClipPlane = 0.02f;
        c.fieldOfView = 45;
        go.transform.position = cam.position + cam.right * right + cam.forward * fwd + Vector3.up * up;
        go.transform.LookAt(cam.position + cam.forward * 0.55f - cam.up * 0.25f);
        return "placed";
    }
}
