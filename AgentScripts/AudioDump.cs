using System.IO;
using System.Text;
using KW.Presentation.Audio;
using UnityEngine;

/// <summary>Agent check for the synthesised sounds: writes every SoundKit clip as WAV (to listen to later) and reports
/// peak, loudness and click risk (start/end level, biggest sample jump) without playing anything.</summary>
public static class AudioDump
{
    public static string Run(string dir)
    {
#if UNITY_EDITOR
        UnityEditor.EditorUtility.audioMasterMute = true;
#endif
        Directory.CreateDirectory(dir);
        var host = new GameObject("AudioDumpHost");
        var kit = SoundKit.Create(host.transform);
        var sb = new StringBuilder();
        sb.AppendLine("clip\tlen_s\tpeak\trms\tstart\tend\tmaxJump");
        foreach (var f in typeof(SoundKit).GetFields())
        {
            if (f.FieldType == typeof(AudioClip)) Dump((AudioClip)f.GetValue(kit), dir, sb);
            else if (f.FieldType == typeof(AudioClip[])) foreach (var c in (AudioClip[])f.GetValue(kit)) Dump(c, dir, sb);
        }
        Object.DestroyImmediate(host);
        File.WriteAllText(Path.Combine(dir, "report.tsv"), sb.ToString());
        return sb.ToString();
    }

    static void Dump(AudioClip c, string dir, StringBuilder sb)
    {
        if (c == null) return;
        var d = new float[c.samples * c.channels];
        c.GetData(d, 0);
        float peak = 0, jump = 0;
        double sq = 0;
        for (int i = 0; i < d.Length; i++)
        {
            peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            sq += d[i] * d[i];
            if (i > 0) jump = Mathf.Max(jump, Mathf.Abs(d[i] - d[i - 1]));
        }
        float rms = (float)System.Math.Sqrt(sq / Mathf.Max(1, d.Length));
        sb.AppendLine($"{c.name}\t{c.length:0.00}\t{peak:0.00}\t{rms:0.000}\t{Mathf.Abs(d[0]):0.000}\t{Mathf.Abs(d[d.Length - 1]):0.000}\t{jump:0.000}");
        WriteWav(Path.Combine(dir, c.name + ".wav"), d, c.frequency, c.channels);
    }

    static void WriteWav(string path, float[] d, int rate, int ch)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = d.Length * 2;
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(rate); w.Write(rate * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
        foreach (var v in d) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
    }
}
