using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MM : MonoBehaviour
{
    public static MM Ins;

    [Header("Transition")]
    [SerializeField] private Image screen;
    [SerializeField] private RectTransform canvas;
    [SerializeField] private RectTransform up;
    [SerializeField] private RectTransform down;
    [SerializeField] private AudioClip close;
    [SerializeField] private AudioClip open;
    private float closeScale = 0.38f;//potential placeholder?
    private float margin = 10f;//potential placeholder?

    [Header("Sounds")]
    [SerializeField] private AudioSource MusicPlayer;
    [SerializeField] private AudioSource EffectsPlayer;

    private bool transitioning;

    public Track Track;
    public Result Result;
    
    private void Awake()
    {
        if (Ins != null && Ins != this)
            Destroy(gameObject);
        else
        {
            Ins = this;
            DontDestroyOnLoad(gameObject);
        }

        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y + margin);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y - margin);
    }

    public void LoadScene(string scene, bool simple)
    {
        if (!transitioning)
        {
            transitioning = true;
            if(simple)
                StartCoroutine(Load(scene, simple));
        }
    }

    private IEnumerator SimpleLoad(string scene, bool simple)
    {
        transitioning = true;

        float t = 0f;
        while (t < Settings.TransitionTime)
        {
            if (simple)
                screen.color = Color.Lerp(Color.clear, Color.black, t / Settings.TransitionTime);
            else
            {
                float pos = Mathf.Lerp(canvas.rect.size.y + margin, canvas.rect.size.y * closeScale, t / Settings.TransitionTime);
                up.offsetMin = up.offsetMax = new Vector2(0f, pos);
                down.offsetMin = down.offsetMax = new Vector2(0f, -pos);
            }
            t += Time.deltaTime;
            yield return null;
        }


        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y * closeScale);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y * closeScale);

        yield return new WaitForSeconds(Settings.TransitionWaitTime);
        SceneManager.LoadScene(scene);
        yield return new WaitForSeconds(Settings.TransitionWaitTime);



        transitioning = false;
    }

    private IEnumerator Load(string scene, bool simple)
    {
        transitioning = true;

        float t = 0f;
        while (t < Settings.TransitionTime)
        {
            if (simple)
                screen.color = Color.Lerp(Color.clear, Color.black, t / Settings.TransitionTime);
            else
            {
                float pos = Mathf.Lerp(canvas.rect.size.y + margin, canvas.rect.size.y * closeScale, t / Settings.TransitionTime);
                up.offsetMin = up.offsetMax = new Vector2(0f, pos);
                down.offsetMin = down.offsetMax = new Vector2(0f, -pos);
            }
            t += Time.deltaTime;
            yield return null;
        }


        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y * closeScale);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y * closeScale);

        yield return new WaitForSeconds(Settings.TransitionWaitTime);
        SceneManager.LoadScene(scene);
        yield return new WaitForSeconds(Settings.TransitionWaitTime);



        transitioning = false;
    }

}
