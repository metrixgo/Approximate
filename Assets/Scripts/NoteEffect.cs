using UnityEngine;

public class NoteEffect : MonoBehaviour
{
    private SpriteRenderer sr;

    private float t = 0f;
    private float l = Settings.NoteEffectLength;
    private Color effectColor = Color.white;
    private Color finalColor = Color.clear;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        if (t > l) Destroy(gameObject);

        transform.localScale = Vector3.one * Mathf.Lerp(1.4f, 2.7f, t / l);
        sr.color = Color.Lerp(effectColor, finalColor, t / l);

        t += Time.deltaTime;
    }

    public void SetColor(Color color)
    {
        effectColor = color;
        finalColor = new Color(effectColor.r, effectColor.g, effectColor.b, 0f);
        sr.color = effectColor;
    }
}
