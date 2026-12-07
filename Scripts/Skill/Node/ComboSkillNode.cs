namespace SkillFramework
{
    public sealed class ComboSkillNode : SkillNode
    {
        private readonly ISkillCondition condition;
        private readonly int nextSkillId;

        public ComboSkillNode(ComboSkillNodeConfig config) : base(config)
        {
            condition = SkillConditionFactory.CreateCondition(config.Condition);
            nextSkillId = config.NextSkillId;
        }

        protected override void OnTick(SkillContext context)
        {
            if (condition?.Evaluate(context) == true)
            {
                if (context.SkillContainer.TryGetSkill(context.SkillId, out var current))
                    current.Stop();
                context.SkillContainer.TryPlay(nextSkillId);
                SetFinished();
            }
        }
    }
}