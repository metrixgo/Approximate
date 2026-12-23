using UnityEngine;

public class MoveEffect : MonoBehaviour
{
    private SpriteRenderer sr;

    private float t = 0f;
    private float l = Settings.MoveEffectLength;
    private Vector3 startPos;
    private Vector3 endPos;
    private Color effectColor = Settings.MoveColor;
    private Color finalColor;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        finalColor = new Color(Settings.MoveColor.r, Settings.MoveColor.g, Settings.MoveColor.b, 0f);

        transform.localScale = Vector3.one * Settings.MoveEffectSize;

        startPos = transform.position;
        endPos = transform.position + (Vector3)(Random.insideUnitCircle.normalized * Settings.MoveEffectDistance);
    }

    private void Update()
    {
        if (t > l) Destroy(gameObject);

        sr.color = Color.Lerp(effectColor, finalColor, t / l);
        transform.position = Vector3.Lerp(startPos, endPos, t / l);

        t += Time.deltaTime;
    }
}
