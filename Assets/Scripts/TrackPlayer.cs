using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions.Must;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
public enum NodeType
{
    Tap,
    Hold,
    Touch,
    Double,
    Move,
    BackgroundColor,
    Text,
    Speed,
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
    public float endTime;

    public GameObject node;
    public SpriteRenderer sprite;
    public Edge edge;
    public float position;

    public bool hit;
    public bool scored;
    public float effectTime;
    public float releaseTime;
    public Judge judge;

    public float startSpeed;
    public float endSpeed;

    public Color startColor;
    public Color endColor;

    public string text;
    public TextMeshProUGUI tmp;
}

public class TrackPlayer : MonoBehaviour
{
    [Header("Track")]
    public static Track track;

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

    [Header("Camera")]
    [SerializeField] private Camera cam;

    [Header("UI")]
    [SerializeField] private Transform canvas;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI levelText;

    [Header("AudioSources")]
    [SerializeField] private AudioSource musicPlayer;
    [SerializeField] private AudioSource effectsPlayer;

    [Header("Nodes")]
    [SerializeField] private GameObject note;
    [SerializeField] private AudioClip tapSound;
    [SerializeField] private AudioClip holdSound;
    [SerializeField] private AudioClip touchSound;
    [SerializeField] private AudioClip doubleSound;
    [SerializeField] private GameObject noteEffect;
    [SerializeField] private GameObject move;
    [SerializeField] private GameObject text;
    private Color perfectColor = new Color(0.65f, 1f, 0.65f);
    private Color goodColor = new Color(0.65f, 0.65f, 1f);
    private Color badColor = new Color(1f, 0.65f, 0.65f);

    [Header("Placeholder")]
    [SerializeField] private GameObject transition;

    private double startTime;
    private double ChartTime => AudioSettings.dspTime - startTime - track.chartOffset - Settings.offset;

    private List<(float beat, float bpm)> bpmChanges = new List<(float, float)>();
    private Color curColor = Settings.backgroundColor;
    private float curSpeed = Settings.noteSpeed;

    private List<Node> notes = new List<Node>();
    private int notesIdx = 0;
    private List<Node> moves = new List<Node>();
    private int movesIdx = 0;
    private List<Node> effects = new List<Node>();
    private int effectsIdx = 0;
    private List<Node> curNotes = new List<Node>();
    private List<Node> curMoves = new List<Node>();
    private List<Node> curEffects = new List<Node>();
    //private System.Comparison<Node> sortNotes;

    private float score = 0;
    private int combo = 0;
    private Result result = new Result();

