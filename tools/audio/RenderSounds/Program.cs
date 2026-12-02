using System;
using System.IO;
using KW.Presentation.Audio;

// Writes every synthesised clip as 16-bit mono WAV and prints peak, RMS and length (clipping / silence check).
string dir = args.Length > 0 ? args[0] : "sounds";
Directory.CreateDirectory(dir);
foreach (var group in new[] { ("slot", SlotSounds.All()), ("juice", JuiceSounds.All()) })
    foreach (var (name, data) in group.Item2)
    {
        string path = Path.Combine(dir, $"{group.Item1}_{name}.wav");
        Write(path, data);
        double peak = 0, sum = 0; bool bad = false;
        foreach (var v in data) { peak = Math.Max(peak, Math.Abs(v)); sum += v * v; if (float.IsNaN(v)) bad = true; }
        Console.WriteLine($"{group.Item1}_{name,-14} {data.Length / 44100.0,5:0.00} s  peak {peak:0.00}  rms {Math.Sqrt(sum / data.Length):0.000}{(bad ? "  NaN!" : "")}");
    }

static void Write(string path, float[] d)
{
    using var w = new BinaryWriter(File.Create(path));
    int bytes = d.Length * 2;
    w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
    w.Write(System.Text.Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(44100); w.Write(44100 * 2); w.Write((short)2); w.Write((short)16);
    w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
    foreach (var v in d) w.Write((short)Math.Clamp((int)Math.Round(v * 32767), -32768, 32767));
}
