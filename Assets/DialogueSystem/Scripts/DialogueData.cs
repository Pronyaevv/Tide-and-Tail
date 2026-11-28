using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewDialogue",
    menuName = "Dialogue System/Dialogue")]
public sealed class DialogueData : ScriptableObject
{
    public const int EndNodeIndex = -1;

    [SerializeField]
    private int startNodeIndex;

    [SerializeField]
    private DialogueNode[] nodes = Array.Empty<DialogueNode>();

    public int StartNodeIndex => startNodeIndex;

    public int NodeCount => nodes?.Length ?? 0;

    public bool TryGetNode(int index, out DialogueNode node)
    {
        node = null;

        if (index < 0 || index >= NodeCount)
        {
            return false;
        }

        node = nodes[index];
        return node != null;
    }

    public bool TryValidate(out string error)
    {
        error = null;

        if (NodeCount == 0)
        {
            error = "Dialogue contains no nodes.";
            return false;
        }

        if (!TryGetNode(startNodeIndex, out _))
        {
            error = $"Invalid start node: {startNodeIndex}.";
            return false;
        }

        for (int i = 0; i < NodeCount; i++)
        {
            if (!TryGetNode(i, out DialogueNode node))
            {
                error = $"Node {i} is null.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(node.Text))
            {
                error = $"Node {i} has empty text.";
                return false;
            }

            if (node.ChoiceCount > 0)
            {
                if (node.NextNodeIndex != EndNodeIndex)
                {
                    error = $"Node {i} has both choices and a linear transition.";
                    return false;
                }

                for (int j = 0; j < node.ChoiceCount; j++)
                {
                    if (!node.TryGetChoice(j, out DialogueChoice choice))
                    {
                        error = $"Node {i}, choice {j} is null.";
                        return false;
                    }

                    if (string.IsNullOrWhiteSpace(choice.Text))
                    {
                        error = $"Node {i}, choice {j} has empty text.";
                        return false;
                    }

                    if (!IsValidTransition(choice.NextNodeIndex))
                    {
                        error = $"Node {i}, choice {j} has an invalid transition.";
                        return false;
                    }
                }
            }
            else if (!IsValidTransition(node.NextNodeIndex))
            {
                error = $"Node {i} has an invalid transition.";
                return false;
            }
        }

        return true;
    }

    private bool IsValidTransition(int index)
    {
        return index == EndNodeIndex ||
               (index >= 0 &&
                index < NodeCount &&
                nodes[index] != null);
    }

    [ContextMenu("Validate Dialogue")]
    private void ValidateDialogue()
    {
        if (TryValidate(out string error))
        {
            Debug.Log($"Dialogue '{name}' is valid.", this);
        }
        else
        {
            Debug.LogError(
                $"Dialogue '{name}' is invalid: {error}",
                this);
        }
    }
}

[Serializable]
public sealed class DialogueNode
{
    [SerializeField]
    private string speakerName = "";

    [SerializeField, TextArea(3, 6)]
    private string text = "";

    [SerializeField, Min(-1)]
    private int nextNodeIndex = DialogueData.EndNodeIndex;

    [SerializeField]
    private DialogueChoice[] choices = Array.Empty<DialogueChoice>();

    public string SpeakerName => speakerName;
    public string Text => text;
    public int NextNodeIndex => nextNodeIndex;
    public int ChoiceCount => choices?.Length ?? 0;

    public bool TryGetChoice(int index, out DialogueChoice choice)
    {
        choice = null;

        if (index < 0 || index >= ChoiceCount)
        {
            return false;
        }

        choice = choices[index];
        return choice != null;
    }
}

[Serializable]
public sealed class DialogueChoice
{
    [SerializeField, TextArea(2, 4)]
    private string text = "";

    [SerializeField, Min(-1)]
    private int nextNodeIndex = DialogueData.EndNodeIndex;

    public string Text => text;
    public int NextNodeIndex => nextNodeIndex;
}
