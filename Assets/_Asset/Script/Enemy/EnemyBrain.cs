using System.Collections;
using UnityEngine;
using UnityEngine.UI; // Untuk Image UI
using TMPro; // Untuk teks angka
using DG.Tweening; 

// Enum untuk tipe niat musuh
public enum EnemyIntent { Attack, Defend }

public class EnemyBrain : MonoBehaviour
{
    [Header("Intent UI")]
    public Image intentIcon;      // Masukkan UI Image untuk ikon di sini
    public TMP_Text intentText;   // Masukkan UI Text untuk angka di sini
    public Sprite attackSprite;   // Masukkan sprite pedang/tangan menyerang
    public Sprite defendSprite;   // Masukkan sprite tameng/tangan bertahan

    [Header("Intent Stats (Min/Max)")]
    public int minAttack = 3;
    public int maxAttack = 7;
    public int minDefend = 4;
    public int maxDefend = 8;

    private EnemyIntent currentIntent;
    private int intentValue;
    private HealthManager healthManager;

    private void Awake()
    {
        healthManager = GetComponent<HealthManager>();
    }

    // Fungsi untuk merencanakan aksi di giliran berikutnya
    public void GenerateNextIntent()
    {
        if (!this.enabled) return;
        // Acak antara 0 (Attack) dan 1 (Defend)
        int randomChoice = Random.Range(0, 2); 

        if (randomChoice == 0)
        {
            currentIntent = EnemyIntent.Attack;
            intentValue = Random.Range(minAttack, maxAttack + 1);
            if (intentIcon != null) intentIcon.sprite = attackSprite;
        }
        else
        {
            currentIntent = EnemyIntent.Defend;
            intentValue = Random.Range(minDefend, maxDefend + 1);
            if (intentIcon != null) intentIcon.sprite = defendSprite;
        }

        if (intentText != null) intentText.text = intentValue.ToString();
        
        Debug.Log($"{gameObject.name} berencana untuk {currentIntent} sebesar {intentValue}");
    }

    // Fungsi eksekusi yang dipanggil TurnManager
    // Fungsi eksekusi yang dipanggil TurnManager
    public IEnumerator TakeTurn()
    {
        if (!this.enabled) yield break;
        Debug.Log($"{gameObject.name} mengeksekusi aksinya!");

        // --- BUG FIX: RESET SHIELD MUSUH DI AWAL GILIRANNYA ---
        if (healthManager != null)
        {
            healthManager.ResetShield();
        }
        // ------------------------------------------------------

        if (currentIntent == EnemyIntent.Attack)
        {
            Animator anim = GetComponent<Animator>();
            if (anim != null) anim.SetTrigger("attack");
            // Animasi menyerang maju mundur
            Vector3 originalPos = transform.position;
            transform.DOMoveX(originalPos.x - 1f, 0.2f).SetLoops(2, LoopType.Yoyo);
            yield return new WaitForSeconds(0.3f); 

            // Cari Player dan berikan damage
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                HealthManager playerHealth = player.GetComponent<HealthManager>();
                if (playerHealth != null) playerHealth.TakeDamage(intentValue);
            }
        }
        else if (currentIntent == EnemyIntent.Defend)
        {
            // Animasi bertahan (membesar sedikit lalu mengecil)
            transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0.0f), 0.3f, 5);
            yield return new WaitForSeconds(0.3f);
            
            // Tambahkan shield ke dirinya sendiri (tidak akan menumpuk dari giliran sebelumnya)
            if (healthManager != null) healthManager.AddShield(intentValue);
        }

        // Tunggu sebentar setelah mengeksekusi
        yield return new WaitForSeconds(0.5f);
        
        // Buat rencana niat baru untuk giliran berikutnya
        GenerateNextIntent(); 
    }
}