using System;
using UnityEngine;

namespace SkillFramework
{
    /// <summary>将 Unity 键位映射为技能输入动作。其他输入系统可直接实现 ISkillInputSource。</summary>
    public sealed class UnitySkillInputSource : MonoBehaviour, ISkillInputSource
    {
        [Serializable]
        private struct Binding
        {
            public string ActionId;
            public KeyCode Key;
        }

        [SerializeField] private Binding[] bindings = Array.Empty<Binding>();

        public bool WasPressed(string actionId)
        {
            if (!isActiveAndEnabled)
                return false;

            foreach (Binding binding in bindings)
            {
                if (string.Equals(binding.ActionId, actionId, StringComparison.Ordinal) && Input.GetKeyDown(binding.Key))
                    return true;
            }

            return false;
        }
    }
}
