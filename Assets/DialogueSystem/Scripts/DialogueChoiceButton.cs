using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[RequireComponent(typeof(Button), typeof(LayoutElement))]
public sealed class DialogueChoiceButton : MonoBehaviour, IScrollHandler
{
    [SerializeField] private TMP_Text choiceText;
    [SerializeField] private RectTransform textViewport;
    [SerializeField, Min(1f)] private float maxButtonHeight = 110f;
    [SerializeField, Min(1f)] private float scrollStep = 24f;

    private Button button;
    private int choiceIndex;
    private Action<int> onSelected;
    private float textHeight;
    private float scrollOffset;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    public void Configure(string text, int index, Action<int> callback)
    {
        choiceIndex = index;
        onSelected = callback;
        string label = text ?? "";

        if (index < 10)
        {
            int keyNumber = index == 9 ? 0 : index + 1;
            label = $"{keyNumber}. {label}";
        }

        choiceText.text = label;
        scrollOffset = 0f;
        LayoutElement layout = GetComponent<LayoutElement>();

        // The row uses the prefab's fixed layout width. The stretched
        // viewport's size delta supplies the horizontal and vertical padding.
        float textWidth = Mathf.Max(1f, layout.preferredWidth + textViewport.sizeDelta.x);
        textHeight = Mathf.Ceil(choiceText.GetPreferredValues(
            choiceText.text, textWidth, Mathf.Infinity).y);

        float minimumHeight = Mathf.Max(0f, layout.minHeight);
        layout.preferredHeight = Mathf.Clamp(
            textHeight - textViewport.sizeDelta.y,
            minimumHeight,
            Mathf.Max(minimumHeight, maxButtonHeight));

        UpdateTextRect();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (textViewport != null && choiceText != null)
            UpdateTextRect();
    }

    private void UpdateTextRect()
    {
        float visibleHeight = Mathf.Max(0f, textViewport.rect.height);
        scrollOffset = Mathf.Clamp(scrollOffset, 0f, Mathf.Max(0f, textHeight - visibleHeight));

        RectTransform textRect = choiceText.rectTransform;
        textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(visibleHeight, textHeight));
        textRect.anchoredPosition = new Vector2(0f, scrollOffset);
    }

    public void OnScroll(PointerEventData eventData)
    {
        float wheel = eventData.scrollDelta.y;
        if (eventData.currentInputModule is InputSystemUIInputModule inputModule)
        {
            float deltaPerTick = Mathf.Abs(inputModule.scrollDeltaPerTick);
            if (deltaPerTick > Mathf.Epsilon)
                wheel /= deltaPerTick;
        }
        float maxOffset = Mathf.Max(0f, textHeight - textViewport.rect.height);
        float nextOffset = Mathf.Clamp(scrollOffset - wheel * scrollStep, 0f, maxOffset);

        if (button.IsInteractable() && nextOffset != scrollOffset)
        {
            scrollOffset = nextOffset;
            UpdateTextRect();
            eventData.Use();
            return;
        }

        // uGUI sends the wheel event to the first IScrollHandler in the
        // hierarchy. Forward it only when this button cannot scroll further.
        if (transform.parent != null)
            ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, eventData, ExecuteEvents.scrollHandler);
    }

    private void HandleClick()
    {
        onSelected?.Invoke(choiceIndex);
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(HandleClick);

        onSelected = null;
    }
}
