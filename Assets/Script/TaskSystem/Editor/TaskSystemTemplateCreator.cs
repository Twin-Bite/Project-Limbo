using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public static class TaskSystemTemplateCreator
{
    [MenuItem("GameObject/Task System/Create Complete Task Checklist Template", false, 10)]
    public static void CreateTaskSystemTemplate()
    {
        // 1. Create or Find TaskManager
        TaskManager taskManager = Object.FindFirstObjectByType<TaskManager>();
        if (taskManager == null)
        {
            GameObject tmGO = new GameObject("TaskManager");
            taskManager = tmGO.AddComponent<TaskManager>();
            tmGO.AddComponent<AudioSource>();
            Undo.RegisterCreatedObjectUndo(tmGO, "Create TaskManager");
        }

        // Configure default tasks on TaskManager via SerializedObject
        SerializedObject soTM = new SerializedObject(taskManager);
        SerializedProperty tasksProp = soTM.FindProperty("tasks");
        tasksProp.ClearArray();

        AddTaskSerialized(tasksProp, "task_key", "Find the brass key", 1);
        AddTaskSerialized(tasksProp, "task_batteries", "Collect flashlight batteries", 3);
        AddTaskSerialized(tasksProp, "task_radio", "Inspect emergency radio", 1);
        soTM.ApplyModifiedProperties();

        // 2. Ensure Canvas exists
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        GameObject canvasGO;
        if (canvas == null)
        {
            canvasGO = new GameObject("Canvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas");
        }
        else
        {
            canvasGO = canvas.gameObject;
        }

        // 3. Ensure EventSystem exists
        if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(esGO, "Create EventSystem");
        }

        // 4. Create Checklist Panel
        GameObject checklistPanelGO = new GameObject("Task Checklist Window");
        checklistPanelGO.transform.SetParent(canvasGO.transform, false);

        RectTransform panelRT = checklistPanelGO.AddComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(1f, 1f);
        panelRT.anchorMax = new Vector2(1f, 1f);
        panelRT.pivot = new Vector2(1f, 1f);
        panelRT.anchoredPosition = new Vector2(-20f, -20f);
        panelRT.sizeDelta = new Vector2(320f, 240f);

        Image panelBg = checklistPanelGO.AddComponent<Image>();
        panelBg.color = new Color(0.08f, 0.09f, 0.12f, 0.88f);

        TaskChecklistUI checklistUI = checklistPanelGO.AddComponent<TaskChecklistUI>();

        // Header Title Text
        GameObject headerGO = new GameObject("Header");
        headerGO.transform.SetParent(checklistPanelGO.transform, false);
        RectTransform headerRT = headerGO.AddComponent<RectTransform>();
        headerRT.anchorMin = new Vector2(0f, 1f);
        headerRT.anchorMax = new Vector2(1f, 1f);
        headerRT.pivot = new Vector2(0.5f, 1f);
        headerRT.anchoredPosition = new Vector2(0f, -12f);
        headerRT.sizeDelta = new Vector2(280f, 32f);

        TextMeshProUGUI headerTMP = headerGO.AddComponent<TextMeshProUGUI>();
        headerTMP.text = "OBJECTIVES";
        headerTMP.fontSize = 20;
        headerTMP.fontStyle = FontStyles.Bold;
        headerTMP.color = new Color(1f, 0.85f, 0.3f, 1f);

        // Counter Text
        GameObject counterGO = new GameObject("Counter");
        counterGO.transform.SetParent(checklistPanelGO.transform, false);
        RectTransform counterRT = counterGO.AddComponent<RectTransform>();
        counterRT.anchorMin = new Vector2(0f, 1f);
        counterRT.anchorMax = new Vector2(1f, 1f);
        counterRT.pivot = new Vector2(0.5f, 1f);
        counterRT.anchoredPosition = new Vector2(0f, -44f);
        counterRT.sizeDelta = new Vector2(280f, 24f);

        TextMeshProUGUI counterTMP = counterGO.AddComponent<TextMeshProUGUI>();
        counterTMP.text = "Remaining: 3/3";
        counterTMP.fontSize = 15;
        counterTMP.color = new Color(0.8f, 0.85f, 0.9f, 0.8f);

        // Items Container with VerticalLayoutGroup
        GameObject containerGO = new GameObject("Items Container");
        containerGO.transform.SetParent(checklistPanelGO.transform, false);
        RectTransform containerRT = containerGO.AddComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0f, 0f);
        containerRT.anchorMax = new Vector2(1f, 1f);
        containerRT.pivot = new Vector2(0.5f, 0.5f);
        containerRT.offsetMin = new Vector2(15f, 15f);
        containerRT.offsetMax = new Vector2(-15f, -75f);

        VerticalLayoutGroup vlg = containerGO.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childControlHeight = true;
        vlg.childControlWidth = true;

        // 5. Create 3 Sample Task Item Rows
        CreateSampleTaskRow(containerGO.transform, "task_key", "Find the brass key");
        CreateSampleTaskRow(containerGO.transform, "task_batteries", "Collect flashlight batteries (0/3)");
        CreateSampleTaskRow(containerGO.transform, "task_radio", "Inspect emergency radio");

        // Hook up TaskChecklistUI serialized fields
        SerializedObject soUI = new SerializedObject(checklistUI);
        soUI.FindProperty("headerText").objectReferenceValue = headerTMP;
        soUI.FindProperty("counterText").objectReferenceValue = counterTMP;
        soUI.FindProperty("itemsContainer").objectReferenceValue = containerGO.transform;
        soUI.ApplyModifiedProperties();

        // 6. Spawn Sample 3D Clickable Objects in front of camera
        Vector3 camPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        Vector3 camForward = Camera.main != null ? Camera.main.transform.forward : Vector3.forward;

        GameObject rootInteractables = new GameObject("Demo Clickable Tasks");
        rootInteractables.transform.position = camPos + camForward * 4f;

        Create3DClickableItem(rootInteractables.transform, PrimitiveType.Cube, "Clickable_Key", new Vector3(-2f, 0f, 0f), "task_key", 1, new Color(1f, 0.85f, 0.2f));
        Create3DClickableItem(rootInteractables.transform, PrimitiveType.Cylinder, "Clickable_Battery_1", new Vector3(-0.7f, 0f, 0f), "task_batteries", 1, new Color(0.2f, 0.7f, 1f));
        Create3DClickableItem(rootInteractables.transform, PrimitiveType.Cylinder, "Clickable_Battery_2", new Vector3(0.5f, 0f, 0f), "task_batteries", 1, new Color(0.2f, 0.7f, 1f));
        Create3DClickableItem(rootInteractables.transform, PrimitiveType.Cylinder, "Clickable_Battery_3", new Vector3(1.7f, 0f, 0f), "task_batteries", 1, new Color(0.2f, 0.7f, 1f));
        Create3DClickableItem(rootInteractables.transform, PrimitiveType.Sphere, "Clickable_Radio", new Vector3(3f, 0f, 0f), "task_radio", 1, new Color(1f, 0.3f, 0.3f));

        Undo.RegisterCreatedObjectUndo(checklistPanelGO, "Create Task Checklist Window");
        Undo.RegisterCreatedObjectUndo(rootInteractables, "Create Clickable Tasks");

        Selection.activeGameObject = checklistPanelGO;
        EditorGUIUtility.PingObject(checklistPanelGO);

        Debug.Log("[Task System] Successfully spawned Complete Task Checklist Template! Press Play and click on the 3D objects to see the checklist tick off!");
    }

    private static void AddTaskSerialized(SerializedProperty arrayProp, string id, string title, int required)
    {
        arrayProp.arraySize++;
        SerializedProperty elem = arrayProp.GetArrayElementAtIndex(arrayProp.arraySize - 1);
        elem.FindPropertyRelative("taskId").stringValue = id;
        elem.FindPropertyRelative("title").stringValue = title;
        elem.FindPropertyRelative("requiredCount").intValue = required;
        elem.FindPropertyRelative("currentCount").intValue = 0;
        elem.FindPropertyRelative("isCompleted").boolValue = false;
        elem.FindPropertyRelative("hideOnCompletion").boolValue = false;
    }

    private static void CreateSampleTaskRow(Transform parent, string taskId, string defaultText)
    {
        GameObject rowGO = new GameObject($"TaskRow_{taskId}");
        rowGO.transform.SetParent(parent, false);

        RectTransform rowRT = rowGO.AddComponent<RectTransform>();
        rowRT.sizeDelta = new Vector2(0f, 28f);

        HorizontalLayoutGroup hlg = rowGO.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childForceExpandHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childControlHeight = true;
        hlg.childControlWidth = false;

        // Checkbox box
        GameObject boxGO = new GameObject("Checkbox");
        boxGO.transform.SetParent(rowGO.transform, false);
        RectTransform boxRT = boxGO.AddComponent<RectTransform>();
        boxRT.sizeDelta = new Vector2(22f, 22f);
        Image boxImg = boxGO.AddComponent<Image>();
        boxImg.color = new Color(0.25f, 0.28f, 0.35f, 1f);

        // Checkmark inside box
        GameObject checkGO = new GameObject("Checkmark");
        checkGO.transform.SetParent(boxGO.transform, false);
        RectTransform checkRT = checkGO.AddComponent<RectTransform>();
        checkRT.anchorMin = Vector2.zero;
        checkRT.anchorMax = Vector2.one;
        checkRT.offsetMin = new Vector2(3f, 3f);
        checkRT.offsetMax = new Vector2(-3f, -3f);
        Image checkImg = checkGO.AddComponent<Image>();
        checkImg.color = new Color(0.2f, 0.95f, 0.45f, 1f);
        checkGO.SetActive(false); // initially uncompleted

        // Text label
        GameObject labelGO = new GameObject("Label");
        labelGO.transform.SetParent(rowGO.transform, false);
        RectTransform labelRT = labelGO.AddComponent<RectTransform>();
        labelRT.sizeDelta = new Vector2(240f, 24f);
        TextMeshProUGUI labelTMP = labelGO.AddComponent<TextMeshProUGUI>();
        labelTMP.text = defaultText;
        labelTMP.fontSize = 15;
        labelTMP.alignment = TextAlignmentOptions.MidlineLeft;
        labelTMP.color = Color.white;

        // TaskUIItem component
        TaskUIItem uiItem = rowGO.AddComponent<TaskUIItem>();
        SerializedObject so = new SerializedObject(uiItem);
        so.FindProperty("taskText").objectReferenceValue = labelTMP;
        so.FindProperty("checkmarkImage").objectReferenceValue = checkImg;
        so.FindProperty("checkboxBackground").objectReferenceValue = boxImg;
        so.ApplyModifiedProperties();
    }

    private static void Create3DClickableItem(Transform parent, PrimitiveType type, string name, Vector3 localPos, string taskId, int progress, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * 0.75f;

        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = color;
            rend.material = mat;
        }

        ClickableTaskObject clickable = go.AddComponent<ClickableTaskObject>();
        clickable.TargetTaskId = taskId;
    }
}
