using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PacmanMazeCharacterMover : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 8f;

    public Slider slider;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip successSound;


    [Header("Success Settings")]
    [SerializeField] private string targetTag = "mazeTarget";
    [SerializeField] private GameObject greatJobPopup;
    [SerializeField] private GameObject tryJobPopup;
    [SerializeField] private GameObject levelUpPopup;
    [SerializeField] private TMP_Text popupMessage;
    [SerializeField] private string successMessage = "Bravo! Great Job!";
    [SerializeField] private float restartDelay = 2f;
    [SerializeField] public GameObject[] targetObjectsArry; // Target object ko public banaya taaki inspector se assign kiya ja sake

    public Color[] colorsSlider; // Array of colors for each level
    private Rigidbody2D rb;
    private Collider2D characterCollider;
    private SpriteRenderer spriteRenderer;
    private Vector3 originalScale;
    public bool hasReachedTarget = false;

    private Vector2 targetPosition;
    private Vector2 pointerToCharacterOffset;
    private bool isPointerActive;
    private bool isPointerDragging;
    public bool isMovingToTarget = false; // Kya player abhi target ki taraf ja raha hai?

    public Transform startPostionCharacter;
    private Vector2 startCharacterPosition;

    private void Awake()
    {
        originalScale = transform.localScale;
        rb = GetComponent<Rigidbody2D>();
        characterCollider = GetComponent<Collider2D>();

        // Configure Rigidbody for smooth movement without gravity
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        spriteRenderer = GetComponent<SpriteRenderer>();

        // Auto-get AudioSource if not assigned
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (greatJobPopup != null)
        {
            greatJobPopup.SetActive(false);
        }

        // Auto-find Slider in scene if not assigned in Inspector
        if (slider == null)
        {
            slider = FindFirstObjectByType<Slider>();
        }

        // Default colors if array is not configured
        if (colorsSlider == null || colorsSlider.Length == 0)
        {
            colorsSlider = new Color[]
            {
                Color.red,
                new Color(1f, 0.5f, 0f), // Orange
                Color.orange,
                Color.yellow,
                Color.green
            };
        }
    }

    void Start()
    {
        DisableAnimator();
        Debug.Log("DisableAnimator called in Start");
        startCharacterPosition = rb.position;
        if (startPostionCharacter == null)
        {
            Debug.LogWarning("Start position reference is not assigned. The character's current position will be used as its start position.", this);
        }
        else
        {
            startPostionCharacter.position = startCharacterPosition;
        }

        if (MazeTraverseManager.instance != null && targetObjectsArry != null)
        {
            int currentLevel = MazeTraverseManager.instance.mazeLevelIndex;
            if (currentLevel >= 0 && currentLevel < targetObjectsArry.Length)
            {
                if (targetObjectsArry[currentLevel] != null && targetObjectsArry[currentLevel].transform.parent != null)
                {
                    Animator anim = targetObjectsArry[currentLevel].transform.parent.GetComponent<Animator>();
                    if (anim != null)
                    {
                        anim.enabled = true;
                    }
                }
            }

            UpdateSlider(currentLevel);
        }
    }
    public void OnLevelUpBackButtonClick()
    {
        SceneManager.LoadScene("MazeTraverse");
    }

    private void Update()
    {
        if (hasReachedTarget)
        {
            return;
        }

        Pointer currentPointer = Pointer.current;
        if (currentPointer == null)
        {
            isPointerActive = false;
            isPointerDragging = false;
            return;
        }

        if (currentPointer.press.wasPressedThisFrame)
        {
            Vector2 pointerPosition = currentPointer.position.ReadValue();
            if (!TryGetWorldPosition(pointerPosition, out Vector2 worldPosition))
            {
                isPointerActive = false;
                isPointerDragging = false;
                isMovingToTarget = false;
                return;
            }

            isPointerActive = true;
            isPointerDragging = characterCollider.OverlapPoint(worldPosition);
            if (isPointerDragging)
            {
                pointerToCharacterOffset = rb.position - worldPosition;
                targetPosition = rb.position;
                isMovingToTarget = false;
            }
            else
            {
                targetPosition = worldPosition;
                isMovingToTarget = (targetPosition - rb.position).sqrMagnitude > 0.0004f;
            }
            return;
        }

        if (!currentPointer.press.isPressed)
        {
            isPointerActive = false;
            isPointerDragging = false;
            return;
        }

        if (isPointerActive && isPointerDragging)
        {
            if (TryGetWorldPosition(currentPointer.position.ReadValue(), out Vector2 worldPosition))
            {
                targetPosition = worldPosition + pointerToCharacterOffset;
                isMovingToTarget = (targetPosition - rb.position).sqrMagnitude > 0.0004f;
            }
        }
    }

    private bool TryGetWorldPosition(Vector2 pointerPosition, out Vector2 worldPosition)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            worldPosition = default;
            return false;
        }

        float cameraDepth = mainCamera.WorldToScreenPoint(transform.position).z;
        Vector3 screenPosition = new Vector3(pointerPosition.x, pointerPosition.y, cameraDepth);
        worldPosition = mainCamera.ScreenToWorldPoint(screenPosition);
        return true;
    }

    private void FixedUpdate()
    {
        if (hasReachedTarget)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (isMovingToTarget)
        {
            Vector2 toTarget = targetPosition - rb.position;
            if (toTarget.sqrMagnitude <= 0.0004f)
            {
                rb.linearVelocity = Vector2.zero;
                isMovingToTarget = false;
            }
            else
            {
                rb.linearVelocity = Vector2.ClampMagnitude(toTarget / Time.fixedDeltaTime, moveSpeed);
            }
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void LateUpdate()
    {
        // Ensure scale never changes
        if (transform.localScale != originalScale)
        {
            transform.localScale = originalScale;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("MazeWall") ||
            collision.collider.CompareTag("wallboder"))
        {
            return;
        }

        CheckTarget(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckTarget(other);
    }

    private void CheckTarget(Collider2D other)
    {
        if (hasReachedTarget) return;

        if (other.CompareTag(targetTag))
        {
            hasReachedTarget = true;
            isMovingToTarget = false;
            rb.linearVelocity = Vector2.zero;

            // 1. Turn character Green
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.green;
            }

            // 2. Show Bravo / Great Job Popup
            if (popupMessage != null)
            {
                popupMessage.text = successMessage;
            }



            if (MazeTraverseManager.instance != null)
            {
                if (!MazeTraverseManager.instance.isheadPhone && other.gameObject.name == "Headphones" && MazeTraverseManager.instance.mazeLevelIndex == 0)
                {
                    MazeTraverseManager.instance.isheadPhone = true;
                    if (greatJobPopup != null)
                    {
                        greatJobPopup.SetActive(true);
                    }
                    other.transform.GetChild(0).gameObject.SetActive(true);
                    other.transform.GetComponent<BoxCollider2D>().enabled = false;
                    PlaySuccessAudio();
                    StartCoroutine(ReloadSceneAfterDelay());
                }
                else if (!MazeTraverseManager.instance.isblackBall && other.gameObject.name == "blanket" && MazeTraverseManager.instance.mazeLevelIndex == 1)
                {
                    if (greatJobPopup != null)
                    {
                        greatJobPopup.SetActive(true);
                    }
                    MazeTraverseManager.instance.isblackBall = true;
                    other.transform.GetChild(0).gameObject.SetActive(true);
                    other.transform.GetComponent<BoxCollider2D>().enabled = false;
                    PlaySuccessAudio();
                    StartCoroutine(ReloadSceneAfterDelay());
                }
                else if (!MazeTraverseManager.instance.isbedsheet && other.gameObject.name == "ball" && MazeTraverseManager.instance.mazeLevelIndex == 2)
                {
                    if (greatJobPopup != null)
                    {
                        greatJobPopup.SetActive(true);
                    }
                    MazeTraverseManager.instance.isbedsheet = true;
                    other.transform.GetChild(0).gameObject.SetActive(true);
                    other.transform.GetComponent<BoxCollider2D>().enabled = false;
                    PlaySuccessAudio();
                    StartCoroutine(ReloadSceneAfterDelay());
                }
                else if (!MazeTraverseManager.instance.istravel && other.gameObject.name == "Summer" && MazeTraverseManager.instance.mazeLevelIndex == 3)
                {
                    if (greatJobPopup != null)
                    {
                        greatJobPopup.SetActive(true);
                    }
                    MazeTraverseManager.instance.istravel = true;
                    other.transform.GetChild(0).gameObject.SetActive(true);
                    other.transform.GetComponent<BoxCollider2D>().enabled = false;
                    PlaySuccessAudio();
                    StartCoroutine(ReloadSceneAfterDelay());
                }
                else
                {
                    if (tryJobPopup != null)
                    {
                        tryJobPopup.SetActive(true);
                    }
                    Debug.Log("No matching condition for the collided object.");
                    SimpleAudioPlayerTraversePath.instance.PlaySound2();
                    hasReachedTarget = false;
                    isMovingToTarget = false;
                    rb.linearVelocity = Vector2.zero;
                    // Reset character color
                    if (spriteRenderer != null)
                    {
                        spriteRenderer.color = Color.white;
                    }

                    if (greatJobPopup != null)
                    {
                        greatJobPopup.SetActive(false);
                    }
                }
            }

        }
    }

    public void PlaySuccessAudio()
    {
        if (MazeTraverseManager.instance.mazeLevelIndex <= 2)
        {
            audioSource.PlayOneShot(successSound);
        }

        if (SimpleAudioPlayerTraversePath.instance != null && MazeTraverseManager.instance.mazeLevelIndex == 3)
        {
            SimpleAudioPlayerTraversePath.instance.PlaySound1();
        }
    }



    private IEnumerator ReloadSceneAfterDelay()
    {
        yield return new WaitForSecondsRealtime(restartDelay);

        hasReachedTarget = false;
        isMovingToTarget = false;
        rb.linearVelocity = Vector2.zero;
        rb.position = startCharacterPosition;

        // Reset character color
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }

        if (greatJobPopup != null)
        {
            greatJobPopup.SetActive(false);
        }

        if (MazeTraverseManager.instance != null)
        {
            MazeTraverseManager.instance.mazeLevelIndex++;
            int currentLevel = MazeTraverseManager.instance.mazeLevelIndex;

            DisableAnimator();

            // Enable next target animator if within array bounds
            if (targetObjectsArry != null && currentLevel >= 0 && currentLevel < targetObjectsArry.Length)
            {
                if (targetObjectsArry[currentLevel] != null && targetObjectsArry[currentLevel].transform.parent != null)
                {
                    Animator anim = targetObjectsArry[currentLevel].transform.parent.GetComponent<Animator>();
                    if (anim != null)
                    {
                        anim.enabled = true;
                    }
                }
            }
            else
            {
                Debug.Log("All maze targets completed or index out of bounds!");
            }

            UpdateSlider(currentLevel);
        }
        if (MazeTraverseManager.instance.mazeLevelIndex >= 4)
        {
            if (levelUpPopup != null)
            {
                levelUpPopup.SetActive(true);
            }
        }
    }

    private void UpdateSlider(int levelIndex)
    {
        if (slider != null)
        {
            slider.value = levelIndex;

            if (slider.fillRect != null)
            {
                Image fillImage = slider.fillRect.GetComponent<Image>();
                if (fillImage != null && colorsSlider != null && levelIndex >= 0 && levelIndex < colorsSlider.Length)
                {
                    fillImage.color = colorsSlider[levelIndex];
                }
            }
        }
    }

    public void DisableAnimator()
    {
        if (targetObjectsArry == null) return;

        for (int i = 0; i < targetObjectsArry.Length; i++)
        {
            if (targetObjectsArry[i] != null && targetObjectsArry[i].transform.parent != null)
            {
                Animator anim = targetObjectsArry[i].transform.parent.GetComponent<Animator>();
                if (anim != null)
                {
                    anim.enabled = false;
                }
            }
        }
    }
}
