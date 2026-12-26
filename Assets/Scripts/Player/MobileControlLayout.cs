using UnityEngine;
using UnityEngine.EventSystems;

public class MobileControlLayout : MonoBehaviour
{
    [SerializeField] private bool editMode;
    public bool EditMode => editMode;

    public void ToggleEditMode() { SetEditMode(!editMode); }
    public void SetEditMode(bool enabled) { editMode = enabled; }

    public void ResetAllPositions()
    {
        DraggableMobileButton[] controls = GetComponentsInChildren<DraggableMobileButton>(true);
        foreach (DraggableMobileButton control in controls)
            control.ResetPosition();
    }
}

public class DraggableMobileButton : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private MobileControlLayout layout;
    [SerializeField] private string controlId = "button";
    [SerializeField] private RectTransform target;
    [SerializeField] private bool clampToParent = true;

    private Canvas rootCanvas;
    private Vector2 dragOffset;
    private string SaveKey => "SURVIVAK_CONTROL_" + controlId;

    private void Awake()
    {
        if (target == null) target = transform as RectTransform;
        rootCanvas = GetComponentInParent<Canvas>();
        if (layout == null) layout = GetComponentInParent<MobileControlLayout>();

        if (target != null && PlayerPrefs.HasKey(SaveKey))
        {
            string[] values = PlayerPrefs.GetString(SaveKey).Split(',');
            if (values.Length == 2 &&
                float.TryParse(values[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) &&
                float.TryParse(values[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y))
                target.anchoredPosition = new Vector2(x, y);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!CanEdit() || target == null || rootCanvas == null) return;
        RectTransform parent = target.parent as RectTransform;
        if (parent == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, eventData.position, eventData.pressEventCamera, out Vector2 local))
            dragOffset = target.anchoredPosition - local;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!CanEdit() || target == null || rootCanvas == null) return;
        RectTransform parent = target.parent as RectTransform;
        if (parent == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, eventData.position, eventData.pressEventCamera, out Vector2 local))
        {
            Vector2 next = local + dragOffset;
            if (clampToParent)
            {
                Rect rect = parent.rect;
                Vector2 half = target.rect.size * 0.5f;
                next.x = Mathf.Clamp(next.x, rect.xMin + half.x, rect.xMax - half.x);
                next.y = Mathf.Clamp(next.y, rect.yMin + half.y, rect.yMax - half.y);
            }
            target.anchoredPosition = next;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!CanEdit() || target == null) return;
        PlayerPrefs.SetString(SaveKey,
            target.anchoredPosition.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "," +
            target.anchoredPosition.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
    }

    public void ResetPosition()
    {
        if (target == null) target = transform as RectTransform;
        if (target == null) return;
        PlayerPrefs.DeleteKey(SaveKey);
        target.anchoredPosition = Vector2.zero;
    }

    private bool CanEdit() { return layout != null && layout.EditMode; }
}
