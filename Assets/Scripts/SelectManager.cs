using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SelectSongManager : MonoBehaviour
{
    [Header("Tracks")]
    public Track[] tracks;
    private Track curTrack;
    private int idx = 0;

    [Header("UI")]
    public TextMeshProUGUI title;
    public TextMeshProUGUI author;
    public TextMeshProUGUI level;
    public Image thumbnail;

    private void Awake()
    {
        SetTrack(idx);
    }

    private void Update()
    {
        if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
        {
            if (idx == 0) idx = tracks.Length - 1;
            else idx--;
            SetTrack(idx);
        }
        if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)
        {
            if (idx == tracks.Length - 1) idx = 0;
            else idx++;
            SetTrack(idx);
        }
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            TrackPlayer.track = curTrack;
            SceneManager.LoadScene("PlayScene");
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Application.Quit();
        }
    }

    private void SetTrack(int idx)
    {
        curTrack = tracks[idx];
        title.text = curTrack.title;
        author.text = curTrack.author;
        level.text = curTrack.level;
        thumbnail.sprite = curTrack.thumbnail;
    }
}
