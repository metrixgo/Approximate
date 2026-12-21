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
    [SerializeField] private GameObject lockCover;
    [SerializeField] private TextMeshProUGUI lockPrompt;

    private int idx = 0;

    private AudioSource ad;
    private float t = 0f;

    private void Start()
    {
        ad = GetComponent<AudioSource>();

        if (MM.Ins.Track != null) idx = MM.Ins.Track.id;

        SetTrack(idx);
    }

    private void Update()
    {
        if (t < Settings.PreviewBlend)
            ad.volume = Mathf.Lerp(0f, 1f, t / Settings.PreviewBlend);
        else if (t > Settings.PreviewLength - Settings.PreviewBlend)
            ad.volume = Mathf.Lerp(0f, 1f, (Settings.PreviewLength - t) / Settings.PreviewBlend);
        else
            ad.volume = 1f;

        if (t > Settings.PreviewLength)
        {
            t -= Settings.PreviewLength;
            ad.Play();
            ad.time = MM.Ins.Tracks[idx].previewStart;
        }

        t += Time.deltaTime;

        if (MM.Ins.Transitioning) return;

        if (Keyboard.current.upArrowKey.wasPressedThisFrame)
        {
            Up();
        }
        if (Keyboard.current.downArrowKey.wasPressedThisFrame)
        {
            Down();
        }
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            GoPlay();
        }
        if (Keyboard.current.cKey.wasPressedThisFrame ||
            Keyboard.current.ctrlKey.wasPressedThisFrame ||
            Keyboard.current.sKey.wasPressedThisFrame)
        {
            GoSettings();
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            MM.Ins.LoadScene("StartingScene", true);
        }
    }

    public void Up()
    {
        if (MM.Ins.Transitioning) return;
        if (idx == 0) idx = MM.Ins.Tracks.Count - 1;
        else idx--;
        SetTrack(idx);
    }

    public void Down()
    {
        if (MM.Ins.Transitioning) return;
        if (idx == MM.Ins.Tracks.Count - 1) idx = 0;
        else idx++;
        SetTrack(idx);
    }

    public void GoPlay()
    {
        if (MM.Ins.Transitioning) return;
        if (MM.Ins.Unlocked(idx))
            MM.Ins.LoadScene("PlayScene", false);
    }

    public void GoSettings()
    {
        if (MM.Ins.Transitioning) return;
        MM.Ins.LoadScene("SettingsScene", true);
    }

    private void SetTrack(int idx)
    {
        Track curTrack = MM.Ins.Tracks[idx];
        MM.Ins.Track = curTrack;
        title.text = curTrack.title;
        author.text = curTrack.author;
        level.text = curTrack.level;
        thumbnail.sprite = curTrack.thumbnail;

        if (!MM.Ins.Unlocked(idx))
        {
            lockCover.SetActive(true);
            lockPrompt.text = "Play <i>" + MM.Ins.Id2Track(curTrack.unlock).title + "</i> to unlock";
        }
        else
        {
            lockCover.SetActive(false);
        }

        lockCover.SetActive(!MM.Ins.Unlocked(idx));

        HighScore hs = MM.Ins.GetScore();
        score.text = hs.Score.ToString("D7");
        rank.text = hs.Rank;
        accuracy.text = (hs.Accuracy * 100f).ToString("F2") + "%";

        ad.clip = curTrack.clip;
        ad.Play();
        ad.time = curTrack.previewStart;
        t = 0f;
    }
}