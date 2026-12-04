
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class NPCDialogueTrigger : MonoBehaviour
{
    [SerializeField] private DialogueData dialogue;

    public DialogueData Dialogue => dialogue;

    private readonly HashSet<PlayerDialogueInteractor> playersInRange = new();

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || dialogue == null)
            return;

        PlayerDialogueInteractor player =
            other.GetComponentInParent<PlayerDialogueInteractor>();

        if (player == null)
            return;

        if (playersInRange.Add(player))
            player.EnterRange(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerDialogueInteractor player =
            other.GetComponentInParent<PlayerDialogueInteractor>();

        if (player == null)
            return;

        if (playersInRange.Remove(player))
            player.ExitRange(this);
    }

    private void OnDisable()
    {
        foreach (PlayerDialogueInteractor player in playersInRange)
        {
            if (player != null)
                player.ExitRange(this);
        }

        playersInRange.Clear();
    }
}
