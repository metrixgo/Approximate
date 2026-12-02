using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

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
    Bad,
}

public class Node
{
    public NodeType type;
    public float time;
    public float spawnTime;

    //Notes
    public GameObject note;

    //Hold & Touch
    public bool hit;
    public bool scored;
    public float length;
    public float effectTime;
    public JudgeType judge;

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
    [SerializeField] private Transform boxMask;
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
    [SerializeField] private GameObject hold;
    [SerializeField] private GameObject touch;
    [SerializeField] private GameObject ddouble;
    [SerializeField] private GameObject noteEffect;
    private Color perfectColor = new Color(0.65f, 1f, 0.65f);
    private Color goodColor = new Color(0.65f, 0.65f, 1f);
    private Color badColor = new Color(1f, 0.65f, 0.65f);

    private double startTime;
    private double ChartTime => AudioSettings.dspTime - startTime - track.chartOffset;
    private float beatLength;

    private AudioSource ad;

    private List<Node> chart = new List<Node>();
    private List<int> curNotes = new List<int>();
    private System.Comparison<int> sortNotes;
    private int spawnIdx = 0;

    private void Awake()
    {
        TP = this;

        boxMask.localScale = new Vector3(GameSettings.boxWidth, GameSettings.boxHeight, 1f);
        up.position = new Vector3(0f, GameSettings.boxHeight / 2f + GameSettings.boxThickness / 2f, 0f);
        up.localScale = new Vector3(GameSettings.boxWidth + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);
        down.position = new Vector3(0f, -GameSettings.boxHeight / 2f - GameSettings.boxThickness / 2f, 0f);
        down.localScale = new Vector3(GameSettings.boxWidth + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);
        left.position = new Vector3(-GameSettings.boxWidth / 2f - GameSettings.boxThickness / 2f, 0f, 0f);
        left.localScale = new Vector3(GameSettings.boxThickness, GameSettings.boxHeight + GameSettings.boxThickness * 2f, 1f);
        right.position = new Vector3(GameSettings.boxWidth / 2f + GameSettings.boxThickness / 2f, 0f, 0f);
        right.localScale = new Vector3(GameSettings.boxThickness, GameSettings.boxHeight + GameSettings.boxThickness * 2f, 1f);

        if (cam.aspect > (GameSettings.boxWidth + GameSettings.boxMargin * 2f) / (GameSettings.boxHeight + GameSettings.boxMargin * 2f))
            cam.orthographicSize = (GameSettings.boxHeight + GameSettings.boxMargin * 2f) / 2f;
        else
            cam.orthographicSize = (GameSettings.boxWidth + GameSettings.boxMargin * 2f) / cam.aspect / 2f;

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
                    break;
                case "hold":
                    node.type = NodeType.Hold;
                    node.time = float.Parse(curLine[1]) * beatLength;
                    node.spawnTime = node.time - GameSettings.boxHeight / GameSettings.noteSpeed;
                    node.hit = false;
                    node.scored = false;
                    node.length = float.Parse(curLine[2]) * beatLength;
                    node.effectTime = GameSettings.holdEffectLength;
                    break;
                case "touch":
                    node.type = NodeType.Touch;
                    node.time = float.Parse(curLine[1]) * beatLength;
                    node.spawnTime = node.time - GameSettings.boxHeight / GameSettings.noteSpeed;
                    node.hit = false;
                    break;
                case "double":
                    node.type = NodeType.Double;
                    node.time = float.Parse(curLine[1]) * beatLength;
                    node.spawnTime = node.time - GameSettings.boxHeight / GameSettings.noteSpeed;
                    node.hit = false;
                    break;
                default:
                    Debug.LogError("Unknown Type: " + curLine[0]);
                    break;
            }
            chart.Add(node);
        }
        chart.Sort((a, b) => a.spawnTime.CompareTo(b.spawnTime));

        sortNotes = (a, b) =>
        {
            float aTime = Mathf.Abs(chart[a].time - (float)ChartTime);
            float bTime = Mathf.Abs(chart[b].time - (float)ChartTime);
            if (aTime == bTime) return chart[a].type.CompareTo(chart[b].type);
            return aTime.CompareTo(bTime);
        };
    }

    private void Update()
    {
        while (spawnIdx < chart.Count && ChartTime > chart[spawnIdx].spawnTime)
        {
            //STILL PLACEHOLDER RANDOMIZATION??? DO I NEED TO FIX IT???
            float left = box.position.x - GameSettings.boxWidth / 2f + GameSettings.tapWidth / 2f;
            float right = box.position.x + GameSettings.boxWidth / 2f - GameSettings.tapWidth / 2f;
            int laneNum = 12;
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
                    curNotes.Add(spawnIdx);
                    break;
                case NodeType.Hold:
                    location.y += GameSettings.noteSpeed * chart[spawnIdx].length / 2f;
                    chart[spawnIdx].note = Instantiate(hold, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.tapWidth, GameSettings.tapHeight + GameSettings.noteSpeed * chart[spawnIdx].length, 1f);
                    curNotes.Add(spawnIdx);
                    break;
                case NodeType.Touch:
                    chart[spawnIdx].note = Instantiate(touch, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.touchWidth, GameSettings.touchHeight, 1f);
                    curNotes.Add(spawnIdx);
                    break;
                case NodeType.Double:
                    chart[spawnIdx].note = Instantiate(ddouble, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.doubleWidth, GameSettings.doubleHeight, 1f);
                    curNotes.Add(spawnIdx);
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

        curNotes.Sort(sortNotes);

        for (int i = 0; i < curNotes.Count; i++)
        {
            Node note = chart[curNotes[i]];

            Vector3 notePos = note.note.transform.localPosition;
            notePos.y = -GameSettings.boxHeight / 2f + GameSettings.noteSpeed * (note.time - (float)ChartTime);
            if (note.type == NodeType.Hold) notePos.y += GameSettings.noteSpeed * note.length / 2f;
            note.note.transform.localPosition = notePos;

            switch (note.type)
            {
                case NodeType.Tap:
                    if (cnt > 0)
                    {
                        if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.perfectRange)
                        {
                            ScoreNote(JudgeType.Perfect);
                            PlayNoteEffect(JudgeType.Perfect, note.note.transform.position);
                            RemoveNote(i);
                            i--; cnt--;
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.goodRange)
                        {
                            ScoreNote(JudgeType.Good);
                            PlayNoteEffect(JudgeType.Good, note.note.transform.position);
                            RemoveNote(i);
                            i--; cnt--;
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.badRange)
                        {
                            ScoreNote(JudgeType.Bad);
                            PlayNoteEffect(JudgeType.Bad, note.note.transform.position);
                            RemoveNote(i);
                            i--; cnt--;
                        }
                        else if (ChartTime > note.time + GameSettings.goodRange)
                        {
                            ScoreNote(JudgeType.Bad);
                            PlayNoteEffect(JudgeType.Bad, note.note.transform.position);
                            RemoveNote(i);
                            i--;
                        }
                    }
                    else if (ChartTime > note.time + GameSettings.goodRange)
                    {
                        ScoreNote(JudgeType.Bad);
                        PlayNoteEffect(JudgeType.Bad, note.note.transform.position);
                        RemoveNote(i);
                        i--;
                    }
                    break;

                case NodeType.Hold:
                    Vector3 effectPos = new Vector3(note.note.transform.position.x, down.position.y, 0f);
                    if (note.hit)
                    {
                        if (ChartTime > note.time + note.length - GameSettings.holdTail)
                        {
                            if (ChartTime > note.time + note.length && note.scored)
                            {
                                RemoveNote(i);
                                i--;
                            }
                            else if (!note.scored)
                            {
                                switch (note.judge)
                                {
                                    case JudgeType.Perfect:
                                        ScoreNote(JudgeType.Perfect);
                                        break;
                                    case JudgeType.Good:
                                        ScoreNote(JudgeType.Good);
                                        break;
                                    case JudgeType.Bad:
                                        Debug.LogError("Didn't do bad for hold yet");
                                        break;
                                    default:
                                        Debug.LogError("Unimplemented JudgeType: " + note.judge);
                                        break;
                                }
                                note.scored = true;
                            }

                            if (note.effectTime < 0f)
                            {
                                if (note.judge == JudgeType.Perfect)
                                    PlayNoteEffect(JudgeType.Perfect, effectPos);
                                else if (note.judge == JudgeType.Good)
                                    PlayNoteEffect(JudgeType.Good, effectPos);
                                note.effectTime = GameSettings.holdEffectLength;
                            }
                            else
                            {
                                note.effectTime -= Time.deltaTime;
                            }
                        }
                        else if (!pressed)
                        {
                            ScoreNote(JudgeType.Bad);
                            PlayNoteEffect(JudgeType.Bad, effectPos);
                            RemoveNote(i);
                            i--;
                        }
                        else if (note.effectTime < 0f)
                        {
                            if (note.judge == JudgeType.Perfect)
                                PlayNoteEffect(JudgeType.Perfect, effectPos);
                            else if (note.judge == JudgeType.Good)
                                PlayNoteEffect(JudgeType.Good, effectPos);
                            note.effectTime = GameSettings.holdEffectLength;
                        }
                        else
                        {
                            note.effectTime -= Time.deltaTime;
                        }
                    }
                    else
                    {
                        if (ChartTime > note.time + GameSettings.goodRange)
                        {
                            ScoreNote(JudgeType.Bad);
                            PlayNoteEffect(JudgeType.Bad, effectPos);
                            RemoveNote(i);
                            i--;
                        }
                        else if (cnt > 0 && Mathf.Abs((float)ChartTime - note.time) < GameSettings.perfectRange)
                        {
                            PlayNoteEffect(JudgeType.Perfect, effectPos);
                            note.hit = true;
                            note.judge = JudgeType.Perfect;
                            cnt--;
                        }
                        else if (cnt > 0 && Mathf.Abs((float)ChartTime - note.time) < GameSettings.goodRange)
                        {
                            PlayNoteEffect(JudgeType.Good, effectPos);
                            note.hit = true;
                            note.judge = JudgeType.Good;
                            cnt--;
                        }
                    }
                    break;

                case NodeType.Touch:
                    if (note.hit && ChartTime > note.time)
                    {
                        ScoreNote(JudgeType.Perfect);
                        PlayNoteEffect(JudgeType.Perfect, note.note.transform.position);
                        RemoveNote(i);
                        i--;
                    }
                    else if (!note.hit && ChartTime > note.time + GameSettings.perfectRange)
                    {
                        ScoreNote(JudgeType.Bad);
                        PlayNoteEffect(JudgeType.Bad, note.note.transform.position);
                        RemoveNote(i);
                        i--;
                    }
                    else if (!note.hit && Mathf.Abs((float)ChartTime - note.time) < GameSettings.perfectRange && pressed)
                    {
                        note.hit = true;
                    }
                    break;
                case NodeType.Double:
                    if (cnt > 0)
                    {
                        if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.perfectRange)
                        {
                            if (note.hit)
                            {
                                ScoreNote(note.judge);
                                PlayNoteEffect(note.judge, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt--;
                            }
                            else if (cnt > 1)
                            {
                                ScoreNote(JudgeType.Perfect);
                                PlayNoteEffect(JudgeType.Perfect, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt-=2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = JudgeType.Perfect;
                                cnt--;
                            }
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.goodRange)
                        {
                            if (note.hit)
                            {
                                JudgeType judge = note.judge == JudgeType.Bad ? JudgeType.Bad : JudgeType.Good;
                                ScoreNote(judge);
                                PlayNoteEffect(judge, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt--;
                            }
                            else if (cnt > 1)
                            {
                                ScoreNote(JudgeType.Good);
                                PlayNoteEffect(JudgeType.Good, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = JudgeType.Good;
                                cnt--;
                            }
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.badRange)
                        {
                            if (note.hit)
                            {
                                ScoreNote(JudgeType.Bad);
                                PlayNoteEffect(JudgeType.Bad, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt--;
                            }
                            else if (cnt > 1)
                            {
                                ScoreNote(JudgeType.Bad);
                                PlayNoteEffect(JudgeType.Bad, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = JudgeType.Bad;
                                cnt--;
                            }
                        }
                        else if (ChartTime > note.time + GameSettings.goodRange)
                        {
                            ScoreNote(JudgeType.Bad);
                            PlayNoteEffect(JudgeType.Bad, note.note.transform.position);
                            RemoveNote(i);
                            i--;
                        }
                    }
                    else if (ChartTime > note.time + GameSettings.goodRange)
                    {
                        ScoreNote(JudgeType.Bad);
                        PlayNoteEffect(JudgeType.Bad, note.note.transform.position);
                        RemoveNote(i);
                        i--;
                    }
                    break;
                default:
                    Debug.LogError("Unimplemented Type: " + chart[curNotes[i]].type);
                    break;
            }
        }
    }

    private void ScoreNote(JudgeType judge)
    {
        switch (judge)
        {
            case JudgeType.Perfect:
                score += 10;
                combo++;
                break;
            case JudgeType.Good:
                score += 5;
                combo++;
                break;
            case JudgeType.Bad:
                combo = 0;
                break;
            default:
                Debug.LogError("Unimplemented JudgeType: " + judge);
                break;
        }

        scoreText.text = score.ToString();
        comboText.text = combo.ToString() + " combo";
    }

    private void RemoveNote(int idx)
    {
        GameObject note = chart[curNotes[idx]].note;
        curNotes.RemoveAt(idx);
        Destroy(note);
    }

    private void PlayNoteEffect(JudgeType judge, Vector3 pos)
    {
        Color color = judge switch
        {
            JudgeType.Perfect => perfectColor,
            JudgeType.Good => goodColor,
            JudgeType.Bad => badColor,
            _ => Color.white,
        };

        Instantiate(noteEffect, pos, Quaternion.identity).GetComponent<NoteEffect>().SetColor(color);
    }
}