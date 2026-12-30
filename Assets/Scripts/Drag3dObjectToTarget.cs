using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditorInternal;
#endif

public class Drag3dObjectToTarget : MonoBehaviour
{
    [Header("Collision Sequence")]
    [Tooltip("Target ka tag (jaise soda, beaker, elementry).")]
    public string targetTag = "elementry";

    [Tooltip("Collision par on hone wala animation GameObject.")]
    public GameObject animationObject;

    [Tooltip("Jis object se collide ho uska liquid GameObject jo show karna hai.")]
    public GameObject targetLiquid;

    [Tooltip("Optional: Is object ka liquid GameObject jise off karna hai.")]
    public GameObject sourceLiquid;

    [Tooltip("Optional: Source line indicator.")]
    public GameObject sourceLine;

    [Tooltip("Optional: Target line indicator.")]
    public GameObject targetLine;

    [Min(0f)]
    public float animationDuration = 2f;

    [Min(0f)]
    public float collideRotateDuration = 0.2f;

    [Header("Drag")]
    public Camera dragCamera;

    private float zDistanceToCamera;
    private Vector3 dragOffset;
    private Vector3 startingPosition;
    private Quaternion startingRotation;
    private bool isDragging;
    private bool hasTriggered;

    private void OnEnable()
    {
        isDragging = false;
        hasTriggered = false;
        if (dragCamera == null)
            dragCamera = Camera.main;

        SyncValcanoEffect();
    }

    private void Start()
    {
        if (dragCamera == null)
            dragCamera = Camera.main;

        SyncValcanoEffect();
    }

    private void Update()
    {
        SyncValcanoEffect();

        if (dragCamera == null)
            dragCamera = Camera.main;

        if (!TryGetPointer(
                out Vector2 pointerPosition,
                out bool pointerDown,
                out bool pointerHeld,
                out bool pointerUp))
        {
            return;
        }

        if (pointerDown && !isDragging && !hasTriggered)
            TryStartDrag(pointerPosition);

        if (isDragging && pointerHeld)
        {
            transform.position = GetWorldPosition(pointerPosition) + dragOffset;

            if (TryTriggerByOverlap())
                FinishDrag(true);
        }

        if (pointerUp && isDragging)
            FinishDrag(TryTriggerByOverlap());
    }

    private void TryStartDrag(Vector2 pointerPosition)
    {
        if (dragCamera == null)
            return;

        Ray ray = dragCamera.ScreenPointToRay(pointerPosition);
        RaycastHit[] hits = Physics.RaycastAll(ray);
        bool hitSelf = false;
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                hitSelf = true;
                break;
            }
        }

        if (!hitSelf)
            return;

        startingPosition = transform.position;
        startingRotation = transform.rotation;
        zDistanceToCamera = dragCamera.WorldToScreenPoint(transform.position).z;
        dragOffset = transform.position - GetWorldPosition(pointerPosition);
        isDragging = true;

        if (sourceLine != null)
            sourceLine.SetActive(false);
    }

    private Vector3 GetWorldPosition(Vector3 screenPosition)
    {
        screenPosition.z = zDistanceToCamera;
        return dragCamera.ScreenToWorldPoint(screenPosition);
    }

    private bool TryGetPointer(
        out Vector2 position,
        out bool down,
        out bool held,
        out bool up)
    {
        position = default;
        down = false;
        held = false;
        up = false;

        if (Mouse.current != null &&
            (Mouse.current.leftButton.wasPressedThisFrame ||
             Mouse.current.leftButton.isPressed ||
             Mouse.current.leftButton.wasReleasedThisFrame))
        {
            position = Mouse.current.position.ReadValue();
            down = Mouse.current.leftButton.wasPressedThisFrame;
            held = Mouse.current.leftButton.isPressed;
            up = Mouse.current.leftButton.wasReleasedThisFrame;
            return true;
        }

        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            var phase = touch.phase.ReadValue();

            if (phase == UnityEngine.InputSystem.TouchPhase.Began ||
                phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                phase == UnityEngine.InputSystem.TouchPhase.Stationary ||
                phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                phase == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                position = touch.position.ReadValue();
                down = phase == UnityEngine.InputSystem.TouchPhase.Began;
                held = phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                       phase == UnityEngine.InputSystem.TouchPhase.Stationary;
                up = phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                     phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                return true;
            }
        }

        return false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isDragging)
            return;

        if (HasTargetTag(other.transform))
            FinishDrag(true);
        else
            ActivateTryObject();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isDragging)
            return;

        if (HasTargetTag(collision.transform))
            FinishDrag(true);
        else
            ActivateTryObject();
    }

    private static void ActivateTryObject()
    {
        if (Lab4Manager.instance != null && Lab4Manager.instance.tryObj != null)
            Lab4Manager.instance.tryObj.SetActive(true);
    }

    private void FinishMissDrag()
    {
        isDragging = false;
        transform.position = startingPosition;
        transform.rotation = startingRotation;
    }

    private bool TryTriggerByOverlap()
    {
        Collider[] draggedColliders = GetComponentsInChildren<Collider>();
        foreach (Collider draggedCollider in draggedColliders)
        {
            if (!draggedCollider.enabled)
                continue;

            foreach (GameObject target in FindActiveAndInactiveObjectsWithTag(targetTag))
            {
                Collider[] targetColliders = target.GetComponentsInChildren<Collider>(true);
                foreach (Collider targetCollider in targetColliders)
                {
                    if (targetCollider != null &&
                        targetCollider.enabled &&
                        targetCollider.gameObject.activeInHierarchy &&
                        draggedCollider.bounds.Intersects(targetCollider.bounds))
                        return true;
                }
            }
        }

        return false;
    }

    private bool HasTargetTag(Transform target)
    {
        while (target != null)
        {
            if (MatchesTargetTag(target.gameObject))
                return true;

            target = target.parent;
        }

        return false;
    }

    private bool MatchesTargetTag(GameObject candidate)
    {
        if (string.IsNullOrEmpty(targetTag))
            return false;

        if (IsDefinedTag(targetTag) && candidate.CompareTag(targetTag))
            return true;

        if ((targetTag == "erlementry" || targetTag == "elementry") &&
            IsDefinedTag("elementry") &&
            candidate.CompareTag("elementry"))
            return true;

        return false;
    }

    private static bool IsDefinedTag(string tag)
    {
        if (string.IsNullOrEmpty(tag))
            return false;

#if UNITY_EDITOR
        return System.Array.IndexOf(InternalEditorUtility.tags, tag) >= 0;
#else
        try
        {
            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.hideFlags == HideFlags.None)
                {
                    try
                    {
                        if (candidate.CompareTag(tag))
                            return true;
                    }
                    catch
                    {
                        return false;
                    }
                }
            }

            return tag == "Untagged";
        }
        catch
        {
            return false;
        }
