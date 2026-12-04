
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class DialogueTextAnimator : MonoBehaviour
{
    [Header("Typewriter")]
    [SerializeField, Min(1f)]
    private float charactersPerSecond = 38f;

    [Header("Long Sentence Scrolling")]
    [SerializeField] private ScrollRect textScrollRect;

    [SerializeField, Range(0.5f, 1f)]
    private float scrollStep = 0.85f;

    [SerializeField, Min(0f)]
    private float extraContentPadding = 12f;

    private TMP_Text textComponent;
    private Coroutine typingCoroutine;
    private List<string> pages = new();

    private bool isPreparing;

    public bool IsTyping { get; private set; }

    public int CurrentPage { get; private set; } = 1;

    public int PageCount => pages.Count;

    public bool HasNextPage => CurrentPage < PageCount;

    public bool CanScrollDown
    {
        get
        {
            if (textComponent == null ||
                textScrollRect == null ||
                textScrollRect.viewport == null)
            {
                return false;
            }

            float extraHeight =
                textComponent.rectTransform.rect.height -
                textScrollRect.viewport.rect.height;

            return extraHeight > 1f &&
                textScrollRect.verticalNormalizedPosition > 0.005f;
        }
    }

    public event Action Completed;
    public event Action ReadingPositionChanged;

    private void Awake()
    {
        textComponent = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        if (textScrollRect != null)
        {
            textScrollRect.onValueChanged.AddListener(
                OnScrollChanged);
        }
    }

    private void OnDisable()
    {
        if (textScrollRect != null)
        {
            textScrollRect.onValueChanged.RemoveListener(
                OnScrollChanged);
        }

        Cancel();
    }

    public void Play(string text)
    {
        Cancel();

        if (textScrollRect == null ||
            textScrollRect.viewport == null ||
            textScrollRect.content != textComponent.rectTransform)
        {
            Debug.LogError(
                "DialogueTextAnimator: configure the Scroll Rect.",
                this);
            return;
        }

        isPreparing = true;

        Canvas.ForceUpdateCanvases();

        // Возвращаем обычную высоту для расчёта страниц.
        textComponent.rectTransform.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            textScrollRect.viewport.rect.height);

        textComponent.overflowMode = TextOverflowModes.Overflow;

        pages = DialogueSentencePaginator.BuildPages(
            textComponent,
            text);

        CurrentPage = 1;
        StartCurrentPage();
    }

    public bool TryNextPage()
    {
        if (IsTyping || !HasNextPage)
            return false;

        CurrentPage++;
        StartCurrentPage();

        return true;
    }

    public bool TryScrollDown()
    {
        if (IsTyping || !CanScrollDown)
            return false;

        float viewportHeight = textScrollRect.viewport.rect.height;

        float extraHeight =
            textComponent.rectTransform.rect.height - viewportHeight;

        float normalizedStep =
            scrollStep * viewportHeight / extraHeight;

        textScrollRect.StopMovement();

        textScrollRect.verticalNormalizedPosition = Mathf.Max(
            0f,
            textScrollRect.verticalNormalizedPosition - normalizedStep);

        ReadingPositionChanged?.Invoke();

        return true;
    }

    private void StartCurrentPage()
    {
        Cancel();
        isPreparing = true;

        string pageText = pages[CurrentPage - 1];

        textComponent.text = pageText;
        textComponent.maxVisibleCharacters = int.MaxValue;

        RectTransform content = textComponent.rectTransform;

        Vector4 margins = textComponent.margin;

        float usableWidth = Mathf.Max(
            1f,
            content.rect.width - margins.x - margins.z);

        float requiredHeight = textComponent.GetPreferredValues(
            pageText,
            usableWidth,
            Mathf.Infinity).y;

        float viewportHeight =
            textScrollRect.viewport.rect.height;

        float contentHeight = Mathf.Max(
            viewportHeight,
            requiredHeight + margins.y + margins.w +
            extraContentPadding);

        // Длинное предложение увеличивает высоту текста,
        // но не высоту видимой области.
        content.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            contentHeight);

        textComponent.maxVisibleCharacters = 0;
        textComponent.ForceMeshUpdate();

        Canvas.ForceUpdateCanvases();

        textScrollRect.StopMovement();
        textScrollRect.verticalNormalizedPosition = 1f;

        int characterCount =
            textComponent.textInfo.characterCount;

        if (characterCount == 0)
        {
            isPreparing = false;
            Finish();
            return;
        }

        IsTyping = true;
        isPreparing = false;

        typingCoroutine = StartCoroutine(
            TypeText(characterCount));
    }

    private IEnumerator TypeText(int characterCount)
    {
        float progress = 0f;

        while (progress < characterCount)
        {
            progress += Time.unscaledDeltaTime *
                charactersPerSecond;

            textComponent.maxVisibleCharacters = Mathf.Min(
                characterCount,
                Mathf.FloorToInt(progress));

            yield return null;
        }

        Finish();
    }

    public void RevealAll()
    {
        if (!IsTyping)
            return;

        Cancel();
        Finish();
    }

    public void Cancel()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        IsTyping = false;
    }

    private void Finish()
    {
        textComponent.maxVisibleCharacters = int.MaxValue;

        typingCoroutine = null;
        IsTyping = false;

        Completed?.Invoke();
    }

    private void OnScrollChanged(Vector2 position)
    {
        if (!isPreparing && !IsTyping)
            ReadingPositionChanged?.Invoke();
    }
}
