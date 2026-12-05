
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Collider2D))]
public sealed class NPCDialogueTrigger : MonoBehaviour
{
    [SerializeField] private DialogueData dialogue;

    [Header("Consumable interaction")]
    [SerializeField] private Tilemap consumableTilemap;
    [SerializeField] private TileBase consumableTile;

    [Header("Dialogue transition")]
    [SerializeField] private NPCDialogueTrigger targetNPC;
    [SerializeField] private DialogueData nextDialogue;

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

    public void CompleteInteraction()
    {
        if (consumableTilemap == null || consumableTile == null)
            return;

        Vector3Int cell = consumableTilemap.WorldToCell(
            transform.position);

        if (consumableTilemap.GetTile(cell) != consumableTile)
        {
            Debug.LogWarning("Interaction tile not found.", this);
            return;
        }

        consumableTilemap.SetTile(cell, null);

        if (targetNPC != null && nextDialogue != null)
        {
            targetNPC.dialogue = nextDialogue;
        }

        gameObject.SetActive(false);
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
