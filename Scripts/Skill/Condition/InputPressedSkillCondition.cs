namespace SkillFramework
{
    public sealed class InputPressedSkillCondition : ISkillCondition
    {
        private readonly string actionId;

        public InputPressedSkillCondition(InputPressedSkillConditionConfig config)
        {
            actionId = config.ActionId;
        }

        public bool Evaluate(SkillContext context)
        {
            return !string.IsNullOrWhiteSpace(actionId) &&
                   context?.InputSource?.WasPressed(actionId) == true;
        }
    }
}
