
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerDialogueInteractor : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private DialogueUI dialogueUI;
    [SerializeField] private PlayerMovement movement;

    [Header("UI")]
    [SerializeField] private GameObject interactionHint;

    private readonly List<NPCDialogueTrigger> nearbyNPCs = new();

    private bool ownsDialogue;
    private static readonly (Key Main, Key Numpad)[] ChoiceKeys =
{
    (Key.Digit1, Key.Numpad1),
    (Key.Digit2, Key.Numpad2),
    (Key.Digit3, Key.Numpad3),
    (Key.Digit4, Key.Numpad4),
    (Key.Digit5, Key.Numpad5),
    (Key.Digit6, Key.Numpad6),
    (Key.Digit7, Key.Numpad7),
    (Key.Digit8, Key.Numpad8),
    (Key.Digit9, Key.Numpad9),
    (Key.Digit0, Key.Numpad0)
};

    private void Awake()
    {
        if (interactionHint != null)
            interactionHint.SetActive(false);

        if (dialogueManager == null ||
            movement == null ||
            interactionHint == null ||
            dialogueUI == null)
        {
            Debug.LogError(
                "PlayerDialogueInteractor: missing Inspector references.",
                this);

            enabled = false;
            return;
        }
    }

    private void OnEnable()
    {
        if (dialogueManager != null)
            dialogueManager.DialogueEnded += OnDialogueEnded;
    }


    private void OnDisable()
    {
        if (dialogueManager != null)
            dialogueManager.DialogueEnded -= OnDialogueEnded;

        if (ownsDialogue &&
            dialogueManager != null &&
            dialogueManager.IsDialogueActive)
        {
            dialogueManager.EndDialogue();
        }

        ownsDialogue = false;
        nearbyNPCs.Clear();

        if (movement != null)
            movement.SetMovementEnabled(true);

        if (interactionHint != null)
            interactionHint.SetActive(false);
    }


    private void Update()
    {
        if (dialogueManager == null || movement == null)
            return;

        if (ownsDialogue)
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            if (keyboard.rKey.wasPressedThisFrame)
            {
                dialogueUI.RequestContinue();
                return;
            }

            for (int i = 0; i < ChoiceKeys.Length; i++)
            {
                if (keyboard[ChoiceKeys[i].Main].wasPressedThisFrame ||
                    keyboard[ChoiceKeys[i].Numpad].wasPressedThisFrame)
                {
                    dialogueUI.OnChoiceSelected(i);
                    break;
                }
            }

            return;
        }

        if (dialogueManager.IsDialogueActive)
            return;

        if (Keyboard.current?.eKey.wasPressedThisFrame != true)
            return;

        NPCDialogueTrigger npc = GetNearbyNPC();

        if (npc == null || npc.Dialogue == null)
            return;

        if (dialogueManager.StartDialogue(npc.Dialogue))
        {
            ownsDialogue = true;
            movement.SetMovementEnabled(false);
            RefreshHint();
        }
    }

    public void EnterRange(NPCDialogueTrigger npc)
    {
        if (npc == null || nearbyNPCs.Contains(npc))
            return;

        nearbyNPCs.Add(npc);
        RefreshHint();
    }

    public void ExitRange(NPCDialogueTrigger npc)
    {
        nearbyNPCs.Remove(npc);
        RefreshHint();
    }

    private NPCDialogueTrigger GetNearbyNPC()
    {
        NPCDialogueTrigger closest = null;
        float closestDistance = float.PositiveInfinity;

        foreach (NPCDialogueTrigger npc in nearbyNPCs)
        {
            if (npc == null || !npc.isActiveAndEnabled)
                continue;

            float distance = (
                npc.transform.position - transform.position
            ).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = npc;
            }
        }

        return closest;
    }

    private void RefreshHint()
    {
        if (interactionHint == null)
            return;

        bool canInteract =
            !ownsDialogue &&
            dialogueManager != null &&
            !dialogueManager.IsDialogueActive &&
            GetNearbyNPC() != null;

        interactionHint.SetActive(canInteract);
    }

    private void OnDialogueEnded()
    {
        if (!ownsDialogue)
            return;

        ownsDialogue = false;
        movement.SetMovementEnabled(true);
        RefreshHint();
    }
}
