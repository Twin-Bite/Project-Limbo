using UnityEngine;
using UnityEditor;
using TMPro;

[CustomEditor(typeof(TypewriterText))]
public class TypewriterTextEditor : Editor
{
    private string testInputText = "Incoming transmission... All units be advised, anomaly detected at Sector 4.";

    public override void OnInspectorGUI()
    {
        TypewriterText typewriter = (TypewriterText)target;

        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox(
            "Typewriter Text Effect for TextMeshPro.\n" +
            "• Optimized character-by-character reveal without layout reflow\n" +
            "• Supports audio blips, punctuation pauses, and skip functionality",
            MessageType.Info);
        EditorGUILayout.Space(4);

        // Playmode & Editor Testing Controls
        EditorGUILayout.LabelField("Testing & Controls", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        GUI.enabled = Application.isPlaying;

        if (GUILayout.Button(typewriter.IsTyping ? "Restart Type" : "Play Text", GUILayout.Height(28)))
        {
            typewriter.Play();
        }

        if (GUILayout.Button("Skip to End", GUILayout.Height(28)))
        {
            typewriter.Skip();
        }

        if (GUILayout.Button("Stop", GUILayout.Height(28)))
        {
            typewriter.StopTyping();
        }

        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play Mode to test the typing effect live with audio.", MessageType.None);
        }

        EditorGUILayout.Space(8);
        DrawDefaultInspector();
    }

    [MenuItem("GameObject/UI/Typewriter Text (TMP)", false, 20)]
    public static void CreateTypewriterTextObject(MenuCommand menuCommand)
    {
        // 1. Ensure Canvas exists
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        GameObject canvasGO;

        if (canvas == null)
        {
            canvasGO = new GameObject("Canvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas");
        }
        else
        {
            canvasGO = canvas.gameObject;
        }

        // 2. Ensure EventSystem exists
        if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(esGO, "Create EventSystem");
        }

        // 3. Create Typewriter Text GameObject
        GameObject go = new GameObject("Typewriter Text (TMP)");
        GameObject parent = menuCommand.context as GameObject;
        if (parent == null || parent.GetComponentInParent<Canvas>() == null)
        {
            parent = canvasGO;
        }

        GameObjectUtility.SetParentAndAlign(go, parent);

        RectTransform rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(600, 150);
        rect.anchoredPosition = Vector2.zero;

        // TextMeshProUGUI
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = "Incoming transmission... All units be advised, anomaly detected at Sector 4.";
        tmp.fontSize = 28;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.enableWordWrapping = true;
        tmp.color = new Color(0.9f, 0.95f, 1f, 1f);

        // TypewriterText component
        TypewriterText typewriter = go.AddComponent<TypewriterText>();

        // Optional AudioSource for click sounds
        AudioSource audioSource = go.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        Undo.RegisterCreatedObjectUndo(go, "Create Typewriter Text");
        Selection.activeGameObject = go;
        EditorGUIUtility.PingObject(go);

        Debug.Log("[Typewriter] Created Typewriter Text GameObject under Canvas!");
    }
}
