using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour
{
    [Header("Sounds")]
    [SerializeField] private AudioSource musicPlayer;
    [SerializeField] private AudioSource effectsPlayer;
    [SerializeField] private AudioClip CLoop;
    [SerializeField] private AudioClip tapHit;

    [Header("Layout")]
    [SerializeField] private Transform downLane;
    [SerializeField] private SpriteRenderer downLine;
    [SerializeField] private Camera cam;
    [SerializeField] private TextMeshProUGUI offsetText;
    [SerializeField] private Slider offsetSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectsSlider;
    [SerializeField] private Toggle useWASDToggle;

    [Header("Note")]
    [SerializeField] private GameObject note;
    [SerializeField] private Sprite tapSprite;
    [SerializeField] private GameObject noteEffect;
    private Color perfectColor = new Color(0.65f, 1f, 0.65f);
    private Color goodColor = new Color(0.65f, 0.65f, 1f);
    private Color badColor = new Color(1f, 0.65f, 0.65f);

    private float beatLength = 60f / 90f;
    private float height;
    private float distance;

    private List<Node> curNotes = new List<Node>();

    private double startTime = 2.0;
    private double ChartTime => AudioSettings.dspTime - startTime - MM.Ins.Data.GlobalOffsetMS / 1000f;
    private double ClipTime => AudioSettings.dspTime - startTime;
    private int nextBeat = 2;
    private int nextLoopBeat = 4;

    private void Start()
    {
        musicPlayer.clip = CLoop;
        startTime += AudioSettings.dspTime;
        musicPlayer.PlayScheduled(startTime);

        downLane.position = new Vector3(0f, -Settings.BoxHeight / 2f - Settings.BoxThickness / 2f, 0f);
        downLine.transform.localScale = new Vector3(Settings.BoxWidth + Settings.BoxThickness * 2f, Settings.BoxThickness, 1f);

        if (cam.aspect > (Settings.BoxWidth + Settings.BoxMargin * 2f) / (Settings.BoxHeight + Settings.BoxMargin * 2f))
            cam.orthographicSize = (Settings.BoxHeight + Settings.BoxMargin * 2f) / 2f;
        else
            cam.orthographicSize = (Settings.BoxWidth + Settings.BoxMargin * 2f) / cam.aspect / 2f;

        height = cam.orthographicSize * 2f;
        distance = height - Settings.BoxMargin;

        UpdateSliders();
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
            musicPlayer.Play();
            nextLoopBeat += 4;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame ||
            Keyboard.current.cKey.wasPressedThisFrame ||
            Keyboard.current.ctrlKey.wasPressedThisFrame ||
            Keyboard.current.sKey.wasPressedThisFrame)
            Menu();

        JudgeNotes();
    }

    public void Menu()
    {
        MM.Ins.LoadScene("SelectScene", false);
    }

    public void SetOffset(float f)
    {
        offsetText.text = f.ToString() + "ms";

        MM.Ins.Data.GlobalOffsetMS = f;
        MM.Ins.SaveData();
    }

    public void SetMusic(float f)
    {
        MM.Ins.Data.MusicVolume = f;
        MM.Ins.SaveData();
    }

    public void SetEffects(float f)
    {
        MM.Ins.Data.EffectsVolume = f;
        MM.Ins.SaveData();
    }

    public void UseWASD(bool b)
    {
        MM.Ins.Data.UseWASD = b;
        MM.Ins.SaveData();
    }

    public void ClearData()
    {
        MM.Ins.SaveData(true);
        UpdateSliders();
    }

    private void UpdateSliders()
    {
        offsetSlider.value = (int)(MM.Ins.Data.GlobalOffsetMS);
        offsetText.text = ((int)MM.Ins.Data.GlobalOffsetMS).ToString() + "ms";
        musicSlider.value = MM.Ins.Data.MusicVolume;
        effectsSlider.value = MM.Ins.Data.EffectsVolume;
        useWASDToggle.isOn = MM.Ins.Data.UseWASD;
    }

    private void JudgeNotes()
    {
        int numPresses = 0;
        foreach (KeyControl key in Keyboard.current.allKeys)
            if (key.wasPressedThisFrame)
                numPresses++;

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
                effectsPlayer.PlayOneShot(tapHit);
                PlayNoteEffect(Judge.Perfect, note.node.transform.position);
                RemoveNode(ref curNotes, ref i);
                numPresses--;
            }
            else if (numPresses > 0 && Mathf.Abs(difference) < Settings.GoodRange)
            {
                effectsPlayer.PlayOneShot(tapHit);
                PlayNoteEffect(Judge.Good, note.node.transform.position);
                RemoveNode(ref curNotes, ref i);
                numPresses--;
            }
            else if (numPresses > 0 && Mathf.Abs(difference) < Settings.BadRange)
            {
                effectsPlayer.PlayOneShot(tapHit);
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
        note.node = Instantiate(this.note, downLane);
        note.node.transform.localPosition = new Vector3(0f, distance, 0f);
        note.node.transform.localScale = Vector3.one * Settings.TapWidth;
        note.sprite = note.node.GetComponent<SpriteRenderer>();
        note.sprite.sprite = tapSprite;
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
