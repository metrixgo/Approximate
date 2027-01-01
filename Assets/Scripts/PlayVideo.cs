using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public class PlayVideo : MonoBehaviour
{
    private VideoPlayer vp;

    private void Awake()
    {
        vp = GetComponent<VideoPlayer>();
    }

    private IEnumerator Start()
    {
        vp.clip = MM.I.Track.unlockVideo;
        vp.Play();
        yield return new WaitForSeconds((float)vp.clip.length - Settings.TransitionTime);
        MM.I.LoadScene("SelectScene", true);
    }
}