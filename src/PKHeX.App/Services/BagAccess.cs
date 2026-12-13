using System.Collections;
using System.Reflection;
using PKHeX.Core;

namespace PKHeX.App.Services;

/// <summary>
/// Acceso a la mochila (PlayerBag) por reflexión: la API cambió y ya no se asigna SaveFile.Inventory;
/// ahora se edita la bolsa y se vuelca al save.
/// </summary>
public static class BagAccess
{
    public static List<object> Pouches(object bag)
    {
        var list = new List<object>();
        var src = Refl.GetObj(bag, "Pouches") as IEnumerable ?? bag as IEnumerable;
        if (src is null) return list;
        foreach (var p in src)
            if (p is not null) list.Add(p);
        return list;
    }

    /// <summary>Vuelca la bolsa al save. Devuelve null si todo fue bien, o un mensaje de error.</summary>
    public static string? Commit(object bag, SaveFile sav)
    {
        try
        {
            var savType = sav.GetType();
            string[] names = { "CopyTo", "Save", "Write", "Apply", "Store", "SetTo" };
            var candidates = bag.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.IsAssignableFrom(savType))
                .ToList();

            var method = candidates.FirstOrDefault(m => names.Contains(m.Name)) ?? candidates.FirstOrDefault();
            if (method is null)
            {
                var all = bag.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Select(m => m.Name + "(" + string.Join(",", m.GetParameters().Select(p => p.ParameterType.Name)) + ")");
                return $"No encontré cómo guardar la mochila ({bag.GetType().Name}). Métodos: {string.Join(", ", all)}";
            }

            method.Invoke(bag, new object[] { sav });
            return null;
        }
        catch (Exception ex)
        {
            var inner = ex is TargetInvocationException { InnerException: { } ie } ? ie : ex;
            return $"Error al guardar la mochila: {inner.Message}";
        }
    }
}