#endif
    }

    private void FinishDrag(bool collidedWithTarget)
    {
        if (!isDragging)
            return;

        isDragging = false;

        if (!collidedWithTarget)
        {
            FinishMissDrag();
            return;
        }

        hasTriggered = true;
        StartCoroutine(PlayCollisionSequence());
    }

    private IEnumerator PlayCollisionSequence()
    {
        Quaternion startRot = Quaternion.Euler(0f, 0f, 0f);
        Camera cam = dragCamera != null ? dragCamera : Camera.main;
        bool isLeftSide = cam == null || cam.WorldToScreenPoint(startingPosition).x < Screen.width * 0.5f;
        Quaternion endRot = isLeftSide ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.Euler(0f, 0f, 90f);
        transform.rotation = startRot;

        if (collideRotateDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < collideRotateDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / collideRotateDuration);
                transform.rotation = Quaternion.Lerp(startRot, endRot, t);
                yield return null;
            }
        }

        transform.rotation = endRot;

        transform.position = startingPosition;
        transform.rotation = startingRotation;

        if (sourceLiquid != null)
            sourceLiquid.SetActive(false);

        SyncValcanoEffect();

        if (sourceLine != null)
            sourceLine.SetActive(false);

        if (targetLine != null)
            targetLine.SetActive(true);

        if (targetLiquid != null)
            targetLiquid.SetActive(true);

        if (animationObject != null)
        {
            animationObject.SetActive(true);
            yield return new WaitForSeconds(animationDuration);
            animationObject.SetActive(false);
        }

        hasTriggered = false;
    }

    private static System.Collections.Generic.List<GameObject>
        FindActiveAndInactiveObjectsWithTag(string tag)
    {
        var results = new System.Collections.Generic.List<GameObject>();
        if (string.IsNullOrEmpty(tag))
            return results;

        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.hideFlags != HideFlags.None)
                continue;

            bool matches = IsDefinedTag(tag) && candidate.CompareTag(tag);
            if (!matches &&
                (tag == "erlementry" || targetTagAlias(tag)) &&
                IsDefinedTag("elementry") &&
                candidate.CompareTag("elementry"))
                matches = true;

            if (matches)
                results.Add(candidate);
        }

        return results;
    }

    private void SyncValcanoEffect()
    {
        if (Lab4Manager.instance == null || Lab4Manager.instance.valcanoEffect == null)
            return;

        Drag3dObjectToTarget[] allDraggers = FindObjectsByType<Drag3dObjectToTarget>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        bool hasAnyLiquid = false;
        bool allLiquidsInactive = true;

        foreach (Drag3dObjectToTarget dragger in allDraggers)
        {
            if (dragger == null || dragger.sourceLiquid == null)
                continue;

            hasAnyLiquid = true;
            if (dragger.sourceLiquid.activeSelf)
            {
                allLiquidsInactive = false;
                break;
            }
        }

        if (!hasAnyLiquid)
            return;

        bool shouldBeActive = allLiquidsInactive;
        if (Lab4Manager.instance.valcanoEffect.activeSelf != shouldBeActive)
        {
            Lab4Manager.instance.valcanoEffect.SetActive(shouldBeActive);

            if (shouldBeActive &&
                !greatObjScheduled &&
                SceneManager.GetActiveScene().name == "Lab3")
            {
                greatObjScheduled = true;
                StartCoroutine(ActivateGreatObjAfterDelay(5f));
            }
            else if (!shouldBeActive)
            {
                greatObjScheduled = false;
            }
        }

        if (Lab4Manager.instance.valcanoManagerObject != null)
        {
            ValcanoManager valcanoManager = Lab4Manager.instance.valcanoManagerObject.GetComponent<ValcanoManager>();
            if (valcanoManager != null)
            {
                valcanoManager.scrollSpeed = shouldBeActive ? new Vector2(0f, -0.01f) : Vector2.zero;
            }
        }
    }

    private static bool greatObjScheduled;

    private IEnumerator ActivateGreatObjAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (Lab4Manager.instance != null && Lab4Manager.instance.greatObj != null)
            Lab4Manager.instance.greatObj.SetActive(true);
    }

    private static bool targetTagAlias(string tag)
    {
        return tag == "elementry";
    }
}
