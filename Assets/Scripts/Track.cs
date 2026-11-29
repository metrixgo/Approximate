using UnityEngine;

[CreateAssetMenu(fileName = "New Track", menuName = "Rhythm Game/Track")]
public class Track : ScriptableObject
{
    [Header("Info")]
    public string title;
    public string author;
    public Sprite thumbnail;

    [Header("Audio")]
    public AudioClip clip;
    public float bpm;
    public float offset;

    [Header("Chart")]
    public TextAsset chart;

    [Header("Layout")]
    public float boxWidth = 12f;
    public float boxHeight = 8f;
    public float boxThickness = 0.1f;
    public float boxMargin = 2f;

    [Header("Notes")]
    public float noteWidth = 2f;
    public float noteSpeed = 8f;
    public float perfectRange = 0.06f;
    public float goodRange = 0.12f;
    public float badRange = 0.18f;
    public float goodMultiplier = 0.7f;
}
