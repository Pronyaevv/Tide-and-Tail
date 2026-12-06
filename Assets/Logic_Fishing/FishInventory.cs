
using UnityEngine;
using UnityEngine.UI;

public class FishInventory : MonoBehaviour
{
    [Header("Ячейки инвентаря")]
    [SerializeField] private Image[] fishSlots = new Image[5];

    // Проверяем, есть ли свободная ячейка
    public bool HasFreeSlot()
    {
        foreach (Image slot in fishSlots)
        {
            if (slot != null && slot.sprite == null)
            {
                return true;
            }
        }

        return false;
    }

    // Добавляем рыбу в первую свободную ячейку
    public bool AddFish(Sprite fishSprite)
    {
        if (fishSprite == null)
        {
            Debug.LogWarning("Не назначен спрайт рыбы!");
            return false;
        }

        foreach (Image slot in fishSlots)
        {
            if (slot != null && slot.sprite == null)
            {
                slot.sprite = fishSprite;
                slot.color = Color.white;
                slot.enabled = true;
                slot.preserveAspect = true;

                Debug.Log("Рыба добавлена в инвентарь!");

                return true;
            }
        }

        Debug.Log("Инвентарь заполнен!");
        return false;
    }
}
