using System;
using System.Collections.Generic;

namespace SkillFramework
{
    public abstract class DecoratorSkillNode : SkillNode
    {
        protected ISkillNode Child { get; }

        protected DecoratorSkillNode(DecoratorSkillNodeConfig nodeConfig) : base(nodeConfig)
        {
            Child = SkillNodeFactory.CreateNode(nodeConfig?.ChildNode);
        }

        internal override void Interrupt(SkillContext context)
        {
            (Child as SkillNode)?.Interrupt(context);
            base.Interrupt(context);
        }

        public override void Reset()
        {
            base.Reset();
            Child?.Reset();
        }
    }
}
