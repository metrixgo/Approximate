using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CalibrationManager : MonoBehaviour
{
    [Header("Clip")]
    [SerializeField] private AudioClip CLoop;

    [Header("Layout")]
    [SerializeField] private Transform downLane;
    [SerializeField] private SpriteRenderer downLine;
    [SerializeField] private Camera cam;
    [SerializeField] private TextMeshProUGUI offsetText;
    [SerializeField] private Slider offsetSlider;

    [Header("Note")]
    [SerializeField] private GameObject tap;
    [SerializeField] private GameObject noteEffect;
    private Color perfectColor = new Color(0.65f, 1f, 0.65f);
    private Color goodColor = new Color(0.65f, 0.65f, 1f);
    private Color badColor = new Color(1f, 0.65f, 0.65f);

    [Header("Placeholder")]
    [SerializeField] private Transform canvas;
    [SerializeField] private GameObject transition;

    private AudioSource ad;

    private float beatLength = 60f / 90f;
    private float height;
    private float distance;

    private List<Node> curNotes = new List<Node>();

    private double startTime = 2.0;
    private double ChartTime => AudioSettings.dspTime - startTime - Settings.GlobalOffset;
    private double ClipTime => AudioSettings.dspTime - startTime;
    private int nextBeat = 2;
    private int nextLoopBeat = 4;

    private void Awake()
    {
        ad = GetComponent<AudioSource>();
        ad.clip = CLoop;
        startTime += AudioSettings.dspTime;
        ad.PlayScheduled(startTime);
        ad.volume = Settings.MusicVolume;

        downLane.position = new Vector3(0f, -Settings.BoxHeight / 2f - Settings.BoxThickness / 2f, 0f);
        downLine.transform.localScale = new Vector3(Settings.BoxWidth + Settings.BoxThickness * 2f, Settings.BoxThickness, 1f);

        if (cam.aspect > (Settings.BoxWidth + Settings.BoxMargin * 2f) / (Settings.BoxHeight + Settings.BoxMargin * 2f))
            cam.orthographicSize = (Settings.BoxHeight + Settings.BoxMargin * 2f) / 2f;
        else
            cam.orthographicSize = (Settings.BoxWidth + Settings.BoxMargin * 2f) / cam.aspect / 2f;

        height = cam.orthographicSize * 2f;
        distance = height - Settings.BoxMargin;

        offsetSlider.value = (int)(Settings.GlobalOffset * 1000f);
        offsetText.text = ((int)(Settings.GlobalOffset * 1000f)).ToString() + "ms";
    }

    private void Update()
    {
        while(ChartTime > nextBeat * beatLength - distance / Settings.NoteSpeed)
        {
            SpawnNote();
            nextBeat += 4;
        }

        if (ClipTime > nextLoopBeat * beatLength)
        {
            ad.Play();
            nextLoopBeat += 4;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            StartCoroutine(Quit("SelectScene"));
        }

        JudgeNotes();
    }

    public void SetOffset(float f)
    {
        Settings.GlobalOffset = f / 1000f;
        offsetText.text = f.ToString() + "ms";
    }

    private IEnumerator Quit(string s)//PLACEHOLDER!!!
    {
        Instantiate(transition, canvas);
        yield return new WaitForSeconds(Settings.TransitionTime);
        SceneManager.LoadScene(s);
    }

    private void JudgeNotes()
    {
        int numPresses = 0;
        foreach (KeyControl key in Keyboard.current.allKeys)
        {
            if (key.keyCode == Key.UpArrow ||
                key.keyCode == Key.DownArrow ||
                key.keyCode == Key.LeftArrow ||
                key.keyCode == Key.RightArrow)
                continue;

            if (key.wasPressedThisFrame) numPresses++;
        }

        for (int i = 0; i < curNotes.Count; i++)
        {
            Node note = curNotes[i];
            Vector3 notePos = note.node.transform.localPosition;
            float difference = (float)ChartTime - note.time;
            notePos.y = Settings.NoteSpeed * -difference;
            if (note.type == NodeType.Hold) notePos.y += Settings.NoteSpeed * (note.endTime - note.time) / 2f;
            note.node.transform.localPosition = notePos;

            if (numPresses > 0 && Mathf.Abs(difference) < Settings.PerfectRange)
            {
                PlayNoteEffect(Judge.Perfect, note.node.transform.position);
                RemoveNode(ref curNotes, ref i);
                numPresses--;
            }
            else if (numPresses > 0 && Mathf.Abs(difference) < Settings.GoodRange)
            {
                PlayNoteEffect(Judge.Good, note.node.transform.position);
                RemoveNode(ref curNotes, ref i);
                numPresses--;
            }
            else if (numPresses > 0 && Mathf.Abs(difference) < Settings.BadRange)
            {
                PlayNoteEffect(Judge.Bad, note.node.transform.position);
                RemoveNode(ref curNotes, ref i);
                numPresses--;
            }
            else if (difference > Settings.GoodRange)
            {
                PlayNoteEffect(Judge.Bad, note.node.transform.position);
                RemoveNode(ref curNotes, ref i);
            }
        }
    }

    private void SpawnNote()
    {
        Node note = new Node();
        note.time = nextBeat * beatLength;
        note.node = Instantiate(tap, downLane);
        note.node.transform.localPosition = new Vector3(0f, distance, 0f);
        note.node.transform.localScale = new Vector3(Settings.TapWidth, Settings.TapHeight, 1f);
        note.sprite = note.node.GetComponent<SpriteRenderer>();
        curNotes.Add(note);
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
