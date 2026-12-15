using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Serializable]
public class Data
{
    public Dictionary<Track, HighScore> highScores = new Dictionary<Track, HighScore>();
    public float GlobalOffset = Settings.GlobalOffset;
}

[Serializable]
public class HighScore
{
    public Track Track;
    public int Score = 0;
    public string Rank = "-";
    public float Accuracy = 0f;
}

public class MM : MonoBehaviour
{
    public static MM Ins;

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

    private bool transitioning;

    public Track Track;
    public Result Result;
    public Data Data;
    
    private void Awake()
    {
        Debug.Log(Application.persistentDataPath);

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

        string dataPath = Application.persistentDataPath + Settings.DataFile;

        if (File.Exists(dataPath))
        {
            try
            {
                Data = JsonConvert.DeserializeObject<Data>(File.ReadAllText(dataPath));
                if (Data == null)
                {
                    Data = new Data();
                    SaveData();
                }
                
                Settings.GlobalOffset = Data.GlobalOffset;
            }
            catch (Exception e)
            {
                Debug.LogError("Save File Is Corrupted: " + e.Message);
                Data = new Data();
                SaveData();
            }
        }
        else
        {
            Data = new Data();
            SaveData();
        }
    }

    public void StoreScore()
    {
        if (!Data.highScores.ContainsKey(Track))
            Data.highScores[Track] = new HighScore();

        HighScore hs = Data.highScores[Track];
        hs.Score = Mathf.Max(hs.Score, Result.Score);
        hs.Accuracy = Mathf.Max(hs.Accuracy, Result.Accuracy);
    }

    public HighScore GetScore()
    {
        if (!Data.highScores.ContainsKey(Track))
            Data.highScores[Track] = new HighScore();

        return Data.highScores[Track];
    }

    public string Rank(int score)
    {
        if (score == Settings.MaxScore) return "<color=#868686>¡Ö</color>";
        else if (score >= Settings.ChiScore) return "¦Ö";
        else if (score >= Settings.AlphaScore) return "¦Á";
        else if (score >= Settings.BetaScore) return "¦Â";
        else if (score >= Settings.GammaScore) return "¦Ã";
        else if (score >= Settings.DeltaScore) return "¦Ä";
        else return "¦Å";
    }

    public void SaveData()
    {
        Settings.GlobalOffset = Data.GlobalOffset;
        string dataPath = Application.persistentDataPath + Settings.DataFile;
        File.WriteAllText(dataPath, JsonUtility.ToJson(Data));
    }

    public void LoadScene(string scene, bool simple)
    {
        if (!transitioning)
        {
            transitioning = true;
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
        if(scene.Trim().ToLower() == "quit")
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
        transitioning = false;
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

        transitioning = false;
    }
}