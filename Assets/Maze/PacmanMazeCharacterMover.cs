
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PacmanMazeCharacterMover : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 15f;
    [SerializeField] private float stopDistance = 0.02f;

    [Header("UI Settings")]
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

    [Header("Target Objects")]
    public GameObject[] targetObjectsArry;

    [Header("Slider Colors")]
    public Color[] colorsSlider;

    [Header("Start Position")]
    public Transform startPostionCharacter;

    private Rigidbody2D rb;
    private Collider2D characterCollider;
    private SpriteRenderer spriteRenderer;

    private Vector3 originalScale;
    private Vector2 startCharacterPosition;

    private Vector2 targetPosition;
    private Vector2 pointerToCharacterOffset;

    private bool isPointerActive;
    private bool isPointerDragging;
    private bool isMovingToTarget;

    public bool hasReachedTarget = false;

    private void Awake()
    {
        originalScale = transform.localScale;

        rb = GetComponent<Rigidbody2D>();
        characterCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Rigidbody configuration
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // AudioSource
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // Hide popups
        if (greatJobPopup != null)
            greatJobPopup.SetActive(false);

        if (tryJobPopup != null)
            tryJobPopup.SetActive(false);

        if (levelUpPopup != null)
            levelUpPopup.SetActive(false);

        // Find Slider automatically
        if (slider == null)
            slider = FindFirstObjectByType<Slider>();

        // Default slider colors
        if (colorsSlider == null || colorsSlider.Length == 0)
        {
            colorsSlider = new Color[]
            {
                Color.red,
                new Color(1f, 0.5f, 0f),
                new Color(1f, 0.65f, 0f),
                Color.yellow,
                Color.green
            };
        }
    }

    private void Start()
    {
        DisableAnimator();

        startCharacterPosition = rb.position;

        if (startPostionCharacter != null)
        {
            startPostionCharacter.position = startCharacterPosition;
        }
        else
        {
            Debug.LogWarning(
                "Start position reference is not assigned.", this);
        }

        if (MazeTraverseManager.instance != null)
        {
            int currentLevel =
                MazeTraverseManager.instance.mazeLevelIndex;

            EnableLevelAnimator(currentLevel);
            UpdateSlider(currentLevel);
        }
    }

    // =========================================
    // LEVEL UP BACK BUTTON
    // =========================================

    public void OnLevelUpBackButtonClick()
    {
        SceneManager.LoadScene("MazeTraverse");
    }

    // =========================================
    // TOUCH AND MOUSE INPUT
    // =========================================

    private void Update()
    {
        if (hasReachedTarget)
            return;

        Pointer currentPointer = Pointer.current;

        if (currentPointer == null)
            return;

        // Finger or mouse pressed
        if (currentPointer.press.wasPressedThisFrame)
        {
            Vector2 screenPosition =
                currentPointer.position.ReadValue();

            if (!TryGetWorldPosition(
                screenPosition, out Vector2 worldPosition))
                return;

            isPointerActive = true;
            isPointerDragging = true;

            // If finger touched Pacman directly, keep offset; otherwise move straight to touch point
            if (characterCollider.OverlapPoint(worldPosition))
            {
                pointerToCharacterOffset =
                    rb.position - worldPosition;
            }
            else
            {
                pointerToCharacterOffset = Vector2.zero;
            }

            targetPosition = worldPosition + pointerToCharacterOffset;
            isMovingToTarget =
                (targetPosition - rb.position).sqrMagnitude >
                stopDistance * stopDistance;
        }

        // Finger or mouse released
        if (currentPointer.press.wasReleasedThisFrame)
        {
            bool wasDragging = isPointerDragging;

            isPointerActive = false;
            isPointerDragging = false;

            // Stop only if it was a drag
            if (wasDragging)
                isMovingToTarget = false;

            Debug.Log("Pacman Drag Released");
            return;
        }

        // Follow finger movement
        if (isPointerActive &&
            isPointerDragging &&
            currentPointer.press.isPressed)
        {
            Vector2 screenPosition =
                currentPointer.position.ReadValue();

            if (TryGetWorldPosition(
                screenPosition, out Vector2 worldPosition))
            {
                targetPosition =
                    worldPosition + pointerToCharacterOffset;

                isMovingToTarget = true;
            }
        }
    }

    // =========================================
    // SCREEN TO WORLD POSITION
    // =========================================

    private bool TryGetWorldPosition(
        Vector2 pointerPosition,
        out Vector2 worldPosition)
    {
        Camera mainCamera = Camera.main;

        if (mainCamera == null)
        {
            worldPosition = default;
            return false;
        }

        float cameraDepth =
            mainCamera.WorldToScreenPoint(transform.position).z;

        Vector3 screenPosition = new Vector3(
            pointerPosition.x,
            pointerPosition.y,
            cameraDepth
        );

        worldPosition =
            mainCamera.ScreenToWorldPoint(screenPosition);

        return true;
    }

    // =========================================
    // PHYSICS MOVEMENT
    // =========================================

    private void FixedUpdate()
    {
        if (hasReachedTarget)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (isPointerActive && isPointerDragging)
        {
            MoveCharacter(targetPosition);
            return;
        }

        if (isMovingToTarget)
        {
            MoveCharacter(targetPosition);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void MoveCharacter(Vector2 destination)
    {
        Vector2 direction = destination - rb.position;

        if (direction.sqrMagnitude <= stopDistance * stopDistance)
        {
            rb.linearVelocity = Vector2.zero;

            if (!isPointerDragging)
                isMovingToTarget = false;

            return;
        }

        // Fast, smooth velocity toward destination while keeping 2D wall collisions
        Vector2 targetVelocity = direction * (moveSpeed * 3f);
        rb.linearVelocity = Vector2.ClampMagnitude(targetVelocity, moveSpeed);
    }

    // =========================================
    // KEEP ORIGINAL SCALE
    // =========================================

    private void LateUpdate()
    {
        if (transform.localScale != originalScale)
        {
            transform.localScale = originalScale;
        }
    }

    // =========================================
    // COLLISION DETECTION
    // =========================================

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

    // =========================================
    // CHECK CORRECT TARGET
    // =========================================

    private void CheckTarget(Collider2D other)
    {
        if (hasReachedTarget)
            return;

        if (!other.CompareTag(targetTag))
            return;

        if (MazeTraverseManager.instance == null)
        {
            Debug.LogError("MazeTraverseManager is missing!");
            return;
        }

        int currentLevel =
            MazeTraverseManager.instance.mazeLevelIndex;

        bool correctTarget = false;

        switch (currentLevel)
        {
            case 0:

                if (!MazeTraverseManager.instance.isheadPhone &&
                    other.gameObject.name == "Headphones")
                {
                    MazeTraverseManager.instance.isheadPhone = true;
                    correctTarget = true;
                }

                break;

            case 1:

                if (!MazeTraverseManager.instance.isblackBall &&
                    other.gameObject.name == "blanket")
                {
                    MazeTraverseManager.instance.isblackBall = true;
                    correctTarget = true;
                }

                break;

            case 2:

                if (!MazeTraverseManager.instance.isbedsheet &&
                    other.gameObject.name == "ball")
                {
                    MazeTraverseManager.instance.isbedsheet = true;
                    correctTarget = true;
                }

                break;

            case 3:

                if (!MazeTraverseManager.instance.istravel &&
                    other.gameObject.name == "Summer")
                {
                    MazeTraverseManager.instance.istravel = true;
                    correctTarget = true;
                }

                break;
        }

        if (correctTarget)
        {
            // Stop movement
            hasReachedTarget = true;
            isMovingToTarget = false;
            isPointerActive = false;
            isPointerDragging = false;

            rb.linearVelocity = Vector2.zero;

            // Change character color
            if (spriteRenderer != null)
                spriteRenderer.color = Color.green;

            // Success message
            if (popupMessage != null)
                popupMessage.text = successMessage;

            // Show popup
            if (greatJobPopup != null)
                greatJobPopup.SetActive(true);

            // Activate target child
            if (other.transform.childCount > 0)
                other.transform.GetChild(0).gameObject.SetActive(true);

            // Disable target collider
            other.enabled = false;

            // Play audio
            PlaySuccessAudio();

            StartCoroutine(ReloadSceneAfterDelay());
        }
        else
        {
            // Wrong target
            if (tryJobPopup != null)
                tryJobPopup.SetActive(true);

            Debug.Log("Wrong Target!");

            if (SimpleAudioPlayerTraversePath.instance != null)
                SimpleAudioPlayerTraversePath.instance.PlaySound2();

            hasReachedTarget = false;
            isMovingToTarget = false;
            isPointerActive = false;
            isPointerDragging = false;

            rb.linearVelocity = Vector2.zero;

            if (spriteRenderer != null)
                spriteRenderer.color = Color.white;

            if (greatJobPopup != null)
                greatJobPopup.SetActive(false);
        }
    }

    // =========================================
    // SUCCESS AUDIO
    // =========================================

    public void PlaySuccessAudio()
    {
        if (MazeTraverseManager.instance == null)
            return;

        int level =
            MazeTraverseManager.instance.mazeLevelIndex;

        if (level <= 2)
        {
            if (audioSource != null && successSound != null)
                audioSource.PlayOneShot(successSound);
        }

        if (level == 3 &&
            SimpleAudioPlayerTraversePath.instance != null)
        {
            SimpleAudioPlayerTraversePath.instance.PlaySound1();
        }
    }

    // =========================================
    // RELOAD AFTER SUCCESS
    // =========================================

    private IEnumerator ReloadSceneAfterDelay()
    {
        yield return new WaitForSecondsRealtime(restartDelay);

        rb.linearVelocity = Vector2.zero;
        rb.position = startCharacterPosition;

        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;

        if (greatJobPopup != null)
            greatJobPopup.SetActive(false);

        if (tryJobPopup != null)
            tryJobPopup.SetActive(false);

        if (MazeTraverseManager.instance != null)
        {
            MazeTraverseManager.instance.mazeLevelIndex++;

            int currentLevel =
                MazeTraverseManager.instance.mazeLevelIndex;

            DisableAnimator();
            EnableLevelAnimator(currentLevel);

            UpdateSlider(currentLevel);
        }

        if (MazeTraverseManager.instance != null &&
            MazeTraverseManager.instance.mazeLevelIndex >= 4)
        {
            hasReachedTarget = true;

            if (levelUpPopup != null)
                levelUpPopup.SetActive(true);
        }
        else
        {
            hasReachedTarget = false;
        }
    }

    // =========================================
    // ENABLE NEXT LEVEL ANIMATOR
    // =========================================

    private void EnableLevelAnimator(int levelIndex)
    {
        if (targetObjectsArry == null)
            return;

        if (levelIndex < 0 ||
            levelIndex >= targetObjectsArry.Length)
            return;

        if (targetObjectsArry[levelIndex] == null)
            return;

        Transform parent =
            targetObjectsArry[levelIndex].transform.parent;

        if (parent == null)
            return;

        Animator anim = parent.GetComponent<Animator>();

        if (anim != null)
            anim.enabled = true;
    }

    // =========================================
    // DISABLE ALL ANIMATORS
    // =========================================

    public void DisableAnimator()
    {
        if (targetObjectsArry == null)
            return;

        for (int i = 0; i < targetObjectsArry.Length; i++)
        {
            if (targetObjectsArry[i] == null)
                continue;

            Transform parent =
                targetObjectsArry[i].transform.parent;

            if (parent == null)
                continue;

            Animator anim = parent.GetComponent<Animator>();

            if (anim != null)
                anim.enabled = false;
        }
    }

    // =========================================
    // UPDATE LEVEL SLIDER
    // =========================================

    private void UpdateSlider(int levelIndex)
    {
        if (slider == null)
            return;

        slider.value = levelIndex;

        if (slider.fillRect == null)
            return;

        Image fillImage =
            slider.fillRect.GetComponent<Image>();

        if (fillImage != null &&
            colorsSlider != null &&
            levelIndex >= 0 &&
            levelIndex < colorsSlider.Length)
        {
            fillImage.color = colorsSlider[levelIndex];
        }
    }
}
