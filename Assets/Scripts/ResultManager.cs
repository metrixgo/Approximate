using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[System.Serializable]
public class Result
{
    public int Score;
    public float Accuracy;
    public int MaxCombo;
    public int NumNotes;
    public int Perfect;
    public int Good;
    public int Bad;
}

public class ResultManager : MonoBehaviour
{
    [Header("Info")]
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI level;
    [SerializeField] private Image thumbnail;

    [Header("Stats")]
    [SerializeField] private TextMeshProUGUI rank;
    [SerializeField] private TextMeshProUGUI score;
    [SerializeField] private TextMeshProUGUI accuracy;
    [SerializeField] private TextMeshProUGUI perfect;
    [SerializeField] private TextMeshProUGUI good;
    [SerializeField] private TextMeshProUGUI bad;

    [Header("Music")]
    [SerializeField] private AudioClip resultMusic;

    private Track track;
    private static Result result;

    private AudioSource ad;

    private void Start()
    {
        track = MM.Ins.Track;
        result = MM.Ins.Result;
        MM.Ins.StoreScore();

        title.text = track.title;
        level.text = track.level;
        thumbnail.sprite = track.thumbnail;

        rank.text = MM.Ins.Rank(result.Score);

        score.text = result.Score.ToString("D7");
        accuracy.text = (result.Accuracy * 100f).ToString("F2") + "%";

        perfect.text = "Perfect: " + result.Perfect.ToString();
        good.text = "Good: " + result.Good.ToString();
        bad.text = "Bad: " + result.Bad.ToString();

        ad = GetComponent<AudioSource>();
        ad.volume = Settings.MusicVolume;
        ad.clip = resultMusic;
        ad.Play();
    }

    private void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            MM.Ins.LoadScene("SelectScene", false);
        if (Keyboard.current.enterKey.wasPressedThisFrame)
            MM.Ins.LoadScene("PlayScene", false);
    }
}
