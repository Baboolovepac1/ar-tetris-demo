using UnityEngine;

// Faint squares drifting slowly upwards across the menu background; they wrap to the bottom.
public class FloatingBlocks : MonoBehaviour
{
    public RectTransform[] blocks;
    public float speed = 40f;      // canvas units per second

    private float[] drift;
    private float[] spin;

    void Start()
    {
        drift = new float[blocks.Length];
        spin = new float[blocks.Length];
        for (int i = 0; i < blocks.Length; i++)
        {
            drift[i] = Random.Range(0.5f, 1.3f);
            spin[i] = Random.Range(-10f, 10f);
        }
    }

    void Update()
    {
        Rect area = ((RectTransform)transform).rect;
        for (int i = 0; i < blocks.Length; i++)
        {
            RectTransform block = blocks[i];
            float half = block.rect.height * 0.75f;
            Vector2 p = block.anchoredPosition + Vector2.up * (speed * drift[i] * Time.unscaledDeltaTime);
            if (p.y - half > area.yMax)
                p = new Vector2(Random.Range(area.xMin, area.xMax), area.yMin - half);
            block.anchoredPosition = p;
            block.Rotate(0f, 0f, spin[i] * Time.unscaledDeltaTime);
        }
    }
}
