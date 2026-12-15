using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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

    private void Start()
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
            MM.Ins.Track = curTrack;
            MM.Ins.LoadScene("PlayScene", false);
        }
        if (Keyboard.current.cKey.wasPressedThisFrame || Keyboard.current.ctrlKey.wasPressedThisFrame)
        {
            MM.Ins.LoadScene("CalibrationScene", true);
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            MM.Ins.LoadScene("Quit", true);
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
}