    private void Awake()
    {
        boxMask.localScale = new Vector3(Settings.boxWidth, Settings.boxHeight, 1f);
        upLane.position = new Vector3(0f, Settings.boxHeight / 2f + Settings.boxThickness / 2f, 0f);
        upLine.transform.localScale = new Vector3(Settings.boxWidth + Settings.boxThickness * 2f, Settings.boxThickness, 1f);
        downLane.position = new Vector3(0f, -Settings.boxHeight / 2f - Settings.boxThickness / 2f, 0f);
        downLine.transform.localScale = new Vector3(Settings.boxWidth + Settings.boxThickness * 2f, Settings.boxThickness, 1f);
        leftLane.position = new Vector3(-Settings.boxWidth / 2f - Settings.boxThickness / 2f, 0f, 0f);
        leftLine.transform.localScale = new Vector3(Settings.boxHeight + Settings.boxThickness * 2f, Settings.boxThickness, 1f);
        rightLane.position = new Vector3(Settings.boxWidth / 2f + Settings.boxThickness / 2f, 0f, 0f);
        rightLine.transform.localScale = new Vector3(Settings.boxHeight + Settings.boxThickness * 2f, Settings.boxThickness, 1f);

        if (cam.aspect > (Settings.boxWidth + Settings.boxMargin * 2f) / (Settings.boxHeight + Settings.boxMargin * 2f))
            cam.orthographicSize = (Settings.boxHeight + Settings.boxMargin * 2f) / 2f;
        else
            cam.orthographicSize = (Settings.boxWidth + Settings.boxMargin * 2f) / cam.aspect / 2f;

        scoreText.text = 0.ToString("D7");
        comboText.text = "0 Combo";
        titleText.text = track.title;
        levelText.text = track.level;

        startTime = AudioSettings.dspTime + track.clipOffset;

        musicPlayer.clip = track.clip;
        musicPlayer.PlayScheduled(startTime);

        musicPlayer.volume = Settings.musicVolume;
        effectsPlayer.volume = Settings.effectsVolume;

        if (track.bpmChanges != null)
            foreach (string line in track.bpmChanges.text.Split("\n"))
                AddBPM(line);

        bpmChanges.Sort((a, b) => a.beat.CompareTo(b.beat));

        foreach (string line in track.chart.text.Split("\n"))
            AddChart(line);

        notes.Sort((a, b) =>
        {
            float aTime = a.time - NoteTravelTime(a);
            float bTime = b.time - NoteTravelTime(b);
            return aTime.CompareTo(bTime);
        }
        );
        moves.Sort((a, b) => a.time.CompareTo(b.time));
        effects.Sort((a, b) =>
        {
            float aTime = a.time;
            float bTime = b.time;
            if (a.type == NodeType.Text) aTime -= Settings.textFadeInTime;
            if (b.type == NodeType.Text) bTime -= Settings.textFadeInTime;
            return aTime.CompareTo(bTime);
        }
        );

        /*sortNotes = (a, b) =>
        {
            float curTime = (float)ChartTime;
            float aTime = Mathf.Abs(a.time - curTime);
            float bTime = Mathf.Abs(b.time - curTime);
            if (aTime == bTime) return a.type.CompareTo(b.type);
            return aTime.CompareTo(bTime);
        };*/
    }

    private void Update()
    {
        //titleText.text = ((int)(ChartTime / (60f / track.bpm))).ToString();//TESTING PURPOSE

        while (notesIdx < notes.Count &&
            ChartTime > notes[notesIdx].time - NoteTravelTime(notes[notesIdx]) - Settings.noteEnter)
            SpawnNote();

        while (movesIdx < moves.Count &&
            ChartTime > moves[movesIdx].time - Settings.moveFadeInTime)
            SpawnMove();

        while (effectsIdx < effects.Count &&
            ((effects[effectsIdx].type == NodeType.Text && ChartTime > effects[effectsIdx].time - Settings.textFadeInTime) ||
                ChartTime > effects[effectsIdx].time))
            SpawnEffect();

        HandleNotes();
        HandleMoves();
        HandleEffects();

        if (ChartTime > track.clip.length + track.clipTail)
        {
            result.score = (int)Mathf.Round(score);
            ResultManager.track = track;
            ResultManager.result = result;
            StartCoroutine(Quit("ResultScene"));
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            StartCoroutine(Quit("SelectScene"));
        }
    }

    private IEnumerator Quit(string s)//PLACEHOLDER!!!
    {
        Instantiate(transition, canvas);
        yield return new WaitForSeconds(Settings.transitionTime);
        SceneManager.LoadScene(s);
    }

    private void AddBPM(string line)
    {
        string trimLine = line.Trim();
        if (trimLine.StartsWith("//") || trimLine.StartsWith("#") || trimLine.Length == 0) return;

        string[] curLine = trimLine.Split(";");
        for (int i = 0; i < curLine.Length; i++)
            curLine[i] = curLine[i].Trim();

        bpmChanges.Add((float.Parse(curLine[0]), float.Parse(curLine[1])));
    }

