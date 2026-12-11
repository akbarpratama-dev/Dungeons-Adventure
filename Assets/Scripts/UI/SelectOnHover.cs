using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hover mouse = pilih tombol, supaya hanya satu tombol yang menyala merah (mouse dan keyboard selaras).
[RequireComponent(typeof(Selectable))]
public class SelectOnHover : MonoBehaviour, IPointerEnterHandler
{
    public void OnPointerEnter(PointerEventData eventData) {
        Selectable s = GetComponent<Selectable>();
        if (s.IsInteractable() && EventSystem.current != null) {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
