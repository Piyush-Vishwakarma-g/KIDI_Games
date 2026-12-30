using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditorInternal;
#endif

public class DragBreakerandTigger : MonoBehaviour
{
    [Header("Collision Sequence")]
    [Tooltip("Erlenmeyer target ka tag.")]
    public string targetTag = "erlementry";

    [Tooltip("Erlenmeyer ke pass/on hone wala cubeDropAnim (2).")]
    public GameObject cubeDropAnimation;

    [Tooltip("Erlenmeyer liquid GameObject.")]
    public GameObject erlementryLiquid;
    public GameObject erlenmeyerLine;
    public GameObject beakerLine;

    [Tooltip("Beaker liquid GameObject jise off karna hai.")]
    public GameObject beakerLiquid;

    [Min(0f)]
    public float animationDuration = 2f;

    [Min(0f)]
    public float collideRotateDuration = 0.3f;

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

        ResolveSceneReferences();
    }

    private void Start()
    {
        if (dragCamera == null)
            dragCamera = Camera.main;

        ResolveSceneReferences();
    }

    private void Update()
    {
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
        if (beakerLine != null)
            beakerLine.SetActive(false);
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
        if (isDragging && HasTargetTag(other.transform))
            FinishDrag(true);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isDragging && HasTargetTag(collision.transform))
            FinishDrag(true);
    }

    private void FinishWrongDrag()
    {
        if (!isDragging)
            return;

        isDragging = false;
        transform.position = startingPosition;
        transform.rotation = startingRotation;
        ActivateTryObject();
    }

    private void FinishMissDrag()
    {
        isDragging = false;
        transform.position = startingPosition;
        transform.rotation = startingRotation;
        ActivateTryObject();
    }

    private static void ActivateTryObject()
    {
        if (Lab4Manager.instance != null && Lab4Manager.instance.tryObj != null)
            Lab4Manager.instance.tryObj.SetActive(true);
    }

    private bool TryTriggerByOverlap()
    {
        ResolveSceneReferences();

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
        ResolveSceneReferences();

        Quaternion startRot = Quaternion.Euler(0f, 0f, 0f);
        Quaternion endRot = Quaternion.Euler(0f, 0f, -90f);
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

        if (beakerLiquid != null)
        {
            beakerLiquid.SetActive(false);
            erlenmeyerLine.SetActive(true);
            beakerLine.SetActive(false);
        } 

        if (erlementryLiquid != null)
            {
                erlementryLiquid.SetActive(true);
                 Lab4Manager.instance.speakChangeButtonText.text = "";
                 Lab4Manager.instance.speakChangeButtonText.text = "Put erlemeyer flask on hotplate";
            }
        if (cubeDropAnimation != null)
        {
            cubeDropAnimation.SetActive(true);
            Lab4Manager.instance.DragErlementryandTigger.enabled = true;
            yield return new WaitForSeconds(animationDuration);
            cubeDropAnimation.SetActive(false);
        }

        hasTriggered = false;
    }

    private void ResolveSceneReferences()
    {
        if (cubeDropAnimation == null)
            cubeDropAnimation = FindObjectIncludingInactive(
                "cubeDropAnim (2)");

        if (erlementryLiquid == null)
        {
            erlementryLiquid = FindObjectIncludingInactive("erlementryLiquid");
            if (erlementryLiquid == null)
                erlementryLiquid = FindObjectIncludingInactive("Erlenmeyer_flask with water (1)");
            if (erlementryLiquid == null)
                erlementryLiquid = FindObjectIncludingInactive("Erlenmeyer_flask with water");
        }

        if (beakerLiquid == null)
            beakerLiquid = FindObjectIncludingInactive("Beaker liquid");
    }

    private static GameObject FindObjectIncludingInactive(string objectName)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.hideFlags == HideFlags.None && candidate.name == objectName)
                return candidate;
        }

        return null;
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
                (tag == "erlementry" || tag == "elementry") &&
                IsDefinedTag("elementry") &&
                candidate.CompareTag("elementry"))
                matches = true;

            if (matches)
                results.Add(candidate);
        }

        return results;
    }
}
