using UnityEngine;
using UnityEditor;

public class AutoSetupDragBeaker : EditorWindow
{
    private GameObject cubeObject;
    private GameObject beakerObject;
    private GameObject dropAnimChildObject;
    private bool hideCubeAfterDrop = true;

    [MenuItem("Tools/Auto Setup Drag & Beaker")]
    public static void ShowWindow()
    {
        GetWindow<AutoSetupDragBeaker>("Auto Drag Setup");
    }

    private void OnEnable()
    {
        cubeObject = FindObjectIncludingInactive("cube");
        beakerObject = FindObjectIncludingInactive("BeakerIceCubeLiquid");

        if (beakerObject != null)
        {
            Transform child = FindChildIncludingInactive(beakerObject.transform, "cubeDropAnim (1)");
            if (child == null)
                child = FindChildIncludingInactive(beakerObject.transform.root, "cubeDropAnim (1)");
            if (child != null)
            {
                dropAnimChildObject = child.gameObject;
            }
        }
    }

    private void OnGUI()
    {
        GUILayout.Label("Automatic Cube & Beaker Setup", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        cubeObject = (GameObject)EditorGUILayout.ObjectField("Draggable Cube", cubeObject, typeof(GameObject), true);
        beakerObject = (GameObject)EditorGUILayout.ObjectField("Beaker Object", beakerObject, typeof(GameObject), true);
        dropAnimChildObject = (GameObject)EditorGUILayout.ObjectField("Child Object (cubeDropAnim)", dropAnimChildObject, typeof(GameObject), true);
        hideCubeAfterDrop = EditorGUILayout.Toggle("Hide Dragged Cube On Touch", hideCubeAfterDrop);

        EditorGUILayout.Space();

        if (GUILayout.Button("Auto Setup Everything", GUILayout.Height(35)))
        {
            SetupSceneObjects();
        }
    }

    private void SetupSceneObjects()
    {
        if (cubeObject == null || beakerObject == null)
        {
            EditorUtility.DisplayDialog("Error", "Kripya Cube aur Beaker dono objects ko select karein!", "OK");
            return;
        }

        // 1. 'Beaker' Tag banayein aur Beaker par lagayein
        CreateTagIfNotExists("Beaker");
        beakerObject.tag = "Beaker";

        // 2. Beaker par Collider check/add karein
        Collider beakerCol = beakerObject.GetComponent<Collider>();
        if (beakerCol == null)
        {
            BoxCollider box = beakerObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
        }
        else
        {
            beakerCol.isTrigger = true;
        }

        // 3. Cube par Rigidbody lagayein
        Rigidbody rb = cubeObject.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = cubeObject.AddComponent<Rigidbody>();
        }
        rb.useGravity = false;
        rb.isKinematic = true;

        // 4. Cube par DragObjectAndTriggerAnim script lagayein
        DragObjectAndTriggerAnim dragScript = cubeObject.GetComponent<DragObjectAndTriggerAnim>();
        if (dragScript == null)
        {
            dragScript = cubeObject.AddComponent<DragObjectAndTriggerAnim>();
        }

        // 5. 'cubeDropAnim (1)' object ko script mein assign karein
        if (dropAnimChildObject != null)
        {
            dragScript.cubeDropAnimation = dropAnimChildObject;
            dragScript.beakerIceCubeLiquid = beakerObject;
            dropAnimChildObject.SetActive(false); // Shuruat mein off kar dega
        }
        else
        {
            Debug.LogWarning("'cubeDropAnim (1)' nahi mila. Kripya manually drag karein.");
        }

        dragScript.beakerIceCubeLiquid = beakerObject;
        dragScript.beakerTag = "Beaker";
        dragScript.hideDraggedCubeOnCollision = hideCubeAfterDrop;
        dragScript.cubeToHide = cubeObject;

        if (dragScript.beakerIceLiquid == null)
        {
            Transform beakerIceLiquid = FindChildIncludingInactive(beakerObject.transform.root, "Beaker Iceliquid");
            if (beakerIceLiquid != null)
                dragScript.beakerIceLiquid = beakerIceLiquid.gameObject;
        }

        EditorUtility.SetDirty(cubeObject);
        EditorUtility.SetDirty(beakerObject);
        if (dropAnimChildObject != null) EditorUtility.SetDirty(dropAnimChildObject);

        EditorUtility.DisplayDialog("Success", "Setup poora ho gaya! Ab Play karke check karein.", "Badhiya!");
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

    private static Transform FindChildIncludingInactive(Transform root, string objectName)
    {
        foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
        {
            if (candidate.name == objectName)
                return candidate;
        }

        return null;
    }

    private void CreateTagIfNotExists(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            SerializedProperty t = tagsProp.GetArrayElementAtIndex(i);
            if (t.stringValue.Equals(tagName)) return;
        }

        tagsProp.InsertArrayElementAtIndex(0);
        SerializedProperty newTag = tagsProp.GetArrayElementAtIndex(0);
        newTag.stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }
}
