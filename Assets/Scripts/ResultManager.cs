using System.Collections.Generic;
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

    [Header("Quotes")]
    [SerializeField] private TextMeshProUGUI quoteText;
    [SerializeField] private TextAsset quotes;
    private static List<string> quoteList = new List<string>();

    private AudioSource ad;
    private bool newUnlock = false;

    private void Start()
    {
        newUnlock = MM.I.StoreScore();

        title.text = MM.I.Track.title;
        level.text = MM.I.Track.charts[MM.I.Diff].name;
        thumbnail.sprite = MM.I.Track.thumbnail;

        rank.text = MM.I.Rank(MM.I.Result.Score);

        score.text = MM.I.Result.Score.ToString("D7");
        accuracy.text = (MM.I.Result.Accuracy * 100f).ToString("F2") + "%";

        perfect.text = MM.I.Result.Perfect.ToString();
        good.text = MM.I.Result.Good.ToString();
        bad.text = MM.I.Result.Bad.ToString();

        ad = GetComponent<AudioSource>();
        ad.clip = resultMusic;
        ad.Play();

        NewQuote();
    }

    private void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            Menu();
        if (Keyboard.current.enterKey.wasPressedThisFrame)
            Play();
    }

    public void Menu()
    {
        if (newUnlock)
            MM.I.LoadScene("VideoScene", true);
        else
            MM.I.LoadScene("SelectScene", false);
    }

    public void Play()
    {
        if (newUnlock)
            MM.I.LoadScene("VideoScene", true);
        else
            MM.I.LoadScene("PlayScene", false);
    }

    public void NewQuote()
    {
        if (quoteList.Count == 0)
            foreach (string quote in quotes.text.Split("\n"))
                quoteList.Add(quote.Trim());

        quoteText.text = "¡ª \"" + quoteList[Random.Range(0, quoteList.Count)] + "\"";
    }
}