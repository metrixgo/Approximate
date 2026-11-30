using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class NoteData
{
    public GameObject note;
    public float time;

    public NoteData(float time)
    {
        this.time = time;
    }
}

public class TrackPlayer : MonoBehaviour
{
    public static TrackPlayer TP;

    [Header("Track")]
    [SerializeField] private Track track;

    [Header("Box")]
    [SerializeField] private Transform box;
    [SerializeField] private Transform up;
    [SerializeField] private Transform down;
    [SerializeField] private Transform left;
    [SerializeField] private Transform right;

    [Header("Camera")]
    [SerializeField] private Camera cam;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI comboText;
    private int score = 0;
    private int combo = 0;

    [Header("Notes")]
    [SerializeField] private GameObject tap;
    [SerializeField] private GameObject perfectEffect;
    [SerializeField] private GameObject goodEffect;

    private double startTime;
    private double ChartTime => AudioSettings.dspTime - startTime - track.chartOffset;
    private float beatLength;

    private AudioSource ad;

    private List<NoteData> chart = new List<NoteData>();
    private int spawnIdx = 0;
    private int judgeIdx = 0;

    private void Awake()
    {
        TP = this;

        up.position = new Vector3(0f, GameSettings.boxHeight / 2f + GameSettings.boxThickness / 2f, 0f);
        up.localScale = new Vector3(GameSettings.boxWidth + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);
        down.position = new Vector3(0f, -GameSettings.boxHeight / 2f - GameSettings.boxThickness / 2f, 0f);
        down.localScale = new Vector3(GameSettings.boxWidth + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);
        left.position = new Vector3(-GameSettings.boxWidth / 2f - GameSettings.boxThickness / 2f, 0f, 0f);
        left.localScale = new Vector3(GameSettings.boxThickness, GameSettings.boxHeight + GameSettings.boxThickness * 2f, 1f);
        right.position = new Vector3(GameSettings.boxWidth / 2f + GameSettings.boxThickness / 2f, 0f, 0f);
        right.localScale = new Vector3(GameSettings.boxThickness, GameSettings.boxHeight + GameSettings.boxThickness * 2f, 1f);

        scoreText.text = score.ToString();

        startTime = AudioSettings.dspTime + track.clipOffset;
        beatLength = 60f / track.bpm;

        ad = GetComponent<AudioSource>();
        ad.clip = track.clip;
        ad.PlayScheduled(startTime);

        string[] lines = track.chart.text.Split("\n");
        foreach (string line in lines)
        {
            string[] curLine = line.Trim().Split(";");
            chart.Add(new NoteData(float.Parse(curLine[1]) * beatLength));
        }
    }

    private void Update()
    {
        while (spawnIdx < chart.Count && ChartTime + GameSettings.boxHeight / GameSettings.noteSpeed > chart[spawnIdx].time)
        {
            //placeholder randomization becasue i want to avoid overlapping
            float left = box.position.x - GameSettings.boxWidth / 2f + GameSettings.tapWidth / 2f + 0.1f;
            float right = box.position.x + GameSettings.boxWidth / 2f - GameSettings.tapWidth / 2f - 0.1f;
            int laneNum = 8;
            int lane = Random.Range(0, laneNum);
            float laneWidth = (right - left) / (laneNum - 1);
            float xPos = laneWidth * lane + left;
            Vector3 location = new Vector3(
                xPos,
                box.position.y + GameSettings.boxHeight / 2f,
                box.position.z
            );

            chart[spawnIdx].note = Instantiate(tap, location, Quaternion.identity);
            //chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.tapWidth, GameSettings.tapHeight, 1f);
            //need resize image, adjust scale properly
            spawnIdx++;
        }

        int cnt = 0;
        foreach (KeyControl key in Keyboard.current.allKeys)
            if (key.wasPressedThisFrame) cnt++;

        while(cnt > 0 && judgeIdx < spawnIdx && ChartTime > chart[judgeIdx].time - GameSettings.goodRange)
        {
            if (Mathf.Abs((float)ChartTime - chart[judgeIdx].time) < GameSettings.perfectRange) ScorePerfect();
            else ScoreGood();
            cnt--;
        }

        while (judgeIdx < spawnIdx && ChartTime > chart[judgeIdx].time + GameSettings.goodRange)
        {
            ScoreMiss();
        }
    }

    private void ScorePerfect()
    {
        score += 10;
        scoreText.text = score.ToString();
        combo++;
        comboText.text = combo.ToString() + " combo";

        GameObject note = chart[judgeIdx++].note;
        Instantiate(perfectEffect, note.transform.position, Quaternion.identity);
        Destroy(note);
    }

    private void ScoreGood()
    {
        score += 5;
        scoreText.text = score.ToString();
        combo++;
        comboText.text = combo.ToString() + " combo";

        GameObject note = chart[judgeIdx++].note;
        Instantiate(goodEffect, note.transform.position, Quaternion.identity);
        Destroy(note);
    }

    private void ScoreMiss()
    {
        combo = 0;
        comboText.text = combo.ToString() + " combo";

        GameObject note = chart[judgeIdx++].note;
        Destroy(note);
    }
}