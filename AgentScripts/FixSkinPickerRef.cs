using CatchTheFruit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FixSkinPickerRef
{
    public static string Execute()
    {
        var all = Object.FindObjectsByType<SkinPickerUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        SkinPickerUI good = null;
        int removed = 0;

        foreach (var sp in all)
        {
            var so = new SerializedObject(sp);
            var dr = so.FindProperty("drawerRoot")?.objectReferenceValue as GameObject;
            if (dr != null && good == null)
            {
                good = sp;
            }
            else if (dr == null)
            {
                Object.DestroyImmediate(sp);
                removed++;
            }
        }

        if (good != null)
        {
            var ui = Object.FindAnyObjectByType<UIManager>(FindObjectsInactive.Include);
            if (ui != null)
            {
                var uiSo = new SerializedObject(ui);
                uiSo.FindProperty("skinPickerUI").objectReferenceValue = good;
                uiSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        return $"Total found={all.Length}, Removed orphan={removed}, Good={(good != null ? good.gameObject.name : "NULL")}";
    }
}
