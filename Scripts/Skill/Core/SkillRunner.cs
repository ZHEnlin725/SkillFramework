using System.Collections.Generic;
using UnityEngine;

namespace SkillFramework
{
    public sealed class SkillRunner : MonoBehaviour
    {
        private readonly List<Skill> activeSkills = new();
        private readonly List<Skill> cooldownSkills = new();

        public bool Play(Skill skill)
        {
            if (!skill.CanUse())
                return false;
            
            skill.Play();
            if (!activeSkills.Contains(skill))
                activeSkills.Add(skill);
            if (skill.IsCoolingDown && !cooldownSkills.Contains(skill))
                cooldownSkills.Add(skill);
            return true;
        }
        
        private void Update()
        {
            int cooldownCount = cooldownSkills.Count;
            UpdateActiveSkills();
            UpdateCooldownSkills(cooldownCount);
        }

        private void UpdateActiveSkills()
        {
            // 本次迭代中新释放的技能留到下一帧推进。
            for (int i = activeSkills.Count - 1; i >= 0; i--)
            {
                Skill skill = activeSkills[i];
                try
                {
                    skill.Tick();
                }
                finally
                {
                    if (!skill.IsPlaying)
                        activeSkills.RemoveAt(i);
                }
            }
        }
        
        private void UpdateCooldownSkills(int count)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                Skill skill = cooldownSkills[i];
                skill.UpdateCooldown();
                if (!skill.IsCoolingDown)
                    cooldownSkills.RemoveAt(i);
            }
        }
    }
}
