using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SelectManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI author;
    [SerializeField] private TextMeshProUGUI level;
    [SerializeField] private TextMeshProUGUI score;
    [SerializeField] private TextMeshProUGUI rank;
    [SerializeField] private TextMeshProUGUI accuracy;
    [SerializeField] private Image thumbnail;

    private int idx = 0;

    private AudioSource ad;
    private float t = 0f;

    private void Start()
    {
        ad = GetComponent<AudioSource>();
        SetTrack(idx);
    }

    private void Update()
    {
        if (MM.Ins.Transitioning)
            ad.volume = 0f;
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
            ad.time = MM.Ins.Tracks[idx].previewStart;
        }

        t += Time.deltaTime;

        if (MM.Ins.Transitioning) return;

        if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
        {
            if (idx == 0) idx = MM.Ins.Tracks.Count - 1;
            else idx--;
            SetTrack(idx);
        }
        if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)
        {
            if (idx == MM.Ins.Tracks.Count - 1) idx = 0;
            else idx++;
            SetTrack(idx);
        }
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            MM.Ins.LoadScene("PlayScene", false);
        }
        if (Keyboard.current.cKey.wasPressedThisFrame || Keyboard.current.ctrlKey.wasPressedThisFrame)
        {
            MM.Ins.LoadScene("SettingsScene", true);
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            MM.Ins.LoadScene("StartingScene", true);
        }
    }

    private void SetTrack(int idx)
    {
        Track curTrack = MM.Ins.Tracks[idx];
        MM.Ins.Track = curTrack;
        title.text = curTrack.title;
        author.text = curTrack.author;
        level.text = curTrack.level;
        thumbnail.sprite = curTrack.thumbnail;

        HighScore hs = MM.Ins.GetScore();
        score.text = hs.Score.ToString("D7");
        rank.text = MM.Ins.Rank(hs.Score);
        accuracy.text = (hs.Accuracy * 100f).ToString("F2") + "%";

        ad.clip = curTrack.clip;
        ad.Play();
        ad.time = curTrack.previewStart;
        t = 0f;
    }
}