using UnityEngine;

public class CalibrationManager : MonoBehaviour
{
    [SerializeField] private AudioClip CLoop;
    [SerializeField] private Camera cam;
    [SerializeField] private GameObject tap;
    [SerializeField] private Transform line;
    
    private AudioSource ad;

    private int beatCnt = 0;
    private float t = 0f;
    private float t2 = 0f;
    private float beatLength = 60f / 90f;
    private float length;

    private Transform[] notes;

    private void Awake()
    {
        ad = GetComponent<AudioSource>();
        ad.clip = CLoop;
        ad.Play();

        length = cam.aspect * cam.orthographicSize;
    }

    private void Update()
    {
        if (t > beatLength)
        {
            t -= beatLength;
            beatCnt = (beatCnt + 1) % 4;
            if (beatCnt == 0)
            {
                ad.Play();
                t2 -= beatLength * 4f;
            }
        }
        //TBD

        t += Time.deltaTime;
        t2 += Time.deltaTime;
    }
}
