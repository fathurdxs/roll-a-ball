using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerController : MonoBehaviour
{
    // Rigidbody of the player.
    private Rigidbody rb;

    // Variable to keep track of collected "PickUp" objects.
    private int count;

    // Movement along X and Y axes.
    private float movementX;
    private float movementY;

    // Speed at which the player moves.
    public float speed = 0;

    // UI text component to display count of "PickUp" objects collected.
    public TextMeshProUGUI countText;

    // UI object to display winning text.
    public GameObject winTextObject;

    // ===== MODIFIKASI: Lompat & Restart =====
    // Kekuatan lompatan (tekan Space).
    public float jumpForce = 5f;

    // Jarak raycast ke bawah untuk mengecek apakah bola menyentuh tanah.
    public float groundCheckDistance = 0.6f;

    // Status permainan sudah selesai (menang/kalah).
    private bool gameOver;
    // =========================================

    // ===== MODIFIKASI (QoL): Timer + Best Time =====
    // UI text untuk menampilkan waktu bermain dan rekor tercepat.
    public TextMeshProUGUI timerText;

    // Waktu yang sudah berjalan sejak level dimulai.
    private float elapsedTime;

    // Key PlayerPrefs untuk menyimpan rekor waktu tercepat.
    private const string BestTimeKey = "BestTime";
    // ===============================================

    // Start is called before the first frame update.
    void Start()
    {
        // Get and store the Rigidbody component attached to the player.
        rb = GetComponent<Rigidbody>();

        // Initialize count to zero.
        count = 0;

        // Update the count display.
        SetCountText();

        // Initially set the win text to be inactive.
        winTextObject.SetActive(false);

        // MODIFIKASI: mulai timer dari nol.
        elapsedTime = 0f;
        UpdateTimerText();
    }

    // MODIFIKASI: timer berjalan setiap frame selama permainan belum selesai.
    void Update()
    {
        if (!gameOver)
        {
            elapsedTime += Time.deltaTime;
            UpdateTimerText();
        }
    }

    // MODIFIKASI: tampilkan waktu sekarang dan rekor tercepat.
    void UpdateTimerText()
    {
        if (timerText == null)
        {
            return;
        }

        string best = PlayerPrefs.HasKey(BestTimeKey)
            ? PlayerPrefs.GetFloat(BestTimeKey).ToString("0.00") + " s"
            : "-";
        timerText.text = "Time: " + elapsedTime.ToString("0.00") + " s\nBest: " + best;
    }

    // MODIFIKASI: simpan waktu jika lebih cepat dari rekor. Mengembalikan true jika rekor baru.
    bool SaveBestTime()
    {
        if (!PlayerPrefs.HasKey(BestTimeKey) || elapsedTime < PlayerPrefs.GetFloat(BestTimeKey))
        {
            PlayerPrefs.SetFloat(BestTimeKey, elapsedTime);
            PlayerPrefs.Save();
            return true;
        }
        return false;
    }

    // This function is called when a move input is detected.
    void OnMove(InputValue movementValue)
    {
        // Convert the input value into a Vector2 for movement.
        Vector2 movementVector = movementValue.Get<Vector2>();

        // Store the X and Y components of the movement.
        movementX = movementVector.x;
        movementY = movementVector.y;
    }

    // MODIFIKASI: dipanggil saat tombol Jump (Space) ditekan.
    void OnJump(InputValue jumpValue)
    {
        if (jumpValue.isPressed && IsGrounded())
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    // MODIFIKASI: dipanggil saat tombol Restart (R) ditekan.
    void OnRestart(InputValue restartValue)
    {
        if (restartValue.isPressed)
        {
            RestartLevel();
        }
    }

    // MODIFIKASI: cek apakah bola sedang berada di atas tanah/permukaan.
    bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, groundCheckDistance);
    }

    // MODIFIKASI: muat ulang scene yang sedang aktif.
    public static void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Function to update the displayed count of "PickUp" objects collected.
    void SetCountText()
    {
        // Update the count text with the current count.
        countText.text = "Count: " + count.ToString();

        // Check if the count has reached or exceeded the win condition.
        if (count >= 12)
        {
            gameOver = true;

            // MODIFIKASI: simpan best time dan tampilkan di teks kemenangan.
            bool newRecord = SaveBestTime();
            UpdateTimerText();
            string timeInfo = "Waktu: " + elapsedTime.ToString("0.00") + " s" + (newRecord ? "  -  REKOR BARU!" : "");

            // Display the win text.
            winTextObject.SetActive(true);
            winTextObject.GetComponent<TextMeshProUGUI>().text =
                "You Win!\n<size=40%>" + timeInfo + "\nTekan R untuk main lagi</size>";

            // Destroy the enemy GameObject.
            GameObject enemy = GameObject.FindGameObjectWithTag("Enemy");
            if (enemy != null)
            {
                Destroy(enemy);
            }
        }
    }

    // FixedUpdate is called once per fixed frame-rate frame.
    private void FixedUpdate()
    {
        // Create a 3D movement vector using the X and Y inputs.
        Vector3 movement = new Vector3(movementX, 0.0f, movementY);

        // Apply force to the Rigidbody to move the player.
        rb.AddForce(movement * speed);

        // MODIFIKASI: jika bola jatuh dari arena, ulang level.
        if (transform.position.y < -10f)
        {
            RestartLevel();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        // Check if the object the player collided with has the "PickUp" tag.
        if (other.gameObject.CompareTag("PickUp"))
        {
            // Deactivate the collided object (making it disappear).
            other.gameObject.SetActive(false);

            // Increment the count of "PickUp" objects collected.
            count = count + 1;

            // Update the count display.
            SetCountText();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (gameOver)
        {
            return;
        }

        if (collision.gameObject.CompareTag("Enemy"))
        {
            gameOver = true;

            // Update the winText to display "You Lose!"
            winTextObject.SetActive(true);
            winTextObject.GetComponent<TextMeshProUGUI>().text = "You Lose!\n<size=40%>Tekan R untuk main lagi</size>";

            // Restart tetap bisa lewat GameRestarter karena Player dihancurkan.
            GameRestarter.Create();

            // Destroy the current object
            Destroy(gameObject);
        }
    }
}
