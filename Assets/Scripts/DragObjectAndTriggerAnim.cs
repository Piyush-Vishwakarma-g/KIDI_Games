using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class DragObjectAndTriggerAnim : MonoBehaviour
{
    [Header("Beaker Sequence")]
    [Tooltip("BeakerIceCubeLiquid ya Beaker tag wala target object.")]
    public GameObject beakerIceCubeLiquid;

    [Tooltip("BeakerIceCubeLiquid ke andar cubeDropAnim (1).")]
    public GameObject cubeDropAnimation;
    public GameObject beakerLine;
    public GameObject cubeLine;
    [Tooltip("Beaker Iceliquid GameObject.")]
    public GameObject beakerIceLiquid;

    [Tooltip("Drag aur sequence ke liye disable hone wala cube.")]
    public GameObject cubeToHide;

    [Min(0f)]
    public float animationDuration = 2f;

    [Header("Collision")]
    public string beakerTag = "Beaker";
    public bool hideDraggedCubeOnCollision = true;
    public bool pauseWaypointScriptsWhileDragging = true;

    private Camera mainCamera;
    private float zDistanceToCamera;
    private Vector3 dragOffset;
    private Vector3 startingPosition;
    private Quaternion startingRotation;
    private bool isDragging;
    private bool hasTriggered;

    private readonly System.Collections.Generic.List<MonoBehaviour> pausedWaypointScripts =
        new System.Collections.Generic.List<MonoBehaviour>();

    private void OnEnable()
    {
        isDragging = false;
        hasTriggered = false;
        if (mainCamera == null)
            mainCamera = Camera.main;
        if (cubeToHide == null)
            cubeToHide = gameObject;

        ResolveSceneReferences();
    }

    private void Start()
    {
        mainCamera = Camera.main;
        if (cubeToHide == null)
            cubeToHide = gameObject;

        ResolveSceneReferences();
    }

    private void Update()
    {
        if (hasTriggered)
            return;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (!TryGetPointer(out Vector2 pointerPosition, out bool pointerDown,
                out bool pointerHeld, out bool pointerUp))
        {
            return;
        }

        if (pointerDown)
            TryStartDrag(pointerPosition);

        if (isDragging && pointerHeld)
        {
            transform.position = GetWorldPosition(pointerPosition) + dragOffset;
            TryTriggerByOverlap();
        }

        if (pointerUp && isDragging)
        {
            isDragging = false;
            ResumeWaypointScripts();

            if (!TryTriggerByOverlap())
            {
                transform.position = startingPosition;
                transform.rotation = startingRotation;
                ActivateTryObject();
            }
        }
    }

    private void TryStartDrag(Vector2 pointerPosition)
    {
        Ray ray = mainCamera.ScreenPointToRay(pointerPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit))
            return;

        if (hit.transform != transform && !hit.transform.IsChildOf(transform))
            return;

        startingPosition = transform.position;
        startingRotation = transform.rotation;
        zDistanceToCamera = mainCamera.WorldToScreenPoint(transform.position).z;
        dragOffset = transform.position - GetWorldPosition(pointerPosition);
        isDragging = true;
        if (cubeLine != null)
            cubeLine.SetActive(false);
        PauseWaypointScripts();
    }

    private Vector3 GetWorldPosition(Vector3 screenPosition)
    {
        screenPosition.z = zDistanceToCamera;
        return mainCamera.ScreenToWorldPoint(screenPosition);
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
        if (isDragging && IsBeakerObject(other.gameObject))
            TriggerBeakerSequence();
        else if (isDragging)
            HandleWrongCollision();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isDragging && IsBeakerObject(collision.gameObject))
            TriggerBeakerSequence();
        else if (isDragging)
            HandleWrongCollision();
    }

    private void HandleWrongCollision()
    {
        isDragging = false;
        transform.position = startingPosition;
        transform.rotation = startingRotation;
        ResumeWaypointScripts();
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
        if (beakerIceCubeLiquid == null)
            return false;

        Collider[] draggedColliders = (cubeToHide != null ? cubeToHide : gameObject)
            .GetComponentsInChildren<Collider>();
        Collider[] beakerColliders = beakerIceCubeLiquid.GetComponentsInChildren<Collider>(true);

        foreach (Collider draggedCollider in draggedColliders)
        {
            if (!draggedCollider.enabled)
                continue;

            foreach (Collider beakerCollider in beakerColliders)
            {
                if (beakerCollider != null &&
                    beakerCollider.enabled &&
                    beakerCollider.gameObject.activeInHierarchy &&
                    draggedCollider.bounds.Intersects(beakerCollider.bounds))
                {
                    TriggerBeakerSequence();
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsBeakerObject(GameObject hitObject)
    {
        ResolveSceneReferences();

        if (beakerIceCubeLiquid != null &&
            (hitObject == beakerIceCubeLiquid ||
             hitObject.transform.IsChildOf(beakerIceCubeLiquid.transform)))
            return true;

        Transform current = hitObject.transform;
        while (current != null)
        {
            if (!string.IsNullOrEmpty(beakerTag) && current.CompareTag(beakerTag))
                return true;
            current = current.parent;
        }

        return false;
    }

    private void TriggerBeakerSequence()
    {
        if (hasTriggered)
            return;

        hasTriggered = true;
        isDragging = false;
        
        Debug.Log("[DragObjectAndTriggerAnim] TriggerBeakerSequence called. Updating speakChangeButtonText immediately.");
        Lab4Manager.instance.speakChangeButtonText.text = "Put beaker liquid in erlemeyer flask";
             Debug.Log("[0000DragObjectAndTriggerAnim] "+Lab4Manager.instance.speakChangeButtonText.text+" updated successfully.");
            beakerLine.SetActive(true); 
            Lab4Manager.instance.DragBreakerandTigger.enabled = true;
        if (Lab4Manager.instance != null)
        {
            // if (Lab4Manager.instance.speakChangeButtonText != null)
            // {
            //     Lab4Manager.instance.speakChangeButtonText.text = "Put beaker liquid in erlemeyer flask";
            //     Debug.Log("[DragObjectAndTriggerAnim] Successfully updated speakChangeButtonText in TriggerBeakerSequence.");
            // }
            // else
            // {
            //     Debug.LogWarning("[DragObjectAndTriggerAnim] Lab4Manager.instance.speakChangeButtonText is null!");
            // }
        }
        else
        {
            Debug.LogWarning("[DragObjectAndTriggerAnim] Lab4Manager.instance is null!");
        }

        ResumeWaypointScripts();
        SequenceRunner.Run(PlayBeakerSequence());
    }

    private IEnumerator PlayBeakerSequence()
    {
        ResolveSceneReferences();

        if (beakerIceLiquid != null)
        {
            beakerIceLiquid.SetActive(true);
            
            Debug.Log("[DragObjectAndTriggerAnim] beakerIceLiquid activated.");
        }
        else
        {
            Debug.LogWarning("[DragObjectAndTriggerAnim] beakerIceLiquid reference is null when trying to activate!");
        }

        if (cubeDropAnimation != null)
            cubeDropAnimation.SetActive(true);

        if (hideDraggedCubeOnCollision)
        {
            GameObject cube = cubeToHide != null ? cubeToHide : gameObject;
            if (cube != null)
                cube.SetActive(false);
        }

        yield return new WaitForSeconds(animationDuration);

        if (cubeDropAnimation != null)
            cubeDropAnimation.SetActive(false);
    }

    private void ResolveSceneReferences()
    {
        if (beakerIceCubeLiquid == null)
            beakerIceCubeLiquid = FindObjectIncludingInactive("BeakerIceCubeLiquid");

        if (beakerIceCubeLiquid == null)
        {
            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.hideFlags == HideFlags.None &&
                    candidate.CompareTag(beakerTag))
                {
                    beakerIceCubeLiquid = candidate;
                    break;
                }
            }
        }

        if (cubeDropAnimation == null)
        {
            if (beakerIceCubeLiquid != null)
                cubeDropAnimation = FindChildIncludingInactive(
                    beakerIceCubeLiquid.transform, "cubeDropAnim (1)");

            if (cubeDropAnimation == null)
                cubeDropAnimation = FindObjectIncludingInactive("cubeDropAnim (1)");
        }

        if (beakerIceLiquid == null)
            beakerIceLiquid = FindObjectIncludingInactive("Beaker Iceliquid");

        if (cubeToHide == null)
            cubeToHide = gameObject;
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

    private static GameObject FindChildIncludingInactive(Transform root, string objectName)
    {
        foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
        {
            if (candidate.name == objectName)
                return candidate.gameObject;
        }

        return null;
    }

    private void PauseWaypointScripts()
    {
        if (!pauseWaypointScriptsWhileDragging)
            return;

        pausedWaypointScripts.Clear();
        foreach (MonoBehaviour behaviour in GetComponents<MonoBehaviour>())
        {
            if (behaviour != this &&
                behaviour.enabled &&
                behaviour.GetType().Name.IndexOf("Waypoint",
                    System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                behaviour.enabled = false;
                pausedWaypointScripts.Add(behaviour);
            }
        }
    }

    private void ResumeWaypointScripts()
    {
        foreach (MonoBehaviour behaviour in pausedWaypointScripts)
        {
            if (behaviour != null)
                behaviour.enabled = true;
        }

        pausedWaypointScripts.Clear();
    }

    private sealed class SequenceRunner : MonoBehaviour
    {
        private static SequenceRunner instance;

        public static void Run(IEnumerator coroutine)
        {
            if (instance == null)
            {
                GameObject runnerObject = new GameObject("DragSequenceRunner");
                instance = runnerObject.AddComponent<SequenceRunner>();
            }

            instance.StartCoroutine(coroutine);
        }
    }
}
