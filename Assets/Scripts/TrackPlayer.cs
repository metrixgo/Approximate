using System.Collections.Generic;
using TMPro;
using UnityEditor.Experimental.GraphView;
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

    public GameObject note;
    public Edge edge;
    public float position;

    public bool hit;
    public bool scored;
    public float length;
    public float effectTime;
    public Judge judge;

    public float speed;
}

public class TrackPlayer : MonoBehaviour
{
    public static TrackPlayer TP;

    [Header("Track")]
    [SerializeField] private Track track;

    [Header("Box")]
    [SerializeField] private Transform box;
    [SerializeField] private Transform boxMask;
    [SerializeField] private Transform upLane;
    [SerializeField] private Transform downLane;
    [SerializeField] private Transform leftLane;
    [SerializeField] private Transform rightLane;
    [SerializeField] private SpriteRenderer upLine;
    [SerializeField] private SpriteRenderer downLine;
    [SerializeField] private SpriteRenderer leftLine;
    [SerializeField] private SpriteRenderer rightLine;
    [SerializeField] private SpriteRenderer upArrow;
    [SerializeField] private SpriteRenderer downArrow;
    [SerializeField] private SpriteRenderer leftArrow;
    [SerializeField] private SpriteRenderer rightArrow;

    [Header("Camera")]
    [SerializeField] private Camera cam;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI comboText;
    private int score = 0;
    private int combo = 0;

    [Header("AudioSources")]
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioSource effects;

    [Header("Notes")]
    [SerializeField] private GameObject tap;
    [SerializeField] private AudioClip tapSound;
    [SerializeField] private GameObject hold;
    [SerializeField] private AudioClip holdSound;
    [SerializeField] private GameObject touch;
    [SerializeField] private AudioClip touchSound;
    [SerializeField] private GameObject @double;
    [SerializeField] private AudioClip doubleSound;
    [SerializeField] private GameObject noteEffect;
    private Color perfectColor = new Color(0.65f, 1f, 0.65f);
    private Color goodColor = new Color(0.65f, 0.65f, 1f);
    private Color badColor = new Color(1f, 0.65f, 0.65f);

    private double startTime;
    private double ChartTime => AudioSettings.dspTime - startTime - track.chartOffset;
    private float beatLength;

    private List<Node> chart = new List<Node>();
    private List<Node> curNodes = new List<Node>();
    private System.Comparison<Node> sortNotes;
    private int spawnIdx = 0;

    private void Awake()
    {
        TP = this;

        boxMask.localScale = new Vector3(GameSettings.boxWidth, GameSettings.boxHeight, 1f);
        upLane.position = new Vector3(0f, GameSettings.boxHeight / 2f + GameSettings.boxThickness / 2f, 0f);
        upLine.transform.localScale = new Vector3(GameSettings.boxWidth + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);
        upArrow.transform.position = new Vector3(0f, -GameSettings.moveHeight / 2f - GameSettings.boxThickness / 2f, 1f);
        upArrow.transform.localScale = new Vector3(GameSettings.boxWidth + GameSettings.boxThickness * 2f, GameSettings.moveHeight, 1f);
        downLane.position = new Vector3(0f, -GameSettings.boxHeight / 2f - GameSettings.boxThickness / 2f, 0f);
        downLine.transform.localScale = new Vector3(GameSettings.boxWidth + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);
        downArrow.transform.position = new Vector3(0f, -GameSettings.moveHeight / 2f - GameSettings.boxThickness / 2f, 1f);
        downArrow.transform.localScale = new Vector3(GameSettings.boxWidth + GameSettings.boxThickness * 2f, GameSettings.moveHeight, 1f);
        leftLane.position = new Vector3(-GameSettings.boxWidth / 2f - GameSettings.boxThickness / 2f, 0f, 0f);
        leftLine.transform.localScale = new Vector3(GameSettings.boxHeight + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);
        leftArrow.transform.position = new Vector3(0f, -GameSettings.moveHeight / 2f - GameSettings.boxThickness / 2f, 1f);
        leftArrow.transform.localScale = new Vector3(GameSettings.boxHeight + GameSettings.boxThickness * 2f, GameSettings.moveHeight, 1f);
        rightLane.position = new Vector3(GameSettings.boxWidth / 2f + GameSettings.boxThickness / 2f, 0f, 0f);
        rightLine.transform.localScale = new Vector3(GameSettings.boxHeight + GameSettings.boxThickness * 2f, GameSettings.boxThickness, 1f);
        rightArrow.transform.position = new Vector3(0f, -GameSettings.moveHeight / 2f - GameSettings.boxThickness / 2f, 1f);
        rightArrow.transform.localScale = new Vector3(GameSettings.boxHeight + GameSettings.boxThickness * 2f, GameSettings.moveHeight, 1f);

        if (cam.aspect > (GameSettings.boxWidth + GameSettings.boxMargin * 2f) / (GameSettings.boxHeight + GameSettings.boxMargin * 2f))
            cam.orthographicSize = (GameSettings.boxHeight + GameSettings.boxMargin * 2f) / 2f;
        else
            cam.orthographicSize = (GameSettings.boxWidth + GameSettings.boxMargin * 2f) / cam.aspect / 2f;

        scoreText.text = score.ToString();

        startTime = AudioSettings.dspTime + track.clipOffset;
        beatLength = 60f / track.bpm;

        music.clip = track.clip;
        music.PlayScheduled(startTime);

        music.volume = GameSettings.musicVolume;
        effects.volume = GameSettings.effectsVolume;

        string[] lines = track.chart.text.Split("\n");
        foreach (string line in lines)
        {
            Node node = ParseNode(line);
            chart.Add(node);
        }
        chart.Sort((a, b) => a.spawnTime.CompareTo(b.spawnTime));

        sortNotes = (a, b) =>
        {
            float curTime = (float)ChartTime;
            float aTime = Mathf.Abs(a.time - curTime);
            float bTime = Mathf.Abs(b.time - curTime);
            if (aTime == bTime) return a.type.CompareTo(b.type);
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
                    SpawnNote(spawnIdx);
                    break;
                case NodeType.Hold:
                    SpawnNote(spawnIdx);
                    break;
                case NodeType.Touch:
                    SpawnNote(spawnIdx);
                    break;
                case NodeType.Double:
                    SpawnNote(spawnIdx);
                    break;
                case NodeType.Move:
                    SpawnMove(spawnIdx);
                    break;
                default:
                    Debug.LogError("Unimplemented Type: " + chart[spawnIdx].type);
                    break;
            }
            spawnIdx++;
        }

