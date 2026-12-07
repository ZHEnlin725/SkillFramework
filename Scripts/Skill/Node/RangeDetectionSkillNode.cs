using System.Collections.Generic;

namespace SkillFramework
{
    public sealed class RangeDetectionSkillNode : SkillNode
    {
        private readonly ISkillRangeDetector detector;
        private readonly SkillRangeRequest request;
        private readonly SkillNodeResultKey<List<ISkillTarget>> resultKey;

        public RangeDetectionSkillNode(RangeDetectionSkillNodeConfig nodeConfig) : base(nodeConfig)
        {
            detector = SkillRangeDetectorFactory.CreateRangeDetector(nodeConfig.RangeDetectorConfig);
            request = new SkillRangeRequest(nodeConfig.Offset, nodeConfig.Radius, nodeConfig.TargetType);
            resultKey = new SkillNodeResultKey<List<ISkillTarget>>(NodeId);
        }

        protected override void OnTick(SkillContext context)
        {
            if (detector == null)
            {
                return;
            }

            context.SetResult(resultKey, detector.Detect(context, request));
        }
    }
}
