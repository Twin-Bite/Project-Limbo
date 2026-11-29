using System.Collections.Generic;
using UnityEngine;
using TMPro;

[AddComponentMenu("Task System/Task Checklist UI")]
public class TaskChecklistUI : MonoBehaviour
{
    [Header("UI Header & Counters")]
    [Tooltip("Header text (e.g. 'TASKS', 'OBJECTIVES').")]
    [SerializeField] private TMP_Text headerText;

    [Tooltip("Counter text displaying remaining tasks (e.g. 'Remaining: 2/3').")]
    [SerializeField] private TMP_Text counterText;

    [Header("List Container")]
    [Tooltip("Parent transform where task item rows are spawned or listed.")]
    [SerializeField] private Transform itemsContainer;

    [Tooltip("Prefab for an individual task checklist row.")]
    [SerializeField] private TaskUIItem taskItemPrefab;

    [Header("Options")]
    [Tooltip("Text format for the counter. {0} = remaining, {1} = total, {2} = completed.")]
    [SerializeField] private string counterFormat = "Remaining: {0}/{1}";

    [Tooltip("Text displayed when all tasks are complete.")]
    [SerializeField] private string allCompletedText = "All tasks complete!";

    private readonly Dictionary<string, TaskUIItem> spawnedItems = new Dictionary<string, TaskUIItem>();
    private bool isSubscribed = false;

    private void Start()
    {
        SubscribeToTaskManager();
        InitializeChecklist();
    }

    private void OnEnable()
    {
        SubscribeToTaskManager();
    }

    private void OnDisable()
    {
        UnsubscribeFromTaskManager();
    }

    private void SubscribeToTaskManager()
    {
        if (isSubscribed || TaskManager.Instance == null) return;

        TaskManager.Instance.onTaskProgressAdded.AddListener(OnTaskUpdated);
        TaskManager.Instance.onTaskCompleted.AddListener(OnTaskUpdated);
        TaskManager.Instance.onAllTasksCompleted.AddListener(OnAllCompleted);
        isSubscribed = true;
    }

    private void UnsubscribeFromTaskManager()
    {
        if (!isSubscribed || TaskManager.Instance == null) return;

        TaskManager.Instance.onTaskProgressAdded.RemoveListener(OnTaskUpdated);
        TaskManager.Instance.onTaskCompleted.RemoveListener(OnTaskUpdated);
        TaskManager.Instance.onAllTasksCompleted.RemoveListener(OnAllCompleted);
        isSubscribed = false;
    }

    public void InitializeChecklist()
    {
        if (TaskManager.Instance == null)
        {
            Debug.LogWarning("[TaskChecklistUI] No TaskManager found in scene to populate checklist.");
            return;
        }

        SubscribeToTaskManager();

        if (taskItemPrefab != null)
        {
            // Clear any old dynamically spawned items
            foreach (var item in spawnedItems.Values)
            {
                if (item != null)
                    Destroy(item.gameObject);
            }
        }
        spawnedItems.Clear();

        // Check if itemsContainer already has existing child items in scene
        TaskUIItem[] existingChildren = itemsContainer.GetComponentsInChildren<TaskUIItem>(true);
        if (existingChildren.Length > 0 && taskItemPrefab == null)
        {
            // Bind existing scene items to tasks
            var allTasks = TaskManager.Instance.AllTasks;
            for (int i = 0; i < existingChildren.Length && i < allTasks.Count; i++)
            {
                existingChildren[i].Bind(allTasks[i]);
                spawnedItems[allTasks[i].taskId] = existingChildren[i];
            }
        }
        else if (taskItemPrefab != null)
        {
            // Dynamically instantiate prefab for each task
            foreach (var task in TaskManager.Instance.AllTasks)
            {
                TaskUIItem newItem = Instantiate(taskItemPrefab, itemsContainer);
                newItem.gameObject.SetActive(true);
                newItem.Bind(task);
                spawnedItems[task.taskId] = newItem;
            }
        }

        UpdateCounter();
    }

    private void OnTaskUpdated(TaskData task)
    {
        if (task == null) return;

        if (spawnedItems.TryGetValue(task.taskId, out TaskUIItem item))
        {
            item.UpdateVisuals(animate: true);
        }

        UpdateCounter();
    }

    private void OnAllCompleted()
    {
        if (counterText != null)
        {
            counterText.text = allCompletedText;
        }
    }

    public void UpdateCounter()
    {
        if (TaskManager.Instance == null || counterText == null) return;

        int remaining = TaskManager.Instance.GetRemainingTasksCount();
        int total = TaskManager.Instance.GetTotalTasksCount();
        int completed = total - remaining;

        if (remaining == 0 && total > 0)
        {
            counterText.text = allCompletedText;
        }
        else
        {
            counterText.text = string.Format(counterFormat, remaining, total, completed);
        }
    }
}
