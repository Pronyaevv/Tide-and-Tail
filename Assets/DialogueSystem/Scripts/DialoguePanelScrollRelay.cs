
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class DialoguePanelScrollRelay :
    MonoBehaviour, IScrollHandler
{
    [SerializeField]
    private ScrollRect textScrollRect;

    public void OnScroll(PointerEventData eventData)
    {
        if (textScrollRect == null ||
            !textScrollRect.isActiveAndEnabled)
        {
            return;
        }

        // Передаём прокрутку в текстовый Scroll Rect.
        textScrollRect.OnScroll(eventData);
    }
}
