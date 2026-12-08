using UnityEngine;
using UnityEngine.EventSystems;

// Buttons shrink a little while pressed and spring back on release.
public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private const float PressedScale = 0.94f;
    private const float Seconds = 0.08f; // time to press in or spring back

    private Vector3 baseScale = Vector3.one;
    private float factor = 1f;
    private float target = 1f;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (factor >= 0.999f)
            baseScale = transform.localScale;
        target = PressedScale;
    }

    public void OnPointerUp(PointerEventData eventData) => target = 1f;
    public void OnPointerExit(PointerEventData eventData) => target = 1f;

    void OnDisable()
    {
        if (factor < 0.999f)
            transform.localScale = baseScale;
        factor = target = 1f;
    }

    void Update()
    {
        if (Mathf.Approximately(factor, target))
            return;
        factor = Mathf.MoveTowards(factor, target, (1f - PressedScale) / Seconds * Time.unscaledDeltaTime);
        transform.localScale = baseScale * factor;
    }
}
