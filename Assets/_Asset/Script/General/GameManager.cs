using UnityEngine;
using UnityEngine.SceneManagement; // Wajib untuk berpindah scene

public class GameManager : Singelton<GameManager>
{
    [Header("UI Panels")]
    public GameObject winCanvas;  // Masukkan Canvas Win kamu ke sini
    public GameObject loseCanvas; // Masukkan Canvas Lose kamu ke sini

    private void Start()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayBGM("bgm");
        // Pastikan kedua layar UI dimatikan saat game baru dimulai
        if (winCanvas != null) winCanvas.SetActive(false);
        if (loseCanvas != null) loseCanvas.SetActive(false);
    }

    public void GameOver()
    {
        Debug.Log("--- GAME OVER --- Pemain telah dikalahkan.");
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("lose");
        
        // Nyalakan UI Lose
        if (loseCanvas != null) loseCanvas.SetActive(true);
    }

    public void CheckWinCondition()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        
        if (enemies.Length <= 1) 
        {
            Debug.Log("--- VICTORY --- Semua musuh telah dikalahkan!");

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("win");
            
            // Nyalakan UI Win
            if (winCanvas != null) winCanvas.SetActive(true);
        }
    }

    // --- FUNGSI UNTUK BUTTON ---

    // Pasangkan fungsi ini ke OnClick() Button Restart (di layar Lose)
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Pasangkan fungsi ini ke OnClick() Button Next Scene (di layar Win)
    public void NextScene()
    {
        // Berpindah ke scene berikutnya berdasarkan urutan di Build Settings
        int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;
        SceneManager.LoadScene(nextSceneIndex);
    }
}