    private void AddChart(string line)
    {
        string trimLine = line.Trim();
        if (trimLine.StartsWith("//") || trimLine.StartsWith("#") || trimLine.Length == 0) return;

        string[] curLine = trimLine.Split(";");
        for (int i = 0; i < curLine.Length; i++)
            curLine[i] = curLine[i].Trim();

        Node node = new Node();

        switch (curLine[0].ToLower())
        {
            case "tap":
                node.type = NodeType.Tap;
                node.time = B2T(float.Parse(curLine[1]));
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                result.numNotes++;
                notes.Add(node);
                break;
            case "hold":
                node.type = NodeType.Hold;
                node.time = B2T(float.Parse(curLine[1]));
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                node.endTime = B2T(float.Parse(curLine[4]));
                node.effectTime = Settings.holdEffectLength;
                result.numNotes++;
                notes.Add(node);
                break;
            case "touch":
                node.type = NodeType.Touch;
                node.time = B2T(float.Parse(curLine[1]));
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                result.numNotes++;
                notes.Add(node);
                break;
            case "double":
                node.type = NodeType.Double;
                node.time = B2T(float.Parse(curLine[1]));
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                result.numNotes++;
                notes.Add(node);
                break;
            case "move":
                node.type = NodeType.Move;
                node.time = B2T(float.Parse(curLine[1]));
                node.edge = ToEdge(curLine[2]);
                node.endTime = B2T(float.Parse(curLine[3]));
                moves.Add(node);
                break;
            case "backgroundcolor":
                node.type = NodeType.BackgroundColor;
                node.time = B2T(float.Parse(curLine[1]));
                node.endTime = B2T(float.Parse(curLine[2]));
                ColorUtility.TryParseHtmlString(curLine[3], out node.endColor);
                effects.Add(node);
                break;
            case "text":
                node.type = NodeType.Text;
                node.time = B2T(float.Parse(curLine[1]));
                node.text = curLine[2];
                node.endTime = B2T(float.Parse(curLine[3]));
                effects.Add(node);
                break;
            case "speed":
                node.type = NodeType.Speed;
                node.time = B2T(float.Parse(curLine[1]));
                node.endTime = B2T(float.Parse(curLine[2]));
                if (curLine[3].ToLower() == "reset") node.endSpeed = Settings.noteSpeed;
                else node.endSpeed = float.Parse(curLine[3]);
                effects.Add(node);
                break;
            default:
                Debug.LogError("Unknown Node Type: " + curLine[0]);
                break;
        }
    }

