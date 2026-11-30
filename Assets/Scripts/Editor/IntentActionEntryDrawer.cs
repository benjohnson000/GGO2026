using UnityEditor;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Draws an <see cref="IntentActionEntry"/> on one line, without its list label: the action asset, then its amount,
    /// then "x" and the hit count for actions that use hits (attacks).
    /// </summary>
    [CustomPropertyDrawer(typeof(IntentActionEntry))]
    public class IntentActionEntryDrawer : PropertyDrawer
    {
        private const float AmountWidth = 48f;
        private const float TimesWidth = 14f;
        private const float HitsWidth = 36f;
        private const float Gap = 4f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty action = property.FindPropertyRelative("action");
            SerializedProperty amount = property.FindPropertyRelative("amount");
            SerializedProperty hits = property.FindPropertyRelative("hits");

            // Several selected enemies can differ; show hits unless the shown action has none.
            bool showHits = action.hasMultipleDifferentValues || (action.objectReferenceValue is IntentActionSO actionAsset && actionAsset.UsesHits);

            EditorGUI.BeginProperty(position, label, property);
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            float right = AmountWidth + Gap + (showHits ? TimesWidth + HitsWidth : 0f);
            Rect actionRect = new Rect(position.x, position.y, Mathf.Max(40f, position.width - right), position.height);
            Rect amountRect = new Rect(actionRect.xMax + Gap, position.y, AmountWidth, position.height);

            EditorGUI.PropertyField(actionRect, action, GUIContent.none);
            EditorGUI.PropertyField(amountRect, amount, new GUIContent(string.Empty, amount.tooltip));

            if (showHits)
            {
                Rect timesRect = new Rect(amountRect.xMax, position.y, TimesWidth, position.height);
                Rect hitsRect = new Rect(timesRect.xMax, position.y, HitsWidth, position.height);
                EditorGUI.LabelField(timesRect, "x", EditorStyles.centeredGreyMiniLabel);
                // Its [Min(1)] keeps it at 1 or more; a new entry's 0 counts as 1 (IntentActionEntry.Hits).
                EditorGUI.PropertyField(hitsRect, hits, new GUIContent(string.Empty, hits.tooltip));
            }

            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }
}
