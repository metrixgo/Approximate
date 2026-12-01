using System.Collections.Generic;
using TMPro;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using static UnityEditor.FilePathAttribute;

public enum NodeType
{
    Tap,
    Hold,
    Touch,
    Double,
    Move,
    Text,
}

public enum JudgeType
{
    Perfect,
    Good,
}

public class Node
{
    public NodeType type;
    public float time;
    public float spawnTime;

    //Notes
    public GameObject note;

    //Hold
    public bool hit;
    public float length;
    public float effectTime;
    public JudgeType judgeType;

    public string text;
    public float fadeIn;
    public float duration;
    public float fadeOut;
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
    [SerializeField] private GameObject touch;
    [SerializeField] private GameObject perfectEffect;
    [SerializeField] private GameObject goodEffect;
    [SerializeField] private GameObject badEffect;

    private double startTime;
    private double ChartTime => AudioSettings.dspTime - startTime - track.chartOffset;
    private float beatLength;

    private AudioSource ad;

    private List<Node> chart = new List<Node>();
    private List<int> curNodes = new List<int>();
    private int spawnIdx = 0;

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
            string trimLine = line.Trim();
            if (trimLine.StartsWith("//") || trimLine.StartsWith("#") || trimLine.Length == 0)
                continue;

            string[] curLine = trimLine.Split(";");
            for (int i = 0; i < curLine.Length; i++)
                curLine[i] = curLine[i].Trim();

            Node node = new Node();