        JudgeNotes();
    }

    private Node ParseNode(string line)
    {
        string trimLine = line.Trim();
        if (trimLine.StartsWith("//") || trimLine.StartsWith("#") || trimLine.Length == 0) return new Node();

        string[] curLine = trimLine.Split(";");
        for (int i = 0; i < curLine.Length; i++)
            curLine[i] = curLine[i].Trim();

        Node node = new Node();

        switch (curLine[0].ToLower())
        {
            case "tap":
                node.type = NodeType.Tap;
                node.time = float.Parse(curLine[1]) * beatLength;
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                node.spawnTime = node.time - NoteTravelTime(node.edge);
                break;
            case "hold":
                node.type = NodeType.Hold;
                node.time = float.Parse(curLine[1]) * beatLength;
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                node.length = float.Parse(curLine[4]) * beatLength;
                node.spawnTime = node.time - NoteTravelTime(node.edge);
                node.effectTime = GameSettings.holdEffectLength;
                break;
            case "touch":
                node.type = NodeType.Touch;
                node.time = float.Parse(curLine[1]) * beatLength;
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                node.spawnTime = node.time - NoteTravelTime(node.edge);
                break;
            case "double":
                node.type = NodeType.Double;
                node.time = float.Parse(curLine[1]) * beatLength;
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                node.spawnTime = node.time - NoteTravelTime(node.edge);
                break;
            case "move":
                node.time = float.Parse(curLine[1]) * beatLength;
                node.edge = ToEdge(curLine[2]);
                node.length = float.Parse(curLine[3]) * beatLength;
                node.speed = float.Parse(curLine[4]);
                break;
            default:
                Debug.LogError("Unknown Type: " + curLine[0]);
                break;
        }

        return node;
    }

    private Edge ToEdge(string s)
    {
        int idx = 0;
        if (int.TryParse(s, out idx) && idx >= 0 && idx < 4) return (Edge)idx;
        if (s.ToLower() == "up") return Edge.Up;
        if (s.ToLower() == "down") return Edge.Down;
        if (s.ToLower() == "left") return Edge.Left;
        if (s.ToLower() == "right") return Edge.Right;
        Debug.LogError("Unknown Edge: " + s);
        return Edge.Up;
    }

    private float NoteTravelTime(Edge edge)
    {
        if (edge == Edge.Up || edge == Edge.Down) return GameSettings.boxHeight / GameSettings.noteSpeed;
        else if (edge == Edge.Left || edge == Edge.Right) return GameSettings.boxWidth / GameSettings.noteSpeed;
        else Debug.LogError("Unknown Edge: " + edge);
        return 0f;
    }

    private void SpawnNote(int idx)
    {
        Node note = chart[idx];
        Transform edge = upLane;
        float range = GameSettings.boxWidth;
        float length = GameSettings.boxHeight;
        switch (note.edge)
        {
            case Edge.Up:
                edge = upLane;
                range = GameSettings.boxWidth;
                length = GameSettings.boxHeight;
                break;
            case Edge.Down:
                edge = downLane;
                range = GameSettings.boxWidth;
                length = GameSettings.boxHeight;
                break;
            case Edge.Left:
                edge = leftLane;
                range = GameSettings.boxHeight;
                length = GameSettings.boxWidth;
                break;
            case Edge.Right:
                edge = rightLane;
                range = GameSettings.boxHeight;
                length = GameSettings.boxWidth;
                break;
            default:
                Debug.LogError("Unknown Edge: " + note.edge);
                break;
        }

        curNodes.Add(note);

        switch (note.type)
        {
            case NodeType.Tap:
                note.note = Instantiate(tap, edge);
                note.note.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + GameSettings.tapWidth / 2f, range / 2f - GameSettings.tapWidth / 2f, note.position),
                    length,
                    0f
                );
                note.note.transform.localScale = new Vector3(GameSettings.tapWidth, GameSettings.tapHeight, 1f);
                break;
            case NodeType.Hold:
                note.note = Instantiate(hold, edge);
                note.note.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + GameSettings.holdWidth / 2f, range / 2f - GameSettings.holdWidth / 2f, note.position),
                    length + GameSettings.noteSpeed * note.length / 2f,
                    0f
                );
                note.note.transform.localScale = new Vector3(GameSettings.holdWidth, GameSettings.holdHeight + GameSettings.noteSpeed * note.length, 1f);
                break;
            case NodeType.Touch:
                note.note = Instantiate(touch, edge);
                note.note.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + GameSettings.touchWidth / 2f, range / 2f - GameSettings.touchWidth / 2f, note.position),
                    length,
                    0f
                );
                note.note.transform.localScale = new Vector3(GameSettings.touchWidth, GameSettings.touchHeight, 1f);
                break;
            case NodeType.Double:
                note.note = Instantiate(@double, edge);
                note.note.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + GameSettings.doubleWidth / 2f, range / 2f - GameSettings.doubleWidth / 2f, note.position),
                    length,
                    0f
                );
                note.note.transform.localScale = new Vector3(GameSettings.doubleWidth, GameSettings.doubleHeight, 1f);
                break;
            default:
                Debug.LogError("Unimplemented Type: " + note.type);
                break;
        }
    }

    private void SpawnMove(int idx)
    {

    }

    private void JudgeNotes()
    {
        int numPresses = 0;
        foreach (KeyControl key in Keyboard.current.allKeys)
            if (key.wasPressedThisFrame) numPresses++;
        bool pressed = Keyboard.current.anyKey.isPressed;

        curNodes.Sort(sortNotes);

        for (int i = 0; i < curNodes.Count; i++)
        {
            Node note = curNodes[i];
            Vector3 notePos = note.note.transform.localPosition;
            notePos.y = GameSettings.noteSpeed * (note.time - (float)ChartTime);
            if (note.type == NodeType.Hold) notePos.y += GameSettings.noteSpeed * note.length / 2f;
            note.note.transform.localPosition = notePos;

            switch (note.type)
            {
                case NodeType.Tap:
                    if (numPresses > 0 && Mathf.Abs((float)ChartTime - note.time) < GameSettings.perfectRange)
                    {
                        ScoreNote(Judge.Perfect);
                        PlayNoteEffect(Judge.Perfect, note.note.transform.position);
                        RemoveNote(ref i);
                        effects.PlayOneShot(tapSound);
                        numPresses--;
                    }
                    else if (numPresses > 0 && Mathf.Abs((float)ChartTime - note.time) < GameSettings.goodRange)
                    {
                        ScoreNote(Judge.Good);
                        PlayNoteEffect(Judge.Good, note.note.transform.position);
                        RemoveNote(ref i);
                        effects.PlayOneShot(tapSound);
                        numPresses--;
                    }
                    else if (numPresses > 0 && Mathf.Abs((float)ChartTime - note.time) < GameSettings.badRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.note.transform.position);
                        RemoveNote(ref i);
                        effects.PlayOneShot(tapSound);
                        numPresses--;
                    }
                    else if (ChartTime > note.time + GameSettings.goodRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.note.transform.position);
                        RemoveNote(ref i);
                    }
                    break;

                case NodeType.Hold:
                    Vector3 effectPos = note.note.transform.parent.TransformPoint(new Vector3(note.note.transform.localPosition.x, 0f, 0f));
                    if (note.hit)
                    {
                        if (ChartTime > note.time + note.length - GameSettings.holdTail)
                        {
                            if (ChartTime > note.time + note.length && note.scored)
                            {
                                RemoveNote(ref i);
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
                            RemoveNote(ref i);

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
                        if (numPresses > 0 && Mathf.Abs((float)ChartTime - note.time) < GameSettings.perfectRange)
                        {
                            PlayNoteEffect(Judge.Perfect, effectPos);
                            note.hit = true;
                            note.judge = Judge.Perfect;
                            effects.PlayOneShot(holdSound);
                            numPresses--;
                        }
                        else if (numPresses > 0 && Mathf.Abs((float)ChartTime - note.time) < GameSettings.goodRange)
                        {
                            PlayNoteEffect(Judge.Good, effectPos);
                            note.hit = true;
                            note.judge = Judge.Good;
                            effects.PlayOneShot(holdSound);
                            numPresses--;
                        }
                        else if (ChartTime > note.time + GameSettings.goodRange)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, effectPos);
                            RemoveNote(ref i);
                        }
                    }
                    break;

                case NodeType.Touch:
                    if ((note.hit || pressed) && ChartTime > note.time)
                    {
                        ScoreNote(Judge.Perfect);
                        PlayNoteEffect(Judge.Perfect, note.note.transform.position);
                        effects.PlayOneShot(touchSound);
                        RemoveNote(ref i);
                    }
                    else if (!note.hit && ChartTime > note.time + GameSettings.perfectRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.note.transform.position);
                        RemoveNote(ref i);
                    }
                    else if (!note.hit && Mathf.Abs((float)ChartTime - note.time) < GameSettings.perfectRange && pressed)
                    {
                        note.hit = true;
                    }
                    break;
                case NodeType.Double:
                    if (numPresses > 0)
                    {
                        if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.perfectRange)
                        {
                            if (note.hit)
                            {
                                ScoreNote(note.judge);
                                PlayNoteEffect(note.judge, note.note.transform.position);
                                RemoveNote(ref i);
                                effects.PlayOneShot(doubleSound);
                                numPresses--;
                            }
                            else if (numPresses > 1)
                            {
                                ScoreNote(Judge.Perfect);
                                PlayNoteEffect(Judge.Perfect, note.note.transform.position);
                                RemoveNote(ref i);
                                effects.PlayOneShot(doubleSound);
                                numPresses -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = Judge.Perfect;
                                numPresses--;
                            }
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.goodRange)
                        {
                            if (note.hit)
                            {
                                Judge judge = note.judge == Judge.Bad ? Judge.Bad : Judge.Good;
                                ScoreNote(judge);
                                PlayNoteEffect(judge, note.note.transform.position);
                                RemoveNote(ref i);
                                effects.PlayOneShot(doubleSound);
                                numPresses--;
                            }
                            else if (numPresses > 1)
                            {
                                ScoreNote(Judge.Good);
                                PlayNoteEffect(Judge.Good, note.note.transform.position);
                                RemoveNote(ref i);
                                effects.PlayOneShot(doubleSound);
                                numPresses -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = Judge.Good;
                                numPresses--;
                            }
                        }
                        else if (Mathf.Abs((float)ChartTime - note.time) < GameSettings.badRange)
                        {
                            if (note.hit)
                            {
                                ScoreNote(Judge.Bad);
                                PlayNoteEffect(Judge.Bad, note.note.transform.position);
                                RemoveNote(ref i);
                                effects.PlayOneShot(doubleSound);
                                numPresses--;
                            }
                            else if (numPresses > 1)
                            {
                                ScoreNote(Judge.Bad);
                                PlayNoteEffect(Judge.Bad, note.note.transform.position);
                                RemoveNote(ref i);
                                effects.PlayOneShot(doubleSound);
                                numPresses -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = Judge.Bad;
                                numPresses--;
                            }
                        }
                        else if (ChartTime > note.time + GameSettings.goodRange)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, note.note.transform.position);
                            RemoveNote(ref i);
                        }
                    }
                    else if (ChartTime > note.time + GameSettings.goodRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.note.transform.position);
                        RemoveNote(ref i);

                    }
                    break;
                default:
                    Debug.LogError("Unimplemented Type: " + note.type);
                    break;
            }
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

    private void RemoveNote(ref int idx)
    {
        GameObject note = curNodes[idx].note;
        curNodes.RemoveAt(idx);
        idx--;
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