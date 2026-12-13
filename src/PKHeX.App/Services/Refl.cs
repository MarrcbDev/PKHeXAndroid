using System.Reflection;

namespace PKHeX.App.Services;

/// <summary>
/// Acceso por reflexión a miembros de PKHeX.Core cuyo tipo exacto cambia entre versiones
/// (ushort vs enum, campo vs propiedad, struct vs clase...).
/// </summary>
public static class Refl
{
    private const BindingFlags F = BindingFlags.Public | BindingFlags.Instance;

    public static object? GetObj(object o, string name)
    {
        var t = o.GetType();
        var p = t.GetProperty(name, F);
        if (p is not null && p.GetIndexParameters().Length == 0)
            return p.GetValue(o);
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
        var p = t.GetProperty(name, F);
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

    private static object Conv(Type t, int v)
        => t.IsEnum ? Enum.ToObject(t, v) : Convert.ChangeType(v, t);
}
