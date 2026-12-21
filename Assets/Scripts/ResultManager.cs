using NUnit.Framework;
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

        perfect.text = result.Perfect.ToString();
        good.text = result.Good.ToString();
        bad.text = result.Bad.ToString();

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
        MM.Ins.LoadScene("SelectScene", false);
    }

    public void Play()
    {
        MM.Ins.LoadScene("PlayScene", false);
    }

    public void NewQuote()
    {
        if (quoteList.Count == 0)
            foreach (string quote in quotes.text.Split("\n"))
                quoteList.Add(quote.Trim());

        quoteText.text = "¡ª \"" + quoteList[Random.Range(0, quoteList.Count)] + "\"";
    }
}
