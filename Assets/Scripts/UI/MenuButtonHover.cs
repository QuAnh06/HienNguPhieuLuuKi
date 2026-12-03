using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Toggles a decorative sword pointer icon when hovering or selecting a menu button.</summary>
public class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private GameObject hoverIcon;
    [SerializeField] private bool showByDefault;

    private void OnEnable()
    {
        if (hoverIcon != null) hoverIcon.SetActive(showByDefault);
    }

    public void OnPointerEnter(PointerEventData eventData) => SetIconActive(true);
    public void OnPointerExit(PointerEventData eventData) => SetIconActive(false);
    public void OnSelect(BaseEventData eventData) => SetIconActive(true);
    public void OnDeselect(BaseEventData eventData) => SetIconActive(false);

    private void SetIconActive(bool active)
    {
        if (hoverIcon != null) hoverIcon.SetActive(active);
    }
}
