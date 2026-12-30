using UnityEngine;
using UnityEngine.InputSystem;

public class StartingManager : MonoBehaviour
{
    private void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            MM.I.LoadScene("Quit", true);
        if (Keyboard.current.anyKey.wasPressedThisFrame)
            MM.I.LoadScene("SelectScene", false);
    }
}
