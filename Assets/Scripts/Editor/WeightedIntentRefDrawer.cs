using UnityEditor;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Draws a <see cref="WeightedIntentRef"/> on one line, without its list label: the intent dropdown
    /// (<see cref="IntentRefDrawer"/>), then "x" and its weight.
    /// </summary>
    [CustomPropertyDrawer(typeof(WeightedIntentRef))]
    public class WeightedIntentRefDrawer : PropertyDrawer
    {
        private const float TimesWidth = 14f;
        private const float WeightWidth = 40f;
        private const float Gap = 4f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty intent = property.FindPropertyRelative("intent");
            SerializedProperty weight = property.FindPropertyRelative("weight");

            EditorGUI.BeginProperty(position, label, property);
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            Rect intentRect = new Rect(position.x, position.y, Mathf.Max(40f, position.width - Gap - TimesWidth - WeightWidth), position.height);
            Rect timesRect = new Rect(intentRect.xMax + Gap, position.y, TimesWidth, position.height);
            Rect weightRect = new Rect(timesRect.xMax, position.y, WeightWidth, position.height);

            EditorGUI.PropertyField(intentRect, intent, GUIContent.none);
            EditorGUI.LabelField(timesRect, "x", EditorStyles.centeredGreyMiniLabel);
            // Its [Min(1)] keeps it at 1 or more; a new entry's 0 counts as 1 (WeightedIntentRef.Weight).
            EditorGUI.PropertyField(weightRect, weight, new GUIContent(string.Empty, weight.tooltip));

            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }
}
