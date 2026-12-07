using System;
using UnityEngine;

namespace SkillFramework
{
    /// <summary>可序列化的片段定义，负责为每次 Buff 生效创建独立的运行时片段。</summary>
    [Serializable]
    public abstract class BuffClipConfig
    {
        public BuffTrigger Trigger;
        // 时间轴片段从开始帧生效，结束帧不包含在内。
        [Min(0)] public int StartFrame;
        [Min(1)] public int DurationFrames = 1;
        // 刷新延长 Buff 时，片段也会持续到实例结束。
        public bool UntilBuffEnds;
        // 为 0 时，仅在开始帧触发一次。
        [Min(0)] public int IntervalFrames;

        public virtual bool SupportsRemovalTrigger => true;
        public virtual bool SupportsInterval => true;
        public virtual string DisplayName => GetType().Name.Replace("BuffClipConfig", string.Empty);
        public abstract BuffClip CreateClip();
    }

    public readonly struct BuffContext
    {
        public BuffInstance Buff { get; }
        public SkillContext Source => Buff.Source;
        public IBuffHost Target => Buff.Target;
        public ISkillTarget FormulaTarget { get; }
        public int Frame => Buff.AgeFrames;
        public int Stacks => Buff.Stacks;

        internal BuffContext(BuffInstance buff, ISkillTarget formulaTarget)
        {
            Buff = buff;
            FormulaTarget = formulaTarget ?? buff.Target as ISkillTarget;
        }
    }

    /// <summary>一个 Buff 实例独享的片段，派生类实现进入、触发、叠层变化和退出行为。</summary>
    public abstract class BuffClip
    {
        public BuffClipConfig Config { get; }

        private bool active;
        private bool ended;

        protected BuffClip(BuffClipConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
        }

        protected virtual void OnEnter(BuffContext context) { }
        protected virtual void OnTick(BuffContext context) { }
        protected virtual void OnStacksChanged(BuffContext context, int previousStacks) { }

        /// <summary>片段走完自身区间时 reason 为空，随 Buff 一同结束时携带移除原因。</summary>
        protected virtual void OnExit(BuffContext context, BuffRemovalReason? reason) { }

        internal void Tick(BuffContext context)
        {
            if (ended || Config.Trigger != BuffTrigger.Timeline)
                return;

            int elapsed = context.Frame - Math.Max(0, Config.StartFrame);
            if (elapsed < 0 || (!Config.UntilBuffEnds && elapsed >= Math.Max(1, Config.DurationFrames)))
                return;

            if (!active)
            {
                active = true;
                OnEnter(context);
                // 进入回调可能同步移除整个 Buff。
                if (active && context.Buff.IsActive)
                    OnTick(context);
            }
            else if (Config.SupportsInterval && Config.IntervalFrames > 0 && elapsed % Config.IntervalFrames == 0)
            {
                OnTick(context);
            }
        }

        internal void EndFrame(BuffContext context)
        {
            if (active && !Config.UntilBuffEnds &&
                context.Frame - Math.Max(0, Config.StartFrame) >= Math.Max(1, Config.DurationFrames))
            {
                Exit(context, null);
            }
        }

        internal void NotifyStacksChanged(BuffContext context, int previousStacks)
        {
            if (active)
                OnStacksChanged(context, previousStacks);
        }

        internal void Exit(BuffContext context, BuffRemovalReason? reason)
        {
            if (!active)
                return;

            active = false;
            ended = true;
            OnExit(context, reason);
        }

        internal void TriggerOnRemoval(BuffContext context, BuffTrigger trigger, BuffRemovalReason reason)
        {
            if (!Config.SupportsRemovalTrigger || Config.Trigger != trigger)
                return;

            active = true;
            try
            {
                OnEnter(context);
                OnTick(context);
            }
            finally
            {
                Exit(context, reason);
            }
        }

        protected static int ScaleAmount(float amount, int stacks)
        {
            double scaled = (double)amount * stacks;
            return scaled > 0 ? (int)Math.Min(int.MaxValue, Math.Floor(scaled)) : 0;
        }
    }
}
