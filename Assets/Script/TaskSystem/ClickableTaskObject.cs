using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Attach this component to any GameObject with a Collider to make it clickable in 3D/2D,
/// or call Interact() from your player's raycast interaction script.
/// </summary>
[AddComponentMenu("Task System/Clickable Task Object")]
[RequireComponent(typeof(Collider))]
public class ClickableTaskObject : MonoBehaviour
{
    public enum ObjectAfterAction
    {
        None,
        DisableGameObject,
        DestroyGameObject
    }

    [Header("Task Configuration")]
    [Tooltip("The taskId in TaskManager that this object progresses or completes.")]
    [SerializeField] private string targetTaskId;

    [Tooltip("If true, completely finishes the task immediately regardless of required count.")]
    [SerializeField] private bool completeDirectly = false;

    [Tooltip("Amount of progress to add if completeDirectly is false.")]
    [Min(1)]
    [SerializeField] private int progressAmount = 1;

    [Header("Interaction Settings")]
    [Tooltip("Allow direct clicking on this object's Collider using the mouse cursor?")]
    [SerializeField] private bool enableMouseClick = true;

    [Tooltip("Maximum distance from camera to allow clicking (0 = no distance limit).")]
    [SerializeField] private float maxClickDistance = 15f;

    [Tooltip("What happens to this object after it is successfully interacted with.")]
    [SerializeField] private ObjectAfterAction afterAction = ObjectAfterAction.DisableGameObject;

    [Header("Optional Hover Feedback")]
    [Tooltip("Highlight material color on mouse hover.")]
    [SerializeField] private bool highlightOnHover = true;
    [SerializeField] private Color hoverColor = new Color(1.2f, 1.2f, 0.8f, 1f);

    [Header("Events")]
    public UnityEvent onInteracted;

    private Renderer objRenderer;
    private Color originalColor;
    private bool hasInteracted = false;

    public string TargetTaskId
    {
        get => targetTaskId;
        set => targetTaskId = value;
    }

    private void Awake()
    {
        objRenderer = GetComponent<Renderer>();
        if (objRenderer != null && objRenderer.material.HasProperty("_Color"))
        {
            originalColor = objRenderer.material.color;
        }
    }

    private void OnMouseEnter()
    {
        if (!enableMouseClick || hasInteracted || !highlightOnHover || objRenderer == null) return;
        if (objRenderer.material.HasProperty("_Color"))
        {
            objRenderer.material.color = originalColor * hoverColor;
        }
    }

    private void OnMouseExit()
    {
        if (objRenderer == null) return;
        if (objRenderer.material.HasProperty("_Color"))
        {
            objRenderer.material.color = originalColor;
        }
    }

    private void OnMouseDown()
    {
        if (!enableMouseClick || hasInteracted) return;

        // Optional distance check to camera
        if (maxClickDistance > 0f && Camera.main != null)
        {
            float dist = Vector3.Distance(Camera.main.transform.position, transform.position);
            if (dist > maxClickDistance) return;
        }

        Interact();
    }

    /// <summary>
    /// Executes the task interaction. Can be called directly by player Raycast scripts, buttons, or OnMouseDown.
    /// </summary>
    public void Interact()
    {
        if (hasInteracted) return;

        if (TaskManager.Instance == null)
        {
            Debug.LogError("[ClickableTaskObject] No TaskManager found in the scene! Please add a TaskManager.");
            return;
        }

        bool success = false;
        if (completeDirectly)
        {
            success = TaskManager.Instance.CompleteTask(targetTaskId);
        }
        else
        {
            success = TaskManager.Instance.AddProgress(targetTaskId, progressAmount);
        }

        if (success)
        {
            hasInteracted = true;
            onInteracted?.Invoke();

            // Restore color before disable/destroy
            if (objRenderer != null && objRenderer.material.HasProperty("_Color"))
            {
                objRenderer.material.color = originalColor;
            }

            switch (afterAction)
            {
                case ObjectAfterAction.DisableGameObject:
                    gameObject.SetActive(false);
                    break;
                case ObjectAfterAction.DestroyGameObject:
                    Destroy(gameObject);
                    break;
                case ObjectAfterAction.None:
                    // Just stay in scene, but don't allow duplicate interactions
                    break;
            }
        }
    }
}
