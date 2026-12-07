namespace SkillFramework
{
    public sealed class PlayAnimationSkillNode : SkillNode
    {
        private readonly string animationName;
        private readonly bool loop;

        public PlayAnimationSkillNode(PlayAnimationSkillNodeConfig nodeConfig) : base(nodeConfig)
        {
            animationName = nodeConfig.AnimationName;
            loop = nodeConfig.Loop;
        }

        protected override void OnEnter(SkillContext context)
        {
            ISkillAnimationPlayer player = context.AnimationPlayer;
            if (player == null)
            {
                return;
            }

            float playbackDuration = durationFrames / (float)LogicTime.FramesPerSecond;
            float animationDuration = player.GetAnimationDuration(animationName);
            float speed = animationDuration > 0f && !float.IsInfinity(animationDuration)
                ? animationDuration / playbackDuration
                : 1f;
            player.Play(context, animationName, loop, speed);
        }
    }
}
