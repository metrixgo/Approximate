using UnityEngine;
using UnityEngine.Video;

[CreateAssetMenu(fileName = "New Track", menuName = "Rhythm Game/Track")]
[System.Serializable]
public class Track : ScriptableObject
{
    [Header("ID")]
    public int id;

    [Header("Unlock")]
    public int unlock;
    public VideoClip unlockVideo;

    [Header("Info")]
    public string title;
    public string author;
    public Sprite thumbnail;

    [Header("Audio")]
    public AudioClip clip;
    public float previewStart;
    public float bpm;
    public float clipOffset;
    public float chartOffset;
    public float clipTail;

    [Header("Chart")]
    public TextAsset[] charts;
    public TextAsset bpmChanges;
}