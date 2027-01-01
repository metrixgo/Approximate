using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SelectManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI author;
    [SerializeField] private TextMeshProUGUI score;
    [SerializeField] private TextMeshProUGUI rank;
    [SerializeField] private TextMeshProUGUI accuracy;
    [SerializeField] private Image thumbnail;
    [SerializeField] private TextMeshProUGUI[] levels;
    [SerializeField] private Image[] diffs;
    [SerializeField] private GameObject lockCover;
    [SerializeField] private TextMeshProUGUI lockPrompt;

    private int idx = 0;

    private AudioSource ad;
    private float t = 0f;

    private void Start()
    {
        ad = GetComponent<AudioSource>();

        if (MM.I.Track != null) idx = MM.I.Track.id;

        SetTrack(idx);
        SetDiff(MM.I.Diff);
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
            ad.time = MM.I.Tracks[idx].previewStart;
        }

        t += Time.deltaTime;

        if (MM.I.Transitioning) return;

        if (Keyboard.current.upArrowKey.wasPressedThisFrame)
        {
            Up();
        }
        if (Keyboard.current.downArrowKey.wasPressedThisFrame)
        {
            Down();
        }
        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
        {
            SetDiff(MM.I.Diff - 1);
        }
        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
        {
            SetDiff(MM.I.Diff + 1);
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
            MM.I.LoadScene("StartingScene", true);
        }
    }

    public void Up()
    {
        if (MM.I.Transitioning) return;
        if (idx == 0) idx = MM.I.Tracks.Count - 1;
        else idx--;
        SetTrack(idx);
    }

    public void Down()
    {
        if (MM.I.Transitioning) return;
        if (idx == MM.I.Tracks.Count - 1) idx = 0;
        else idx++;
        SetTrack(idx);
    }
    public void SetDiff(int diff)
    {
        MM.I.Diff = Mathf.Clamp(diff, 0, Settings.diffLevels - 1);
        foreach (Image i in diffs)
            i.color = Settings.normalColor;
        diffs[MM.I.Diff].color = Settings.selectedColor;

        SetScores();
    }

    public void GoPlay()
    {
        if (MM.I.Transitioning) return;
        if (MM.I.Cleared(MM.I.Track.unlock))
            MM.I.LoadScene("PlayScene", false);
    }

    public void GoSettings()
    {
        if (MM.I.Transitioning) return;
        MM.I.LoadScene("SettingsScene", true);
    }

    private void SetTrack(int idx)
    {
        MM.I.Track = MM.I.Tracks[idx];
        title.text = MM.I.Track.title;
        author.text = MM.I.Track.author;
        thumbnail.sprite = MM.I.Track.thumbnail;

        for (int i = 0; i < Settings.diffLevels; i++)
            levels[i].text = MM.I.Track.charts[i].name;

        if (!MM.I.Cleared(MM.I.Track.unlock))
        {
            lockCover.SetActive(true);
            lockPrompt.text = "Reach a rank of <i><b>¦Ã</b></i> or higher in any level of <i>" + MM.I.Id2Track(MM.I.Track.unlock).title + "</i> to unlock";
        }
        else
        {
            lockCover.SetActive(false);
        }

        lockCover.SetActive(!MM.I.Cleared(MM.I.Track.unlock));

        SetScores();

        ad.clip = MM.I.Track.clip;
        ad.Play();
        ad.time = MM.I.Track.previewStart;
        t = 0f;
    }

    private void SetScores()
    {
        HighScore hs = MM.I.GetScore();
        score.text = hs.Score.ToString("D7");
        rank.text = hs.Rank;
        accuracy.text = (hs.Accuracy * 100f).ToString("F2") + "%";
    }
}