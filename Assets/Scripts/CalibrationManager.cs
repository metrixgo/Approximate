using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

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

    private Node[] notes;

    private void Awake()
    {
        ad = GetComponent<AudioSource>();
        ad.clip = CLoop;
        ad.Play();

        length = cam.aspect * cam.orthographicSize;
    }

    private void Update()//TBD
    {
        if (t > beatLength)
        {
            t -= beatLength;
            beatCnt = (beatCnt + 1) % 4;
            if (beatCnt == 0) ad.Play();
        }

        foreach(Node note in notes)
        {
            Vector3 pos = note.node.transform.position;
            float difference = t2 - note.time;
            pos.y = Settings.noteSpeed * -difference;
            note.node.transform.position = pos;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene("SelectScene");
        }

        t += Time.deltaTime;
        t2 += Time.deltaTime;
    }
}
