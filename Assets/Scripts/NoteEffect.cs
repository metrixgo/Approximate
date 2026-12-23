using UnityEngine;

public class NoteEffect : MonoBehaviour
{
    [SerializeField] private GameObject subEffect;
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

    private void Start()
    {
        for (int i = 0; i < Settings.NumSubEffects; i++)
            Instantiate(subEffect, transform.position, transform.rotation).GetComponent<SubNoteEffect>().SetColor(effectColor);
    }

    private void Update()
    {
        if (t > l) Destroy(gameObject);

        transform.localScale = Vector3.one * Mathf.Lerp(Settings.NoteEffectSize, Settings.NoteEffectEndSize, t / l);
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
