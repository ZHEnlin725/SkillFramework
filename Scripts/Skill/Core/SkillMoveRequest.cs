namespace SkillFramework
{
    public readonly struct SkillMoveRequest
    {
        public ISkillVector OffsetDirection { get; }
        public ISkillScalar OffsetDistance { get; }
        public int DurationFrames { get; }
        public int NodeId { get; }

        public SkillMoveRequest(ISkillVector offsetDirection, ISkillScalar offsetDistance, int durationFrames, int nodeId)
        {
            OffsetDirection = offsetDirection;
            OffsetDistance = offsetDistance;
            DurationFrames = durationFrames;
            NodeId = nodeId;
        }
    }
}
