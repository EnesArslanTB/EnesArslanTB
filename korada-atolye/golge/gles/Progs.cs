// Notes every program the game builds and the kinds of numbers its vertex inputs get, in the form golge.py reads. Several runs (all quality levels) go into one file.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json;

namespace Korada.Three.Host
{
    public sealed class Progs
    {
        readonly Dictionary<string, (string vs, string fs, HashSet<string> seen)> all = new Dictionary<string, (string, string, HashSet<string>)>();
        /// <summary>Call it with every DrawCall (GpuGles.Drawn) or with a program alone.</summary>
        public void Add(GpuProgram p, DrawCall d = null)
        {
            if (!all.TryGetValue(p.key, out var e)) all[p.key] = e = (p.vs, p.fs, new HashSet<string>()); if (d == null) return; var l = new List<string>();
            for (int i = 0; i < d.inputCount; i++)
            {
                var a = d.inputs[i].at; if (a == null) { l.Add(d.inputs[i].name + ":?:const"); continue; } string t = Type.GetTypeCode(a.Store.array.GetType().GetElementType()) switch { TypeCode.Single => "FLOAT", TypeCode.Byte => "UNSIGNED_BYTE", TypeCode.SByte => "BYTE", TypeCode.UInt16 => "UNSIGNED_SHORT", TypeCode.Int16 => "SHORT", _ => "OTHER" };
                l.Add(d.inputs[i].name + ":x:" + a.itemSize + "x" + t + (a.normalized ? "n" : "") + " s" + (a.data?.stride ?? a.itemSize) + " o" + a.offset + " d" + a.divisor);
            }
            e.seen.Add(string.Join(" ; ", l));
        }
        /// <summary>Writes the file; what an earlier run left in it is kept.</summary>
        public void Save(string file)
        {
            if (File.Exists(file)) using (var j = JsonDocument.Parse(File.ReadAllBytes(file))) foreach (var e in j.RootElement.GetProperty("progs").EnumerateArray()) { string vs = e.GetProperty("vs").GetString(), fs = e.GetProperty("fs").GetString(), k = vs + "\u0001" + fs; if (!all.TryGetValue(k, out var o)) all[k] = o = (vs, fs, new HashSet<string>()); foreach (var s in e.GetProperty("seen").EnumerateArray()) o.seen.Add(s.GetString()); }
            File.WriteAllText(file, JsonSerializer.Serialize(new { progs = all.Values.Select(x => new { x.vs, x.fs, seen = x.seen.ToArray() }) }));
        }
        public int Count => all.Count;
    }
}
