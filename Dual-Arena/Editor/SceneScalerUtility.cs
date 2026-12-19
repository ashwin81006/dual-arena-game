using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class SceneScalerUtility : EditorWindow {
    [MenuItem("Tools/Batch Set Canvas Scaler & Align UI")]
    static void SetCanvasScalerAndAlign() {
        var sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] {"Assets/Scenes"});
        foreach (var guid in sceneGuids) {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var cs in GameObject.FindObjectsOfType<UnityEngine.UI.CanvasScaler>()) {
                cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                cs.referenceResolution = new Vector2(1920,1080);
                cs.matchWidthOrHeight = 0.5f;
            }
            // Align UI elements: ensure proper anchors for stretch
            foreach (var rect in GameObject.FindObjectsOfType<RectTransform>()) {
                // Simple heuristic: if both left and right anchors are different, set stretch horizontally
                if (rect.anchorMin.x != rect.anchorMax.x) {
                    rect.anchorMin = new Vector2(0, rect.anchorMin.y);
                    rect.anchorMax = new Vector2(1, rect.anchorMax.y);
                }
                // Vertical stretch
                if (rect.anchorMin.y != rect.anchorMax.y) {
                    rect.anchorMin = new Vector2(rect.anchorMin.x, 0);
                    rect.anchorMax = new Vector2(rect.anchorMax.x, 1);
                }
            }
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("All CanvasScalers updated and UI anchored for PC/Android consistency.");
    }
}

