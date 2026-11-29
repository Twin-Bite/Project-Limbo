using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

/// <summary>
/// Professional Typewriter Text system for Unity (optimized for TextMeshPro).
/// Features:
/// - Uses TMP maxVisibleCharacters to avoid layout jitter, word wrapping pop, and broken rich-text tags
/// - Audio clicks/blips with customizable pitch randomization (retro dialogue style)
/// - Punctuation pauses for natural dialogue pacing (. , ! ? etc.)
/// - Blinking terminal/typewriter cursor support (_, |, █)
/// - Skip / fast-forward support
/// - UnityEvents for character typed, start, and completion
/// </summary>
[AddComponentMenu("UI/Typewriter Text")]
[DisallowMultipleComponent]
public class TypewriterText : MonoBehaviour
{
    [Header("Text Source")]
    [Tooltip("The TextMeshPro component to apply the typewriter effect to.")]
    [SerializeField] private TMP_Text tmpText;

    [Header("Speed & Timing")]
    [Tooltip("Typing speed in characters per second.")]
    [Range(5f, 120f)]
    [SerializeField] private float charactersPerSecond = 35f;

    [Tooltip("Extra delay added when encountering long punctuation like '.', '!', '?'")]
    [Range(0f, 1f)]
    [SerializeField] private float longPunctuationPause = 0.35f;

    [Tooltip("Extra delay added when encountering short punctuation like ',', ';', ':'")]
    [Range(0f, 0.5f)]
    [SerializeField] private float shortPunctuationPause = 0.15f;

    [Tooltip("If true, starts typing automatically when enabled/started.")]
    [SerializeField] private bool autoStartOnEnable = true;

    [Tooltip("If auto-starting, initial delay before typing begins (in seconds).")]
    [Range(0f, 3f)]
    [SerializeField] private float startDelay = 0.2f;

    [Header("Blinking Cursor")]
    [Tooltip("Display a blinking cursor symbol at the end of the text while typing or after completion.")]
    [SerializeField] private bool showCursor = true;

    [Tooltip("Cursor character symbol (e.g., '_', '|', '█').")]
    [SerializeField] private string cursorSymbol = "_";

    [Tooltip("Cursor blink rate (cycles per second).")]
    [Range(0.5f, 5f)]
    [SerializeField] private float cursorBlinkRate = 2f;

    [Tooltip("Keep blinking cursor after typing completes?")]
    [SerializeField] private bool keepCursorOnComplete = false;

    [Header("Audio Effects")]
    [Tooltip("AudioSource used to play typing sounds (optional).")]
    [SerializeField] private AudioSource audioSource;

    [Tooltip("Typing sound clip(s). A random clip is selected per keystroke if multiple are assigned.")]
    [SerializeField] private AudioClip[] typingClips;

    [Tooltip("Random pitch range to prevent machine-gun sound repetition.")]
    [Range(0.8f, 1.2f)]
    [SerializeField] private float minPitch = 0.95f;
    [Range(0.8f, 1.3f)]
    [SerializeField] private float maxPitch = 1.05f;

    [Tooltip("Play sound every N characters (1 = every char, 2 = every other char).")]
    [Range(1, 4)]
    [SerializeField] private int audioInterval = 1;

    [Tooltip("Mute typing sound on spaces and line breaks.")]
    [SerializeField] private bool muteOnWhitespace = true;

    [Header("Events")]
    public UnityEvent onTypingStarted;
    public UnityEvent<char> onCharacterTyped;
    public UnityEvent onTypingCompleted;

    // Runtime state
    private Coroutine typingCoroutine;
    private Coroutine cursorCoroutine;
    private string originalBaseText = "";
    private bool isTyping = false;
    private bool isCursorVisible = false;

    public bool IsTyping => isTyping;
    public TMP_Text TargetText => tmpText;

    private void Awake()
    {
        if (tmpText == null)
            tmpText = GetComponent<TMP_Text>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        if (tmpText == null)
            tmpText = GetComponent<TMP_Text>();

        if (autoStartOnEnable && tmpText != null)
        {
            originalBaseText = tmpText.text;
            Play(originalBaseText, startDelay);
        }
    }

    private void OnDisable()
    {
        StopTyping();
    }

    /// <summary>
    /// Start typing the current text of the TMP component.
    /// </summary>
    public void Play()
    {
        if (tmpText == null) return;
        Play(tmpText.text, 0f);
    }

