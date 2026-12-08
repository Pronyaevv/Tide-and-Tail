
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

    [Header("Quest")]
    [SerializeField] private QuestTracker questTracker;
    [SerializeField] private NPCDialogueTrigger mirra;
    [SerializeField] private NPCDialogueTrigger badger;
    [SerializeField] private NPCDialogueTrigger bottle;

    private readonly List<NPCDialogueTrigger> nearbyNPCs = new();
    private readonly List<RaycastHit2D> obstacleHits = new();

    private bool ownsDialogue;

    private NPCDialogueTrigger activeInteraction;
    private RaftController nearbyRaft;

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
        activeInteraction = null;
        nearbyRaft = null;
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

        RefreshHint();

        if (Keyboard.current?.eKey.wasPressedThisFrame != true)
            return;

        // Взаимодействие с плотом.
        if (nearbyRaft != null)
        {
            nearbyRaft.Interact();
            RefreshHint();
            return;
        }

        // Взаимодействие с NPC.
        NPCDialogueTrigger npc = GetNearbyNPC();

        if (npc == null || npc.Dialogue == null)
            return;

        if (dialogueManager.StartDialogue(npc.Dialogue))
        {
            activeInteraction = npc;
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

    public void EnterRaftRange(RaftController raft)
    {
        nearbyRaft = raft;
        RefreshHint();
    }

    public void ExitRaftRange(RaftController raft)
    {
        if (nearbyRaft == raft)
            nearbyRaft = null;

        RefreshHint();
    }

    private bool HasObstacle(NPCDialogueTrigger npc)
    {
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = false
        };

        Physics2D.Linecast(
            transform.position,
            npc.transform.position,
            filter,
            obstacleHits);

        foreach (RaycastHit2D hit in obstacleHits)
        {
            if (hit.collider == null)
                continue;

            Transform hitTransform = hit.collider.transform;

            if (hitTransform.IsChildOf(transform))
                continue;

            if (hitTransform.IsChildOf(npc.transform) ||
                npc.transform.IsChildOf(hitTransform))
                continue;

            return true;
        }

        return false;
    }

    private NPCDialogueTrigger GetNearbyNPC()
    {
        NPCDialogueTrigger closest = null;
        float closestDistance = float.PositiveInfinity;

        foreach (NPCDialogueTrigger npc in nearbyNPCs)
        {
            if (npc == null ||
                !npc.isActiveAndEnabled ||
                HasObstacle(npc))
            {
                continue;
            }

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
            (
                GetNearbyNPC() != null ||
                (nearbyRaft != null && nearbyRaft.CanInteract)
            );

        interactionHint.SetActive(canInteract);
    }

    private void OnDialogueEnded()
    {
        if (!ownsDialogue)
            return;

        ownsDialogue = false;

        NPCDialogueTrigger completedInteraction = activeInteraction;
        activeInteraction = null;

        if (completedInteraction != null)
        {
            // Сохраняем прежнее поведение бутылки
            // и других взаимодействий.
            completedInteraction.CompleteInteraction();

            if (questTracker != null)
            {
                if (completedInteraction == mirra)
                {
                    questTracker.CompleteMirraQuest();
                }
                else if (completedInteraction == badger)
                {
                    questTracker.CompleteBadgerQuest();
                    questTracker.CompleteFinalQuest();
                }
                else if (completedInteraction == bottle)
                {
                    questTracker.CompleteBottleQuest();
                }
            }
        }

        movement.SetMovementEnabled(true);

        RefreshHint();
    }
}
