using UnityEngine;
using UnityEngine.UI;

// Popup cards pop in (slight overshoot) when shown; the dimmer behind them fades in.
public class PopupAnimator : MonoBehaviour
{
    private const float Seconds = 0.22f;

    [Tooltip("Fade the Image in instead of scaling (used by the dimmer).")]
    public bool fadeOnly;

    private Image image;
    private float alpha = -1f;
    private float time;

    void OnEnable()
    {
        time = 0f;
        if (fadeOnly)
        {
            image = GetComponent<Image>();
            if (image != null && alpha < 0f)
                alpha = image.color.a;
        }
        Apply(0f);
    }

    void OnDisable()
    {
        Apply(1f);
    }

    void Update()
    {
        if (time >= Seconds)
            return;
        time += Time.unscaledDeltaTime;
        Apply(Mathf.Clamp01(time / Seconds));
    }

    private void Apply(float k)
    {
        if (fadeOnly)
        {
            if (image == null)
                return;
            Color c = image.color;
            c.a = alpha * k;
            image.color = c;
            return;
        }

        // Ease out with a small overshoot.
        const float overshoot = 1.6f;
        float t = k - 1f;
        float eased = 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
        transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.88f, 1f, eased);
    }
}
