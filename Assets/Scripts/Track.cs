using UnityEngine;

[CreateAssetMenu(fileName = "New Track", menuName = "Rhythm Game/Track")]
public class Track : ScriptableObject
{
    [Header("Info")]
    public string title;
    public string level;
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
    public TextAsset chart;
    public TextAsset bpmChanges;
}