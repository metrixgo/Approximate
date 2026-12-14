using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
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
        up.gameObject.SetActive(false);
        down.gameObject.SetActive(false);
    }

    public void LoadScene(string scene, bool simple)
    {
        if (!transitioning)
        {
            transitioning = true;
            if (simple)
                StartCoroutine(SimpleLoad(scene));
            else
                StartCoroutine(Load(scene));
        }
    }

    private IEnumerator SimpleLoad(string scene)
    {
        float t = 0f;
        while (t < Settings.TransitionTime)
        {
            screen.color = Color.Lerp(Color.clear, Color.black, t / Settings.TransitionTime);
            t += Time.deltaTime;
            yield return null;
        }

        screen.color = Color.black;
        yield return new WaitForSeconds(Settings.TransitionWaitTime);
        if(scene.Trim().ToLower() == "quit")
            Application.Quit();
        else
            SceneManager.LoadScene(scene);
        yield return new WaitForSeconds(Settings.TransitionWaitTime);

        t = 0f;
        while (t < Settings.TransitionTime)
        {
            screen.color = Color.Lerp(Color.black, Color.clear, t / Settings.TransitionTime);
            t += Time.deltaTime;
            yield return null;
        }

        transitioning = false;
    }

    private IEnumerator Load(string scene)
    {
        up.gameObject.SetActive(true);
        down.gameObject.SetActive(true);

        EffectsPlayer.PlayOneShot(close);
        float t = 0f;
        while (t < Settings.TransitionTime)
        {
            float pos = Mathf.Lerp(canvas.rect.size.y + margin, canvas.rect.size.y * closeScale, t / Settings.TransitionTime);
            up.offsetMin = up.offsetMax = new Vector2(0f, pos);
            down.offsetMin = down.offsetMax = new Vector2(0f, -pos);
            t += Time.deltaTime;
            yield return null;
        }

        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y * closeScale);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y * closeScale);
        yield return new WaitForSeconds(Settings.TransitionWaitTime);
        if (scene.Trim().ToLower() == "quit")
            Application.Quit();
        else
            SceneManager.LoadScene(scene);
        yield return new WaitForSeconds(Settings.TransitionWaitTime);

        EffectsPlayer.PlayOneShot(open);
        t = 0f;
        while (t < Settings.TransitionTime)
        {
            float pos = Mathf.Lerp(canvas.rect.size.y * closeScale, canvas.rect.size.y + margin, t / Settings.TransitionTime);
            up.offsetMin = up.offsetMax = new Vector2(0f, pos);
            down.offsetMin = down.offsetMax = new Vector2(0f, -pos);
            t += Time.deltaTime;
            yield return null;
        }

        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y + margin);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y - margin);
        up.gameObject.SetActive(false);
        down.gameObject.SetActive(false);

        transitioning = false;
    }

}
