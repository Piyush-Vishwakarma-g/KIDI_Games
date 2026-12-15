using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(FinanceManager))]
public class FinanceManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;

            if (property.isArray)
            {
                EditorGUILayout.LabelField(property.displayName, property.arraySize.ToString());
                continue;
            }

            EditorGUILayout.PropertyField(property, true);
        }

        FinanceManager financeManager = (FinanceManager)target;
        EditorGUILayout.LabelField("Runtime Sprite References", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(
            "Array entries",
            financeManager.selectedItemsSpriteAry == null
                ? "0"
                : financeManager.selectedItemsSpriteAry.Length.ToString());
        if (GUILayout.Button("Sync from Selected Item GameObjects"))
        {
            financeManager.SyncSelectedItemSprites();
            EditorUtility.SetDirty(financeManager);
            serializedObject.Update();
        }

        serializedObject.ApplyModifiedProperties();
    }
}
