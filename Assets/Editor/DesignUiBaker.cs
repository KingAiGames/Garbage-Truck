using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-shot editor command: turns the code-built design screens into real scene objects.
// The generated sprites and typeface are saved as assets by UiKit while the hierarchy is built,
// so every reference in the saved scene points at a real asset.
public static class DesignUiBaker
{
    [MenuItem("Tools/Garbage Truck/Bake Editable UI Into Scene")]
    private static void Bake()
    {
        MainMenu menu = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
        if (menu == null)
        {
            EditorUtility.DisplayDialog("Bake UI",
                "No MainMenu component found in the open scene.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        menu.BakeDesignUiEditor();

        if (menu.uiRoot == null)
        {
            EditorUtility.DisplayDialog("Bake UI",
                "The UI was not baked. Check the Console for the reason.", "OK");
            return;
        }

        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        EditorSceneManager.SaveScene(menu.gameObject.scene);

        Selection.activeGameObject = menu.uiRoot;
        EditorGUIUtility.PingObject(menu.uiRoot);
        Debug.Log("[DesignUiBaker] Screens saved into '" + menu.gameObject.scene.name + "'.");
    }
}
