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
    public TextMeshProUGUI title;
    public TextMeshProUGUI level;
    public Image thumbnail;

    [Header("Stats")]
    public TextMeshProUGUI rank;
    public TextMeshProUGUI score;
    public TextMeshProUGUI accuracy;
    public TextMeshProUGUI perfect;
    public TextMeshProUGUI good;
    public TextMeshProUGUI bad;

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
    }

    private void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene("SelectScene");
        }
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene("PlayScene");
        }
    }
}
