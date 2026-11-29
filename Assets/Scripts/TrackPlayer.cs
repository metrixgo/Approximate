using TMPro;
using UnityEngine;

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

    private float t = 0f;
    private int idx = 0;
    private float beatTime;

    private string[] lines;
    private string[] curLine;
    private float curTime;
    private bool done = false;

    private AudioSource ad;

    private void Awake()
    {
        TP = this;

        up.position = new Vector3(0f, track.boxHeight / 2f + track.boxThickness / 2f, 0f);
        up.localScale = new Vector3(track.boxWidth + track.boxThickness * 2f, track.boxThickness, 1f);
        down.position = new Vector3(0f, -track.boxHeight / 2f - track.boxThickness / 2f, 0f);
        down.localScale = new Vector3(track.boxWidth + track.boxThickness * 2f, track.boxThickness, 1f);
        left.position = new Vector3(-track.boxWidth / 2f - track.boxThickness / 2f, 0f, 0f);
        left.localScale = new Vector3(track.boxThickness, track.boxHeight + track.boxThickness * 2f, 1f);
        right.position = new Vector3(track.boxWidth / 2f + track.boxThickness / 2f, 0f, 0f);
        right.localScale = new Vector3(track.boxThickness, track.boxHeight + track.boxThickness * 2f, 1f);

        scoreText.text = score.ToString();

        beatTime = 60f / track.bpm;

        lines = track.chart.text.Split("\n");
        curLine = lines[idx].Trim().Split(";");
        curTime = float.Parse(curLine[1]) * beatTime;

        ad = GetComponent<AudioSource>();
        ad.clip = track.clip;
        ad.Play();
    }

    private void Update()
    {
        if (done) return;

        if(t - track.offset > curTime)
        {
            Vector3 location = new Vector3(
                Random.Range(box.position.x - 4.8f, box.position.x + 4.8f),
                box.position.y + 3.8f,
                box.position.z
            );
            Instantiate(tap, location, Quaternion.identity);

            idx++;
            if(idx < lines.Length)
            {
                curLine = lines[idx].Trim().Split(";");
                curTime = float.Parse(curLine[1]) * beatTime;
            }
            else
            {
                done = true;
            }
        }

        t += Time.deltaTime;
    }

    public void ScorePerfect()
    {
        score += 10;
        scoreText.text = score.ToString();
    }
}
