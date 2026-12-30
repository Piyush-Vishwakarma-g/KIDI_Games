using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class ElemenrtFlaskHotPlateManager : MonoBehaviour
{
    [SerializeField] private string hotButtonTag = "hotBtn";
    [SerializeField] private Camera clickCamera;
    [SerializeField] private GameObject hotplateElementryFlask;
    [SerializeField] private GameObject whiteFoam;
    [SerializeField] private float greatObjectDelay = 3f;

    private Coroutine disableCoroutine;
    private Coroutine greatObjectCoroutine;

    private void OnEnable()
    {
        if (disableCoroutine != null)
        {
            StopCoroutine(disableCoroutine);
        }
        disableCoroutine = StartCoroutine(DisTryAgainRoutine());
    }

    private void Start()
    {
        ResolveReferences();
    }

    private void Update()
    {
        ResolveReferences();

        if (!TryGetPointerDown(out Vector2 pointerPosition))
            return;

        if (clickCamera == null)
            clickCamera = Camera.main;

        if (clickCamera == null ||
            hotplateElementryFlask == null ||
            !hotplateElementryFlask.activeInHierarchy)
            return;

        Ray ray = clickCamera.ScreenPointToRay(pointerPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit))
            return;

        if (!ObjectHasTag(hit.collider.gameObject, hotButtonTag))
            return;

        if (whiteFoam != null)
            whiteFoam.SetActive(true);

        if (greatObjectCoroutine != null)
            StopCoroutine(greatObjectCoroutine);
        greatObjectCoroutine = StartCoroutine(ActivateGreatObjectAfterDelay());
    }

    private IEnumerator ActivateGreatObjectAfterDelay()
    {
        yield return new WaitForSeconds(greatObjectDelay);

        ResolveReferences();
        if (Lab4Manager.instance != null &&
            Lab4Manager.instance.greatObj != null)
        {
            Lab4Manager.instance.greatObj.SetActive(true);
            Lab4Manager.instance.mobileTTS.SpeakTxt("Bravo! Great Job! Now that you've succeeded, try to do the same exercise without the tablet.");
        }

        greatObjectCoroutine = null;
    }

    private IEnumerator DisTryAgainRoutine()
    {
        yield return new WaitForSeconds(2f);
        
        
            //Lab4Manager.instance.greatObj.SetActive(true);
          //  SceneManager.LoadScene("Lab4");
            
    }

    private void OnDisable()
    {
        if (disableCoroutine != null)
        {
            StopCoroutine(disableCoroutine);
            disableCoroutine = null;
        }

        if (greatObjectCoroutine != null)
        {
            StopCoroutine(greatObjectCoroutine);
            greatObjectCoroutine = null;
        }
    }

    private void ResolveReferences()
    {
        if (clickCamera == null)
            clickCamera = Camera.main;

        if (hotplateElementryFlask == null && Lab4Manager.instance != null)
            hotplateElementryFlask = Lab4Manager.instance.hotplateElementryFlask;

        if (hotplateElementryFlask == null)
            hotplateElementryFlask = FindObjectIncludingInactive("Erlenmeyer_flask with water (1)");

        if (whiteFoam == null)
        {
            whiteFoam = FindObjectIncludingInactive("WhiteFoam_ChemicalReaction_VFX");
            if (whiteFoam == null)
                whiteFoam = FindObjectIncludingInactive("whiteFoam");
        }
    }

    private bool TryGetPointerDown(out Vector2 position)
    {
        position = default;

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            position = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            position = Mouse.current.position.ReadValue();
            return true;
        }

        return false;
    }

    private static bool ObjectHasTag(GameObject candidate, string tag)
    {
        if (candidate == null || string.IsNullOrEmpty(tag))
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

    private static GameObject FindObjectIncludingInactive(string objectName)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.hideFlags == HideFlags.None && candidate.name == objectName)
                return candidate;
        }

        return null;
    }
}
