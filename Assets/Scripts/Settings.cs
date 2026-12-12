using UnityEngine;

public static class Settings
{
    //Audio
    public static float musicVolume = 0.7f;
    public static float effectsVolume = 0f;
    public static float offset = 0.13f;
    public static float previewLength = 15f;
    public static float previewBlend = 2f;

    //Layout
    public static float boxWidth = 16f;
    public static float boxHeight = 9f;
    public static float boxThickness = 0.1f;
    public static float boxMargin = 1f;

    //Notes
    public static float tapWidth = 2.5f;
    public static float tapHeight = 0.25f;
    public static Color tapColor = new Color(0.95f, 1f, 0.8f);
    public static float holdWidth = 2.5f;
    public static float holdHeight = 0.25f;
    public static float holdTail = 0.2f;
    public static float holdRelease = 0.05f;
    public static float holdEffectLength = 0.2f;
    public static Color holdColor = new Color(0.78f, 0.85f, 1f);
    public static float touchWidth = 2.3f;
    public static float touchHeight = 0.1f;
    public static Color touchColor = new Color(0.95f, 0.78f, 1f);
    public static float doubleWidth = 2.8f;
    public static float doubleHeight = 0.3f;
    public static Color doubleColor = new Color(1f, 0.78f, 0.78f);
    public static float noteSpeed = 16f;
    public static float noteTransparency = 0.7f;
    public static float noteEnter = 0.5f;
    public static float noteEffectLength = 0.2f;
    public static float perfectRange = 0.07f;
    public static float goodRange = 0.15f;
    public static float badRange = 0.18f;

    //MoveBox
    public static float moveHeight = 1.2f;
    public static float moveSpeed = 2.5f;
    public static float moveFadeInStrength = 0.4f;
    public static float moveFadeInTime = 0.6f;
    public static Color moveFadeInColor = new Color(0f, 0.9f, 0.5f, 0.5f);
    public static float moveHighlightTime = 0.2f;
    public static Color moveHighlightColor = Color.white;
    public static Color moveColor = new Color(0f, 0.9f, 0.5f, 1f);
    public static float moveFadeOutTime = 0.2f;
    public static float camSnapSpeed = 0.5f;

    //Text
    public static float fontSize = 25f;
    public static float textFadeInTime = 0.2f;
    public static float textFadeOutTime = 0.2f;
    public static Vector3 textPosition = Vector3.zero;
    public static Color textColor = Color.white;
    public static Color textColorClear = new Color(1f, 1f, 1f, 0f);

    //Score
    public static float goodMultiplier = 0.7f;
    public static int maxScore = 1000000;
    public static int chiScore = 980000;
    public static int alphaScore = 950000;
    public static int betaScore = 920000;
    public static int gammaScore = 880000;
    public static int deltaScore = 820000;
    public static int comboScore = 60000;

    //Screen
    public static Color backgroundColor = Color.black;
    public static float transitionTime = 0.5f;
}
