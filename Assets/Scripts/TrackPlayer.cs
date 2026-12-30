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

    [Header("Audio")]
    [SerializeField] private AudioSource musicPlayer;
    [SerializeField] private AudioSource effectsPlayer;

    [Header("Camera")]
    [SerializeField] private Camera cam;

    [Header("UI")]
    [SerializeField] private RectTransform canvas;
    [SerializeField] private RectTransform timeBar;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI levelText;

    [Header("Nodes")]
    [SerializeField] private GameObject note;
    [SerializeField] private Sprite tapSprite;
    [SerializeField] private Sprite holdSprite;
    [SerializeField] private Sprite touchSprite;
    [SerializeField] private Sprite doubleSprite;
    [SerializeField] private AudioClip tapSound;
    [SerializeField] private AudioClip holdSound;
    [SerializeField] private AudioClip touchSound;
    [SerializeField] private AudioClip doubleSound;
    [SerializeField] private GameObject noteEffect;
    [SerializeField] private GameObject move;
    [SerializeField] private GameObject moveEffect;
    [SerializeField] private GameObject text;

    private double startTime;
    private double ChartTime => AudioSettings.dspTime - startTime - MM.I.Track.chartOffset - MM.I.Data.GlobalOffsetMS / 1000f;

    private List<(float beat, float bpm)> bpmChanges = new List<(float, float)>();
    private Color prevColor = Settings.BackgroundColor;
    private float curSpeed = Settings.NoteSpeed;

    private List<Node> notes = new List<Node>();
    private int notesIdx = 0;
    private List<Node> moves = new List<Node>();
    private int movesIdx = 0;
    private List<Node> effects = new List<Node>();
    private int effectsIdx = 0;
    private List<Node> curNotes = new List<Node>();
    private List<Node> curMoves = new List<Node>();
    private List<Node> curEffects = new List<Node>();
    private System.Comparison<Node> sortNotes;

    private float score = 0;
    private int combo = 0;
    private Result result = new Result();

    private void Start()
    {
        boxMask.localScale = new Vector3(Settings.BoxWidth, Settings.BoxHeight, 1f);
        upLane.position = new Vector3(0f, Settings.BoxHeight / 2f + Settings.BoxThickness / 2f, 0f);
        upLine.transform.localScale = new Vector3(Settings.BoxWidth + Settings.BoxThickness * 2f, Settings.BoxThickness, 1f);
        downLane.position = new Vector3(0f, -Settings.BoxHeight / 2f - Settings.BoxThickness / 2f, 0f);
        downLine.transform.localScale = new Vector3(Settings.BoxWidth + Settings.BoxThickness * 2f, Settings.BoxThickness, 1f);
        leftLane.position = new Vector3(-Settings.BoxWidth / 2f - Settings.BoxThickness / 2f, 0f, 0f);
        leftLine.transform.localScale = new Vector3(Settings.BoxHeight + Settings.BoxThickness * 2f, Settings.BoxThickness, 1f);
        rightLane.position = new Vector3(Settings.BoxWidth / 2f + Settings.BoxThickness / 2f, 0f, 0f);
        rightLine.transform.localScale = new Vector3(Settings.BoxHeight + Settings.BoxThickness * 2f, Settings.BoxThickness, 1f);

        if (cam.aspect > (Settings.BoxWidth + Settings.BoxMargin * 2f) / (Settings.BoxHeight + Settings.BoxMargin * 2f))
            cam.orthographicSize = (Settings.BoxHeight + Settings.BoxMargin * 2f) / 2f;
        else
            cam.orthographicSize = (Settings.BoxWidth + Settings.BoxMargin * 2f) / cam.aspect / 2f;

        scoreText.text = 0.ToString("D7");
        comboText.text = "0 Combo";
        titleText.text = MM.I.Track.title;
        levelText.text = MM.I.Track.charts[MM.I.Diff].name;

        startTime = AudioSettings.dspTime + MM.I.Track.clipOffset;

        musicPlayer.clip = MM.I.Track.clip;
        musicPlayer.PlayScheduled(startTime);

        if (MM.I.Track.bpmChanges != null)
            foreach (string line in MM.I.Track.bpmChanges.text.Split("\n"))
                AddBPM(line);

        bpmChanges.Sort((a, b) => a.beat.CompareTo(b.beat));

        foreach (string line in MM.I.Track.charts[MM.I.Diff].text.Split("\n"))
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
            if (a.type == NodeType.Text) aTime -= Settings.TextFadeInTime;
            if (b.type == NodeType.Text) bTime -= Settings.TextFadeInTime;
            return aTime.CompareTo(bTime);
        }
        );

        sortNotes = (a, b) =>
        {
            return a.time.CompareTo(b.time);
        };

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
        //titleText.text = ((int)(ChartTime / (60f / MM.Ins.Track.bpm))).ToString();//TESTING PURPOSE

        while (notesIdx < notes.Count &&
            ChartTime > notes[notesIdx].time - NoteTravelTime(notes[notesIdx]) - Settings.NoteEnter)
            SpawnNote();

        while (movesIdx < moves.Count &&
            ChartTime > moves[movesIdx].time - Settings.MoveFadeInTime)
            SpawnMove();

        while (effectsIdx < effects.Count &&
            ((effects[effectsIdx].type == NodeType.Text && ChartTime > effects[effectsIdx].time - Settings.TextFadeInTime) ||
                ChartTime > effects[effectsIdx].time))
            SpawnEffect();

        HandleNotes();
        HandleMoves();
        HandleEffects();

        float prog = ((float)AudioSettings.dspTime - (float)startTime) / (MM.I.Track.clip.length + MM.I.Track.clipTail);

        timeBar.offsetMax = new Vector2(-canvas.rect.size.x * (1f - prog), timeBar.offsetMax.y);

        if (prog > 1f)
        {
            result.Score = (int)Mathf.Round(score);
            MM.I.Result = result;
            MM.I.LoadScene("ResultScene", true);
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            MM.I.LoadScene("SelectScene", false);
        }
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
                result.NumNotes++;
                notes.Add(node);
                break;
            case "hold":
                node.type = NodeType.Hold;
                node.time = B2T(float.Parse(curLine[1]));
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                node.endTime = B2T(float.Parse(curLine[4]));
                node.effectTime = Settings.HoldEffectLength;
                result.NumNotes++;
                notes.Add(node);
                break;
            case "touch":
                node.type = NodeType.Touch;
                node.time = B2T(float.Parse(curLine[1]));
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                result.NumNotes++;
                notes.Add(node);
                break;
            case "double":
                node.type = NodeType.Double;
                node.time = B2T(float.Parse(curLine[1]));
                node.edge = ToEdge(curLine[2]);
                node.position = Mathf.Clamp01(float.Parse(curLine[3]));
                result.NumNotes++;
                notes.Add(node);
                break;
            case "move":
                node.type = NodeType.Move;
                node.time = B2T(float.Parse(curLine[1]));
                node.edge = ToEdge(curLine[2]);
                node.endTime = B2T(float.Parse(curLine[3]));
                node.effectTime = Settings.MoveEffectLoop;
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
                if (curLine[3].ToLower() == "reset") node.endSpeed = Settings.NoteSpeed;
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
        float t = 0f, prevBeat = 0f, curLength = 60f / MM.I.Track.bpm;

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

        if (edge == Edge.Up || edge == Edge.Down) return Settings.BoxHeight / curSpeed;
        else if (edge == Edge.Left || edge == Edge.Right) return Settings.BoxWidth / curSpeed;
        else Debug.LogError("Unknown Edge: " + edge);
        return 0f;
    }

    private void SpawnNote()
    {
        Node curNote = notes[notesIdx++];
        Transform edge = upLane;
        float range = Settings.BoxWidth;
        switch (curNote.edge)
        {
            case Edge.Up:
                edge = upLane;
                range = Settings.BoxWidth;
                break;
            case Edge.Down:
                edge = downLane;
                range = Settings.BoxWidth;
                break;
            case Edge.Left:
                edge = leftLane;
                range = Settings.BoxHeight;
                break;
            case Edge.Right:
                edge = rightLane;
                range = Settings.BoxHeight;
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
                curNote.sprite.sprite = tapSprite;
                curNote.node.transform.localScale = Vector3.one * Settings.TapWidth;
                curNote.node.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + Settings.TapWidth / 2f, range / 2f - Settings.TapWidth / 2f, curNote.position),
                    0f,
                    0f
                );
                break;
            case NodeType.Hold:
                curNote.sprite.sprite = holdSprite;
                curNote.sprite.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                curNote.node.transform.localScale = Vector3.one * Settings.HoldWidth;
                curNote.node.transform.localScale += Vector3.up * curSpeed * (curNote.endTime - curNote.time) / holdSprite.bounds.size.y;

                curNote.node.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + Settings.HoldWidth / 2f, range / 2f - Settings.HoldWidth / 2f, curNote.position),
                    0f,
                    0f
                );
                break;
            case NodeType.Touch:
                curNote.sprite.sprite = touchSprite;
                curNote.node.transform.localScale = Vector3.one * Settings.TouchWidth;
                curNote.node.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + Settings.TouchWidth / 2f, range / 2f - Settings.TouchWidth / 2f, curNote.position),
                    0f,
                    0f
                );
                break;
            case NodeType.Double:
                curNote.sprite.sprite = doubleSprite;
                curNote.node.transform.localScale = Vector3.one * Settings.DoubleWidth;
                curNote.node.transform.localPosition = new Vector3(
                    Mathf.Lerp(-range / 2f + Settings.DoubleWidth / 2f, range / 2f - Settings.DoubleWidth / 2f, curNote.position),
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
        float range = Settings.BoxWidth;
        switch (move.edge)
        {
            case Edge.Up:
                edge = upLane;
                range = Settings.BoxWidth;
                break;
            case Edge.Down:
                edge = downLane;
                range = Settings.BoxWidth;
                break;
            case Edge.Left:
                edge = leftLane;
                range = Settings.BoxHeight;
                break;
            case Edge.Right:
                edge = rightLane;
                range = Settings.BoxHeight;
                break;
            default:
                Debug.LogError("Unknown Edge: " + move.edge);
                break;
        }

        move.node = Instantiate(this.move, edge);
        move.node.transform.localPosition = new Vector3(0f, -Settings.MoveHeight / 2f - Settings.BoxThickness / 2f, 1f);
        move.node.transform.localScale = new Vector3(range + Settings.BoxThickness * 2f, Settings.MoveHeight, 1f);
        move.sprite = move.node.GetComponent<SpriteRenderer>();
        curMoves.Add(move);
    }

    private void SpawnEffect()
    {
        Node effect = effects[effectsIdx++];

        switch (effect.type)
        {
            case NodeType.BackgroundColor:
                effect.startColor = prevColor;
                prevColor = effect.endColor;
                break;
            case NodeType.Text:
                effect.node = Instantiate(text, canvas);
                effect.node.transform.localPosition = Settings.TextPosition;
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

        curNotes.Sort(sortNotes);

        for (int i = 0; i < curNotes.Count; i++)
        {
            Node note = curNotes[i];
            Vector3 notePos = note.node.transform.localPosition;
            float difference = (float)ChartTime - note.time;
            notePos.y = curSpeed * -difference;
            if (note.type == NodeType.Hold)
            {
                notePos.y += curSpeed * (note.endTime - note.time) / 2f;
                note.node.transform.localScale = Vector3.one * Settings.HoldWidth;
                note.node.transform.localScale += Vector3.up * curSpeed * (note.endTime - note.time) / holdSprite.bounds.size.y;
            }
            note.node.transform.localPosition = notePos;

            float alp = 0f;
            if (note.time - ChartTime > NoteTravelTime(note))
                alp = 0f;
            else if (note.type == NodeType.Hold)
                alp = Settings.NoteTransparency;
            else if (ChartTime - note.time > 0f)
                alp = Mathf.Lerp(Settings.NoteTransparency, 0f,
                    ((float)ChartTime - note.time) / (note.type == NodeType.Touch ? Settings.PerfectRange : Settings.GoodRange));
            else
                alp = Settings.NoteTransparency;

            note.sprite.color = new Color(
                note.sprite.color.r,
                note.sprite.color.g,
                note.sprite.color.b,
                alp
            );


            switch (note.type)
            {
                case NodeType.Tap:
                    if (numPresses > 0 && Mathf.Abs(difference) < Settings.PerfectRange)
                    {
                        ScoreNote(Judge.Perfect);
                        PlayNoteEffect(Judge.Perfect, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                        effectsPlayer.PlayOneShot(tapSound);
                        numPresses--;
                    }
                    else if (numPresses > 0 && Mathf.Abs(difference) < Settings.GoodRange)
                    {
                        ScoreNote(Judge.Good);
                        PlayNoteEffect(Judge.Good, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                        effectsPlayer.PlayOneShot(tapSound);
                        numPresses--;
                    }
                    else if (numPresses > 0 && Mathf.Abs(difference) < Settings.BadRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                        effectsPlayer.PlayOneShot(tapSound);
                        numPresses--;
                    }
                    else if (difference > Settings.GoodRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                    }
                    break;

                case NodeType.Hold:

                    Vector3 effectPos = difference > 0f ? note.node.transform.parent.TransformPoint(
                            new Vector3(note.node.transform.localPosition.x, 0f, 0f)
                        ) : note.node.transform.parent.TransformPoint(
                            new Vector3(note.node.transform.localPosition.x, note.node.transform.localPosition.y - curSpeed * (note.endTime - note.time) / 2f, 0f)
                        );

                    if (note.hit)
                    {
                        if (difference + note.time > note.endTime - Settings.HoldTail)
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
                                        ScoreNote(Judge.Bad);
                                        Debug.LogError("Hold Had Bad Judge");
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
                            if (note.releaseTime > Settings.HoldRelease)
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
                            note.effectTime = Settings.HoldEffectLength;
                        }
                        else
                            note.effectTime -= Time.deltaTime;
                    }
                    else
                    {
                        if (numPresses > 0 && Mathf.Abs(difference) < Settings.PerfectRange)
                        {
                            PlayNoteEffect(Judge.Perfect, effectPos);
                            note.hit = true;
                            note.judge = Judge.Perfect;
                            effectsPlayer.PlayOneShot(holdSound);
                            numPresses--;
                        }
                        else if (numPresses > 0 && Mathf.Abs(difference) < Settings.GoodRange)
                        {
                            PlayNoteEffect(Judge.Good, effectPos);
                            note.hit = true;
                            note.judge = Judge.Good;
                            effectsPlayer.PlayOneShot(holdSound);
                            numPresses--;
                        }
                        else if (difference > Settings.GoodRange)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, effectPos);
                            RemoveNode(ref curNotes, ref i);
                        }
                    }
                    break;

                case NodeType.Touch:
                    if (!note.hit && difference > Settings.PerfectRange)
                    {
                        ScoreNote(Judge.Bad);
                        PlayNoteEffect(Judge.Bad, note.node.transform.position);
                        RemoveNode(ref curNotes, ref i);
                    }
                    else if (!note.hit && Mathf.Abs(difference) < Settings.PerfectRange && pressed)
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
                        if (Mathf.Abs(difference) < Settings.PerfectRange)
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
                        else if (Mathf.Abs(difference) < Settings.GoodRange)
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
                        else if (Mathf.Abs(difference) < Settings.BadRange)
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
                        else if (difference > Settings.GoodRange)
                        {
                            ScoreNote(Judge.Bad);
                            PlayNoteEffect(Judge.Bad, note.node.transform.position);
                            RemoveNode(ref curNotes, ref i);
                        }
                    }
                    else if (difference > Settings.GoodRange)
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
            Color clearFadeIn = Settings.MoveFadeInColor;
            Color clearFadeOut = Settings.MoveColor;
            clearFadeIn.a = 0f;
            clearFadeOut.a = 0f;

            float strength = 1f;
            if (chartTime < move.time) strength = (1f + (chartTime - move.time) / Settings.MoveFadeInTime) * Settings.MoveFadeInStrength;
            else if (chartTime > move.endTime) strength = 1f - (chartTime - move.endTime) / Settings.MoveFadeOutTime;

            direction += edge * Settings.MoveSpeed * strength;

            if (chartTime > move.endTime + Settings.MoveFadeOutTime)
                RemoveNode(ref curMoves, ref i);
            else if (chartTime > move.endTime)
                move.sprite.color = Color.Lerp(Settings.MoveColor, clearFadeOut, (chartTime - move.endTime) / Settings.MoveFadeOutTime);
            else if (chartTime > move.time + Settings.MoveHighlightTime)
                move.sprite.color = Settings.MoveColor;
            else if (chartTime > move.time)
                move.sprite.color = Color.Lerp(Settings.MoveHighlightColor, Settings.MoveColor, (chartTime - move.time) / Settings.MoveHighlightTime);
            else
                move.sprite.color = Color.Lerp(clearFadeIn, Settings.MoveFadeInColor, 1f + (chartTime - move.time) / Settings.MoveFadeInTime);

            if (chartTime > move.time)
            {
                if (move.effectTime < 0f)
                {
                    move.effectTime = Settings.MoveEffectLoop;
                    Instantiate(moveEffect, move.node.transform.position, Quaternion.identity);
                }
                else
                    move.effectTime -= Time.deltaTime;
            }
        }

        if (Keyboard.current.upArrowKey.isPressed)
            direction += Vector3.down * Settings.MoveSpeed;
        if (Keyboard.current.downArrowKey.isPressed)
            direction += Vector3.up * Settings.MoveSpeed;
        if (Keyboard.current.leftArrowKey.isPressed)
            direction += Vector3.right * Settings.MoveSpeed;
        if (Keyboard.current.rightArrowKey.isPressed)
            direction += Vector3.left * Settings.MoveSpeed;

        if (MM.I.Data.UseWASD)
        {
            if (Keyboard.current.wKey.isPressed)
                direction += Vector3.down * Settings.MoveSpeed;
            if (Keyboard.current.sKey.isPressed)
                direction += Vector3.up * Settings.MoveSpeed;
            if (Keyboard.current.aKey.isPressed)
                direction += Vector3.right * Settings.MoveSpeed;
            if (Keyboard.current.dKey.isPressed)
                direction += Vector3.left * Settings.MoveSpeed;
        }


        Vector3 distance = -box.position.normalized;
        distance.z = 0f;
        direction += distance * Settings.CamSnapSpeed;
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
                        RemoveNode(ref curEffects, ref i);
                    }
                    else
                        cam.backgroundColor = Color.Lerp(effect.startColor, effect.endColor, (chartTime - effect.time) / (effect.endTime - effect.time));
                    break;
                case NodeType.Text:
                    if (chartTime > effect.endTime + Settings.TextFadeOutTime)
                        RemoveNode(ref curEffects, ref i);
                    else if (chartTime > effect.endTime)
                        effect.tmp.color = Color.Lerp(Settings.TextColor, Settings.TextColorClear, (chartTime - effect.endTime) / Settings.TextFadeOutTime);
                    else if (chartTime > effect.time)
                        effect.tmp.color = Settings.TextColor;
                    else
                        effect.tmp.color = Color.Lerp(Settings.TextColorClear, Settings.TextColor, 1f + (chartTime - effect.time) / Settings.TextFadeInTime);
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
                result.Perfect++;
                break;
            case Judge.Good:
                combo++;
                result.Good++;
                break;
            case Judge.Bad:
                combo = 0;
                result.Bad++;
                break;
            default:
                Debug.LogError("Unimplemented Judge: " + judge);
                break;
        }

        result.Accuracy = (result.Perfect + result.Good * Settings.GoodMultiplier) / result.NumNotes;
        result.MaxCombo = Mathf.Max(result.MaxCombo, combo);
        score = (Settings.MaxScore - Settings.ComboScore) * result.Accuracy + (float)Settings.ComboScore * result.MaxCombo / result.NumNotes;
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
            Judge.Perfect => Settings.PerfectColor,
            Judge.Good => Settings.GoodColor,
            Judge.Bad => Settings.BadColor,
            _ => Color.white,
        };

        Instantiate(noteEffect, pos, Quaternion.identity).GetComponent<NoteEffect>().SetColor(color);
    }
}