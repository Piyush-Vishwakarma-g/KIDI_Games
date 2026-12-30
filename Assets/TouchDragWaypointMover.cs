using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ControlRig;

public class TouchDragWaypointMover : MonoBehaviour
{
    [Header("Waypoint Path")]
    [SerializeField]
    private Waypoints waypoints;

    [Header("Drag Camera")]
    [SerializeField]
    private Camera dragCamera;

    [Header("Movement Settings")]
    [SerializeField]
    private float rotationSpeed = 8f;

    [SerializeField]
    private float autoMoveSpeed = 2f;

    [SerializeField]
    private float sodaAnimationDuration = 1f;

    [SerializeField]
    private float lastWaypointRotationDuration = 1f;

    public GameObject sodaAnim;

    [Header("Debug")]
    [SerializeField]
    private bool showDebugLogs = true;

    [Header("Right Hand Rig")]
    [SerializeField]
    private Rig_References rigReferences;

    [SerializeField]
    private Vector3 rightHandLocalOffset;

    private Transform currentWaypoint;
    private Transform originalWaypoint;
    private Vector3 originalPosition;
    private Quaternion originalLocalRotation;
    private bool isDragging;
    private bool isAutoMoving;
    private Plane dragPlane;

    private void Awake()
    {
        EnsureDraggableCollider();
    }

    private void Start()
    {
        originalPosition = transform.position;
        originalLocalRotation = transform.localRotation;
        EnsureDraggableCollider();

        if (dragCamera == null)
        {
            dragCamera = Camera.main;

            if (showDebugLogs && dragCamera != null)
            {
                Debug.Log("Drag Camera automatically set: " + dragCamera);
            }
        }

        if (dragCamera == null)
        {
            Debug.LogError("No drag camera is assigned and no MainCamera was found.", this);
            enabled = false;
            return;
        }

        if (waypoints == null)
        {
            Debug.LogError("WAYPOINTS ASSIGN NAHI HAI! Inspector mein Waypoints field mein Waypoints GameObject drag karo.");
            enabled = false;
            return;
        }

        if (waypoints.transform.childCount < 2)
        {
            Debug.LogError("WAYPOINTS KE ANDAR KAM SE KAM 2 CHILD WAYPOINTS CHAHIYE!");
            enabled = false;
            return;
        }

        if (sodaAnim != null)
        {
            sodaAnim.SetActive(false);
        }

        currentWaypoint = waypoints.GetNextWaypoint(currentWaypoint);
        originalWaypoint = currentWaypoint;

        if (showDebugLogs)
        {
            Debug.Log("Starting waypoint: " + currentWaypoint.name);
        }
    }

    private void Update()
    {
        if (!TryGetPointerInput(
                out Vector2 pointerPosition,
                out bool pressedThisFrame,
                out bool isPressed,
                out bool releasedThisFrame))
        {
            return;
        }

        if (pressedThisFrame)
        {
            if (showDebugLogs)
            {
                Debug.Log("Pointer pressed: " + pointerPosition);
            }

            TryStartDrag(pointerPosition);
        }
        else if (isPressed && isDragging && !isAutoMoving)
        {
            DragAlongPath(pointerPosition);
        }
        else if (releasedThisFrame && isDragging && !isAutoMoving)
        {
            transform.position = originalPosition;
            transform.localRotation = originalLocalRotation;
            currentWaypoint = originalWaypoint;
            isDragging = false;
            if (rigReferences != null)
            {
                rigReferences.EndRightHandFollow();
            }

            if (showDebugLogs)
            {
                Debug.Log("Pointer released. Object returned to its original position.");
            }
        }
    }

    private bool TryGetPointerInput(
        out Vector2 pointerPosition,
        out bool pressedThisFrame,
        out bool isPressed,
        out bool releasedThisFrame)
    {
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            if (touch.press.isPressed ||
                touch.press.wasPressedThisFrame ||
                touch.press.wasReleasedThisFrame)
            {
                pointerPosition = touch.position.ReadValue();
                pressedThisFrame = touch.press.wasPressedThisFrame;
                isPressed = touch.press.isPressed;
                releasedThisFrame = touch.press.wasReleasedThisFrame;
                return true;
            }
        }

