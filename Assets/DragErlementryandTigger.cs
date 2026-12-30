using UnityEngine;
using UnityEngine.InputSystem;

public class DragErlementryandTigger : MonoBehaviour
{
    [Header("Collision")]
    public string targetTag = "hot";

    [Header("Sequence Objects")]
    public GameObject erlementryLiquid;
    public GameObject beakerLiquid;
    public GameObject erlenmeyerLine;

    public GameObject hotplateElementryFlask;

    [Header("Drag")]
    public Camera dragCamera;

    private Vector3 startingPosition;
    private Quaternion startingRotation;
    private Vector3 dragOffset;
    private float zDistanceToCamera;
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
        if (hasTriggered)
            return;

        if (dragCamera == null)
            dragCamera = Camera.main;

        if (!TryGetPointer(out Vector2 position, out bool down, out bool held, out bool up))
            return;

        if (down)
            TryStartDrag(position);

        if (isDragging && held)
            transform.position = GetWorldPosition(position) + dragOffset;

        if (isDragging && TryTriggerByOverlap())
        {
            TriggerSequence();
            return;
        }

        if (up && isDragging)
        {
            isDragging = false;
            transform.position = startingPosition;
            transform.rotation = startingRotation;
        }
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
        if (erlenmeyerLine != null)
            erlenmeyerLine.SetActive(false);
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
            TriggerSequence();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isDragging && HasTargetTag(collision.transform))
            TriggerSequence();
    }

    private bool TryTriggerByOverlap()
    {
        ResolveSceneReferences();

        Collider[] draggedColliders = GetComponentsInChildren<Collider>();
        foreach (Collider draggedCollider in draggedColliders)
        {
            if (!draggedCollider.enabled)
                continue;

            foreach (GameObject target in FindObjectsWithTag(targetTag))
            {
                foreach (Collider targetCollider in target.GetComponentsInChildren<Collider>(true))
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
            if (ObjectHasTag(target.gameObject, targetTag))
                return true;

            target = target.parent;
        }

        return false;
    }

    private void TriggerSequence()
    {
        if (hasTriggered)
            return;

        isDragging = false;
        transform.position = startingPosition;
        transform.rotation = startingRotation;
        hasTriggered = true;

        gameObject.SetActive(false);

        foreach (GameObject hotObject in FindObjectsWithTag(targetTag))
        {
            if (hotObject != null)
                hotObject.SetActive(false);
        }

        if (erlementryLiquid != null)
            erlementryLiquid.SetActive(true);
        if (beakerLiquid != null)
            beakerLiquid.SetActive(false);
        if (hotplateElementryFlask != null)
        {
            hotplateElementryFlask.SetActive(true);
            erlenmeyerLine.SetActive(false);
            Lab4Manager.instance.speakChangeButtonText.text = "";
            Lab4Manager.instance.speakChangeButtonText.text = "Press button on hotplate and see effect";
        } 
    }

    private void ResolveSceneReferences()
    {
        if (erlementryLiquid == null)
        {
            erlementryLiquid = FindObjectIncludingInactive("Erlenmeyer_flask with water");
            if (erlementryLiquid == null)
                erlementryLiquid = FindObjectIncludingInactive("Erlenmeyer_flask with water (1)");
        }

        if (beakerLiquid == null)
            beakerLiquid = FindObjectIncludingInactive("Beaker liquid");

        if (hotplateElementryFlask == null)
            hotplateElementryFlask = FindObjectIncludingInactive("Erlenmeyer_flask with water (1)");

        if (Lab4Manager.instance != null)
        {
            if (erlementryLiquid == null)
                erlementryLiquid = Lab4Manager.instance.flaskLiquid;
            if (hotplateElementryFlask == null)
                hotplateElementryFlask = Lab4Manager.instance.hotplateElementryFlask;
        }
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

    private static bool ObjectHasTag(GameObject candidate, string tag)
    {
        if (string.IsNullOrEmpty(tag))
            return false;

        try
        {
            return candidate.CompareTag(tag);
        }
        catch (UnityException)
        {
            return false;
        }
    }

    private static System.Collections.Generic.List<GameObject>
        FindObjectsWithTag(string tag)
    {
        var results = new System.Collections.Generic.List<GameObject>();
        if (string.IsNullOrEmpty(tag))
            return results;

        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.hideFlags == HideFlags.None && ObjectHasTag(candidate, tag))
                results.Add(candidate);
        }

        return results;
    }
}
