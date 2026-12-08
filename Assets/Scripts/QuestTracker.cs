
using TMPro;
using UnityEngine;

public class QuestTracker : MonoBehaviour
{
    [SerializeField] private TMP_Text questText;

    [Header("Barriers")]
    [SerializeField] private Collider2D badgerBarrier;
    [SerializeField] private Collider2D bottleBarrier;

    private int currentQuest = 0;

    private void Start()
    {
        UpdateQuestText();
    }

    // Разговор с Миррой
    public void CompleteMirraQuest()
    {
        if (currentQuest != 0) return;

        currentQuest = 1;

        // Открываем проход к Барсуку
        if (badgerBarrier != null)
            badgerBarrier.enabled = false;

        UpdateQuestText();
    }

    // Первый разговор с Барсуком
    public void CompleteBadgerQuest()
    {
        if (currentQuest != 1) return;

        currentQuest = 2;

        // Открываем проход к бутылке
        if (bottleBarrier != null)
            bottleBarrier.enabled = false;

        UpdateQuestText();
    }

    // Получение бутылки
    public void CompleteBottleQuest()
    {
        if (currentQuest != 2) return;

        currentQuest = 3;
        UpdateQuestText();
    }

    // Завершение последнего разговора с Барсуком
    public void CompleteFinalQuest()
    {
        if (currentQuest != 3) return;

        currentQuest = 4;
        UpdateQuestText();
    }

    private void UpdateQuestText()
    {
        switch (currentQuest)
        {
            case 0:
                questText.text = "Цель: Поговорите с Миррой";
                break;

            case 1:
                questText.text = "Цель: Поговорите с Барсуком";
                break;

            case 2:
                questText.text = "Цель: Найдите бутылку";
                break;

            case 3:
                questText.text = "Цель: Вернитесь к Барсуку";
                break;

            case 4:
                questText.text = "Вы успешно выполнили всё!";
                break;
        }
    }
}
