using System;

namespace SkillFramework
{
    [Serializable]
    public sealed class DamageBuffClipConfig : BuffClipConfig
    {
        public float Amount = 1f;
        public FormulaAsset Formula;

        public override BuffClip CreateClip() => new DamageBuffClip(this);
    }

    public sealed class DamageBuffClip : BuffClip
    {
        private readonly DamageBuffClipConfig damage;

        public DamageBuffClip(DamageBuffClipConfig config) : base(config) => damage = config;

        protected override void OnTick(BuffContext context)
        {
            float amount = damage.Amount;
            if (damage.Formula != null && context.Source != null && context.FormulaTarget != null)
            {
                amount = damage.Formula.Calculate(
                    new FormulaContext(context.Source, context.FormulaTarget, context.Source.ValueProvider));
            }

            context.Target.Damage(context.Buff, ScaleAmount(amount, context.Stacks));
        }
    }

    [Serializable]
    public sealed class HealBuffClipConfig : BuffClipConfig
    {
        public float Amount = 1f;

        public override BuffClip CreateClip() => new HealBuffClip(this);
    }

    public sealed class HealBuffClip : BuffClip
    {
        private readonly HealBuffClipConfig heal;

        public HealBuffClip(HealBuffClipConfig config) : base(config) => heal = config;

        protected override void OnTick(BuffContext context) =>
            context.Target.Heal(context.Buff, ScaleAmount(heal.Amount, context.Stacks));
    }

    [Serializable]
    public sealed class AttributeBuffClipConfig : BuffClipConfig
    {
        public string Key;
        public float Amount = 1f;

        public override bool SupportsRemovalTrigger => false;
        public override bool SupportsInterval => false;
        public override BuffClip CreateClip() => new AttributeBuffClip(this);
    }

    internal sealed class AttributeBuffClip : ResourceBuffClip
    {
        private readonly AttributeBuffClipConfig attribute;

        public AttributeBuffClip(AttributeBuffClipConfig config) : base(config) => attribute = config;

        protected override IBuffClipHandle CreateHandle(BuffContext context) =>
            context.Target.AddAttribute(context.Buff, attribute.Key, attribute.Amount * context.Stacks);

        protected override void OnStacksChanged(BuffContext context, int previousStacks) => ReplaceHandle(context);
    }

    [Serializable]
    public sealed class EffectBuffClipConfig : BuffClipConfig
    {
        public string Key;

        public override bool SupportsRemovalTrigger => false;
        public override bool SupportsInterval => false;
        public override BuffClip CreateClip() => new EffectBuffClip(this);
    }

    internal sealed class EffectBuffClip : ResourceBuffClip
    {
        private readonly EffectBuffClipConfig effect;

        public EffectBuffClip(EffectBuffClipConfig config) : base(config) => effect = config;

        protected override IBuffClipHandle CreateHandle(BuffContext context) => context.Target.PlayEffect(context.Buff, effect.Key);
    }

    [Serializable]
    public sealed class EventBuffClipConfig : BuffClipConfig
    {
        public string Key;

        public override BuffClip CreateClip() => new EventBuffClip(this);
    }

    public sealed class EventBuffClip : BuffClip
    {
        private readonly EventBuffClipConfig effectEvent;

        public EventBuffClip(EventBuffClipConfig config) : base(config) => effectEvent = config;

        protected override void OnTick(BuffContext context) => context.Target.OnEvent(context.Buff, effectEvent.Key);
    }

    internal abstract class ResourceBuffClip : BuffClip
    {
        private IBuffClipHandle handle;
        private int revision;

        protected ResourceBuffClip(BuffClipConfig config) : base(config) { }

        protected abstract IBuffClipHandle CreateHandle(BuffContext context);

        protected override void OnEnter(BuffContext context) => ReplaceHandle(context);

        protected override void OnExit(BuffContext context, BuffRemovalReason? reason)
        {
            revision++;
            Release();
        }

        protected void ReplaceHandle(BuffContext context)
        {
            int request = ++revision;
            Release();
            if (request != revision || !context.Buff.IsActive)
                return;

            IBuffClipHandle created = CreateHandle(context);
            // 宿主可能同步移除 Buff 或触发再次叠层，过期的句柄需要立即释放。
            if (request == revision && context.Buff.IsActive)
                handle = created;
            else
                created?.Release();
        }

        private void Release()
        {
            IBuffClipHandle previous = handle;
            handle = null;
            previous?.Release();
        }
    }
}
