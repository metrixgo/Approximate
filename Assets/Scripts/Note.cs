using UnityEngine;
using UnityEngine.InputSystem;

public class Note : MonoBehaviour
{
    private Track track;

    private Vector3 start;
    private Vector3 end;
    private float t = 0f;
    private float l;
    
    private void Start()
    {
        track = TrackPlayer.TP.track;

        start = transform.position;
        end = transform.position - Vector3.up * track.boxHeight;
        l = track.boxHeight / track.noteSpeed;
    }

    private void Update()
    {
        if (t > l) Destroy(gameObject);
        transform.localPosition = Vector3.Lerp(start, end, t / l);

        if(Keyboard.current.anyKey.wasPressedThisFrame && Mathf.Abs(t - l) <= track.perfectRange)
        {
            TrackPlayer.TP.ScorePerfect();
            Destroy(gameObject);
        }

        t += Time.deltaTime;
    }
}
