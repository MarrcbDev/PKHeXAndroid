using System.Collections;
using System.Reflection;
using PKHeX.Core;

namespace PKHeX.App.Services;

/// <summary>Nombres de formas y lectura/escritura de shiny (por reflexión, tolerante a cambios de PKHeX.Core).</summary>
public static class FormShiny
{
    public static readonly string[] ShinyOptions = ["Normal", "Shiny ★ (estrella)", "Shiny ◆ (cuadrado)"];

    // ---------- Formas ----------
    public static string[] FormNames(object pk, int species, int currentForm)
    {
        var names = TryFormList(pk, species);
        if (names.Length <= 1)
        {
            var pi = Refl.GetObj(pk, "PersonalInfo");
            int fc = pi is null ? 1 : Refl.GetInt(pi, "FormCount", 1);
            names = Enumerable.Range(0, Math.Max(fc, 1)).Select(i => $"Forma {i}").ToArray();
        }
        if (names.Length <= currentForm)
            names = names.Concat(Enumerable.Range(names.Length, currentForm - names.Length + 1).Select(i => $"Forma {i}")).ToArray();
        return names.Select((n, i) => string.IsNullOrWhiteSpace(n) ? (i == 0 ? "Normal" : $"Forma {i}") : n).ToArray();
    }

    private static string[] TryFormList(object pk, int species)
    {
        try
        {
            var m = typeof(FormConverter).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(x => x.Name == "GetFormList" && x.GetParameters().Length == 5);
            if (m is null) return [];
            var gs = typeof(GameInfo).GetMethod("GetStrings", [typeof(string)])?.Invoke(null, ["en"]);
            if (gs is null) return [];
            string[] Field(string n)
            {
                var t = gs.GetType();
                object? v = t.GetField(n)?.GetValue(gs) ?? t.GetProperty(n)?.GetValue(gs);
                return v is IEnumerable e ? e.Cast<object?>().Select(x => x?.ToString() ?? "").ToArray() : [];
            }
            var ps = m.GetParameters();
            var args = new object?[]
            {
                Refl.Conv(ps[0].ParameterType, species),
                Field("types"),
                Field("forms"),
                new[] { "♂", "♀", "-" },
                Refl.GetObj(pk, "Context"),
            };
            var r = m.Invoke(null, args);
            return r is IEnumerable en ? en.Cast<object?>().Select(x => x?.ToString() ?? "").ToArray() : [];
        }
        catch { return []; }
    }

    // ---------- Shiny ----------
    private static (uint pid, int tid, int sid) Ids(object pk)
    {
        uint pid = Convert.ToUInt32(Refl.GetObj(pk, "PID") ?? 0u);
        var pt = Refl.GetObj(pk, "TID16") is not null ? "TID16" : "TID";
        var ps = Refl.GetObj(pk, "SID16") is not null ? "SID16" : "SID";
        return (pid, Refl.GetInt(pk, pt) & 0xFFFF, Refl.GetInt(pk, ps) & 0xFFFF);
    }

    /// <summary>0 = normal, 1 = estrella, 2 = cuadrado.</summary>
    public static int GetKind(object pk)
    {
        var (pid, tid, sid) = Ids(pk);
        int xor = tid ^ sid ^ (int)(pid >> 16) ^ (int)(pid & 0xFFFF);
        return xor == 0 ? 2 : xor < 16 ? 1 : 0;
    }

    public static void SetKind(object pk, int kind)
    {
        if (GetKind(pk) == kind) return;
        var (pid, tid, sid) = Ids(pk);
        uint low = pid & 0xFFFF;
        uint newPid;
        if (kind == 0)
            newPid = pid ^ 0x10000000u; // cambia un bit alto del PID: deja de ser shiny
        else
        {
            uint high = (uint)((tid ^ sid ^ (int)low ^ (kind == 2 ? 0 : 1)) & 0xFFFF);
            newPid = (high << 16) | low;
        }
        Refl.SetValue(pk, "PID", newPid);
    }
}
