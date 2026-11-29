using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[AddComponentMenu("Task System/Task UI Item")]
public class TaskUIItem : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("Text displaying the task title and progress.")]
    [SerializeField] private TMP_Text taskText;

    [Tooltip("Image for the checkbox or checkmark icon.")]
    [SerializeField] private Image checkmarkImage;

    [Tooltip("Visual box outline or background.")]
    [SerializeField] private Image checkboxBackground;

    [Header("Styling")]
    [SerializeField] private Color activeTextColor = Color.white;
    [SerializeField] private Color completedTextColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
    [SerializeField] private Color checkmarkActiveColor = new Color(0.2f, 0.9f, 0.4f, 1f);

    [Tooltip("Apply strikethrough (<s>...</s>) when completed?")]
    [SerializeField] private bool applyStrikethrough = true;

    private TaskData boundTask;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>
    /// Binds this UI row to a specific TaskData instance.
    /// </summary>
    public void Bind(TaskData task)
    {
        boundTask = task;
        UpdateVisuals(animate: false);
    }

    /// <summary>
    /// Refreshes the display to reflect the current task state.
    /// </summary>
    public void UpdateVisuals(bool animate = true)
    {
        if (boundTask == null) return;

        string formatted = boundTask.GetFormattedText();

        if (boundTask.isCompleted)
        {
            if (applyStrikethrough)
            {
                taskText.text = $"<s>{formatted}</s>";
            }
            else
            {
                taskText.text = formatted;
            }

            taskText.color = completedTextColor;

            if (checkmarkImage != null)
            {
                checkmarkImage.gameObject.SetActive(true);
                checkmarkImage.color = checkmarkActiveColor;
            }

            if (boundTask.hideOnCompletion)
            {
                StartCoroutine(FadeAndHideRoutine(1.2f));
            }
        }
        else
        {
            taskText.text = formatted;
            taskText.color = activeTextColor;

            if (checkmarkImage != null)
            {
                checkmarkImage.gameObject.SetActive(false);
            }
        }
    }

    private IEnumerator FadeAndHideRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);

        float elapsed = 0f;
        float duration = 0.5f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / duration);
            }
            yield return null;
        }

        gameObject.SetActive(false);
    }
}
