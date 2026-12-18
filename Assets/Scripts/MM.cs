using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Serializable]
public class Data
{
    public List<HighScore> highScores = new List<HighScore>();
    public float GlobalOffsetMS = Settings.GlobalOffsetMS;
}

[Serializable]
public class HighScore
{
    public Track Track;
    public int Score;
    public float Accuracy;
}

public class MM : MonoBehaviour
{
    public static MM Ins;

    [Header("Tracks")]
    public List<Track> Tracks;

    [Header("Transition")]
    [SerializeField] private Image screen;
    [SerializeField] private RectTransform canvas;
    [SerializeField] private RectTransform up;
    [SerializeField] private RectTransform down;
    [SerializeField] private AudioClip close;
    [SerializeField] private AudioClip open;
    private float closeScale = 0.38f;//potential placeholder?
    private float margin = 10f;//potential placeholder?

    [Header("Sounds")]
    [SerializeField] private AudioSource MusicPlayer;
    [SerializeField] private AudioSource EffectsPlayer;

    public bool Transitioning;

    public Track Track;
    public Result Result;
    public Data Data;

    private void Awake()
    {
        if (Ins != null && Ins != this)
            Destroy(gameObject);
        else
        {
            Ins = this;
            DontDestroyOnLoad(gameObject);
        }

        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y + margin);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y - margin);
        up.gameObject.SetActive(false);
        down.gameObject.SetActive(false);

        MusicPlayer.volume = Settings.MusicVolume;
        EffectsPlayer.volume = Settings.EffectsVolume;

        Tracks.Sort((a, b) => a.id.CompareTo(b.id));

        string dataPath = Application.persistentDataPath + Settings.DataFile;

        if (File.Exists(dataPath))
        {
            try
            {
                Data = JsonUtility.FromJson<Data>(File.ReadAllText(dataPath));
                if (Data == null)
                    SaveData(true);
                Settings.GlobalOffsetMS = Data.GlobalOffsetMS;
            }
            catch (Exception e)
            {
                SaveData(true);
                Debug.LogError("Save File Is Corrupted: " + e.Message);
            }
        }
        else
            SaveData(true);
    }

    public void StoreScore()
    {
        try
        {
            HighScore hs = Data.highScores[Track.id];
            hs.Score = Mathf.Max(hs.Score, Result.Score);
            hs.Accuracy = Mathf.Max(hs.Accuracy, Result.Accuracy);
            SaveData();
        }
        catch (Exception e)
        {
            SaveData(true);
            Debug.LogError("Save File Is Corrupted: " + e.Message);
        }
        
    }

    public HighScore GetScore()
    {
        try
        {
            return Data.highScores[Track.id];
        }
        catch (Exception e)
        {
            Debug.LogError("Save File Is Corrupted: " + e.Message);
            SaveData(true);
            return Data.highScores[Track.id];
        }
    }

    public string Rank(int score)
    {
        if (score == Settings.MaxScore) return "¡Ö";
        else if (score >= Settings.ChiScore) return "¦Ö";
        else if (score >= Settings.AlphaScore) return "¦Á";
        else if (score >= Settings.BetaScore) return "¦Â";
        else if (score >= Settings.GammaScore) return "¦Ã";
        else if (score >= Settings.DeltaScore) return "¦Ä";
        else return "¦Å";
    }

    public void SaveData() => SaveData(false);

    public void SaveData(bool create)
    {
        if (create)
        {
            Data = new Data();
            for (int i = 0; i < Tracks.Count; i++) Data.highScores.Add(new HighScore());
        }

        Settings.GlobalOffsetMS = Data.GlobalOffsetMS;
        string dataPath = Application.persistentDataPath + Settings.DataFile;
        File.WriteAllText(dataPath, JsonUtility.ToJson(Data));
    }

    public void LoadScene(string scene, bool simple)
    {
        if (!Transitioning)
        {
            Transitioning = true;
            if (simple)
                StartCoroutine(SimpleLoad(scene));
            else
                StartCoroutine(Load(scene));
        }
    }

    private IEnumerator SimpleLoad(string scene)
    {
        float t = 0f;
        while (t < Settings.TransitionTime)
        {
            screen.color = Color.Lerp(Color.clear, Color.black, t / Settings.TransitionTime);
            t += Time.deltaTime;
            yield return null;
        }

        screen.color = Color.black;
        yield return new WaitForSeconds(Settings.TransitionWaitTime);
        if (scene.Trim().ToLower() == "quit")
            Application.Quit();
        else
            SceneManager.LoadScene(scene);
        yield return new WaitForSeconds(Settings.TransitionWaitTime);

        t = 0f;
        while (t < Settings.TransitionTime)
        {
            screen.color = Color.Lerp(Color.black, Color.clear, t / Settings.TransitionTime);
            t += Time.deltaTime;
            yield return null;
        }

        screen.color = Color.clear;
        Transitioning = false;
    }

    private IEnumerator Load(string scene)
    {
        up.gameObject.SetActive(true);
        down.gameObject.SetActive(true);

        EffectsPlayer.PlayOneShot(close);
        float t = 0f;
        while (t < Settings.TransitionTime)
        {
            float pos = Mathf.Lerp(canvas.rect.size.y + margin, canvas.rect.size.y * closeScale, t / Settings.TransitionTime);
            up.offsetMin = up.offsetMax = new Vector2(0f, pos);
            down.offsetMin = down.offsetMax = new Vector2(0f, -pos);
            t += Time.deltaTime;
            yield return null;
        }

        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y * closeScale);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y * closeScale);
        yield return new WaitForSeconds(Settings.TransitionWaitTime);
        if (scene.Trim().ToLower() == "quit")
            Application.Quit();
        else
            SceneManager.LoadScene(scene);
        yield return new WaitForSeconds(Settings.TransitionWaitTime);

        EffectsPlayer.PlayOneShot(open);
        t = 0f;
        while (t < Settings.TransitionTime)
        {
            float pos = Mathf.Lerp(canvas.rect.size.y * closeScale, canvas.rect.size.y + margin, t / Settings.TransitionTime);
            up.offsetMin = up.offsetMax = new Vector2(0f, pos);
            down.offsetMin = down.offsetMax = new Vector2(0f, -pos);
            t += Time.deltaTime;
            yield return null;
        }

        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y + margin);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y - margin);
        up.gameObject.SetActive(false);
        down.gameObject.SetActive(false);

        Transitioning = false;
    }
}