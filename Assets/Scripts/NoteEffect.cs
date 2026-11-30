using UnityEngine;

public class NoteEffect : MonoBehaviour
{
    private SpriteRenderer sr;

    private float t = 0f;
    private float l = 0.2f;
    private Color effectColor;
    private Color finalColor;

    private void Awake()
    {
        effectColor = Color.green;
        finalColor = new Color(effectColor.r, effectColor.g, effectColor.b, 0f);

        sr = GetComponent<SpriteRenderer>();
        sr.color = effectColor;

        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        if (t > l) Destroy(gameObject);

        transform.localScale = Vector3.one * Mathf.Lerp(1f, 2.5f, t / l);
        sr.color = Color.Lerp(effectColor, finalColor, t / l);

        t += Time.deltaTime;
    }
}
