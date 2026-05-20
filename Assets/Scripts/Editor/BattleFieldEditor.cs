using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BattleField))]
public class BattleFieldEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        BattleField battlefield = (BattleField) target;

        GUILayout.Space(10);

        if (GUILayout.Button("Generate Hex Board"))
        {
            battlefield.InitializeBattleField();

            EditorUtility.SetDirty(battlefield);
        }

        if (GUILayout.Button("Clear Hex Board"))
        {
            battlefield.ClearBattleField();

            EditorUtility.SetDirty(battlefield);
        }
    }
}