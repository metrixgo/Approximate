using UnityEngine;
using UnityEngine.InputSystem;

public class StartingManager : MonoBehaviour
{
    private void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            MM.Ins.LoadScene("Quit", true);
        if (Keyboard.current.anyKey.wasPressedThisFrame)
            MM.Ins.LoadScene("SelectScene", false);
    }
}
