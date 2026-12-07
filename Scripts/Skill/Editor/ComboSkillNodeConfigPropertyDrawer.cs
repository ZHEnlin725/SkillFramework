using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkillFramework.Editor
{
    [CustomPropertyDrawer(typeof(ComboSkillNodeConfig))]
    public sealed class ComboSkillNodeConfigPropertyDrawer : SkillNodeConfigPropertyDrawer
    {
        private static readonly GUIContent ConditionLabel = new("Condition");
        private static List<SkillConfig> skillAssets;

        static ComboSkillNodeConfigPropertyDrawer()
        {
            EditorApplication.projectChanged += () => skillAssets = null;
        }

        protected override bool ShowIntervalField => false;

        protected override bool IsExtraProperty(SerializedProperty property)
        {
            return property.name == nameof(ComboSkillNodeConfig.Condition) ||
                   property.name == nameof(ComboSkillNodeConfig.NextSkillId);
        }

        protected override float GetExtraHeight(SerializedProperty property)
        {
            SerializedProperty condition = property.FindPropertyRelative(nameof(ComboSkillNodeConfig.Condition));
            if (condition == null)
            {
                return 0f;
            }

            return 2f * EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing +
                   GetConditionFieldsHeight(condition);
        }

        protected override void DrawExtraFields(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty condition = property.FindPropertyRelative(nameof(ComboSkillNodeConfig.Condition));
            if (condition == null)
            {
                return;
            }

            var skillRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            DrawNextSkill(skillRect, property.FindPropertyRelative(nameof(ComboSkillNodeConfig.NextSkillId)));

            object current = condition.managedReferenceValue;
            string conditionName = current == null
                ? "Select Condition"
                : SkillConditionEditorUtility.GetConditionDisplayName(current.GetType());
            Rect rowRect = new(position.x, skillRect.yMax + EditorGUIUtility.standardVerticalSpacing,
                position.width, EditorGUIUtility.singleLineHeight);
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

        private static void DrawNextSkill(Rect rect, SerializedProperty skillId)
        {
            SkillConfig current = FindSkillAsset(skillId.intValue, out bool ambiguous);
            string tooltip = ambiguous
                ? $"Multiple SkillConfig assets have ID {skillId.intValue}."
                : current == null
                    ? $"No SkillConfig asset found for ID {skillId.intValue}."
                    : $"Skill ID: {skillId.intValue}. Select another asset to change it.";

            EditorGUI.BeginChangeCheck();
            SkillConfig selected = (SkillConfig)EditorGUI.ObjectField(
                rect, new GUIContent("Next Skill", tooltip), current, typeof(SkillConfig), false);
            if (EditorGUI.EndChangeCheck() && selected != null)
                skillId.intValue = selected.SkillId;
        }

        private static SkillConfig FindSkillAsset(int skillId, out bool ambiguous)
        {
            if (skillAssets == null)
            {
                skillAssets = new List<SkillConfig>();
                foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(SkillConfig)}"))
                {
                    foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                    {
                        if (asset is SkillConfig skill)
                            skillAssets.Add(skill);
                    }
                }
            }

            ambiguous = false;
            SkillConfig match = null;
            foreach (SkillConfig skill in skillAssets)
            {
                if (skill == null || skill.SkillId != skillId)
                    continue;
                if (match != null && match != skill)
                {
                    ambiguous = true;
                    return null;
                }

                match = skill;
            }

            return match;
        }

        private static float GetConditionFieldsHeight(SerializedProperty condition)
        {
            return condition.managedReferenceValue == null ? 0f :
                EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(condition, ConditionLabel, true);
        }
    }
}