            switch (curLine[0].ToLower())
            {
                case "tap":
                    node.type = NodeType.Tap;
                    node.time = float.Parse(curLine[1]) * beatLength;
                    node.spawnTime = node.time - GameSettings.boxHeight / GameSettings.noteSpeed;
                    chart.Add(node);
                    break;
                case "hold":
                    node.type = NodeType.Hold;
                    node.time = float.Parse(curLine[1]) * beatLength;
                    node.hit = false;
                    node.length = float.Parse(curLine[2]) * beatLength;
                    node.effectTime = GameSettings.holdEffectLength;
                    node.spawnTime = node.time - GameSettings.boxHeight / GameSettings.noteSpeed;
                    chart.Add(node);
                    break;
                default:
                    Debug.LogError("Unknown Type: " + curLine[0]);
                    break;
            }
        }
    }

    private void Update()
    {
        while (spawnIdx < chart.Count && ChartTime > chart[spawnIdx].spawnTime)
        {
            float left = box.position.x - GameSettings.boxWidth / 2f + GameSettings.tapWidth / 2f;
            float right = box.position.x + GameSettings.boxWidth / 2f - GameSettings.tapWidth / 2f;
            int laneNum = 8;
            int lane = Random.Range(0, laneNum);
            float laneWidth = (right - left) / (laneNum - 1);
            float xPos = laneWidth * lane + left;
            Vector3 location = new Vector3(
                xPos,
                box.position.y + GameSettings.boxHeight / 2f,
                box.position.z
            );

            switch (chart[spawnIdx].type)
            {
                case NodeType.Tap:
                    chart[spawnIdx].note = Instantiate(tap, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.tapWidth, GameSettings.tapHeight, 1f);
                    curNodes.Add(spawnIdx);
                    break;
                case NodeType.Hold:
                    location.y += GameSettings.noteSpeed * chart[spawnIdx].length / 2f;
                    chart[spawnIdx].note = Instantiate(tap, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.tapWidth, GameSettings.tapHeight + GameSettings.noteSpeed * chart[spawnIdx].length, 1f);
                    curNodes.Add(spawnIdx);
                    break;
                case NodeType.Touch:
                    chart[spawnIdx].note = Instantiate(touch, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.touchWidth, GameSettings.touchHeight, 1f);
                    curNodes.Add(spawnIdx);
                    break;
                default:
                    Debug.LogError("Unimplemented Type: " + chart[spawnIdx].type);
                    break;
            }

            spawnIdx++;

        }

        int cnt = 0;
        foreach (KeyControl key in Keyboard.current.allKeys)
            if (key.wasPressedThisFrame) cnt++;
        bool pressed = Keyboard.current.anyKey.isPressed;

        for (int i = 0; i < curNodes.Count; i++)
        {
            Node node = chart[curNodes[i]];

            switch (node.type)
            {
                case NodeType.Tap:
                    if (ChartTime > node.time + GameSettings.goodRange)
                    { ScoreMiss(i); i--; }
                    else if (cnt > 0 && Mathf.Abs((float)ChartTime - node.time) < GameSettings.perfectRange)
                    { ScorePerfect(i); i--; cnt--; }
                    else if (cnt > 0 && Mathf.Abs((float)ChartTime - node.time) < GameSettings.goodRange)
                    { ScoreGood(i); i--; cnt--; }
                    break;
                case NodeType.Hold:
                    Vector3 effectPos = new Vector3(node.note.transform.position.x, down.position.y, 0f);
                    if (node.hit)
                    {
                        if (ChartTime > node.time + node.length - GameSettings.holdTail)
                        {
                            if (node.judgeType == JudgeType.Perfect)
                            { ScorePerfect(i, effectPos); i--; }
                            else if (node.judgeType == JudgeType.Good)
                            { ScoreGood(i, effectPos); i--; }
                            else
                                Debug.LogError("Unimplemented JudgeType: " + node.judgeType);
                        }
                        else if (!pressed)
                        {
                            ScoreMiss(i, effectPos); i--;
                        }
                        else if (node.effectTime < 0f)
                        {
                            if (node.judgeType == JudgeType.Perfect)
                                Instantiate(perfectEffect, effectPos, Quaternion.identity);
                            else if (node.judgeType == JudgeType.Good)
                                Instantiate(goodEffect, effectPos, Quaternion.identity);
                            node.effectTime = GameSettings.holdEffectLength;
                        }
                        else
                        {
                            node.effectTime -= Time.deltaTime;
                        }
                    }
                    else
                    {
                        if (cnt > 0)
                        {
                            if (ChartTime > node.time + GameSettings.goodRange)
                            { ScoreMiss(i, effectPos); i--; }
                            else if (Mathf.Abs((float)ChartTime - node.time) < GameSettings.perfectRange)
                            { Instantiate(perfectEffect, effectPos, Quaternion.identity); node.hit = true; node.judgeType = JudgeType.Perfect; cnt--; }
                            else if (Mathf.Abs((float)ChartTime - node.time) < GameSettings.goodRange)
                            { Instantiate(goodEffect, effectPos, Quaternion.identity); node.hit = true; node.judgeType = JudgeType.Good; cnt--; }
                        }
                    }
                    break;
                case NodeType.Touch:
                    if (pressed)
                    {
                        if (ChartTime > node.time + GameSettings.goodRange)
                        { ScoreMiss(i); i--; }
                        else if (Mathf.Abs((float)ChartTime - node.time) < GameSettings.perfectRange)
                        { ScorePerfect(i); i--; }
                        else if (Mathf.Abs((float)ChartTime - node.time) < GameSettings.goodRange)
                        { ScoreGood(i); i--; }
                    }
                    break;
                default:
                    Debug.LogError("Unimplemented Type: " + chart[i].type);
                    break;
            }
        }
    }

    private void ScorePerfect(int idx) => ScorePerfect(idx, chart[curNodes[idx]].note.transform.position);
    private void ScoreGood(int idx) => ScoreGood(idx, chart[curNodes[idx]].note.transform.position);
    private void ScoreMiss(int idx) => ScoreMiss(idx, chart[curNodes[idx]].note.transform.position);

    private void ScorePerfect(int idx, Vector3 pos)
    {
        score += 10;
        scoreText.text = score.ToString();
        combo++;
        comboText.text = combo.ToString() + " combo";

        GameObject note = chart[curNodes[idx]].note;
        curNodes.RemoveAt(idx);
        Instantiate(perfectEffect, pos, Quaternion.identity);
        Destroy(note);
    }

    private void ScoreGood(int idx, Vector3 pos)
    {
        score += 5;
        scoreText.text = score.ToString();
        combo++;
        comboText.text = combo.ToString() + " combo";

        GameObject note = chart[curNodes[idx]].note;
        curNodes.RemoveAt(idx);
        Instantiate(goodEffect, pos, Quaternion.identity);
        Destroy(note);
    }

    private void ScoreMiss(int idx, Vector3 pos)
    {
        combo = 0;
        comboText.text = combo.ToString() + " combo";

        GameObject note = chart[curNodes[idx]].note;
        curNodes.RemoveAt(idx);
        Instantiate(badEffect, pos, Quaternion.identity);
        Destroy(note);
    }
}