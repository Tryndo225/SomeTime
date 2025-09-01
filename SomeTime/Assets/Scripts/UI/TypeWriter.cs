using System.Collections;
using UnityEngine;
using TMPro;

public class TypewriterEffect : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private TMP_Text targetText;

    [Header("Content")]
    [TextArea(3, 10)][SerializeField] private string textToType = "";

    [Header("Speed")]
    [Tooltip("Normal typing speed (characters per second).")]
    [SerializeField] private float charsPerSecond = 40f;

    [Tooltip("How much faster after skip is triggered.")]
    [SerializeField] private float skipMultiplier = 8f;

    [Tooltip("Extra pause after punctuation when NOT skipped.")]
    [SerializeField] private float punctuationPause = 0.08f;

    [SerializeField] private bool useUnscaledTime = false;

    [Header("Behavior")]
    [SerializeField] private bool startOnEnable = true;

    [SerializeField] private bool allowSkipWithMouse = true;
    [Range(0, 2)][SerializeField] private int skipMouseButton = 0; // 0=LMB,1=RMB,2=MMB

    [Header("Scene")]
    [SerializeField] private bool changeSceneWhenFinished = false;

    [SerializeField, ShowIf(nameof(changeSceneWhenFinished))] private SceneAssetHelper nextScene;

    private Coroutine typingRoutine;
    private bool skipLockedFast = false;   // becomes true after first click, stays until end

    private bool _finished = false;

    private void Reset()
    {
        targetText = GetComponent<TMP_Text>();
    }

    private void Awake()
    {
        if (!targetText) targetText = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        if (startOnEnable) Begin();
    }

    private void Update()
    {
        if (_finished)
        {
            if (SkipClickedThisFrame() && changeSceneWhenFinished && nextScene != null)
            {
                SceneManagement.Instance.ChangeScene(nextScene);
            }
        }
        // one-time toggle to fast-forward
        if (!skipLockedFast && allowSkipWithMouse && SkipClickedThisFrame())
            skipLockedFast = true;
    }

    /// <summary>Starts typing using inspector text (or existing TMP text if empty).</summary>
    public void Begin()
    {
        string source = string.IsNullOrEmpty(textToType) && targetText ? targetText.text : textToType;
        StartTyping(source);
    }

    /// <summary>Starts typing a provided string.</summary>
    public void StartTyping(string newText)
    {
        if (!targetText) return;

        // set final text first; reveal via maxVisibleCharacters (TMP handles rich text correctly)
        targetText.text = newText;
        targetText.ForceMeshUpdate();
        targetText.maxVisibleCharacters = 0;

        skipLockedFast = false;

        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeRoutine());
    }

    /// <summary>Public API: programmatically trigger the fast-forward (same as clicking).</summary>
    public void TriggerSkip()
    {
        skipLockedFast = true;
    }

    private IEnumerator TypeRoutine()
    {
        yield return null; // let TMP build textInfo

        targetText.ForceMeshUpdate();
        int total = targetText.textInfo.characterCount;
        float baseDelay = charsPerSecond > 0 ? 1f / charsPerSecond : 0f;

        for (int shown = 0; shown <= total; shown++)
        {
            targetText.maxVisibleCharacters = shown;

            if (shown < total && baseDelay > 0f)
            {
                float delay = baseDelay / (skipLockedFast ? Mathf.Max(1f, skipMultiplier) : 1f);

                // add punctuation pause only when NOT skipping
                if (!skipLockedFast)
                {
                    char c = SafeCharAtVisible(targetText, shown);
                    if (c == '.' || c == ',' || c == '!' || c == '?' || c == ':' || c == ';')
                        delay += punctuationPause;
                }

                if (useUnscaledTime) yield return new WaitForSecondsRealtime(delay);
                else yield return new WaitForSeconds(delay);
            }
            else
            {
                _finished = true;
                yield return null; // final frame / zero-speed safety
            }
        }
    }

    private char SafeCharAtVisible(TMP_Text tmp, int visibleIndex)
    {
        var info = tmp.textInfo;
        if (visibleIndex < 0 || visibleIndex >= info.characterCount) return '\0';
        var ch = info.characterInfo[visibleIndex];
        int strIndex = ch.index;
        if (strIndex < 0 || strIndex >= tmp.text.Length) return '\0';
        return tmp.text[strIndex];
    }

    private bool SkipClickedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null) return false;
        return skipMouseButton switch
        {
            1 => mouse.rightButton.wasPressedThisFrame,
            2 => mouse.middleButton.wasPressedThisFrame,
            _ => mouse.leftButton.wasPressedThisFrame,
        };
#else
        return Input.GetMouseButtonDown(skipMouseButton);
#endif
    }
}