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
            SceneManager.LoadScene("PlayScene");
        }
        if (Keyboard.current.cKey.wasPressedThisFrame || Keyboard.current.ctrlKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene("CalibrationScene");
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Application.Quit();
        }

        if (t < Settings.previewBlend)
            ad.volume = Mathf.Lerp(0f, Settings.musicVolume, t / Settings.previewBlend);
        else if (t > Settings.previewLength - Settings.previewBlend)
            ad.volume = Mathf.Lerp(0f, Settings.musicVolume, (Settings.previewLength - t) / Settings.previewBlend);
        else
            ad.volume = Settings.musicVolume;

        if (t > Settings.previewLength)
        {
            t -= Settings.previewLength;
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
}
