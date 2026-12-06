
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using TMPro;

public class PlayerFishing : MonoBehaviour
{
    private Animator anim;
    private PlayerMovement playerMovement;

    [Header("Объекты")]
    [SerializeField] private Tilemap waterTilemap;
    [SerializeField] private Button biteButton;
    [SerializeField] private RectTransform inventoryPanel;
    [SerializeField] private TMP_Text bitePrompt;

    [SerializeField] private FishInventory fishInventory;
    [Header("Рыба")]
    [SerializeField] private Sprite fishToCatch;

    [Header("Настройки поклёвки")]
    [SerializeField] private float minWaitTime = 2f;
    [SerializeField] private float maxWaitTime = 5f;
    [SerializeField] private float biteDuration = 2f;

    [Header("Положение рыбки")]
    [SerializeField] private float minDistance = 110f;
    [SerializeField] private float maxDistance = 170f;
    [SerializeField] private float screenPadding = 12f;
    [SerializeField] private float inventoryPadding = 20f;
    [SerializeField] private float promptGap = 8f;

    private float lastX = 0f;
    private float lastY = -1f;

    private bool isFishing = false;
    private bool biteAvailable = false;

    private Coroutine fishingCoroutine;

    void Start()
    {
        anim = GetComponent<Animator>();
        playerMovement = GetComponent<PlayerMovement>();

        if (biteButton != null)
        {
            biteButton.onClick.AddListener(OnBiteClicked);
            biteButton.gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning("Не назначена кнопка BiteButton!");
        }

        if (bitePrompt != null)
        {
            bitePrompt.gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning("Не назначена надпись BitePrompt!");
        }

        if (waterTilemap == null)
            Debug.LogWarning("Не назначен Tilemap_Water!");

        if (inventoryPanel == null)
            Debug.LogWarning("Не назначен InventoryPanel!");
    }

    void Update()
    {
        if (anim == null || isFishing) return;

        // Запоминаем направление персонажа
        float x = anim.GetFloat("MoveX");
        float y = anim.GetFloat("MoveY");

        if (Mathf.Abs(x) > 0.01f || Mathf.Abs(y) > 0.01f)
        {
            lastX = x;
            lastY = y;
        }

        // Заброс удочки по нажатию R
        if (Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            if (biteButton == null || !IsWaterInFront())
                return;

            isFishing = true;

            // Останавливаем движение
            if (playerMovement != null)
                playerMovement.SetMovementEnabled(false);

            // Передаём направление анимации
            anim.SetFloat("FishX", lastX);
            anim.SetFloat("FishY", lastY);

            // Запускаем заброс
            anim.SetTrigger("Cast");

            fishingCoroutine = StartCoroutine(FishingRoutine());
        }
    }

    private IEnumerator FishingRoutine()
    {
        // Ждём окончания анимации заброса
        yield return new WaitForSeconds(0.85f);

        while (isFishing)
        {
            // Случайное ожидание поклёвки
            float waitTime = Random.Range(
                Mathf.Min(minWaitTime, maxWaitTime),
                Mathf.Max(minWaitTime, maxWaitTime)
            );

            yield return new WaitForSeconds(waitTime);

            if (!isFishing)
                yield break;

            // Ищем свободное место для рыбки
            if (!PositionBiteButton())
            {
                Debug.Log("Нет свободного места для поклёвки. Ждём...");
                continue;
            }

            // Показываем рыбку
            biteAvailable = true;
            biteButton.gameObject.SetActive(true);

            // Размещаем надпись над рыбкой
            PositionBitePrompt();

            if (bitePrompt != null)
                bitePrompt.gameObject.SetActive(true);

            Debug.Log("Поклёвка! ПОЙМАЙ РЫБКУ!");

            // Время на нажатие
            float timer = biteDuration;

            while (timer > 0f && biteAvailable && isFishing)
            {
                timer -= Time.deltaTime;
                yield return null;
            }

            // Если игрок пропустил поклёвку
            if (isFishing && biteAvailable)
            {
                biteAvailable = false;

                HideBiteUI();

                Debug.Log("Рыбка уплыла! Ждём следующую.");
            }
        }
    }

