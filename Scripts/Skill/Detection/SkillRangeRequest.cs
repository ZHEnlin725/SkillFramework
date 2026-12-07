namespace SkillFramework
{
    public sealed class SkillRangeRequest
    {
        public ISkillVector Offset { get; }
        public ISkillScalar Radius { get; }
        public SkillTargetType TargetType { get; }

        public SkillRangeRequest(ISkillVector offset, ISkillScalar radius, SkillTargetType targetType)
        {
            Offset = offset;
            Radius = radius;
            TargetType = targetType;
        }
    }
}
