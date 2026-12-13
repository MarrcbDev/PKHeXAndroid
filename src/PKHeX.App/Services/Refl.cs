using System.Reflection;

namespace PKHeX.App.Services;

/// <summary>
/// Acceso por reflexión a miembros de PKHeX.Core cuyo tipo exacto cambia entre versiones
/// (ushort vs enum, campo vs propiedad, struct vs clase, miembros "new" que ocultan a la base...).
/// </summary>
public static class Refl
{
    private const BindingFlags F = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    private static PropertyInfo? FindProp(Type type, string name)
    {
        for (var t = type; t is not null; t = t.BaseType)
        {
            var p = t.GetProperties(F).FirstOrDefault(x => x.Name == name && x.GetIndexParameters().Length == 0);
            if (p is not null) return p;
        }
        return null;
    }

    private static FieldInfo? FindField(Type type, string name)
    {
        for (var t = type; t is not null; t = t.BaseType)
        {
            var f = t.GetFields(F).FirstOrDefault(x => x.Name == name);
            if (f is not null) return f;
        }
        return null;
    }

    public static object? GetObj(object o, string name)
    {
        var t = o.GetType();
        var p = FindProp(t, name);
        if (p is not null && p.CanRead) return p.GetValue(o);
        return FindField(t, name)?.GetValue(o);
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
        var p = FindProp(t, name);
        if (p is { CanWrite: true })
        {
            p.SetValue(o, Conv(p.PropertyType, value));
            return true;
        }
        var f = FindField(t, name);
        if (f is not null)
        {
            f.SetValue(o, Conv(f.FieldType, value));
            return true;
        }
        return false;
    }

    public static object Conv(Type t, object v)
    {
        if (t == typeof(bool)) return Convert.ToBoolean(v);
        if (t.IsEnum) return Enum.ToObject(t, Convert.ToInt32(v));
        return Convert.ChangeType(v, t);
    }

    private static object Conv(Type t, int v) => Conv(t, (object)v);
}
