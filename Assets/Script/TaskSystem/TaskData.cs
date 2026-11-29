using System;
using UnityEngine;

[System.Serializable]
public class TaskData
{
    [Tooltip("Unique identifier for this task (e.g. 'find_key', 'collect_batteries').")]
    public string taskId;

    [Tooltip("User-friendly text displayed in the checklist (e.g. 'Pick up the brass key').")]
    public string title;

    [Tooltip("Target count needed to complete the task (e.g. 1 for simple pickup, 3 for collecting items).")]
    public int requiredCount = 1;

    [Tooltip("Current count achieved.")]
    public int currentCount = 0;

    [Tooltip("Is the task marked completed?")]
    public bool isCompleted = false;

    [Tooltip("Hide or remove this task from the checklist after it is completed?")]
    public bool hideOnCompletion = false;

    public TaskData() { }

    public TaskData(string id, string title, int requiredCount = 1)
    {
        this.taskId = id;
        this.title = title;
        this.requiredCount = Mathf.Max(1, requiredCount);
        this.currentCount = 0;
        this.isCompleted = false;
    }

    /// <summary>
    /// Adds progress. Returns true if this progress completed the task.
    /// </summary>
    public bool AddProgress(int amount = 1)
    {
        if (isCompleted) return false;

        currentCount = Mathf.Clamp(currentCount + amount, 0, requiredCount);
        if (currentCount >= requiredCount)
        {
            isCompleted = true;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Formatted title text with progress (e.g., 'Collect Batteries (2/3)').
    /// </summary>
    public string GetFormattedText()
    {
        if (requiredCount > 1)
        {
            return $"{title} ({currentCount}/{requiredCount})";
        }
        return title;
    }
}
