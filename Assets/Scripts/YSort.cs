using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class YSort : MonoBehaviour
{
    [SerializeField] private int baseOrder = 5000;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        // Чем ниже персонаж (меньше Y), тем больше Order in Layer — он рисуется спереди
        spriteRenderer.sortingOrder = baseOrder - Mathf.RoundToInt(transform.position.y * 10f);
    }
}