        if (Mouse.current != null)
        {
            pointerPosition = Mouse.current.position.ReadValue();
            pressedThisFrame = Mouse.current.leftButton.wasPressedThisFrame;
            isPressed = Mouse.current.leftButton.isPressed;
            releasedThisFrame = Mouse.current.leftButton.wasReleasedThisFrame;
            return true;
        }

        pointerPosition = default;
        pressedThisFrame = false;
        isPressed = false;
        releasedThisFrame = false;
        return false;
    }

    private void TryStartDrag(Vector2 touchPosition)
    {
        Ray ray = dragCamera.ScreenPointToRay(touchPosition);

        EnsureDraggableCollider();
        RaycastHit[] hits = Physics.RaycastAll(ray);
        RaycastHit? draggableHit = null;

        if (showDebugLogs)
        {
            Debug.Log("Raycast hits: " + hits.Length);

            foreach (RaycastHit hit in hits)
            {
                Debug.Log("Hit object: " + hit.transform.name);
            }
        }

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                draggableHit = hit;
                break;
            }
        }

        if (draggableHit.HasValue)
        {
            if (!isAutoMoving)
            {
                StartCoroutine(AutoMoveToLastWaypointAndReturn());
            }

            if (showDebugLogs)
            {
                Debug.Log("AUTO WAYPOINT MOVEMENT START HO GAYA: " + gameObject.name);
            }
        }
        else if (showDebugLogs && hits.Length > 0)
        {
            Debug.LogWarning("Pointer hit another object: " + hits[0].transform.name);
        }
        else if (showDebugLogs)
        {
            Debug.LogWarning("Raycast did not hit an object. Check the collider or camera.");
        }
    }

    private void EnsureDraggableCollider()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);

        if (colliders.Length > 0)
        {
            foreach (Collider collider in colliders)
            {
                if (collider != null)
                {
                    collider.enabled = true;
                }
            }

            return;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            gameObject.AddComponent<BoxCollider>();
            return;
        }

        Bounds worldBounds = new Bounds(renderers[0].bounds.center, renderers[0].bounds.size);
        for (int i = 1; i < renderers.Length; i++)
        {
            worldBounds.Encapsulate(renderers[i].bounds);
        }

        BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
        boxCollider.center = transform.InverseTransformPoint(worldBounds.center);

        Vector3 localSize = transform.InverseTransformVector(worldBounds.size);
        boxCollider.size = new Vector3(
            Mathf.Abs(localSize.x),
            Mathf.Abs(localSize.y),
            Mathf.Abs(localSize.z)
        );
    }

    private Rig_References ResolveRigReferences(Collider draggableCollider)
    {
        //if (rigReferences != null)
        //{
          //  return rigReferences;
        //}

        //GameObject modelObject = ChemistryLab1Manager.instance != null
          //  ? ChemistryLab1Manager.instance.IntractableModelObject
            //: null;
        //f (modelObject != null)
        //{
          //  rigReferences = modelObject.GetComponentInChildren<Rig_References>(true);
            //if (rigReferences != null)
            //{
              //  return rigReferences;
            //}
        //}

        Rig_References[] candidates =
            FindObjectsByType<Rig_References>(FindObjectsSortMode.None);
        float closestDistanceSquared = float.PositiveInfinity;

        foreach (Rig_References candidate in candidates)
        {
            if (candidate.RightHandRig == null ||
                candidate.RightHandRig.data.tip == null ||
                candidate.RightHandRig.data.target == null)
            {
                continue;
            }

            Vector3 closestPoint =
                draggableCollider.ClosestPoint(candidate.RightHandRig.data.tip.position);
            float distanceSquared =
                (candidate.RightHandRig.data.tip.position - closestPoint).sqrMagnitude;
            if (distanceSquared < closestDistanceSquared)
            {
                closestDistanceSquared = distanceSquared;
                rigReferences = candidate;
            }
        }

        return rigReferences;
    }

    private IEnumerator AutoMoveToLastWaypointAndReturn()
    {
        isAutoMoving = true;
        isDragging = false;

        if (rigReferences != null)
        {
            rigReferences.EndRightHandFollow();
        }

        int waypointCount = waypoints.transform.childCount;
        Transform firstWaypoint = waypoints.transform.GetChild(0);
        Transform lastWaypoint = waypoints.transform.GetChild(waypointCount - 1);

        yield return StartCoroutine(MoveSmoothly(firstWaypoint.position));

        for (int i = 1; i < waypointCount; i++)
        {
            yield return StartCoroutine(MoveSmoothly(waypoints.transform.GetChild(i).position));
        }

        currentWaypoint = lastWaypoint;
        if (sodaAnim != null)
        {
            sodaAnim.SetActive(true);
        }
        yield return StartCoroutine(RotateSmoothly(
            Quaternion.Euler(0f, 0f, -90f)));
        yield return StartCoroutine(PlaySodaAnimationOnce());

        if (ChemistryLab1Manager.instance != null)
        {
            ChemistryLab1Manager.instance.modelUI3.SetActive(true);
            ChemistryLab1Manager.instance.modelUI2.SetActive(false);
            if (ChemistryLab1Manager.instance.vinegar != null)
            {
                TouchDragVinegarWaypointMover vinegarMover =
                    ChemistryLab1Manager.instance.vinegar.GetComponent<TouchDragVinegarWaypointMover>();
                if (vinegarMover != null)
                {
                    vinegarMover.enabled = true;
                }
            }
        }

        for (int i = waypointCount - 2; i >= 0; i--)
        {
            yield return StartCoroutine(MoveSmoothly(waypoints.transform.GetChild(i).position));
        }

        yield return StartCoroutine(MoveSmoothly(originalPosition));

        transform.position = originalPosition;
        transform.localRotation = originalLocalRotation;

        Transform sodaChild = FindChildByName("soda");
        if (sodaChild != null)
        {
            sodaChild.gameObject.SetActive(false);
        }
        if (sodaAnim != null)
        {
            sodaAnim.SetActive(false);
        }

        currentWaypoint = originalWaypoint;
        isAutoMoving = false;
    }

    private IEnumerator MoveSmoothly(Vector3 destination)
    {
        Vector3 start = transform.position;
        float distance = Vector3.Distance(start, destination);
        float duration = autoMoveSpeed > 0f ? distance / autoMoveSpeed : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            transform.position = Vector3.Lerp(start, destination, Mathf.SmoothStep(0f, 1f, t));

            Vector3 direction = destination - start;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }

            yield return null;
        }

        transform.position = destination;
    }

    private IEnumerator RotateSmoothly(Quaternion targetLocalRotation)
    {
        Quaternion startRotation = transform.localRotation;
        float elapsed = 0f;
        float duration = lastWaypointRotationDuration;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = duration > 0f
                ? Mathf.Clamp01(elapsed / duration)
                : 1f;
            transform.localRotation = Quaternion.Slerp(
                startRotation,
                targetLocalRotation,
                Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        transform.localRotation = targetLocalRotation;
    }

    private IEnumerator PlaySodaAnimationOnce()
    {
        if (sodaAnim == null)
        {
            yield break;
        }

        sodaAnim.SetActive(true);
        Animator animator = sodaAnim.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            yield return new WaitForSeconds(sodaAnimationDuration);
            sodaAnim.SetActive(false);
            yield break;
        }

        animator.enabled = true;
        animator.Rebind();
        animator.Update(0f);
        animator.Play("sodaanimation", 0, 0f);

        AnimatorStateInfo state;
        do
        {
            yield return null;
            state = animator.GetCurrentAnimatorStateInfo(0);
        }
        while (!state.IsName("sodaanimation"));

        do
        {
            yield return null;
            state = animator.GetCurrentAnimatorStateInfo(0);
        }
        while (state.normalizedTime < 1f);

        sodaAnim.SetActive(false);
    }

    private Transform FindChildByName(string name)
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != transform &&
                child.name.ToLowerInvariant().Contains(name.ToLowerInvariant()))
            {
                return child;
            }
        }

        return null;
    }

    private void DragAlongPath(Vector2 touchPosition)
    {
        Ray ray = dragCamera.ScreenPointToRay(touchPosition);

        if (!dragPlane.Raycast(ray, out float enterDistance))
        {
            if (showDebugLogs)
            {
                Debug.LogWarning("Touch plane par project nahi ho raha.");
            }

            return;
        }

        Vector3 touchWorldPosition = ray.GetPoint(enterDistance);

        transform.position = GetClosestPointOnCurrentSegment(touchWorldPosition);

        RotateTowardsCurrentWaypoint();
    }

    private Vector3 GetClosestPointOnCurrentSegment(Vector3 touchWorldPosition)
    {
        int waypointCount = waypoints.transform.childCount;

        for (int i = 0; i < waypointCount; i++)
        {
            Transform endWaypoint = waypoints.GetNextWaypoint(currentWaypoint);
            Transform nextEndWaypoint = waypoints.GetNextWaypoint(endWaypoint);

            Vector3 currentPoint = GetClosestPointOnSegment(
                touchWorldPosition,
                currentWaypoint.position,
                endWaypoint.position,
                Vector3.up,
                out float currentDistance
            );
            GetClosestPointOnSegment(
                touchWorldPosition,
                endWaypoint.position,
                nextEndWaypoint.position,
                Vector3.up,
                out float nextDistance
            );

            if (nextDistance < currentDistance)
            {
                currentWaypoint = endWaypoint;
                if (showDebugLogs)
                {
                    Debug.Log("Next waypoint: " + currentWaypoint.name);
                }

                continue;
            }

            return currentPoint;
        }

        return currentWaypoint.position;
    }

    private static Vector3 GetClosestPointOnSegment(
        Vector3 touchPosition,
        Vector3 startPoint,
        Vector3 endPoint,
        Vector3 planeNormal,
        out float distanceSquared)
    {
        Vector3 segment = Vector3.ProjectOnPlane(endPoint - startPoint, planeNormal);
        float segmentLengthSquared = segment.sqrMagnitude;

        if (segmentLengthSquared < 0.0001f)
        {
            distanceSquared = Vector3.ProjectOnPlane(
                touchPosition - startPoint,
                planeNormal
            ).sqrMagnitude;
            return startPoint;
        }

        Vector3 touchOffset = Vector3.ProjectOnPlane(
            touchPosition - startPoint,
            planeNormal
        );
        float pathPosition = Mathf.Clamp01(
            Vector3.Dot(touchOffset, segment) / segmentLengthSquared
        );
        Vector3 closestPoint = startPoint + (endPoint - startPoint) * pathPosition;
        distanceSquared = Vector3.ProjectOnPlane(
            touchPosition - closestPoint,
            planeNormal
        ).sqrMagnitude;
        return closestPoint;
    }

    private void RotateTowardsCurrentWaypoint()
    {
        int currentWaypointIndex = currentWaypoint.GetSiblingIndex();
        if (currentWaypointIndex == 2 || currentWaypointIndex == 3)
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            transform.GetChild(0).gameObject.SetActive(false);
            sodaAnim.SetActive(true);
            ChemistryLab1Manager.instance.modelUI3.SetActive(true);
            ChemistryLab1Manager.instance.modelUI2.SetActive(false);
              ChemistryLab1Manager.instance.vinegar.GetComponent<TouchDragVinegarWaypointMover>().enabled = true;

            return;
        }

        Transform targetWaypoint = waypoints.GetNextWaypoint(currentWaypoint);

        Vector3 direction = targetWaypoint.position - currentWaypoint.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(
            direction.normalized,
            Vector3.up
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }
}