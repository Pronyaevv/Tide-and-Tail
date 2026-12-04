using System;
using UnityEngine;

public sealed class DialogueManager : MonoBehaviour
{
    private DialogueData currentDialogue;

    public DialogueNode CurrentNode { get; private set; }

    public bool IsDialogueActive => CurrentNode != null;

    public event Action<DialogueNode> NodeChanged;
    public event Action DialogueEnded;


    public bool StartDialogue(DialogueData dialogue)
    {
        if (!isActiveAndEnabled || IsDialogueActive)
        {
            return false;
        }

        if (dialogue == null)
        {
            Debug.LogError("Dialogue data is missing.", this);
            return false;
        }

        if (!dialogue.TryValidate(out string error))
        {
            Debug.LogError(
                $"Cannot start dialogue '{dialogue.name}': {error}",
                this);

            return false;
        }

        if (!dialogue.TryGetNode(
                dialogue.StartNodeIndex,
                out DialogueNode node))
        {
            return false;
        }

        currentDialogue = dialogue;
        CurrentNode = node;

        NodeChanged?.Invoke(node);
        return true;
    }


    public bool ContinueDialogue()
    {
        if (!IsDialogueActive || CurrentNode.ChoiceCount > 0)
        {
            return false;
        }

        return MoveToNode(CurrentNode.NextNodeIndex);
    }

    public bool ChooseAnswer(int choiceIndex)
    {
        if (!IsDialogueActive ||
            !CurrentNode.TryGetChoice(choiceIndex, out DialogueChoice choice))
        {
            return false;
        }

        return MoveToNode(choice.NextNodeIndex);
    }

    public void EndDialogue()
    {
        if (!IsDialogueActive)
        {
            return;
        }

        currentDialogue = null;
        CurrentNode = null;

        DialogueEnded?.Invoke();
    }

    private bool MoveToNode(int nodeIndex)
    {
        if (nodeIndex == DialogueData.EndNodeIndex)
        {
            EndDialogue();
            return true;
        }

        if (currentDialogue == null ||
            !currentDialogue.TryGetNode(nodeIndex, out DialogueNode node))
        {
            Debug.LogError(
                $"Dialogue contains an invalid transition to node {nodeIndex}.",
                this);

            EndDialogue();
            return false;
        }

        CurrentNode = node;

        NodeChanged?.Invoke(node);
        return true;
    }

    private void OnDisable()
    {
        EndDialogue();
    }
}