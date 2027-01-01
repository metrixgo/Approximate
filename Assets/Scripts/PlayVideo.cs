using System.Collections;
using UnityEngine;

public class PlayVideo : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds((float)MM.I.Track.unlockVideo.length - Settings.TransitionTime);
        MM.I.LoadScene("SelectScene", true);
    }
}