using UnityEngine;
using UnityEngine.UI;

public class PlaceholderTransition : MonoBehaviour
{
    [SerializeField] private bool disappear = true;

    private float t = 0f;
    private float l = Settings.transitionTime;
    private Image img;

    private void Awake()
    {
        img = GetComponent<Image>();
        transform.localPosition = Vector3.zero;
    }

    private void Update()
    {
        if (disappear)
            img.color = Color.Lerp(Color.black, Color.clear, t / l);
        else
            img.color = Color.Lerp(Color.clear, Color.black, t / l);

        if (t > l) Destroy(gameObject);
        t += Time.deltaTime;
    }
}
