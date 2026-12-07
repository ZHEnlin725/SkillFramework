using System;
using System.Collections.Generic;

namespace SkillFramework
{
    /// <summary>管理一个角色已初始化的技能实例，并按技能 ID 提供释放入口。</summary>
    public sealed class SkillContainer
    {
        private readonly SkillRunner runner;
        private readonly Dictionary<int, Skill> skills = new();

        public SkillContainer(SkillRunner runner, IEnumerable<Skill> initializedSkills,
            ISkillInputSource inputSource = null)
        {
            this.runner = runner ?? throw new ArgumentNullException(nameof(runner));
            if (initializedSkills == null)
                throw new ArgumentNullException(nameof(initializedSkills));

            foreach (Skill skill in initializedSkills)
            {
                if (skill == null || skill.Context == null || skill.Context.SkillContainer != null ||
                    !skills.TryAdd(skill.Context.SkillId, skill))
                {
                    throw new ArgumentException("Skills must be initialized, unbound and have unique IDs.",
                        nameof(initializedSkills));
                }
            }

            // 全部验证成功后再绑定，避免注册失败时留下部分已绑定的技能。
            foreach (Skill skill in skills.Values)
            {
                skill.Context.SkillContainer = this;
                if (inputSource != null)
                    skill.Context.InputSource = inputSource;
            }
        }

        public bool TryPlay(int skillId)
        {
            return skills.TryGetValue(skillId, out Skill skill) && runner.Play(skill);
        }

        public bool TryGetSkill(int skillId, out Skill skill)
        {
            return skills.TryGetValue(skillId, out skill);
        }
    }
}