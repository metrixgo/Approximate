using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class TrackPlayer : MonoBehaviour
{
    public static TrackPlayer TP;

    [Header("Track")]
    public Track track;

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
    private int score = 0;

    [Header("Notes")]
    [SerializeField] private GameObject tap;
    [SerializeField] private GameObject noteEffect;

    private float t = 0f;
    private float beatTime;

    private string[] lines;

    private int curIdx = 0;
    private string[] curLine;
    private float curTime;

    private Queue<GameObject> notes = new Queue<GameObject>();
    private int lastIdx = 0;
    private string[] lastLine;
    private float lastTime;

    private AudioSource ad;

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

        beatTime = 60f / track.bpm;

        lines = track.chart.text.Split("\n");
        curLine = lines[curIdx].Trim().Split(";");
        curTime = float.Parse(curLine[1]) * beatTime;

        lastLine = lines[lastIdx].Trim().Split(";");
        lastTime = float.Parse(lastLine[1]) * beatTime;

        ad = GetComponent<AudioSource>();
        ad.clip = track.clip;
        ad.Play();
    }

    private void Update()
    {
        while (t - track.chartOffset + GameSettings.boxHeight / GameSettings.noteSpeed > curTime && curIdx < lines.Length)
        {
            float left = box.position.x - GameSettings.boxWidth / 2f + GameSettings.tapWidth / 2f;
            float right = box.position.x + GameSettings.boxWidth / 2f - GameSettings.tapWidth / 2f;
            Vector3 location = new Vector3(
                Random.Range(left, right),
                box.position.y + GameSettings.boxHeight / 2f - GameSettings.tapHeight / 2f,
                box.position.z
            );

            notes.Enqueue(Instantiate(tap, location, Quaternion.identity));

            curIdx++;
            if(curIdx < lines.Length)
            {
                curLine = lines[curIdx].Trim().Split(";");
                curTime = float.Parse(curLine[1]) * beatTime;
            }
        }

        int cnt = 0;
        foreach (KeyControl key in Keyboard.current.allKeys)
            if (key.wasPressedThisFrame) cnt++;

        while(cnt > 0 && t - track.chartOffset > lastTime - GameSettings.perfectRange && lastIdx < lines.Length)
        {
            ScorePerfect();
            cnt--;
        }

        while(t - track.chartOffset > lastTime + GameSettings.perfectRange && lastIdx < lines.Length)
        {
            ScoreMiss();
        }

        t += Time.deltaTime;
    }

    private void ScorePerfect()
    {
        score += 10;
        scoreText.text = score.ToString();

        lastIdx++;
        if (lastIdx < lines.Length)
        {
            lastLine = lines[lastIdx].Trim().Split(";");
            lastTime = float.Parse(lastLine[1]) * beatTime;
        }

        GameObject note = notes.Dequeue();
        Instantiate(noteEffect, note.transform.position, Quaternion.identity);
        Destroy(note);
    }

    private void ScoreMiss()
    {
        lastIdx++;
        if (lastIdx < lines.Length)
        {
            lastLine = lines[lastIdx].Trim().Split(";");
            lastTime = float.Parse(lastLine[1]) * beatTime;
        }

        GameObject note = notes.Dequeue();
        Destroy(note);
    }
}