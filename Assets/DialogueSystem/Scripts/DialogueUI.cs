
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class DialogueUI : MonoBehaviour, IPointerClickHandler
{
    [Header("Dialogue")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private DialogueTextAnimator textAnimator;
    [SerializeField] private ScrollRect dialogueTextScrollRect;

    [Header("Manager")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private DialogueWindowAnimator windowAnimator;

    [Header("Continuation")]
    [SerializeField] private Button continueButton;
    [SerializeField] private GameObject continueArrow;

    [Header("Choices")]
    [SerializeField] private GameObject choicesContainer;
    [SerializeField] private DialogueChoiceButton choiceButtonPrefab;
    [SerializeField] private RectTransform choiceRowPrefab;

    private readonly List<DialogueChoiceButton> activeButtons = new();
    private readonly List<RectTransform> activeRows = new();

    private const float BlockGap = 16f;
    private const float MinChoicePanelHeight = 240f;
    private const float ArrowSpace = 44f;

    private RectTransform speechBlock;
    private ScrollRect choicesScrollRect;
    private VerticalLayoutGroup choicesLayout;
    private bool isConfigured;

    private void Awake()
    {
        if (choicesContainer != null)
            choicesScrollRect = choicesContainer.GetComponent<ScrollRect>();

        if (continueButton != null)
            speechBlock = continueButton.transform.parent as RectTransform;

        if (choicesScrollRect != null && choicesScrollRect.content != null)
            choicesLayout = choicesScrollRect.content.GetComponent<VerticalLayoutGroup>();

        isConfigured = ValidateReferences();

        if (!isConfigured)
        {
            enabled = false;
            return;
        }

        HideDialogueImmediately();
    }

    private bool ValidateReferences()
    {
        if (dialoguePanel == null ||
            speakerNameText == null ||
            dialogueText == null ||
            textAnimator == null ||
            dialogueManager == null ||
            continueButton == null ||
            speechBlock == null ||
            continueArrow == null ||
            choicesContainer == null ||
            choicesScrollRect == null ||
            choicesScrollRect.viewport == null ||
            choicesLayout == null ||
            windowAnimator == null ||
            dialogueTextScrollRect == null ||
            dialogueTextScrollRect.viewport == null ||
            choiceButtonPrefab == null ||
            choiceRowPrefab == null)
        {
            Debug.LogError(
                "DialogueUI: missing references in Inspector.",
                this);

            return false;
        }

        Transform panel = dialoguePanel.transform;

        if (!choicesContainer.transform.IsChildOf(panel) ||
            !speechBlock.IsChildOf(panel) ||
            speechBlock == panel ||
            !dialogueTextScrollRect.transform.IsChildOf(speechBlock) ||
            !continueArrow.transform.IsChildOf(panel))
        {
            Debug.LogError(
                "DialogueUI: some UI elements are outside DialoguePanel.",
                this);

            return false;
        }

        return true;
    }

    private void OnEnable()
    {
        if (!isConfigured)
            return;

        dialogueManager.NodeChanged += OnNodeChanged;
        dialogueManager.DialogueEnded += HideDialogue;

        textAnimator.Completed += OnTextCompleted;

        windowAnimator.Opened += OnWindowOpened;

        textAnimator.ReadingPositionChanged += OnReadingPositionChanged;

        continueButton.onClick.AddListener(RequestContinue);

        if (dialogueManager.IsDialogueActive)
        {
            OnNodeChanged(dialogueManager.CurrentNode);
        }
    }

    private void OnDisable()
    {
        if (dialogueManager != null)
        {
            dialogueManager.NodeChanged -= OnNodeChanged;
            dialogueManager.DialogueEnded -= HideDialogue;
        }

        if (windowAnimator != null)
            windowAnimator.Opened -= OnWindowOpened;

        if (textAnimator != null)
            textAnimator.Completed -= OnTextCompleted;

        if (textAnimator != null)
            textAnimator.ReadingPositionChanged -= OnReadingPositionChanged;

        if (continueButton != null)
            continueButton.onClick.RemoveListener(RequestContinue);

        HideDialogueImmediately();
    }

    private void OnNodeChanged(DialogueNode node)
    {
        if (!isConfigured || node == null)
            return;

        textAnimator.Cancel();
        dialogueText.text = string.Empty;

        ClearChoices();
        choicesContainer.SetActive(false);
        continueArrow.SetActive(false);

        continueButton.interactable = false;

        speakerNameText.text = node.SpeakerName ?? "";

        if (!windowAnimator.IsShowing)
        {
            LayoutDialogueBlocks(node.Text, node.ChoiceCount > 0);
            windowAnimator.Show();
        }

        if (windowAnimator.IsFullyOpen)
            BeginTyping(node.Text);
    }

    private void OnWindowOpened()
    {
        if (!isConfigured ||
            !dialogueManager.IsDialogueActive ||
            dialogueManager.CurrentNode == null)
        {
            return;
        }

        BeginTyping(dialogueManager.CurrentNode.Text);
    }

    private void BeginTyping(string text)
    {
        LayoutDialogueBlocks(text, dialogueManager.CurrentNode.ChoiceCount > 0);
        continueButton.interactable = true;
        textAnimator.Play(text);

    }


    private void LayoutDialogueBlocks(string text, bool hasChoices)
    {
        RectTransform root = (RectTransform)dialoguePanel.transform;
        RectTransform textArea = (RectTransform)dialogueTextScrollRect.transform;
        RectTransform answersArea = (RectTransform)choicesContainer.transform;
        float halfGap = BlockGap * 0.5f;

        // Apply the width before measuring the line or starting pagination.
        speechBlock.anchorMin = new Vector2(0f, 1f);
        speechBlock.anchorMax = new Vector2(hasChoices ? 0.5f : 1f, 1f);
        speechBlock.pivot = new Vector2(0.5f, 1f);
        speechBlock.anchoredPosition = new Vector2(hasChoices ? -halfGap * 0.5f : 0f, 0f);
        speechBlock.sizeDelta = new Vector2(hasChoices ? -halfGap : 0f, speechBlock.sizeDelta.y);

        float headerHeight = -textArea.anchoredPosition.y;
        float maxTextHeight = Mathf.Max(48f, Mathf.Min(
            260f, root.rect.height - headerHeight - ArrowSpace));

        Vector4 margins = dialogueText.margin;
        float textWidth = Mathf.Max(1f, dialogueTextScrollRect.viewport.rect.width - margins.x - margins.z);
        float preferredHeight = dialogueText.GetPreferredValues(text, textWidth, Mathf.Infinity).y;
        float textHeight = Mathf.Clamp(
            Mathf.Ceil(preferredHeight + margins.y + margins.w) + 12f,
            48f, maxTextHeight);

        float speechHeight = headerHeight + textHeight + ArrowSpace;
        if (hasChoices)
        {
            speechHeight = Mathf.Max(speechHeight, Mathf.Min(MinChoicePanelHeight, root.rect.height));
            textHeight = speechHeight - headerHeight - ArrowSpace;

            // The scene instance has older RectTransform overrides.
            answersArea.anchorMin = new Vector2(0.5f, 1f);
            answersArea.anchorMax = Vector2.one;
            answersArea.pivot = new Vector2(0.5f, 1f);
            answersArea.anchoredPosition = new Vector2(halfGap * 0.5f, 0f);
            answersArea.sizeDelta = new Vector2(-halfGap, speechHeight);
        }

        textArea.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, textHeight);
        speechBlock.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, speechHeight);
    }

    private void OnTextCompleted()
    {
        if (!isConfigured ||
            !dialogueManager.IsDialogueActive ||
            !windowAnimator.IsFullyOpen ||
            textAnimator.IsTyping)
        {
            return;
        }

        DialogueNode node = dialogueManager.CurrentNode;

        if (node == null)
            return;

        // Ещё есть текст ниже или следующая страница.
        if (textAnimator.CanScrollDown ||
            textAnimator.HasNextPage)
        {
            continueButton.interactable = true;
            continueArrow.SetActive(true);
            return;
        }

        if (node.ChoiceCount > 0)
        {
            // Не создаём кнопки повторно при прокрутке.
            if (activeButtons.Count == 0)
                ShowChoices(node);

            continueButton.interactable = false;
            continueArrow.SetActive(false);
        }
        else
        {
            continueButton.interactable = true;
            continueArrow.SetActive(true);
        }
    }

    public void RequestContinue()
    {
        if (!isConfigured || !dialogueManager.IsDialogueActive)
            return;

        if (!windowAnimator.IsFullyOpen)
            return;

        if (textAnimator.IsTyping)
        {
            textAnimator.RevealAll();
            return;
        }

        // Сначала дочитываем длинное предложение.
        if (textAnimator.TryScrollDown())
            return;

        // Затем переходим к следующей странице.
        if (textAnimator.HasNextPage)
        {
            continueArrow.SetActive(false);
            textAnimator.TryNextPage();
            return;
        }

        if (dialogueManager.CurrentNode.ChoiceCount > 0)
            return;

        dialogueManager.ContinueDialogue();
    }

    private void OnReadingPositionChanged()
    {
        if (!textAnimator.IsTyping)
            OnTextCompleted();
    }

    private void ShowChoices(DialogueNode node)
    {
        ClearChoices();

        float buttonWidth = Mathf.Max(1f,
            choicesScrollRect.viewport.rect.width - choicesLayout.padding.horizontal);

        for (int i = 0; i < node.ChoiceCount; i++)
        {
            if (!node.TryGetChoice(i, out DialogueChoice choice) ||
                choice == null)
            {
                Debug.LogError(
                    $"DialogueUI: invalid choice at index {i}.",
                    this);
                continue;
            }

            RectTransform row = Instantiate(choiceRowPrefab, choicesScrollRect.content, false);
            activeRows.Add(row);

            DialogueChoiceButton button = Instantiate(choiceButtonPrefab, row, false);
            LayoutElement buttonLayout = button.GetComponent<LayoutElement>();
            buttonLayout.minWidth = buttonWidth;
            buttonLayout.preferredWidth = buttonWidth;

            button.Configure(choice.Text, i, OnChoiceSelected);
            activeButtons.Add(button);
        }

        choicesContainer.SetActive(activeButtons.Count > 0);

        if (activeButtons.Count > 0)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(choicesScrollRect.content);
            choicesScrollRect.StopMovement();
            choicesScrollRect.verticalNormalizedPosition = 1f;
        }
    }


    public void OnChoiceSelected(int choiceIndex)
    {
        if (!isConfigured ||
            !dialogueManager.IsDialogueActive ||
            !windowAnimator.IsFullyOpen ||
            !choicesContainer.activeInHierarchy ||
            activeButtons.Count == 0 ||
            textAnimator.IsTyping)
        {
            return;
        }

        DialogueNode node = dialogueManager.CurrentNode;

        if (node == null ||
            !node.TryGetChoice(choiceIndex, out DialogueChoice choice) ||
            choice == null)
        {
            return;
        }

        dialogueManager.ChooseAnswer(choiceIndex);
    }


    private void ClearChoices()
    {
        foreach (RectTransform row in activeRows)
        {
            if (row != null)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
        }

        activeRows.Clear();
        activeButtons.Clear();
    }


    public void HideDialogue()
    {
        if (textAnimator != null)
            textAnimator.Cancel();

        if (continueArrow != null)
            continueArrow.SetActive(false);

        if (continueButton != null)
            continueButton.interactable = false;

        if (windowAnimator != null)
            windowAnimator.Hide();
    }

    private void HideDialogueImmediately()
    {
        if (textAnimator != null)
            textAnimator.Cancel();

        ClearChoices();

        if (continueArrow != null)
            continueArrow.SetActive(false);

        if (choicesContainer != null)
            choicesContainer.SetActive(false);

        if (continueButton != null)
            continueButton.interactable = false;

        if (windowAnimator != null)
            windowAnimator.HideImmediately();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (speechBlock == null || !speechBlock.gameObject.activeInHierarchy || !continueButton.interactable)
            return;

        GameObject clickTarget = eventData.pointerCurrentRaycast.gameObject;
        if (clickTarget == null || !clickTarget.transform.IsChildOf(speechBlock))
            return;

        if (RectTransformUtility.RectangleContainsScreenPoint(
            speechBlock,
            eventData.position,
            eventData.pressEventCamera))
        {
            RequestContinue();
        }
    }
}
