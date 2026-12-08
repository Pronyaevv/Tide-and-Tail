
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class RaftController : MonoBehaviour
{
    [Header("Настройки плота")]
    [SerializeField] private float moveSpeed = 3f;

    [Header("Карта суши")]
    [SerializeField] private Tilemap groundTilemap;

    [SerializeField] private Tilemap barrierTilemap;

    [SerializeField] private float maxDisembarkDistance = 0.3f;

    private Rigidbody2D rb;
    private BoxCollider2D raftCollider;

    private Rigidbody2D playerRb;
    private Collider2D playerCollider;

    private PlayerMovement playerMovement;
    private PlayerDialogueInteractor playerInteractor;

    private SpriteRenderer playerSprite;
    private SpriteRenderer raftSprite;
    private YSort playerYSort;

    private int originalSortingLayer;
    private int originalSortingOrder;
    private bool originalYSortEnabled;

    private bool playerNearby;
    private bool isOccupied;

    public bool IsPlayerNearby => playerNearby;

    public bool CanInteract
    {
        get
        {
            if (!isOccupied)
                return playerNearby;

            return TryFindNearestGround(out _);
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        raftCollider = GetComponent<BoxCollider2D>();
        raftSprite = GetComponent<SpriteRenderer>();

        if (groundTilemap == null)
            Debug.LogError("Не назначен Tilemap_Ground!", this);
    }

    private void FixedUpdate()
    {
        if (!isOccupied ||
            playerRb == null ||
            Keyboard.current == null ||
            groundTilemap == null)
            return;

        Vector2 direction = Vector2.zero;

        if (Keyboard.current.aKey.isPressed) direction.x -= 1f;
        if (Keyboard.current.dKey.isPressed) direction.x += 1f;
        if (Keyboard.current.sKey.isPressed) direction.y -= 1f;
        if (Keyboard.current.wKey.isPressed) direction.y += 1f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        Vector2 movement =
            direction * moveSpeed * Time.fixedDeltaTime;

        if (!CanMoveTo(movement))
            return;

        rb.MovePosition(rb.position + movement);
        playerRb.MovePosition(playerRb.position + movement);
    }

    private bool CanMoveTo(Vector2 movement)
    {
        Bounds nextBounds = raftCollider.bounds;
        nextBounds.center += (Vector3)movement;

        Vector3Int minCell = groundTilemap.WorldToCell(
            new Vector3(nextBounds.min.x, nextBounds.min.y, 0f));

        Vector3Int maxCell = groundTilemap.WorldToCell(
            new Vector3(nextBounds.max.x, nextBounds.max.y, 0f));

        for (int x = minCell.x; x <= maxCell.x; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, minCell.z);

                // Проверяем сушу
                if (groundTilemap.HasTile(cell))
                    return false;

                // НОВОЕ: Проверяем барьеры (WaterBlock)
                if (barrierTilemap != null && barrierTilemap.HasTile(cell))
                    return false;
            }
        }

        return true;
    }

    private bool TryFindNearestGround(out Vector2 landingPosition)
    {
        landingPosition = Vector2.zero;

        if (groundTilemap == null)
            return false;

        Vector2 origin = rb.position;

        Vector3Int centerCell = groundTilemap.WorldToCell(origin);

        Vector3 cellSize = groundTilemap.cellSize;

        float worldCellWidth = groundTilemap.transform.TransformVector(
            new Vector3(cellSize.x, 0f, 0f)).magnitude;

        float worldCellHeight = groundTilemap.transform.TransformVector(
            new Vector3(0f, cellSize.y, 0f)).magnitude;

        int radiusX = Mathf.CeilToInt(
            maxDisembarkDistance / Mathf.Max(worldCellWidth, 0.01f)
        ) + 1;

        int radiusY = Mathf.CeilToInt(
            maxDisembarkDistance / Mathf.Max(worldCellHeight, 0.01f)
        ) + 1;

        float closestDistance = maxDisembarkDistance *
                                maxDisembarkDistance;

        bool found = false;

        for (int x = centerCell.x - radiusX;
             x <= centerCell.x + radiusX; x++)
        {
            for (int y = centerCell.y - radiusY;
                 y <= centerCell.y + radiusY; y++)
            {
                Vector3Int cell = new Vector3Int(
                    x, y, centerCell.z
                );

                if (!groundTilemap.HasTile(cell))
                    continue;

                Vector2 candidate =
                    groundTilemap.GetCellCenterWorld(cell);

                float distance =
                    (candidate - origin).sqrMagnitude;

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    landingPosition = candidate;
                    found = true;
                }
            }
        }

        return found;
    }

    public void Interact()
    {
        if (isOccupied)
        {
            if (TryFindNearestGround(out Vector2 landingPosition))
            {
                ExitRaft(landingPosition);
            }
            else
            {
                Debug.Log("Рядом нет суши для высадки");
            }

            return;
        }

        if (!playerNearby || playerMovement == null)
            return;

        playerRb = playerMovement.GetComponent<Rigidbody2D>();
        playerCollider = playerMovement.GetComponent<Collider2D>();

        if (playerRb == null || playerCollider == null)
            return;

        Vector2 colliderOffset =
            (Vector2)playerCollider.bounds.center - playerRb.position;

        playerRb.position =
            (Vector2)raftCollider.bounds.center - colliderOffset;

        playerRb.linearVelocity = Vector2.zero;

        SetPlayerSorting();

        isOccupied = true;

        playerMovement.SetMovementEnabled(false);
        playerCollider.enabled = false;

        Debug.Log("Кот сел на плот");
    }

    private void SetPlayerSorting()
    {
        playerSprite = playerMovement.GetComponent<SpriteRenderer>();
        playerYSort = playerMovement.GetComponent<YSort>();

        if (playerSprite == null || raftSprite == null)
            return;

        originalSortingLayer = playerSprite.sortingLayerID;
        originalSortingOrder = playerSprite.sortingOrder;

        if (playerYSort != null)
        {
            originalYSortEnabled = playerYSort.enabled;
            playerYSort.enabled = false;
        }

        playerSprite.sortingLayerID = raftSprite.sortingLayerID;
        playerSprite.sortingOrder = raftSprite.sortingOrder + 1;
    }

    private void RestorePlayerSorting()
    {
        if (playerSprite != null)
        {
            playerSprite.sortingLayerID = originalSortingLayer;
            playerSprite.sortingOrder = originalSortingOrder;
        }

        if (playerYSort != null)
            playerYSort.enabled = originalYSortEnabled;
    }

    private void ExitRaft(Vector2 landingPosition)
    {
        playerRb.position = landingPosition;
        playerRb.linearVelocity = Vector2.zero;

        playerCollider.enabled = true;

        isOccupied = false;

        RestorePlayerSorting();

        playerMovement.SetMovementEnabled(true);

        playerNearby = false;

        if (playerInteractor != null)
            playerInteractor.ExitRaftRange(this);

        playerRb = null;
        playerCollider = null;

        playerMovement = null;
        playerInteractor = null;
        playerSprite = null;
        playerYSort = null;

        Debug.Log("Кот высадился на сушу");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerMovement player =
            other.GetComponentInParent<PlayerMovement>();

        if (player == null)
            return;

        playerMovement = player;

        playerInteractor =
            player.GetComponent<PlayerDialogueInteractor>();

        playerNearby = true;

        if (playerInteractor != null)
            playerInteractor.EnterRaftRange(this);

        Debug.Log("Кот подошёл к плоту");
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerMovement player =
            other.GetComponentInParent<PlayerMovement>();

        if (player == null ||
            player != playerMovement ||
            isOccupied)
            return;

        playerNearby = false;

        if (playerInteractor != null)
            playerInteractor.ExitRaftRange(this);

        playerMovement = null;
        playerInteractor = null;
    }
}
