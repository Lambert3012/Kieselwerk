using System.Linq;
using UnityEngine;

public static class MusicProbe
{
    public static string Go()
    {
        var m = GameObject.Find("Music");
        if (m == null) return "no music object";
        var src = m.GetComponents<AudioSource>();
        return $"sources {src.Length}, playing {src.Count(s => s.isPlaying)}, clips {string.Join(",", src.Where(s => s.isPlaying).Select(s => s.clip.name + "@" + s.volume.ToString("0.000")))}, editor muted {UnityEditor.EditorUtility.audioMasterMute}";
    }
}
