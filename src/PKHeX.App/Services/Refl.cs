using System.Reflection;

namespace PKHeX.App.Services;

/// <summary>
/// Acceso tolerante a miembros de PKHeX.Core cuyo tipo exacto cambia entre versiones.
/// Evita Type.GetProperty(name), que puede lanzar AmbiguousMatchException cuando
/// existen miembros ocultos/redeclarados en la jerarquía.
/// </summary>
public static class Refl
{
    private const BindingFlags F = BindingFlags.Public | BindingFlags.Instance;

    private static PropertyInfo? FindProperty(Type type, string name)
    {
        // Preferir la propiedad declarada en el tipo más derivado.
        for (var current = type; current is not null; current = current.BaseType)
        {
            var matches = current.GetProperties(F | BindingFlags.DeclaredOnly)
                .Where(p => p.Name == name && p.GetIndexParameters().Length == 0)
                .ToArray();
            if (matches.Length > 0)
                return matches.FirstOrDefault(p => p.GetMethod is not null) ?? matches[0];
        }
        return null;
    }

    public static object? GetObj(object o, string name)
    {
        var t = o.GetType();
        var p = FindProperty(t, name);
        if (p?.GetMethod is not null) return p.GetValue(o);
        return t.GetField(name, F)?.GetValue(o);
    }

    public static int GetInt(object o, string name, int def = 0)
    {
        var v = GetObj(o, name);
        if (v is null) return def;
        try { return Convert.ToInt32(v); }
        catch { return def; }
    }

    public static bool SetInt(object o, string name, int value)
    {
        var t = o.GetType();
        var p = FindProperty(t, name);
        if (p is { CanWrite: true })
        {
            p.SetValue(o, Conv(p.PropertyType, value));
            return true;
        }
        var f = t.GetField(name, F);
        if (f is not null)
        {
            f.SetValue(o, Conv(f.FieldType, value));
            return true;
        }
        return false;
    }

    public static object? Invoke(object target, string methodName, params object[] args)
    {
        var methods = target.GetType().GetMethods(F)
            .Where(m => m.Name == methodName && m.GetParameters().Length == args.Length)
            .ToArray();
        foreach (var method in methods)
        {
            try { return method.Invoke(target, args); }
            catch (ArgumentException) { }
        }
        throw new MissingMethodException(target.GetType().FullName, methodName);
    }

    private static object Conv(Type t, int v)
        => t.IsEnum ? Enum.ToObject(t, v) : Convert.ChangeType(v, t);
}
