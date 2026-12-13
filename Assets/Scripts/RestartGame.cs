using UnityEngine;
using UnityEngine.SceneManagement;

public class RestartGame : MonoBehaviour
{
    // Called by the Restart button's OnClick event.
    public void Restart()
    {
        // Make sure a paused game doesn't stay paused after reloading.
        Time.timeScale = 1f;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