    private bool PositionBiteButton()
    {
        Camera cam = Camera.main;

        if (cam == null || biteButton == null ||
            inventoryPanel == null || bitePrompt == null)
            return false;

        Canvas canvas = biteButton.GetComponentInParent<Canvas>();

        if (canvas == null)
            return false;

        RectTransform buttonRect =
            biteButton.GetComponent<RectTransform>();

        RectTransform buttonParent =
            buttonRect.parent as RectTransform;

        RectTransform promptRect =
            bitePrompt.GetComponent<RectTransform>();

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        // Позиция кота на экране
        Vector3 playerPosition =
            cam.WorldToScreenPoint(transform.position);

        if (playerPosition.z <= 0f)
            return false;

        // Размер рыбки в экранных пикселях
        float halfFishWidth =
            buttonRect.rect.width *
            Mathf.Abs(buttonRect.lossyScale.x) *
            canvas.scaleFactor / 2f;

        float halfFishHeight =
            buttonRect.rect.height *
            Mathf.Abs(buttonRect.lossyScale.y) *
            canvas.scaleFactor / 2f;

        // Размер надписи в экранных пикселях
        float halfTextWidth =
            promptRect.rect.width *
            Mathf.Abs(promptRect.lossyScale.x) *
            canvas.scaleFactor / 2f;

        float textHeight =
            promptRect.rect.height *
            Mathf.Abs(promptRect.lossyScale.y) *
            canvas.scaleFactor;

        // Определяем безопасные границы экрана
        float minX = Mathf.Max(halfFishWidth, halfTextWidth)
            + screenPadding;

        float maxX = Screen.width
            - Mathf.Max(halfFishWidth, halfTextWidth)
            - screenPadding;

        float minY = halfFishHeight + screenPadding;

        // Оставляем место и для надписи над рыбкой
        float maxY = Screen.height
            - halfFishHeight
            - textHeight
            - promptGap
            - screenPadding;

        // Получаем границы панели инвентаря
        Vector3[] corners = new Vector3[4];
        inventoryPanel.GetWorldCorners(corners);

        float panelMinX = Screen.width;
        float panelMaxX = 0f;
        float panelMinY = Screen.height;
        float panelMaxY = 0f;

        for (int i = 0; i < 4; i++)
        {
            Vector2 point =
                RectTransformUtility.WorldToScreenPoint(
                    uiCamera, corners[i]);

            panelMinX = Mathf.Min(panelMinX, point.x);
            panelMaxX = Mathf.Max(panelMaxX, point.x);
            panelMinY = Mathf.Min(panelMinY, point.y);
            panelMaxY = Mathf.Max(panelMaxY, point.y);
        }

        // Ищем подходящее место случайным образом
        for (int i = 0; i < 100; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(minDistance, maxDistance);

            Vector2 offset = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            ) * distance;

            Vector2 candidate =
                (Vector2)playerPosition + offset;

            // Проверяем границы экрана
            if (candidate.x < minX || candidate.x > maxX ||
                candidate.y < minY || candidate.y > maxY)
                continue;

            // Проверяем пересечение рыбки с инвентарём
            bool fishOverlapsInventory =
                candidate.x + halfFishWidth >
                    panelMinX - inventoryPadding &&
                candidate.x - halfFishWidth <
                    panelMaxX + inventoryPadding &&
                candidate.y + halfFishHeight >
                    panelMinY - inventoryPadding &&
                candidate.y - halfFishHeight <
                    panelMaxY + inventoryPadding;

            // Проверяем пересечение надписи с инвентарём
            float textBottom =
                candidate.y + halfFishHeight + promptGap;

            float textTop =
                textBottom + textHeight;

            bool textOverlapsInventory =
                candidate.x + halfTextWidth >
                    panelMinX - inventoryPadding &&
                candidate.x - halfTextWidth <
                    panelMaxX + inventoryPadding &&
                textTop > panelMinY - inventoryPadding &&
                textBottom < panelMaxY + inventoryPadding;

            if (fishOverlapsInventory || textOverlapsInventory)
                continue;

            // Переводим экранные координаты в координаты Canvas
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                buttonParent,
                candidate,
                uiCamera,
                out Vector3 worldPosition))
            {
                buttonRect.position = worldPosition;
                return true;
            }
        }

        return false;
    }

    private void PositionBitePrompt()
    {
        if (bitePrompt == null || biteButton == null)
            return;

        Canvas canvas = biteButton.GetComponentInParent<Canvas>();

        if (canvas == null)
            return;

        RectTransform buttonRect =
            biteButton.GetComponent<RectTransform>();

        RectTransform promptRect =
            bitePrompt.GetComponent<RectTransform>();

        RectTransform promptParent =
            promptRect.parent as RectTransform;

        if (buttonRect == null || promptParent == null)
            return;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        // Получаем верхнюю центральную точку рыбки
        Vector3[] corners = new Vector3[4];
        buttonRect.GetWorldCorners(corners);

        Vector3 topCenter = (corners[1] + corners[2]) / 2f;

        // Переводим её в экранные координаты
        Vector2 screenPosition =
            RectTransformUtility.WorldToScreenPoint(
                uiCamera, topCenter);

        // Ставим текст над рыбкой
        float halfTextHeight =
            promptRect.rect.height *
            Mathf.Abs(promptRect.lossyScale.y) *
            canvas.scaleFactor / 2f;

        screenPosition.y += halfTextHeight + promptGap;

        // Переводим экранную точку обратно в Canvas
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
            promptParent,
            screenPosition,
            uiCamera,
            out Vector3 promptWorldPosition))
        {
            promptRect.position = promptWorldPosition;
        }
    }

    private void OnBiteClicked()
    {
        if (!isFishing || !biteAvailable) return;

        if (fishInventory == null)
        {
            Debug.LogError("Не назначен FishInventory!");
            return;
        }

        if (fishToCatch == null)
        {
            Debug.LogError("Не назначен спрайт пойманной рыбы!");
            return;
        }

        // Добавляем рыбу в первую свободную ячейку
        bool added = fishInventory.AddFish(fishToCatch);

        if (added)
        {
            Debug.Log("Рыба поймана и добавлена в инвентарь!");
        }
        else
        {
            Debug.LogWarning("Инвентарь заполнен! Рыба не поймана.");
        }

        biteAvailable = false;

        // Завершаем рыбалку
        FinishFishing();
    }

    private void FinishFishing()
    {
        isFishing = false;
        biteAvailable = false;

        HideBiteUI();

        if (fishingCoroutine != null)
        {
            StopCoroutine(fishingCoroutine);
            fishingCoroutine = null;
        }

        // Возвращаем обычную анимацию
        if (anim != null)
            anim.Play("Idle");

        // Возвращаем управление
        if (playerMovement != null)
            playerMovement.SetMovementEnabled(true);
    }

    private void HideBiteUI()
    {
        if (biteButton != null)
            biteButton.gameObject.SetActive(false);

        if (bitePrompt != null)
            bitePrompt.gameObject.SetActive(false);
    }

    private bool IsWaterInFront()
    {
        if (waterTilemap == null)
        {
            Debug.LogWarning("Не назначен Tilemap_Water!");
            return false;
        }

        Vector3 direction =
            new Vector3(lastX, lastY, 0).normalized;

        Vector3 checkPosition =
            transform.position + direction * 0.7f;

        Vector3Int cell =
            waterTilemap.WorldToCell(checkPosition);

        bool hasWater = waterTilemap.HasTile(cell);

        Debug.Log(
            hasWater
                ? "Вода найдена!"
                : "Перед котом нет воды."
        );

        return hasWater;
    }

    private void OnDestroy()
    {
        if (biteButton != null)
            biteButton.onClick.RemoveListener(OnBiteClicked);
    }
}
