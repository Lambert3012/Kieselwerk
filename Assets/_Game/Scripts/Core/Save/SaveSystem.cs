using System;
using System.IO;
using System.IO.Compression;
using KW.Core.Economy;
using KW.Core.World;

namespace KW.Core.Save
{
    /// <summary>
    /// Save file = JSON header (version, state) produced by the host's JSON serializer plus the pebble counts
    /// as a compressed binary blob. Core stays serializer-agnostic: Unity passes JsonUtility, tests pass System.Text.Json.
    /// </summary>
    [Serializable]
    public class SaveFile
    {
        public const int CurrentVersion = 4;   // 4 = belt lines + station bunkers keep their stones; 3 = carry by hand first; 2 = the 5-million mountain
        public int version = CurrentVersion;
        public string savedAtUtc;
        public int fieldSize;
        public long fieldTotal;
        public string countsGzipBase64;
        public GameState state;
    }

    public static class SaveSystem
    {
        public static SaveFile Capture(GameState state, PebbleField field, DateTime nowUtc)
        {
            return new SaveFile
            {
                version = SaveFile.CurrentVersion,
                savedAtUtc = nowUtc.ToString("o"),
                fieldSize = field.N,
                fieldTotal = field.Total,
                countsGzipBase64 = PackCounts(field.CopyCounts()),
                state = state,
            };
        }

        /// <summary>Applies a loaded save to a freshly generated field. Throws <see cref="InvalidDataException"/> if it is damaged.</summary>
        public static GameState Restore(SaveFile file, PebbleField field)
        {
            if (file == null) throw new InvalidDataException("empty save");
            if (file.version == 1)
                throw new InvalidDataException("save from the old 25-million mountain - starting the new 5-million mountain");
            if (file.version < 1 || file.version > SaveFile.CurrentVersion)
                throw new InvalidDataException("unsupported save version " + file.version);
            if (file.state == null) throw new InvalidDataException("save without state");
            if (file.version == 2 && file.state.Level("bin") >= 0)
                file.state.SetLevel("bin", file.state.Level("bin") + 2);   // the old bucket (level 0) is level 2 now
            if (file.fieldSize == field.N && !string.IsNullOrEmpty(file.countsGzipBase64))
            {
                var counts = UnpackCounts(file.countsGzipBase64, field.CellCount);
                long sum = 0;
                foreach (var c in counts) sum += c;
                if (sum != file.fieldTotal) throw new InvalidDataException("pebble total mismatch (damaged save)");
                field.LoadCounts(counts);
            }
            if (file.state.bag < 0 || double.IsNaN(file.state.money) || file.state.money < 0)
                throw new InvalidDataException("invalid state values");
            return file.state;
        }

        public static string PackCounts(int[] counts)
        {
            using var ms = new MemoryStream();
            using (var gz = new GZipStream(ms, CompressionLevel.Optimal, true))
            using (var bw = new BinaryWriter(gz))
            {
                bw.Write(counts.Length);
                foreach (var c in counts) bw.Write(c);
            }
            return Convert.ToBase64String(ms.ToArray());
        }

        public static int[] UnpackCounts(string b64, int expected)
        {
            try
            {
                using var ms = new MemoryStream(Convert.FromBase64String(b64));
                using var gz = new GZipStream(ms, CompressionMode.Decompress);
                using var br = new BinaryReader(gz);
                int n = br.ReadInt32();
                if (n != expected) throw new InvalidDataException($"count array has {n} cells, expected {expected}");
                var r = new int[n];
                for (int i = 0; i < n; i++) r[i] = br.ReadInt32();
                return r;
            }
            catch (FormatException e) { throw new InvalidDataException("bad base64", e); }
            catch (EndOfStreamException e) { throw new InvalidDataException("truncated counts", e); }
        }
    }
}
