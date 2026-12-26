using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CleanDuplicateMenuObjects
{
    public static string CleanAndVerify()
    {
        var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null) return "No Canvas";

        var toDestroy = new List<GameObject>();
        foreach (var tr in canvas.GetComponentsInChildren<Transform>(true))
        {
            if (tr == null) continue;
            if (tr.name == "ModeSelectorDeck")
            {
                // Keep the NEW deck (it has Btn_AnotherMode/Title == "MODES")
                var amTitle = tr.Find("CasualMainActionList/Btn_AnotherMode/Title")?.GetComponent<TMP_Text>();
                if (amTitle == null || amTitle.text != "MODES")
                {
                    toDestroy.Add(tr.gameObject);
                }
            }
            else if (tr.name == "SkinPickerDrawer")
            {
                // Keep the NEW drawer (it has TabBar)
                if (tr.Find("TabBar") == null)
                {
                    toDestroy.Add(tr.gameObject);
                }
            }
        }

        int removed = 0;
        foreach (var go in toDestroy)
        {
            if (go != null)
            {
                Object.DestroyImmediate(go);
                removed++;
            }
        }

        // Verify zero remaining forbidden Unicode symbols in TMP_Text
        var bad = new List<string>();
        foreach (var t in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            string s = t.text ?? string.Empty;
            if (s.Contains("\u2715") || s.Contains("\u25B6") || s.Contains("\u25B8") || s.Contains("\u2190") || s.Contains("\u25A1") || s.Contains("\u2713"))
            {
                bad.Add($"{t.transform.parent?.name}/{t.name}: {s}");
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        return $"Removed {removed} old duplicate objects. Remaining bad glyphs: {bad.Count}" + (bad.Count > 0 ? "\n" + string.Join("\n", bad) : "");
    }
}
