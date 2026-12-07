using UnityEditor;
using UnityEngine;

namespace SkillFramework.Editor
{
    [CustomPropertyDrawer(typeof(ComboSkillNodeConfig))]
    public sealed class ComboSkillNodeConfigPropertyDrawer : SkillNodeConfigPropertyDrawer
    {
        private static readonly GUIContent ConditionLabel = new("Condition");

        protected override bool ShowIntervalField => false;

        protected override bool IsExtraProperty(SerializedProperty property)
        {
            return property.name == nameof(ComboSkillNodeConfig.Condition);
        }

        protected override float GetExtraHeight(SerializedProperty property)
        {
            SerializedProperty condition = property.FindPropertyRelative(nameof(ComboSkillNodeConfig.Condition));
            if (condition == null)
            {
                return 0f;
            }

            return EditorGUIUtility.singleLineHeight + GetConditionFieldsHeight(condition);
        }

        protected override void DrawExtraFields(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty condition = property.FindPropertyRelative(nameof(ComboSkillNodeConfig.Condition));
            if (condition == null)
            {
                return;
            }

            object current = condition.managedReferenceValue;
            string conditionName = current == null
                ? "Select Condition"
                : SkillConditionEditorUtility.GetConditionDisplayName(current.GetType());
            Rect rowRect = new(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            Rect buttonRect = EditorGUI.PrefixLabel(rowRect, ConditionLabel);
            if (EditorGUI.DropdownButton(buttonRect, new GUIContent(conditionName), FocusType.Keyboard))
            {
                GenericMenu menu = new();
                SkillConditionEditorUtility.AddConditionMenuItems(menu, condition);
                if (current != null)
                {
                    SerializedObject serializedObject = condition.serializedObject;
                    string propertyPath = condition.propertyPath;
                    menu.AddSeparator(string.Empty);
                    menu.AddItem(new GUIContent("Clear"), false, () =>
                    {
                        SerializedProperty field = serializedObject.FindProperty(propertyPath);
                        if (field != null)
                        {
                            field.managedReferenceValue = null;
                            serializedObject.ApplyModifiedProperties();
                        }
                    });
                }

                menu.DropDown(buttonRect);
            }

            if (current != null)
            {
                Rect fieldsRect = new(position.x, rowRect.yMax + EditorGUIUtility.standardVerticalSpacing,
                    position.width, GetConditionFieldsHeight(condition) - EditorGUIUtility.standardVerticalSpacing);
                EditorGUI.PropertyField(fieldsRect, condition, ConditionLabel, true);
            }
        }

        private static float GetConditionFieldsHeight(SerializedProperty condition)
        {
            return condition.managedReferenceValue == null ? 0f :
                EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(condition, ConditionLabel, true);
        }
    }
}
