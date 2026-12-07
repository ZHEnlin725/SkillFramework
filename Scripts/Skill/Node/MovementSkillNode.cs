namespace SkillFramework
{
    public sealed class MovementSkillNode : SkillNode
    {
        private readonly SkillMoveRequest request;

        public MovementSkillNode(MovementSkillNodeConfig nodeConfig) : base(nodeConfig)
        {
            request = new SkillMoveRequest(nodeConfig.OffsetDirection, nodeConfig.OffsetDistance, durationFrames, NodeId);
        }

        protected override void OnTick(SkillContext context)
        {
            context.MovementController?.Move(context, request);
        }
    }
}
