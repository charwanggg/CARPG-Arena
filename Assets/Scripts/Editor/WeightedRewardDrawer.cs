using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(WeightedReward))]
public class WeightedRewardDrawer : PropertyDrawer
{
    private static readonly float LineHeight = EditorGUIUtility.singleLineHeight;
    private static readonly float Spacing = EditorGUIUtility.standardVerticalSpacing;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
        {
            return LineHeight;
        }

        SerializedProperty rewardType = property.FindPropertyRelative("rewardType");
        int fieldCount = 2; // Reward type and weight.
        if (rewardType.enumValueIndex == (int)RewardType.Item)
        {
            SerializedProperty mode = property.FindPropertyRelative("quantityMode");
            fieldCount += mode.enumValueIndex == (int)RewardQuantityMode.RandomRange ? 4 : 3;
        }

        return LineHeight + fieldCount * (LineHeight + Spacing);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        Rect line = new Rect(position.x, position.y, position.width, LineHeight);
        property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, label, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            SerializedProperty rewardType = property.FindPropertyRelative("rewardType");
            DrawField(ref line, rewardType, new GUIContent("Reward Type"));

            if (rewardType.enumValueIndex == (int)RewardType.Item)
            {
                DrawField(ref line, property.FindPropertyRelative("item"));
                SerializedProperty mode = property.FindPropertyRelative("quantityMode");
                DrawField(ref line, mode, new GUIContent("Quantity Mode"));

                if (mode.enumValueIndex == (int)RewardQuantityMode.RandomRange)
                {
                    DrawField(ref line, property.FindPropertyRelative("minQuantity"), new GUIContent("Minimum Quantity"));
                    DrawField(ref line, property.FindPropertyRelative("maxQuantity"), new GUIContent("Maximum Quantity"));
                }
                else
                {
                    DrawField(ref line, property.FindPropertyRelative("quantity"), new GUIContent("Quantity"));
                }
            }

            DrawField(ref line, property.FindPropertyRelative("weight"));
            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private static void DrawField(ref Rect line, SerializedProperty property, GUIContent label = null)
    {
        line.y += LineHeight + Spacing;
        EditorGUI.PropertyField(line, property, label ?? new GUIContent(property.displayName));
    }
}
