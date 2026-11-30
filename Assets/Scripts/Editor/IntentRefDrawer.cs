using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Draws an <see cref="IntentRef"/> as a dropdown of the labelled intents on the same asset (its <c>intents</c> list,
    /// as on <see cref="EnemyDataSO"/>). A label that no intent has any more shows as "(missing)". Elsewhere it is a
    /// plain text field.
    /// </summary>
    [CustomPropertyDrawer(typeof(IntentRef))]
    public class IntentRefDrawer : PropertyDrawer
    {
        private const string None = "(None)";

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty labelProperty = property.FindPropertyRelative("label");
            SerializedProperty intents = property.serializedObject.FindProperty("intents");

            EditorGUI.BeginProperty(position, label, property);
            if (intents == null || !intents.isArray)
            {
                EditorGUI.PropertyField(position, labelProperty, label);
                EditorGUI.EndProperty();
                return;
            }

            List<string> labels = new List<string>();
            for (int i = 0; i < intents.arraySize; i++)
            {
                SerializedProperty intentLabel = intents.GetArrayElementAtIndex(i).FindPropertyRelative("label");
                string text = intentLabel != null ? intentLabel.stringValue : null;
                if (!string.IsNullOrEmpty(text) && !labels.Contains(text)) labels.Add(text);
            }

            string current = labelProperty.stringValue;
            List<GUIContent> options = new List<GUIContent> { new GUIContent(None) };
            foreach (string text in labels) options.Add(new GUIContent(text));

            int index = string.IsNullOrEmpty(current) ? 0 : labels.IndexOf(current) + 1;
            if (index == 0 && !string.IsNullOrEmpty(current))
            {
                // Kept until changed, so renaming an intent doesn't silently clear the references to it.
                options.Add(new GUIContent($"{current} (missing)"));
                index = options.Count - 1;
            }

            EditorGUI.showMixedValue = labelProperty.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            int chosen = EditorGUI.Popup(position, label, index, options.ToArray());
            if (EditorGUI.EndChangeCheck())
            {
                if (chosen == 0) labelProperty.stringValue = string.Empty;
                else if (chosen <= labels.Count) labelProperty.stringValue = labels[chosen - 1];
            }
            EditorGUI.showMixedValue = false;
            EditorGUI.EndProperty();
        }
    }
}