    private float B2T(float b)
    {
        float t = 0f, prevBeat = 0f, curLength = 60f / track.bpm;

        foreach ((float beat, float bpm) bc in bpmChanges)
        {
            if (b < bc.beat - prevBeat) return t + b * curLength;

            b -= (bc.beat - prevBeat);
            t += (bc.beat - prevBeat) * curLength;
            curLength = 60f / bc.bpm;
            prevBeat = bc.beat;
        }

        return t + b * curLength;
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

    private float NoteTravelTime(Node note)
    {
        Edge edge = note.edge;

        if (edge == Edge.Up || edge == Edge.Down) return Settings.boxHeight / curSpeed;
        else if (edge == Edge.Left || edge == Edge.Right) return Settings.boxWidth / curSpeed;
        else Debug.LogError("Unknown Edge: " + edge);
        return 0f;
    }

    private void SpawnNote()
    {
        Node curNote = notes[notesIdx++];
        Transform edge = upLane;
        float range = Settings.boxWidth;
        switch (curNote.edge)
        {
            case Edge.Up:
                edge = upLane;
                range = Settings.boxWidth;
                break;
            case Edge.Down:
                edge = downLane;
                range = Settings.boxWidth;
                break;
            case Edge.Left:
                edge = leftLane;
                range = Settings.boxHeight;
                break;
            case Edge.Right:
                edge = rightLane;
                range = Settings.boxHeight;
                break;
            default:
                Debug.LogError("Unknown Edge: " + curNote.edge);
                break;
        }

        curNote.node = Instantiate(note, edge);
        curNote.sprite = curNote.node.GetComponent<SpriteRenderer>();
        switch (curNote.type)
        {
            case NodeType.Tap:
                curNote.sprite.color = Settings.tapColor;
                curNote.node.transform.localScale = new Vector3(Settings.tapWidth, Settings.tapHeight, 1f);
                curNote.node.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + Settings.tapWidth / 2f, range / 2f - Settings.tapWidth / 2f, curNote.position),
                    0f,
                    0f
                );
                break;
            case NodeType.Hold:
                curNote.sprite.color = Settings.holdColor;
                curNote.sprite.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                curNote.node.transform.localScale = new Vector3(Settings.holdWidth, Settings.holdHeight + curSpeed * (curNote.endTime - curNote.time), 1f);
                curNote.node.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + Settings.holdWidth / 2f, range / 2f - Settings.holdWidth / 2f, curNote.position),
                    0f,
                    0f
                );
                break;
            case NodeType.Touch:
                curNote.sprite.color = Settings.touchColor;
                curNote.node.transform.localScale = new Vector3(Settings.touchWidth, Settings.touchHeight, 1f);
                curNote.node.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + Settings.touchWidth / 2f, range / 2f - Settings.touchWidth / 2f, curNote.position),
                    0f,
                    0f
                );
                break;
            case NodeType.Double:
                curNote.sprite.color = Settings.doubleColor;
                curNote.node.transform.localScale = new Vector3(Settings.doubleWidth, Settings.doubleHeight, 1f);
                curNote.node.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + Settings.doubleWidth / 2f, range / 2f - Settings.doubleWidth / 2f, curNote.position),
                    0f,
                    0f
                );
                break;
            default:
                Debug.LogError("Unimplemented Type: " + curNote.type);
                break;
        }
        curNotes.Add(curNote);
    }

    private void SpawnMove()
    {
        Node move = moves[movesIdx++];
        Transform edge = upLane;
        float range = Settings.boxWidth;
        switch (move.edge)
        {
            case Edge.Up:
                edge = upLane;
                range = Settings.boxWidth;
                break;
            case Edge.Down:
                edge = downLane;
                range = Settings.boxWidth;
                break;
            case Edge.Left:
                edge = leftLane;
                range = Settings.boxHeight;
                break;
            case Edge.Right:
                edge = rightLane;
                range = Settings.boxHeight;
                break;
            default:
                Debug.LogError("Unknown Edge: " + move.edge);
                break;
        }

        move.node = Instantiate(this.move, edge);
        move.node.transform.localPosition = new Vector3(0f, -Settings.moveHeight / 2f - Settings.boxThickness / 2f, 1f);
        move.node.transform.localScale = new Vector3(range + Settings.boxThickness * 2f, Settings.moveHeight, 1f);
        move.sprite = move.node.GetComponent<SpriteRenderer>();
        curMoves.Add(move);
    }

    private void SpawnEffect()
    {
        Node effect = effects[effectsIdx++];

        switch (effect.type)
        {
            case NodeType.BackgroundColor:
                effect.startColor = curColor;
                break;
            case NodeType.Text:
                effect.node = Instantiate(text, canvas);
                effect.node.transform.localPosition = Settings.textPosition;
                effect.tmp = effect.node.GetComponent<TextMeshProUGUI>();
                effect.tmp.text = effect.text;
                effect.tmp.color = Color.clear;
                break;
            case NodeType.Speed:
                effect.startSpeed = curSpeed;
                break;
        }

        curEffects.Add(effect);
    }

    private void HandleNotes()
    {
        bool pressed = Keyboard.current.anyKey.isPressed;
        int numPresses = 0;
        foreach (KeyControl key in Keyboard.current.allKeys)
            if (key.wasPressedThisFrame)
                numPresses++;

        //curNotes.Sort(sortNotes);

        for (int i = 0; i < curNotes.Count; i++)
        {
            Node note = curNotes[i];
            Vector3 notePos = note.node.transform.localPosition;
            float difference = (float)ChartTime - note.time;
            notePos.y = curSpeed * -difference;
            if (note.type == NodeType.Hold)
            {
                notePos.y += curSpeed * (note.endTime - note.time) / 2f;
                note.node.transform.localScale = new Vector3(Settings.holdWidth, Settings.holdHeight + curSpeed * (note.endTime - note.time), 1f);
            }
            note.node.transform.localPosition = notePos;

            float alp = 0f;
            if (note.time - ChartTime > NoteTravelTime(note))
                alp = 0f;
            else if (note.type == NodeType.Hold)
                alp = Settings.noteTransparency;
            else if (ChartTime - note.time > 0f)
                alp = Mathf.Lerp(Settings.noteTransparency, 0f,
                    ((float)ChartTime - note.time) / (note.type == NodeType.Touch ? Settings.perfectRange : Settings.goodRange));
            else
                alp = Settings.noteTransparency;

            note.sprite.color = new Color(
                note.sprite.color.r,
                note.sprite.color.g,
                note.sprite.color.b,
                alp
            );


            switch (note.type)
            {
                case NodeType.Tap:
                    if (numPresses > 0 && Mathf.Abs(difference) < Settings.perfectRange)
                    {
                        ScoreNote(Judge.Perfect);
                        PlayNoteEffect(Judge.Perfect, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                        effectsPlayer.PlayOneShot(tapSound);
                        numPresses--;
                    }
                    else if (numPresses > 0 && Mathf.Abs(difference) < Settings.goodRange)
                    {
                        ScoreNote(Judge.Good);
                        PlayNoteEffect(Judge.Good, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                        effectsPlayer.PlayOneShot(tapSound);
                        numPresses--;
                    }
                    else if (numPresses > 0 && Mathf.Abs(difference) < Settings.badRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                        effectsPlayer.PlayOneShot(tapSound);
                        numPresses--;
                    }
                    else if (difference > Settings.goodRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                    }
                    break;

                case NodeType.Hold:

                    Vector3 effectPos = note.node.transform.parent.TransformPoint(
                            new Vector3(note.node.transform.localPosition.x, 0f, 0f)
                        );
                    Vector3 noteEndPos = note.node.transform.parent.TransformPoint(
                            new Vector3(note.node.transform.localPosition.x, note.node.transform.localPosition.y - curSpeed * (note.endTime - note.time) / 2f, 0f)
                        );

                    if (note.hit)
                    {
                        if (difference + note.time > note.endTime - Settings.holdTail)
                        {
                            if (difference + note.time > note.endTime && note.scored)
                            {
                                RemoveNode(ref curNotes, ref i);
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
                        }
                        else if (!pressed)
                        {
                            if (note.releaseTime > Settings.holdRelease)
                            {
                                ScoreNote(Judge.Bad);
                                PlayNoteEffect(Judge.Bad, effectPos);
                                RemoveNode(ref curNotes, ref i);
                            }
                            else
                                note.releaseTime += Time.deltaTime;
                        }
                        else
                            note.releaseTime = 0f;

                        if (note.effectTime < 0f)
                        {
                            if (note.judge == Judge.Perfect)
                                PlayNoteEffect(Judge.Perfect, effectPos);
                            else if (note.judge == Judge.Good)
                                PlayNoteEffect(Judge.Good, effectPos);
                            note.effectTime = Settings.holdEffectLength;
                        }
                        else
                            note.effectTime -= Time.deltaTime;
                    }
                    else
                    {
                        if (numPresses > 0 && Mathf.Abs(difference) < Settings.perfectRange)
                        {
                            PlayNoteEffect(Judge.Perfect, noteEndPos);
                            note.hit = true;
                            note.judge = Judge.Perfect;
                            effectsPlayer.PlayOneShot(holdSound);
                            numPresses--;
                        }
                        else if (numPresses > 0 && Mathf.Abs(difference) < Settings.goodRange)
                        {
                            PlayNoteEffect(Judge.Good, noteEndPos);
                            note.hit = true;
                            note.judge = Judge.Good;
                            effectsPlayer.PlayOneShot(holdSound);
                            numPresses--;
                        }
                        else if (difference > Settings.goodRange)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, effectPos);
                            RemoveNode(ref curNotes, ref i);
                        }
                    }
                    break;

                case NodeType.Touch:
                    if (!note.hit && difference > Settings.perfectRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                    }
                    else if (!note.hit && Mathf.Abs(difference) < Settings.perfectRange && pressed)
                    {
                        note.hit = true;
                    }
                    else if (note.hit && difference > 0f)
                    {
                        ScoreNote(Judge.Perfect);
                        PlayNoteEffect(Judge.Perfect, note.node.transform.position);
                        effectsPlayer.PlayOneShot(touchSound);
                        RemoveNode(ref curNotes, ref i);
                    }
                    break;
                case NodeType.Double:
                    if (numPresses > 0)
                    {
                        if (Mathf.Abs(difference) < Settings.perfectRange)
                        {
                            if (note.hit)
                            {
                                ScoreNote(note.judge);
                                PlayNoteEffect(note.judge, note.node.transform.position);
                                RemoveNode(ref curNotes, ref i);
                                effectsPlayer.PlayOneShot(doubleSound);
                                numPresses--;
                            }
                            else if (numPresses > 1)
                            {
                                ScoreNote(Judge.Perfect);
                                PlayNoteEffect(Judge.Perfect, note.node.transform.position);
                                RemoveNode(ref curNotes, ref i);
                                effectsPlayer.PlayOneShot(doubleSound);
                                numPresses -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = Judge.Perfect;
                                numPresses--;
                            }
                        }
                        else if (Mathf.Abs(difference) < Settings.goodRange)
                        {
                            if (note.hit)
                            {
                                Judge judge = note.judge == Judge.Bad ? Judge.Bad : Judge.Good;
                                ScoreNote(judge);
                                PlayNoteEffect(judge, note.node.transform.position);
                                RemoveNode(ref curNotes, ref i);
                                effectsPlayer.PlayOneShot(doubleSound);
                                numPresses--;
                            }
                            else if (numPresses > 1)
                            {
                                ScoreNote(Judge.Good);
                                PlayNoteEffect(Judge.Good, note.node.transform.position);
                                RemoveNode(ref curNotes, ref i);
                                effectsPlayer.PlayOneShot(doubleSound);
                                numPresses -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = Judge.Good;
                                numPresses--;
                            }
                        }
                        else if (Mathf.Abs(difference) < Settings.badRange)
                        {
                            if (note.hit)
                            {
                                ScoreNote(Judge.Bad);
                                PlayNoteEffect(Judge.Bad, note.node.transform.position);
                                RemoveNode(ref curNotes, ref i);
                                effectsPlayer.PlayOneShot(doubleSound);
                                numPresses--;
                            }
                            else if (numPresses > 1)
                            {
                                ScoreNote(Judge.Bad);
                                PlayNoteEffect(Judge.Bad, note.node.transform.position);
                                RemoveNode(ref curNotes, ref i);
                                effectsPlayer.PlayOneShot(doubleSound);
                                numPresses -= 2;
                            }
                            else
                            {
                                note.hit = true;
                                note.judge = Judge.Bad;
                                numPresses--;
                            }
                        }
                        else if (difference > Settings.goodRange)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, note.node.transform.position);
                            RemoveNode(ref curNotes, ref i);
                        }
                    }
                    else if (difference > Settings.goodRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                    }
                    break;
                default:
                    Debug.LogError("Unimplemented Type: " + note.type);
                    break;
            }
        }
    }

    private void HandleMoves()
    {
        Vector3 direction = Vector3.zero;

        for (int i = 0; i < curMoves.Count; i++)
        {
            Node move = curMoves[i];

            Vector3 edge = move.edge switch
            {
                Edge.Up => Vector3.up,
                Edge.Down => Vector3.down,
                Edge.Left => Vector3.left,
                Edge.Right => Vector3.right,
                _ => Vector3.up
            };

            float chartTime = (float)ChartTime;
            Color clearFadeIn = Settings.moveFadeInColor;
            Color clearFadeOut = Settings.moveColor;
            clearFadeIn.a = 0f;
            clearFadeOut.a = 0f;

            float strength = 1f;
            if (chartTime < move.time) strength = (1f + (chartTime - move.time) / Settings.moveFadeInTime) * Settings.moveFadeInStrength;
            else if (chartTime > move.endTime) strength = 1f - (chartTime - move.endTime) / Settings.moveFadeOutTime;

            direction += edge * Settings.moveSpeed * strength;

            if (chartTime > move.endTime + Settings.moveFadeOutTime)
                RemoveNode(ref curMoves, ref i);
            else if (chartTime > move.endTime)
                move.sprite.color = Color.Lerp(Settings.moveColor, clearFadeOut, (chartTime - move.endTime) / Settings.moveFadeOutTime);
            else if (chartTime > move.time + Settings.moveHighlightTime)
                move.sprite.color = Settings.moveColor;
            else if (chartTime > move.time)
                move.sprite.color = Color.Lerp(Settings.moveHighlightColor, Settings.moveColor, (chartTime - move.time) / Settings.moveHighlightTime);
            else
                move.sprite.color = Color.Lerp(clearFadeIn, Settings.moveFadeInColor, 1f + (chartTime - move.time) / Settings.moveFadeInTime);
        }

        if (Keyboard.current.upArrowKey.isPressed)
            direction += Vector3.down * Settings.moveSpeed;
        if (Keyboard.current.downArrowKey.isPressed)
            direction += Vector3.up * Settings.moveSpeed;
        if (Keyboard.current.leftArrowKey.isPressed)
            direction += Vector3.right * Settings.moveSpeed;
        if (Keyboard.current.rightArrowKey.isPressed)
            direction += Vector3.left * Settings.moveSpeed;

        Vector3 distance = -box.position.normalized;
        distance.z = 0f;
        direction += distance * Settings.camSnapSpeed;
        box.Translate(direction * Time.deltaTime);
    }

    private void HandleEffects()
    {
        for (int i = 0; i < curEffects.Count; i++)
        {
            Node effect = curEffects[i];
            float chartTime = (float)ChartTime;

            switch (effect.type)
            {
                case NodeType.BackgroundColor:
                    if (ChartTime > effect.endTime)
                    {
                        cam.backgroundColor = effect.endColor;
                        curColor = effect.endColor;
                        RemoveNode(ref curEffects, ref i);
                    }
                    else
                        cam.backgroundColor = Color.Lerp(effect.startColor, effect.endColor, (chartTime - effect.time) / (effect.endTime - effect.time));
                    break;
                case NodeType.Text:
                    if (chartTime > effect.endTime + Settings.textFadeOutTime)
                        RemoveNode(ref curEffects, ref i);
                    else if (chartTime > effect.endTime)
                        effect.tmp.color = Color.Lerp(Settings.textColor, Settings.textColorClear, (chartTime - effect.endTime) / Settings.textFadeOutTime);
                    else if (chartTime > effect.time)
                        effect.tmp.color = Settings.textColor;
                    else
                        effect.tmp.color = Color.Lerp(Settings.textColorClear, Settings.textColor, 1f + (chartTime - effect.time) / Settings.textFadeInTime);
                    break;
                case NodeType.Speed:
                    if (ChartTime > effect.endTime)
                    {
                        curSpeed = effect.endSpeed;
                        RemoveNode(ref curEffects, ref i);
                    }
                    else
                        curSpeed = Mathf.Lerp(effect.startSpeed, effect.endSpeed, (chartTime - effect.time) / (effect.endTime - effect.time));
                    break;
                default:
                    Debug.LogError("Unimplemented Effect: " + effect.type);
                    break;
            }
        }
    }

    private void ScoreNote(Judge judge)
    {
        switch (judge)
        {
            case Judge.Perfect:
                combo++;
                result.perfect++;
                break;
            case Judge.Good:
                combo++;
                result.good++;
                break;
            case Judge.Bad:
                combo = 0;
                result.bad++;
                break;
            default:
                Debug.LogError("Unimplemented Judge: " + judge);
                break;
        }

        result.accuracy = (result.perfect + result.good * Settings.goodMultiplier) / result.numNotes;
        result.maxCombo = Mathf.Max(result.maxCombo, combo);
        score = (Settings.maxScore - Settings.comboScore) * result.accuracy + Settings.comboScore * result.maxCombo / result.numNotes;
        scoreText.text = ((int)Mathf.Round(score)).ToString("D7");
        comboText.text = combo.ToString() + " combo";
    }

    private void RemoveNode(ref List<Node> nodes, ref int idx)
    {
        GameObject node = nodes[idx].node;
        nodes.RemoveAt(idx);
        idx--;
        if (node != null) Destroy(node);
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