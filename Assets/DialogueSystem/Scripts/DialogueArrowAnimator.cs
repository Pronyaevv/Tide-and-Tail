
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public sealed class DialogueArrowAnimator : MonoBehaviour
{
    [Header("Arrow Animation")]
    [SerializeField, Min(0f)]
    private float moveDistance = 3f;

    [SerializeField, Min(0.1f)]
    private float cycleDuration = 0.9f;

    [SerializeField, Range(0.1f, 1f)]
    private float minimumAlpha = 0.75f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;

    private Vector2 originalPosition;
    private float elapsed;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        originalPosition = rectTransform.anchoredPosition;
        elapsed = 0f;

        canvasGroup.alpha = 1f;
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;

        float phase =
            elapsed / cycleDuration * Mathf.PI * 2f;

        float wave =
            (1f - Mathf.Cos(phase)) * 0.5f;

        rectTransform.anchoredPosition =
            originalPosition + Vector2.up * (wave * moveDistance);

        canvasGroup.alpha =
            Mathf.Lerp(1f, minimumAlpha, wave);
    }

    private void OnDisable()
    {
        if (rectTransform != null)
            rectTransform.anchoredPosition = originalPosition;

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
    }
}
