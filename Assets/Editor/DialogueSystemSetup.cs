using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Builds the dialogue GameObject hierarchy in the open scene:
//
// DialogueSystem            (DialogueRunner)
// ├─ TaskManager            (TaskManager)
// └─ DialogueCanvas         (Canvas, CanvasScaler, DialogueView)
//    └─ Panel               (Image)
//       ├─ Speaker          (Text)
//       ├─ Body             (Text)
//       └─ Choices          (Text)
public static class DialogueSystemSetup{
    [MenuItem("Echoes/Create Dialogue System")]
    static void Create(){
        if(Object.FindFirstObjectByType<DialogueRunner>() != null){
            Debug.LogWarning("DialogueSystem already exists in this scene.");
            return;
        }

        GameObject root = new GameObject("DialogueSystem");
        Undo.RegisterCreatedObjectUndo(root, "Create Dialogue System");

        GameObject tasksObject = new GameObject("TaskManager");
        tasksObject.transform.SetParent(root.transform, false);
        tasksObject.AddComponent<TaskManager>();

        GameObject canvasObject = new GameObject("DialogueCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(root.transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
        Stretch(panel.GetComponent<RectTransform>(), new Vector2(0.1f, 0.03f), new Vector2(0.9f, 0.33f));

        Text speaker = CreateText("Speaker", panel.transform, new Vector2(0.03f, 0.78f), new Vector2(0.97f, 0.97f), 38, FontStyle.Bold);
        Text body = CreateText("Body", panel.transform, new Vector2(0.03f, 0.45f), new Vector2(0.97f, 0.78f), 34, FontStyle.Normal);
        Text choices = CreateText("Choices", panel.transform, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.45f), 30, FontStyle.Normal);

        DialogueView view = canvasObject.AddComponent<DialogueView>();
        SerializedObject viewObject = new SerializedObject(view);
        viewObject.FindProperty("panel").objectReferenceValue = panel;
        viewObject.FindProperty("speakerText").objectReferenceValue = speaker;
        viewObject.FindProperty("bodyText").objectReferenceValue = body;
        viewObject.FindProperty("choicesText").objectReferenceValue = choices;
        viewObject.ApplyModifiedPropertiesWithoutUndo();

        DialogueRunner runner = root.AddComponent<DialogueRunner>();
        SerializedObject runnerObject = new SerializedObject(runner);
        runnerObject.FindProperty("view").objectReferenceValue = view;
        runnerObject.FindProperty("player").objectReferenceValue = Object.FindFirstObjectByType<Player>();
        runnerObject.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    static Text CreateText(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, int size, FontStyle style){
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        Stretch(textObject.GetComponent<RectTransform>(), anchorMin, anchorMax);

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = style;
        text.color = Color.white;
        text.alignment = TextAnchor.UpperLeft;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax){
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
