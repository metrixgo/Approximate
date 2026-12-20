using UnityEngine;

[CreateAssetMenu(fileName = "New Track", menuName = "Rhythm Game/Track")]
[System.Serializable]
public class Track : ScriptableObject
{
    [Header("ID")]
    public int id;
    public int unlock;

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