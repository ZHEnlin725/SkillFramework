using System;
using UnityEngine;

namespace SkillFramework
{
    [Serializable]
    [SkillNodeAlias("Combo")]
    public sealed class ComboSkillNodeConfig : SkillNodeConfig
    {
        [SerializeReference] public SkillConditionConfig Condition;
        public int NextSkillId;
    }
}
