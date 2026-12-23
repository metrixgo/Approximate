using UnityEngine;

public static class Settings
{
    //Audio
    public static float MusicVolume = 0.2f;
    public static float EffectsVolume = 1f;
    public static float GlobalOffsetMS = 20f;
    public static float PreviewLength = 15f;
    public static float PreviewBlend = 2f;

    //Layout
    public static float BoxWidth = 16f;
    public static float BoxHeight = 9f;
    public static float BoxThickness = 0.1f;
    public static float BoxMargin = 1f;

    //Notes
    public static float TapWidth = 2.5f;
    public static float TapHeight = 0.25f;
    public static Color TapColor = new Color(0.95f, 1f, 0.8f);
    public static float HoldWidth = 2.5f;
    public static float HoldHeight = 0.25f;
    public static float HoldTail = 0.2f;
    public static float HoldRelease = 0.05f;
    public static float HoldEffectLength = 0.2f;
    public static Color HoldColor = new Color(0.78f, 0.85f, 1f);
    public static float TouchWidth = 2.3f;
    public static float TouchHeight = 0.1f;
    public static Color TouchColor = new Color(0.95f, 0.78f, 1f);
    public static float DoubleWidth = 2.8f;
    public static float DoubleHeight = 0.3f;
    public static Color DoubleColor = new Color(1f, 0.78f, 0.78f);
    public static float NoteSpeed = 16f;
    public static float NoteTransparency = 0.7f;
    public static float NoteEnter = 0.2f;
    public static float PerfectRange = 0.07f;
    public static float GoodRange = 0.15f;
    public static float BadRange = 0.18f;
    public static Color PerfectColor = new Color(0.65f, 1f, 0.65f);
    public static Color GoodColor = new Color(0.65f, 0.65f, 1f);
    public static Color BadColor = new Color(1f, 0.65f, 0.65f);

    //NoteEffect
    public static float NoteEffectLength = 0.3f;
    public static float NoteEffectSize = 1.5f;
    public static float SubEffectSize = 1f;
    public static float NoteEffectEndSize = 2.5f;
    public static int NumSubEffects = 3;
    public static float EffectDistance = 2f;

    //Move
    public static float MoveHeight = 1.2f;
    public static float MoveSpeed = 2.5f;
    public static float MoveFadeInStrength = 0.4f;
    public static float MoveFadeInTime = 0.6f;
    public static Color MoveFadeInColor = new Color(0f, 0.9f, 0.5f, 0.5f);
    public static float MoveHighlightTime = 0.2f;
    public static Color MoveHighlightColor = new Color(1f, 1f, 1f, 0.8f);
    public static Color MoveColor = new Color(0f, 0.9f, 0.5f, 0.8f);
    public static float MoveFadeOutTime = 0.2f;
    public static float CamSnapSpeed = 0.5f;

    //MoveEffect
    public static float MoveEffectLoop = 0.15f;
    public static float MoveEffectLength = 0.3f;
    public static float MoveEffectSize = 0.8f;
    public static float MoveEffectDistance = 1.7f;

    //Text
    public static float FontSize = 25f;
    public static float TextFadeInTime = 0.2f;
    public static float TextFadeOutTime = 0.2f;
    public static Vector3 TextPosition = Vector3.zero;
    public static Color TextColor = new Color(1f, 1f, 1f, 0.8f);
    public static Color TextColorClear = new Color(1f, 1f, 1f, 0f);

    //Score
    public static float GoodMultiplier = 0.7f;
    public static int MaxScore = 1000000;
    public static int ChiScore = 980000;
    public static int AlphaScore = 950000;
    public static int BetaScore = 920000;
    public static int GammaScore = 880000;
    public static int DeltaScore = 820000;
    public static int ComboScore = 50000;

    //Screen
    public static Color BackgroundColor = Color.black;
    public static float TransitionTime = 0.4f;
    public static float TransitionWaitTime = 0.2f;

    //Data
    public static string DataFile = "/approximate.json";
}