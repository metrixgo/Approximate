using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Result
{
    public int score;
    public float accuracy;
    public int maxCombo;
    public int numNotes;
    public int perfect;
    public int good;
    public int bad;
}

public class ResultManager : MonoBehaviour
{
    [Header("Track")]
    public static Track track;
    public static Result result;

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

    [Header("Placeholder")]
    [SerializeField] private Transform canvas;
    [SerializeField] private GameObject transition;

    private AudioSource ad;

    private void Awake()
    {
        title.text = track.title;
        level.text = track.level;
        thumbnail.sprite = track.thumbnail;

        if (result.score == Settings.maxScore) rank.text = "¡Ö";
        else if (result.score >= Settings.chiScore) rank.text = "¦Ö";
        else if (result.score >= Settings.alphaScore) rank.text = "¦Á";
        else if (result.score >= Settings.betaScore) rank.text = "¦Â";
        else if (result.score >= Settings.gammaScore) rank.text = "¦Ã";
        else if (result.score >= Settings.deltaScore) rank.text = "¦Ä";
        else rank.text = "¦Å";

        score.text = result.score.ToString("D7");
        accuracy.text = (result.accuracy * 100f).ToString("F2") + "%";

        perfect.text = "Perfect: " + result.perfect.ToString();
        good.text = "Good: " + result.good.ToString();
        bad.text = "Bad: " + result.bad.ToString();

        ad = GetComponent<AudioSource>();
        ad.volume = Settings.musicVolume;
        ad.clip = resultMusic;
        ad.Play();
    }

    private void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            StartCoroutine(Quit("SelectScene"));
        }
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            StartCoroutine(Quit("PlayScene"));
        }
    }

    private IEnumerator Quit(string s)//PLACEHOLDER!!!
    {
        Instantiate(transition, canvas);
        yield return new WaitForSeconds(Settings.transitionTime);
        SceneManager.LoadScene(s);
    }
}
