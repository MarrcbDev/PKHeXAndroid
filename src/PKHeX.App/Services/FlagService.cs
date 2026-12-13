using System.Reflection;
using PKHeX.Core;

namespace PKHeX.App.Services;

/// <summary>Banderas de evento / sistema / valores de trabajo (FlagWork) por reflexión.</summary>
public static class FlagService
{
    public static readonly string[] KindNames = { "Evento", "Sistema", "Work" };
    private static readonly string[] GetNames = { "GetFlag", "GetSystemFlag", "GetWork" };
    private static readonly string[] SetNames = { "SetFlag", "SetSystemFlag", "SetWork" };

    public static object? Find(SaveFile sav) => Refl.GetObj(sav, "FlagWork");

    private static MethodInfo? FindMethod(object fw, string name, int args)
        => fw.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(m => m.Name == name && m.GetParameters().Length == args);

    public static bool TryGet(object fw, int kind, int index, out int value, out string? error)
    {
        value = 0;
        error = null;
        var m = FindMethod(fw, GetNames[kind], 1);
        if (m is null) { error = $"No existe {GetNames[kind]} en {fw.GetType().Name}."; return false; }
        try
        {
            var arg = Refl.Conv(m.GetParameters()[0].ParameterType, index);
            var r = m.Invoke(fw, new[] { arg });
            value = r is bool b ? (b ? 1 : 0) : Convert.ToInt32(r);
            return true;
        }
        catch (TargetInvocationException) { error = "Índice fuera de rango."; return false; }
        catch (Exception ex) { error = ex.Message; return false; }
    }

    public static bool TrySet(object fw, int kind, int index, int value, out string? error)
    {
        error = null;
        var m = FindMethod(fw, SetNames[kind], 2);
        if (m is null) { error = $"No existe {SetNames[kind]} en {fw.GetType().Name}."; return false; }
        try
        {
            var ps = m.GetParameters();
            m.Invoke(fw, new[] { Refl.Conv(ps[0].ParameterType, index), Refl.Conv(ps[1].ParameterType, value) });
            return true;
        }
        catch (TargetInvocationException) { error = "Índice fuera de rango."; return false; }
        catch (Exception ex) { error = ex.Message; return false; }
    }

    /// <summary>Cuenta cuántos índices válidos hay (lee hasta que falla o llega al tope).</summary>
    public static int Count(object fw, int kind, int cap = 8192)
    {
        int n = 0;
        while (n < cap && TryGet(fw, kind, n, out _, out _)) n++;
        return n;
    }

    public static string Describe(object fw)
    {
        var names = fw.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(m => m.Name).Distinct();
        return $"{fw.GetType().Name}: {string.Join(", ", names)}";
    }

    public record Diff(int Kind, int Index, int Reference, int Current);

    public static List<Diff> Compare(object current, object reference)
    {
        var list = new List<Diff>();
        for (int kind = 0; kind < 3; kind++)
        {
            int n = Math.Min(Count(current, kind), Count(reference, kind));
            for (int i = 0; i < n; i++)
            {
                if (!TryGet(current, kind, i, out var a, out _)) break;
                if (!TryGet(reference, kind, i, out var b, out _)) break;
                if (a != b) list.Add(new Diff(kind, i, b, a));
            }
        }
        return list;
    }
}
