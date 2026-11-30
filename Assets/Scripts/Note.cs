using UnityEngine;

public class Note : MonoBehaviour
{
    private void Update()
    {
        transform.Translate(Vector3.down * GameSettings.noteSpeed * Time.deltaTime);
    }
}