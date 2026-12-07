using System;
using System.Collections.Generic;

namespace SkillFramework
{
    [Serializable]
    [SkillNodeAlias("Apply Buff")]
    public sealed class ApplyBuffSkillNodeConfig : SkillNodeConfig
    {
        public BuffConfig Buff;
        public bool ApplyToOwner = true;
        // 对命中目标施加时，从此节点的结果中取得目标列表。
        public int TargetSourceNodeId;
    }

    public sealed class ApplyBuffSkillNode : SkillNode
    {
        private readonly BuffConfig buff;
        private readonly bool applyToOwner;
        private readonly SkillNodeResultKey<List<ISkillTarget>> targetKey;

        public ApplyBuffSkillNode(ApplyBuffSkillNodeConfig config)
            : base(config, config.ApplyToOwner ? null : config.TargetSourceNodeId)
        {
            buff = config.Buff;
            applyToOwner = config.ApplyToOwner;
            targetKey = new SkillNodeResultKey<List<ISkillTarget>>(config.TargetSourceNodeId);
        }

        protected override void OnTick(SkillContext context)
        {
            if (buff == null)
            {
                SetFinished();
                return;
            }

            if (applyToOwner)
            {
                if (context.Owner is IBuffReceiver receiver)
                    receiver.Buffs?.Apply(buff, context, formulaTarget: context.Owner as ISkillTarget);
            }
            else
            {
                if (!context.TryGetResult(targetKey, out List<ISkillTarget> targets))
                    return;

                if (targets != null)
                {
                    // 检测结果可能重复引用同一目标，每个控制器只施加一次。
                    HashSet<BuffController> applied = new();
                    foreach (ISkillTarget target in targets)
                    {
                        if (target is IBuffReceiver receiver && receiver.Buffs is BuffController controller &&
                            applied.Add(controller))
                        {
                            controller.Apply(buff, context, formulaTarget: target);
                        }
                    }
                }
            }

            SetFinished();
        }
    }
}
