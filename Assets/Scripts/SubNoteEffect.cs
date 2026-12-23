using UnityEngine;

public class SubNoteEffect : MonoBehaviour
{
    private SpriteRenderer sr;

    private float t = 0f;
    private float l = Settings.NoteEffectLength;
    private Vector3 startPos;
    private Vector3 endPos;
    private Color effectColor = Color.white;
    private Color finalColor = Color.clear;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();

        transform.localScale = Vector3.one * Settings.SubEffectSize;

        startPos = transform.position;
        endPos = transform.position + (Vector3)(Random.insideUnitCircle.normalized * Settings.EffectDistance);
    }

    private void Update()
    {
        if (t > l) Destroy(gameObject);

        sr.color = Color.Lerp(effectColor, finalColor, t / l);
        transform.position = Vector3.Lerp(startPos, endPos, t / l);

        t += Time.deltaTime;
    }

    public void SetColor(Color color)
    {
        effectColor = color;
        finalColor = new Color(effectColor.r, effectColor.g, effectColor.b, 0f);
        sr.color = effectColor;
    }
}
