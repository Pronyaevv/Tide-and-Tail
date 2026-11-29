
using System;
using System.Collections;
using UnityEngine;

public sealed class DialogueWindowAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform dialoguePanel;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Animation")]
    [SerializeField, Min(0.01f)]
    private float openDuration = 0.32f;

    [SerializeField, Min(0.01f)]
    private float closeDuration = 0.24f;

    [SerializeField, Min(0f)]
    private float moveDistance = 14f;

    private Vector2 originalPosition;
    private Coroutine animationCoroutine;
    private bool initialized;

    public bool IsShowing { get; private set; }
    public bool IsFullyOpen { get; private set; }

    public event Action Opened;

    private void Awake()
    {
        if (dialoguePanel == null ||
            canvasGroup == null ||
            canvasGroup.gameObject != dialoguePanel.gameObject)
        {
            Debug.LogError(
                "DialogueWindowAnimator: invalid Inspector references.",
                this);

            enabled = false;
            return;
        }

        originalPosition = dialoguePanel.anchoredPosition;
        initialized = true;

        HideImmediately();
    }

    public void Show()
    {
        if (!initialized || IsShowing)
            return;

        StopAnimation();

        IsShowing = true;
        IsFullyOpen = false;

        dialoguePanel.gameObject.SetActive(true);

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        animationCoroutine = StartCoroutine(Animate(true));
    }

    public void Hide()
    {
        if (!initialized || !IsShowing)
            return;

        StopAnimation();

        IsShowing = false;
        IsFullyOpen = false;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        animationCoroutine = StartCoroutine(Animate(false));
    }

    public void HideImmediately()
    {
        if (!initialized)
            return;

        StopAnimation();

        IsShowing = false;
        IsFullyOpen = false;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        dialoguePanel.anchoredPosition =
            originalPosition + Vector2.down * moveDistance;

        dialoguePanel.gameObject.SetActive(false);
    }

    private IEnumerator Animate(bool opening)
    {
        float startAlpha = canvasGroup.alpha;
        Vector2 startPosition = dialoguePanel.anchoredPosition;

        Vector2 targetPosition = originalPosition;

        if (!opening)
        {
            targetPosition += Vector2.down * moveDistance;
        }

        float targetAlpha = opening ? 1f : 0f;
        float duration = opening ? openDuration : closeDuration;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float eased = opening
                ? 1f - Mathf.Pow(1f - t, 3f)
                : t * t * t;

            canvasGroup.alpha =
                Mathf.Lerp(startAlpha, targetAlpha, eased);

            dialoguePanel.anchoredPosition =
                Vector2.Lerp(startPosition, targetPosition, eased);

            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        dialoguePanel.anchoredPosition = targetPosition;
        animationCoroutine = null;

        if (opening)
        {
            IsFullyOpen = true;

            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;

            Opened?.Invoke();
        }
        else
        {
            dialoguePanel.gameObject.SetActive(false);
        }
    }

    private void StopAnimation()
    {
        if (animationCoroutine == null)
            return;

        StopCoroutine(animationCoroutine);
        animationCoroutine = null;
    }

    private void OnDisable()
    {
        HideImmediately();
    }
}

