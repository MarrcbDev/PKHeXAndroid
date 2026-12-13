using System.Reflection;
using System.Text.RegularExpressions;
using PKHeX.Core;

namespace PKHeX.App.Services;

/// <summary>
/// Diccionario nombre → número de banderas/valores (p. ej. HAIHUEVENT_ID_D30).
/// Se alimenta de (1) recursos de texto embebidos en PKHeX.Core, si existen, y
/// (2) listas que importes tú (.txt/.csv), que se guardan en el dispositivo.
/// </summary>
public static class FlagNames
{
    public sealed record Entry(string Name, int Kind, int Index);

    private static readonly List<Entry> Builtin = [];
    private static readonly List<Entry> Imported = [];
    private static bool _loaded;
    private static readonly Regex Ident = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    public static string Info { get; private set; } = "Sin nombres cargados.";
    public static int Count => Builtin.Count + Imported.Count;

    private static string StorePath
        => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "flag_names.txt");

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        int files = LoadBuiltIn();
        int stored = LoadStored();
        UpdateInfo(files, stored);
    }

    private static void UpdateInfo(int files, int stored)
        => Info = Count == 0
            ? "Sin nombres cargados: PKHeX.Core no trae lista de nombres para este juego. Importa una lista (.txt/.csv)."
            : $"{Builtin.Count} nombres de PKHeX.Core ({files} archivos) + {Imported.Count} importados.";

    // ---------- carga ----------

    private static int LoadBuiltIn()
    {
        int files = 0;
        try
        {
            var asm = typeof(SaveFile).Assembly;
            foreach (var res in asm.GetManifestResourceNames())
            {
                var low = res.ToLowerInvariant();
                bool game = low.Contains("bdsp") || low.Contains("8b") || low.Contains("_bs");
                bool topic = low.Contains("flag") || low.Contains("work") || low.Contains("event") || low.Contains("haihu");
                if (!game || !topic) continue;

                using var s = asm.GetManifestResourceStream(res);
                if (s is null || s.Length > 4_000_000) continue;
                using var r = new StreamReader(s);
                var text = r.ReadToEnd();
                if (text.Length > 0 && text.AsSpan(0, Math.Min(text.Length, 2000)).Contains('\0')) continue;

                int kind = low.Contains("system") || low.Contains("sys") ? 1
                         : low.Contains("work") || low.Contains("const") ? 2 : 0;
                int before = Builtin.Count;
                foreach (var line in text.Split('\n'))
                {
                    var e = ParseLine(line, kind);
                    if (e is not null && !Builtin.Contains(e)) Builtin.Add(e);
                }
                if (Builtin.Count > before) files++;
            }
        }
        catch
        {
            // sin recursos legibles
        }
        return files;
    }

    private static int LoadStored()
    {
        try
        {
            if (!File.Exists(StorePath)) return 0;
            foreach (var line in File.ReadAllLines(StorePath))
            {
                var p = line.Split('\t');
                if (p.Length == 3 && int.TryParse(p[0], out var k) && int.TryParse(p[1], out var i))
                    Imported.Add(new Entry(p[2], k, i));
            }
        }
        catch
        {
            // ignorar archivo dañado
        }
        return Imported.Count;
    }

    // ---------- importación ----------

    public static int Import(string text, int defaultKind)
    {
        EnsureLoaded();
        int kind = defaultKind;
        int added = 0;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                var l = line.ToLowerInvariant();
                kind = l.Contains("work") ? 2 : l.Contains("sys") ? 1 : 0;
                continue;
            }
            var e = ParseLine(line, kind);
            if (e is null) continue;
            Imported.RemoveAll(x => x.Kind == e.Kind && x.Name.Equals(e.Name, StringComparison.OrdinalIgnoreCase));
            Imported.Add(e);
            added++;
        }

        try
        {
            File.WriteAllLines(StorePath, Imported.Select(e => $"{e.Kind}\t{e.Index}\t{e.Name}"));
        }
        catch
        {
            // no se pudo persistir; sigue en memoria
        }
        UpdateInfo(0, Imported.Count);
        return added;
    }

    private static bool TryNum(string t, out int value)
    {
        if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return int.TryParse(t.AsSpan(2), System.Globalization.NumberStyles.HexNumber, null, out value);
        return int.TryParse(t, out value);
    }

    private static Entry? ParseLine(string line, int defaultKind)
    {
        line = line.Trim();
        if (line.Length == 0 || line[0] == '#' || line.StartsWith("//")) return null;

        var toks = Regex.Split(line, @"[\t,;|]+").Select(t => t.Trim().Trim('"')).Where(t => t.Length > 0).ToArray();
        if (toks.Length < 2)
            toks = Regex.Split(line, @"[\s:=]+").Where(t => t.Length > 0).ToArray();

        int? idx = null;
        var idents = new List<string>();
        var others = new List<string>();
        foreach (var t in toks)
        {
            if (idx is null && TryNum(t, out var v)) { idx = v; continue; }
            if (Ident.IsMatch(t)) idents.Add(t); else others.Add(t);
        }
        if (idx is null || idx < 0 || idents.Count == 0) return null;

        var name = idents.FirstOrDefault(t => t.Contains('_') && t == t.ToUpperInvariant())
                   ?? idents.FirstOrDefault(t => t.Contains('_'))
                   ?? idents[0];

        int kind = defaultKind;
        foreach (var t in others.Concat(idents.Where(x => x != name)))
        {
            var l = t.ToLowerInvariant();
            if (l.Contains("work")) { kind = 2; break; }
            if (l.Contains("sys")) { kind = 1; break; }
        }
        return new Entry(name, kind, idx.Value);
    }

    // ---------- búsqueda ----------

    private static IEnumerable<Entry> All => Imported.Concat(Builtin);

    public static Entry? Exact(string q)
        => All.FirstOrDefault(e => e.Name.Equals(q.Trim(), StringComparison.OrdinalIgnoreCase));

    public static List<Entry> Find(string q, int max)
    {
        q = q.Trim();
        if (q.Length == 0) return [];
        return All.Where(e => e.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
            .DistinctBy(e => (e.Kind, e.Index, e.Name.ToUpperInvariant()))
            .OrderByDescending(e => e.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase))
            .ThenBy(e => e.Name.Length)
            .Take(max)
            .ToList();
    }
}
