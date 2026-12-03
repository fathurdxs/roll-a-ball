using UnityEngine;
using UnityEngine.InputSystem;

// MODIFIKASI: setelah Player hancur (kalah), objek ini tetap mendengarkan tombol R
// supaya level bisa di-restart.
public class GameRestarter : MonoBehaviour
{
    public static void Create()
    {
        if (FindAnyObjectByType<GameRestarter>() == null)
        {
            new GameObject("GameRestarter").AddComponent<GameRestarter>();
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            PlayerController.RestartLevel();
        }
    }
}
