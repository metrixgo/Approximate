using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Serializable]
public class Data
{
    public List<List<HighScore>> highScores = new List<List<HighScore>>();
    public float GlobalOffsetMS = Settings.GlobalOffsetMS;
    public float MusicVolume = Settings.MusicVolume;
    public float EffectsVolume = Settings.EffectsVolume;
    public bool UseWASD = false;
}

[Serializable]
public class HighScore
{
    public int Score = 0;
    public string Rank = "/";
    public float Accuracy = 0f;
}

public class MM : MonoBehaviour
{
    public static MM I;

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
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private AudioSource MusicPlayer;
    [SerializeField] private AudioSource EffectsPlayer;

    public bool Transitioning;

    public Track Track;
    public int Diff;
    public Result Result;
    public Data Data;

    private void Awake()
    {
        Debug.Log(Application.persistentDataPath);

        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }
        else
        {
            I = this;
            DontDestroyOnLoad(gameObject);
        }

        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y + margin);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y - margin);
        up.gameObject.SetActive(false);
        down.gameObject.SetActive(false);

        string dataPath = Application.persistentDataPath + Settings.DataFile;

        if (File.Exists(dataPath))
        {
            try
            {
                Data = JsonConvert.DeserializeObject<Data>(File.ReadAllText(dataPath));
                SaveData(Data == null);
            }
            catch (Exception e)
            {
                SaveData(true);
                Debug.LogError("Save File Is Corrupted: " + e.Message);
            }
        }
        else
            SaveData(true);

        while (Data.highScores.Count < Tracks.Count)
            Data.highScores.Add(new List<HighScore>());

        foreach(List<HighScore> hs in Data.highScores)
            while (hs.Count < Settings.diffLevels)
                hs.Add(new HighScore());
    }

    private float ToDb(float volume) => volume <= 0.0001f ? -80f : 20f * Mathf.Log10(volume);
    private void SetMusic(float volume) => audioMixer.SetFloat("Music", ToDb(volume));
    private void SetEffects(float volume) => audioMixer.SetFloat("Effects", ToDb(volume));

    public bool StoreScore()
    {
        try
        {
            bool alr = Cleared(Track.id);
            HighScore hs = Data.highScores[Track.id][Diff];
            hs.Score = Mathf.Max(hs.Score, Result.Score);
            hs.Rank = Rank(hs.Score);
            hs.Accuracy = Mathf.Max(hs.Accuracy, Result.Accuracy);
            SaveData();
            return Cleared(Track.id) && !alr && Track.unlockVideo != null;
        }
        catch (Exception e)
        {
            SaveData(true);
            Debug.LogError("Save File Is Corrupted: " + e.Message);
            return false;
        }
        
    }

    public HighScore GetScore()
    {
        try
        {
            return Data.highScores[Track.id][Diff];
        }
        catch (Exception e)
        {
            Debug.LogError("Save File Is Corrupted: " + e.Message);
            SaveData(true);
            return Data.highScores[Track.id][Diff];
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
            while (Data.highScores.Count < Tracks.Count)
                Data.highScores.Add(new List<HighScore>());

            foreach (List<HighScore> hs in Data.highScores)
                while (hs.Count < Settings.diffLevels)
                    hs.Add(new HighScore());
        }

        SetMusic(Data.MusicVolume);
        SetEffects(Data.EffectsVolume);

        string dataPath = Application.persistentDataPath + Settings.DataFile;
        File.WriteAllText(dataPath, JsonConvert.SerializeObject(Data, Formatting.Indented));
    }

    public Track Id2Track(int id)
    {
        foreach(Track t in Tracks)
            if (t.id == id) return t;
        return null;
    }

    public bool Cleared(int idx)
    {
        if (idx < 0) return true;

        foreach (HighScore hs in Data.highScores[idx])
            if (hs.Score >= Settings.GammaScore)
                return true;

        return false;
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
            SetMusic(Mathf.Lerp(Data.MusicVolume, 0f, t / Settings.TransitionTime));
            t += Time.deltaTime;
            yield return null;
        }

        screen.color = Color.black;
        SetMusic(0f);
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
            SetMusic(Mathf.Lerp(0f, Data.MusicVolume, t / Settings.TransitionTime));
            t += Time.deltaTime;
            yield return null;
        }

        screen.color = Color.clear;
        SetMusic(Data.MusicVolume);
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
            SetMusic(Mathf.Lerp(Data.MusicVolume, 0f, t / Settings.TransitionTime));
            t += Time.deltaTime;
            yield return null;
        }

        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y * closeScale);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y * closeScale);
        SetMusic(0f);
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
            SetMusic(Mathf.Lerp(0f, Data.MusicVolume, t / Settings.TransitionTime));
            t += Time.deltaTime;
            yield return null;
        }

        up.offsetMin = up.offsetMax = new Vector2(0f, canvas.rect.size.y + margin);
        down.offsetMin = down.offsetMax = new Vector2(0f, -canvas.rect.size.y - margin);
        up.gameObject.SetActive(false);
        down.gameObject.SetActive(false);
        SetMusic(Data.MusicVolume);
        Transitioning = false;
    }
}