    /// <summary>
    /// Set new text and begin the typewriter animation.
    /// </summary>
    /// <param name="newText">Text to display and type out.</param>
    /// <param name="initialDelay">Optional initial delay before starting.</param>
    public void Play(string newText, float initialDelay = 0f)
    {
        if (tmpText == null) return;

        StopTyping();
        originalBaseText = newText;
        typingCoroutine = StartCoroutine(TypeRoutine(newText, initialDelay));
    }

    /// <summary>
    /// Instantly reveal the full text and stop typing.
    /// </summary>
    public void Skip()
    {
        if (!isTyping) return;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        isTyping = false;

        // Restore clean text without cursor
        tmpText.text = originalBaseText;
        tmpText.maxVisibleCharacters = int.MaxValue;

        if (showCursor && keepCursorOnComplete)
        {
            cursorCoroutine = StartCoroutine(CursorBlinkRoutine());
        }
        else
        {
            StopCursor();
        }

        onTypingCompleted?.Invoke();
    }

    /// <summary>
    /// Completely stop typing and reset visible characters.
    /// </summary>
    public void StopTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        StopCursor();
        isTyping = false;
    }

    private void StopCursor()
    {
        if (cursorCoroutine != null)
        {
            StopCoroutine(cursorCoroutine);
            cursorCoroutine = null;
        }

        isCursorVisible = false;
        if (tmpText != null && !string.IsNullOrEmpty(originalBaseText))
        {
            tmpText.text = originalBaseText;
        }
    }

    private IEnumerator TypeRoutine(string textToType, float initialDelay)
    {
        isTyping = true;
        onTypingStarted?.Invoke();

        // 1. Prepare base text on TMP
        tmpText.text = textToType;
        tmpText.maxVisibleCharacters = 0;
        tmpText.ForceMeshUpdate();

        if (initialDelay > 0f)
        {
            yield return new WaitForSeconds(initialDelay);
        }

        if (showCursor)
        {
            cursorCoroutine = StartCoroutine(CursorBlinkRoutine());
        }

        // Get total visible character count (excluding tags)
        TMP_TextInfo textInfo = tmpText.textInfo;
        int totalVisibleCharacters = textInfo.characterCount;

        float charDelay = 1f / Mathf.Max(1f, charactersPerSecond);
        int audioCounter = 0;

        for (int i = 0; i <= totalVisibleCharacters; i++)
        {
            tmpText.maxVisibleCharacters = i;

            if (i > 0 && i <= totalVisibleCharacters)
            {
                char c = textInfo.characterInfo[i - 1].character;
                onCharacterTyped?.Invoke(c);

                // Audio
                audioCounter++;
                if (audioCounter >= audioInterval)
                {
                    audioCounter = 0;
                    PlayTypingAudio(c);
                }

                // Check for punctuation delays
                float pause = GetPunctuationPause(c);
                if (pause > 0f)
                {
                    yield return new WaitForSeconds(pause);
                }
            }

            yield return new WaitForSeconds(charDelay);
        }

        isTyping = false;

        // Handle end of typing cursor
        if (!keepCursorOnComplete)
        {
            StopCursor();
        }

        onTypingCompleted?.Invoke();
    }

    private float GetPunctuationPause(char c)
    {
        switch (c)
        {
            case '.':
            case '!':
            case '?':
                return longPunctuationPause;
            case ',':
            case ';':
            case ':':
            case '-':
            case '—':
                return shortPunctuationPause;
            default:
                return 0f;
        }
    }

    private void PlayTypingAudio(char c)
    {
        if (audioSource == null || typingClips == null || typingClips.Length == 0) return;
        if (muteOnWhitespace && (char.IsWhiteSpace(c) || c == '\n' || c == '\r')) return;

        AudioClip clip = typingClips[UnityEngine.Random.Range(0, typingClips.Length)];
        if (clip == null) return;

        audioSource.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(clip);
    }

    private IEnumerator CursorBlinkRoutine()
    {
        float interval = 1f / Mathf.Max(0.5f, cursorBlinkRate * 2f);

        while (true)
        {
            isCursorVisible = !isCursorVisible;
            UpdateTextWithCursor();
            yield return new WaitForSeconds(interval);
        }
    }

    private void UpdateTextWithCursor()
    {
        if (tmpText == null) return;

        if (isCursorVisible)
        {
            tmpText.text = originalBaseText + cursorSymbol;
        }
        else
        {
            tmpText.text = originalBaseText;
        }
    }
}
