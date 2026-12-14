using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SelectSongManager : MonoBehaviour
{
    [Header("Tracks")]
    public Track[] tracks;
    private Track curTrack;
    private int idx = 0;

    [Header("UI")]
    public TextMeshProUGUI title;
    public TextMeshProUGUI author;
    public TextMeshProUGUI level;
    public Image thumbnail;

    [Header("Placeholder")]
    [SerializeField] private Transform canvas;
    [SerializeField] private GameObject transition;

    private AudioSource ad;
    private float t = 0f;

    private void Awake()
    {
        ad = GetComponent<AudioSource>();

        SetTrack(idx);
    }

    private void Update()
    {
        if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
        {
            if (idx == 0) idx = tracks.Length - 1;
            else idx--;
            SetTrack(idx);
        }
        if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)
        {
            if (idx == tracks.Length - 1) idx = 0;
            else idx++;
            SetTrack(idx);
        }
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            TrackPlayer.track = curTrack;
            StartCoroutine(Quit("PlayScene"));
        }
        if (Keyboard.current.cKey.wasPressedThisFrame || Keyboard.current.ctrlKey.wasPressedThisFrame)
        {
            StartCoroutine(Quit("CalibrationScene"));
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            StartCoroutine(Quit());
        }

        if (t < Settings.PreviewBlend)
            ad.volume = Mathf.Lerp(0f, Settings.MusicVolume, t / Settings.PreviewBlend);
        else if (t > Settings.PreviewLength - Settings.PreviewBlend)
            ad.volume = Mathf.Lerp(0f, Settings.MusicVolume, (Settings.PreviewLength - t) / Settings.PreviewBlend);
        else
            ad.volume = Settings.MusicVolume;

        if (t > Settings.PreviewLength)
        {
            t -= Settings.PreviewLength;
            ad.Play();
            ad.time = curTrack.previewStart;
        }

        t += Time.deltaTime;
    }

    private void SetTrack(int idx)
    {
        curTrack = tracks[idx];
        title.text = curTrack.title;
        author.text = curTrack.author;
        level.text = curTrack.level;
        thumbnail.sprite = curTrack.thumbnail;

        ad.clip = curTrack.clip;
        ad.Play();
        ad.time = curTrack.previewStart;
        t = 0f;
    }

    private IEnumerator Quit(string s)//PLACEHOLDER!!!
    {
        Instantiate(transition, canvas);
        yield return new WaitForSeconds(Settings.TransitionTime);
        SceneManager.LoadScene(s);
    }

    private IEnumerator Quit()//PLACEHOLDER!!!
    {
        Instantiate(transition, canvas);
        yield return new WaitForSeconds(Settings.TransitionTime);
        Application.Quit();
    }
}
