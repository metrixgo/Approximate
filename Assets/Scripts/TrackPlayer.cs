using System.Collections.Generic;
using TMPro;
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

public enum Judge
{
    Perfect,
    Good,
    Bad,
}

public enum Edge
{
    Up,
    Down,
    Left,
    Right,
}

public class Node
{
    public NodeType type;
    public float time;
    public float spawnTime;

    //Notes
    public GameObject note;
    public Edge edge;

    //Hold & Touch
    public bool hit;
    public bool scored;
    public float length;
    public float effectTime;
    public Judge judge;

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
    private List<int> upNotes = new List<int>();
    private List<int> downNotes = new List<int>();
    private List<int> leftNotes = new List<int>();
    private List<int> rightNotes = new List<int>();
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
        left.localScale = new Vector3(GameSettings.boxHeight + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);
        right.position = new Vector3(GameSettings.boxWidth / 2f + GameSettings.boxThickness / 2f, 0f, 0f);
        right.localScale = new Vector3(GameSettings.boxHeight + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);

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
                    node.edge = ToEdge(curLine[2]);
                    break;
                case "hold":
                    node.type = NodeType.Hold;
                    node.time = float.Parse(curLine[1]) * beatLength;
                    node.spawnTime = node.time - GameSettings.boxHeight / GameSettings.noteSpeed;
                    node.edge = ToEdge(curLine[2]);
                    node.hit = false;
                    node.scored = false;
                    node.length = float.Parse(curLine[3]) * beatLength;
                    node.effectTime = GameSettings.holdEffectLength;
                    break;
                case "touch":
                    node.type = NodeType.Touch;
                    node.time = float.Parse(curLine[1]) * beatLength;
                    node.spawnTime = node.time - GameSettings.boxHeight / GameSettings.noteSpeed;
                    node.edge = ToEdge(curLine[2]);
                    node.hit = false;
                    break;
                case "double":
                    node.type = NodeType.Double;
                    node.time = float.Parse(curLine[1]) * beatLength;
                    node.spawnTime = node.time - GameSettings.boxHeight / GameSettings.noteSpeed;
                    node.edge = ToEdge(curLine[2]);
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
            float curTime = (float)ChartTime;
            float aTime = Mathf.Abs(chart[a].time - curTime);
            float bTime = Mathf.Abs(chart[b].time - curTime);
            if (aTime == bTime) return chart[a].type.CompareTo(chart[b].type);
            return aTime.CompareTo(bTime);
        };
    }

    private void Update()
    {
        while (spawnIdx < chart.Count && ChartTime > chart[spawnIdx].spawnTime)
        {
            switch (chart[spawnIdx].type)
            {
                case NodeType.Tap:
                    chart[spawnIdx].note = Instantiate(tap, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.tapWidth, GameSettings.tapHeight, 1f);
                    AddNote(spawnIdx);
                    break;
                case NodeType.Hold:
                    location.y += GameSettings.noteSpeed * chart[spawnIdx].length / 2f;
                    chart[spawnIdx].note = Instantiate(hold, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.tapWidth, GameSettings.tapHeight + GameSettings.noteSpeed * chart[spawnIdx].length, 1f);
                    AddNote(spawnIdx);
                    break;
                case NodeType.Touch:
                    chart[spawnIdx].note = Instantiate(touch, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.touchWidth, GameSettings.touchHeight, 1f);
                    AddNote(spawnIdx);
                    break;
                case NodeType.Double:
                    chart[spawnIdx].note = Instantiate(ddouble, location, Quaternion.identity, box);
                    chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.doubleWidth, GameSettings.doubleHeight, 1f);
                    AddNote(spawnIdx);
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

        downNotes.Sort(sortNotes);

        for (int i = 0; i < downNotes.Count; i++)
        {
            Node note = chart[downNotes[i]];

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
                            ScoreNote(Judge.Perfect);
                            PlayNoteEffect(Judge.Perfect, note.note.transform.position);
                            RemoveNote(i);
                            i--; cnt--;
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.goodRange)
                        {
                            ScoreNote(Judge.Good);
                            PlayNoteEffect(Judge.Good, note.note.transform.position);
                            RemoveNote(i);
                            i--; cnt--;
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.badRange)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, note.note.transform.position);
                            RemoveNote(i);
                            i--; cnt--;
                        }
                        else if (ChartTime > note.time + GameSettings.goodRange)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, note.note.transform.position);
                            RemoveNote(i);
                            i--;
                        }
                    }
                    else if (ChartTime > note.time + GameSettings.goodRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.note.transform.position);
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
                                    case Judge.Perfect:
                                        ScoreNote(Judge.Perfect);
                                        break;
                                    case Judge.Good:
                                        ScoreNote(Judge.Good);
                                        break;
                                    case Judge.Bad:
                                        Debug.LogError("Didn't do bad for hold yet");
                                        break;
                                    default:
                                        Debug.LogError("Unimplemented Judge: " + note.judge);
                                        break;
                                }
                                note.scored = true;
                            }

                            if (note.effectTime < 0f)
                            {
                                if (note.judge == Judge.Perfect)
                                    PlayNoteEffect(Judge.Perfect, effectPos);
                                else if (note.judge == Judge.Good)
                                    PlayNoteEffect(Judge.Good, effectPos);
                                note.effectTime = GameSettings.holdEffectLength;
                            }
                            else
                            {
                                note.effectTime -= Time.deltaTime;
                            }
                        }
                        else if (!pressed)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, effectPos);
                            RemoveNote(i);
                            i--;
                        }
                        else if (note.effectTime < 0f)
                        {
                            if (note.judge == Judge.Perfect)
                                PlayNoteEffect(Judge.Perfect, effectPos);
                            else if (note.judge == Judge.Good)
                                PlayNoteEffect(Judge.Good, effectPos);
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
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, effectPos);
                            RemoveNote(i);
                            i--;
                        }
                        else if (cnt > 0 && Mathf.Abs((float)ChartTime - note.time) < GameSettings.perfectRange)
                        {
                            PlayNoteEffect(Judge.Perfect, effectPos);
                            note.hit = true;
                            note.judge = Judge.Perfect;
                            cnt--;
                        }
                        else if (cnt > 0 && Mathf.Abs((float)ChartTime - note.time) < GameSettings.goodRange)
                        {
                            PlayNoteEffect(Judge.Good, effectPos);
                            note.hit = true;
                            note.judge = Judge.Good;
                            cnt--;
                        }
                    }
                    break;

                case NodeType.Touch:
                    if (note.hit && ChartTime > note.time)
                    {
                        ScoreNote(Judge.Perfect);
                        PlayNoteEffect(Judge.Perfect, note.note.transform.position);
                        RemoveNote(i);
                        i--;
                    }
                    else if (!note.hit && ChartTime > note.time + GameSettings.perfectRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.note.transform.position);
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
                                ScoreNote(Judge.Perfect);
                                PlayNoteEffect(Judge.Perfect, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt-=2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = Judge.Perfect;
                                cnt--;
                            }
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.goodRange)
                        {
                            if (note.hit)
                            {
                                Judge judge = note.judge == Judge.Bad ? Judge.Bad : Judge.Good;
                                ScoreNote(judge);
                                PlayNoteEffect(judge, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt--;
                            }
                            else if (cnt > 1)
                            {
                                ScoreNote(Judge.Good);
                                PlayNoteEffect(Judge.Good, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = Judge.Good;
                                cnt--;
                            }
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.badRange)
                        {
                            if (note.hit)
                            {
                                ScoreNote(Judge.Bad);
                                PlayNoteEffect(Judge.Bad, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt--;
                            }
                            else if (cnt > 1)
                            {
                                ScoreNote(Judge.Bad);
                                PlayNoteEffect(Judge.Bad, note.note.transform.position);
                                RemoveNote(i);
                                i--; cnt -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = Judge.Bad;
                                cnt--;
                            }
                        }
                        else if (ChartTime > note.time + GameSettings.goodRange)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, note.note.transform.position);
                            RemoveNote(i);
                            i--;
                        }
                    }
                    else if (ChartTime > note.time + GameSettings.goodRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.note.transform.position);
                        RemoveNote(i);
                        i--;
                    }
                    break;
                default:
                    Debug.LogError("Unimplemented Type: " + chart[downNotes[i]].type);
                    break;
            }
        }
    }

    private Edge ToEdge(string s)
    {
        int idx = 0;
        if (int.TryParse(s, out idx) && idx < 4) return (Edge)idx;
        if (s.ToLower() == "up") return Edge.Up;
        if (s.ToLower() == "down") return Edge.Down;
        if (s.ToLower() == "left") return Edge.Left;
        if (s.ToLower() == "right") return Edge.Right;
        Debug.LogError("Unknown Edge: " + s);
        return Edge.Up;
    }

    private void AddNote(int idx)
    {
        //STILL PLACEHOLDER RANDOMIZATION??? DO I NEED TO FIX IT???
        float leftPos = box.position.x - GameSettings.boxWidth / 2f + GameSettings.tapWidth / 2f;
        float rightPos = box.position.x + GameSettings.boxWidth / 2f - GameSettings.tapWidth / 2f;
        int laneNum = 16;
        int lane = Random.Range(0, laneNum);
        float laneWidth = (rightPos - leftPos) / (laneNum - 1);
        float xPos = laneWidth * lane + leftPos;
        Vector3 position = new Vector3(
            xPos,
            box.position.y + GameSettings.boxHeight / 2,
            box.position.z
        );

        Transform edge = up;

        switch (chart[idx].edge)
        {
            case Edge.Up:
                edge = up;
                upNotes.Add(idx);
                break;
            case Edge.Down:
                edge = down;
                downNotes.Add(idx);
                break;
            case Edge.Left:
                edge = left;
                leftNotes.Add(idx);
                break;
            case Edge.Right:
                edge = right;
                rightNotes.Add(idx);
                break;
            default:
                Debug.LogError("Unknown Edge: " + chart[idx].edge);
                break;
        }

        switch (chart[idx].type)
        {
            case NodeType.Tap:
                chart[spawnIdx].note = Instantiate(tap, position, Quaternion.identity, edge);
                chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.tapWidth, GameSettings.tapHeight, 1f);
                break;
            case NodeType.Hold:
                position.y += GameSettings.noteSpeed * chart[spawnIdx].length / 2f;
                chart[spawnIdx].note = Instantiate(hold, position, Quaternion.identity, edge);
                chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.tapWidth, GameSettings.tapHeight + GameSettings.noteSpeed * chart[spawnIdx].length, 1f);
                break;
            case NodeType.Touch:
                chart[spawnIdx].note = Instantiate(touch, position, Quaternion.identity, edge);
                chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.touchWidth, GameSettings.touchHeight, 1f);
                break;
            case NodeType.Double:
                chart[spawnIdx].note = Instantiate(ddouble, position, Quaternion.identity, edge);
                chart[spawnIdx].note.transform.localScale = new Vector3(GameSettings.doubleWidth, GameSettings.doubleHeight, 1f);
                break;
            default:
                Debug.LogError("Unimplemented Type: " + chart[spawnIdx].type);
                break;
        }
    }

    private void ScoreNote(Judge judge)
    {
        switch (judge)
        {
            case Judge.Perfect:
                score += 10;
                combo++;
                break;
            case Judge.Good:
                score += 5;
                combo++;
                break;
            case Judge.Bad:
                combo = 0;
                break;
            default:
                Debug.LogError("Unimplemented Judge: " + judge);
                break;
        }

        scoreText.text = score.ToString();
        comboText.text = combo.ToString() + " combo";
    }

    private void RemoveNote(int idx)
    {
        GameObject note = chart[downNotes[idx]].note;
        downNotes.RemoveAt(idx);
        Destroy(note);
    }

    private void PlayNoteEffect(Judge judge, Vector3 pos)
    {
        Color color = judge switch
        {
            Judge.Perfect => perfectColor,
            Judge.Good => goodColor,
            Judge.Bad => badColor,
            _ => Color.white,
        };

        Instantiate(noteEffect, pos, Quaternion.identity).GetComponent<NoteEffect>().SetColor(color);
    }
}