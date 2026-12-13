using System.Collections;
using System.Reflection;
using PKHeX.Core;

namespace PKHeX.App.Services;

/// <summary>
/// Inyecta un evento (mystery gift) en el álbum de eventos del save.
/// Usa reflexión porque el acceso al álbum difiere entre generaciones/versiones de PKHeX.Core.
/// </summary>
public static class GiftInjector
{
    public static string TryInject(SaveFile sav, MysteryGift gift)
    {
        try
        {
            // Caso 1: propiedad GiftAlbum (álbum clásico)
            var albumProp = sav.GetType().GetProperty("GiftAlbum");
            if (albumProp?.GetValue(sav) is { } album)
            {
                var gifts = album.GetType().GetProperty("Gifts")?.GetValue(album) as Array;
                if (gifts is not null)
                {
                    int slot = FindEmpty(gifts);
                    if (slot < 0) return "El álbum de eventos está lleno.";
                    gifts.SetValue(gift, slot);
                    SetAlbumFlag(album, gift);
                    if (albumProp.CanWrite) albumProp.SetValue(sav, album);
                    return $"Evento inyectado en la ranura {slot + 1} del álbum.";
                }
            }

            // Caso 2: IMysteryGiftStorage (en el save o en una propiedad suya)
            var storage = FindStorage(sav);
            if (storage is not null)
            {
                var t = storage.GetType();
                int count = Convert.ToInt32(t.GetProperty("GiftCountMax")?.GetValue(storage) ?? 0);
                var getGift = t.GetMethod("GetGift", new[] { typeof(int) });
                var setGift = t.GetMethods().FirstOrDefault(m => m.Name == "SetGift" && m.GetParameters().Length == 2);
                if (count > 0 && getGift is not null && setGift is not null)
                {
                    for (int i = 0; i < count; i++)
                    {
                        var g = getGift.Invoke(storage, new object[] { i });
                        if (!IsEmpty(g)) continue;
                        setGift.Invoke(storage, new object[] { gift, i });
                        var setFlag = t.GetMethod("SetFlag", new[] { typeof(int), typeof(bool) });
                        var cardId = Refl.GetInt(gift, "CardID", -1);
                        if (setFlag is not null && cardId >= 0)
                            setFlag.Invoke(storage, new object[] { cardId, true });
                        return $"Evento inyectado en la ranura {i + 1}.";
                    }
                    return "El almacén de eventos está lleno.";
                }
            }

            return "Este save no expone un álbum de eventos que pueda localizar.\n" + Describe(sav);
        }
        catch (Exception ex)
        {
            var inner = ex is TargetInvocationException { InnerException: { } ie } ? ie : ex;
            return $"No se pudo inyectar: {inner.GetType().Name}: {inner.Message}\n(¿el evento es de otra generación que el save?)";
        }
    }

    private static object? FindStorage(SaveFile sav)
    {
        bool IsStorage(object o) => o.GetType().GetInterfaces().Any(i => i.Name == "IMysteryGiftStorage");
        if (IsStorage(sav)) return sav;
        foreach (var p in sav.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (p.GetIndexParameters().Length != 0) continue;
            object? v;
            try { v = p.GetValue(sav); }
            catch { continue; }
            if (v is not null && IsStorage(v)) return v;
        }
        return null;
    }

    private static int FindEmpty(Array gifts)
    {
        for (int i = 0; i < gifts.Length; i++)
            if (IsEmpty(gifts.GetValue(i))) return i;
        return -1;
    }

    private static bool IsEmpty(object? g)
    {
        if (g is null) return true;
        var v = Refl.GetObj(g, "Empty");
        return v is bool b && b;
    }

    private static void SetAlbumFlag(object album, MysteryGift gift)
    {
        var flags = Refl.GetObj(album, "Flags") as bool[];
        int id = Refl.GetInt(gift, "CardID", -1);
        if (flags is not null && id >= 0 && id < flags.Length)
            flags[id] = true;
    }

    private static string Describe(SaveFile sav)
    {
        var t = sav.GetType();
        var names = t.GetInterfaces().Select(i => i.Name)
            .Concat(t.GetProperties().Select(p => p.Name + ":" + p.PropertyType.Name))
            .Where(n => n.Contains("Gift", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return $"Tipo de save: {t.Name}. Miembros relacionados: {(names.Length == 0 ? "ninguno" : string.Join(", ", names))}";
    }
}
