using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("Task System/Task Manager")]
[DisallowMultipleComponent]
public class TaskManager : MonoBehaviour
{
    public static TaskManager Instance { get; private set; }

    [Header("Initial Tasks Configuration")]
    [Tooltip("List of tasks pre-configured in the scene.")]
    [SerializeField] private List<TaskData> tasks = new List<TaskData>();

    [Header("Audio Feedback")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("Sound played when task progress is made.")]
    [SerializeField] private AudioClip progressSound;
    [Tooltip("Sound played when an entire task is completed.")]
    [SerializeField] private AudioClip taskCompletedSound;
    [Tooltip("Sound played when all tasks in the checklist are finished.")]
    [SerializeField] private AudioClip allTasksCompletedSound;

    [Header("Global Events")]
    public UnityEvent<TaskData> onTaskProgressAdded;
    public UnityEvent<TaskData> onTaskCompleted;
    public UnityEvent onAllTasksCompleted;

    private Dictionary<string, TaskData> taskMap = new Dictionary<string, TaskData>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<TaskData> AllTasks => tasks;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        BuildTaskMap();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void BuildTaskMap()
    {
        taskMap.Clear();
        foreach (var task in tasks)
        {
            if (!string.IsNullOrEmpty(task.taskId))
            {
                taskMap[task.taskId] = task;
            }
        }
    }

    /// <summary>
    /// Register a new task dynamically at runtime.
    /// </summary>
    public void RegisterTask(TaskData newTask)
    {
        if (newTask == null || string.IsNullOrEmpty(newTask.taskId)) return;

        if (!taskMap.ContainsKey(newTask.taskId))
        {
            tasks.Add(newTask);
            taskMap[newTask.taskId] = newTask;
        }
    }

    /// <summary>
    /// Add progress to a task by its taskId (e.g. collecting 1 of 3 items).
    /// </summary>
    public bool AddProgress(string taskId, int amount = 1)
    {
        if (string.IsNullOrEmpty(taskId)) return false;

        if (!taskMap.TryGetValue(taskId, out TaskData task))
        {
            Debug.LogWarning($"[TaskManager] Task with ID '{taskId}' not found.");
            return false;
        }

        if (task.isCompleted) return false;

        bool completed = task.AddProgress(amount);

        if (completed)
        {
            PlaySound(taskCompletedSound);
            onTaskCompleted?.Invoke(task);
            Debug.Log($"[TaskManager] Task '{task.title}' COMPLETED!");

            if (AreAllTasksCompleted())
            {
                PlaySound(allTasksCompletedSound);
                onAllTasksCompleted?.Invoke();
                Debug.Log("[TaskManager] ALL TASKS COMPLETED!");
            }
        }
        else
        {
            PlaySound(progressSound);
            onTaskProgressAdded?.Invoke(task);
            Debug.Log($"[TaskManager] Task '{task.title}' Progress: {task.currentCount}/{task.requiredCount}");
        }

        return true;
    }

    /// <summary>
    /// Directly marks a task as completely finished.
    /// </summary>
    public bool CompleteTask(string taskId)
    {
        if (string.IsNullOrEmpty(taskId)) return false;

        if (taskMap.TryGetValue(taskId, out TaskData task))
        {
            int remaining = task.requiredCount - task.currentCount;
            return AddProgress(taskId, remaining);
        }

        Debug.LogWarning($"[TaskManager] Task with ID '{taskId}' not found.");
        return false;
    }

    /// <summary>
    /// Get a task by its ID.
    /// </summary>
    public TaskData GetTask(string taskId)
    {
        if (string.IsNullOrEmpty(taskId)) return null;
        taskMap.TryGetValue(taskId, out TaskData task);
        return task;
    }

    /// <summary>
    /// Returns the number of tasks that are still incomplete.
    /// </summary>
    public int GetRemainingTasksCount()
    {
        int remaining = 0;
        foreach (var task in tasks)
        {
            if (!task.isCompleted)
                remaining++;
        }
        return remaining;
    }

    /// <summary>
    /// Returns the total number of tasks in the checklist.
    /// </summary>
    public int GetTotalTasksCount()
    {
        return tasks.Count;
    }

    /// <summary>
    /// Returns true if all registered tasks are completed.
    /// </summary>
    public bool AreAllTasksCompleted()
    {
        if (tasks.Count == 0) return false;
        foreach (var task in tasks)
        {
            if (!task.isCompleted)
                return false;
        }
        return true;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
}
