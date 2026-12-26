using CatchTheFruit;
using UnityEngine;

public static class DriveSkinPicker
{
    public static string OpenAll()
    {
        var tm = ThemeManager.Instance;
        var sp = Object.FindAnyObjectByType<SkinPickerUI>(FindObjectsInactive.Include);
        if (tm == null || sp == null) return "ERROR: Missing ThemeManager or SkinPickerUI";

        tm.ApplyThemeById("blocky_craft");
        sp.OpenTab(SkinSlot.All);
        return $"OK: OpenAll. BG={tm.ActiveBgThemeId}, Basket={tm.ActiveBasketThemeId}, Fruit={tm.ActiveFruitThemeId}";
    }

    public static string ShowMixFruit()
    {
        var tm = ThemeManager.Instance;
        var sp = Object.FindAnyObjectByType<SkinPickerUI>(FindObjectsInactive.Include);
        if (tm == null || sp == null) return "ERROR: Missing ThemeManager or SkinPickerUI";

        // Mix & Match: BG BlockyCraft + Basket SunburstMarket + Fruit PixelArcade!
        tm.ApplyBgThemeById("blocky_craft", save: true);
        tm.ApplyBasketThemeById("sunburst_market", save: true);
        tm.ApplyFruitThemeById("pixel_arcade", save: true);

        sp.OpenTab(SkinSlot.Fruit);
        return $"OK: Mix active! BG={tm.ActiveBgThemeId}, Basket={tm.ActiveBasketThemeId}, Fruit={tm.ActiveFruitThemeId}, IsMixed={tm.IsMixed}, IsOpen={sp.IsOpen}";
    }

    public static string DebugState()
    {
        var sp = Object.FindAnyObjectByType<SkinPickerUI>(FindObjectsInactive.Include);
        if (sp == null) return "NO SkinPickerUI";
        var so = new UnityEditor.SerializedObject(sp);
        var dr = so.FindProperty("drawerRoot")?.objectReferenceValue as GameObject;
        var hA = so.FindProperty("hideWhileOpenA")?.objectReferenceValue as GameObject;
        return $"IsOpen={sp.IsOpen}, drawerRoot={(dr != null ? dr.name + " active=" + dr.activeSelf + " activeInH=" + dr.activeInHierarchy : "NULL")}, hideWhileOpenA={(hA != null ? hA.name + " active=" + hA.activeSelf : "NULL")}";
    }
}
