using System;
using System.Collections.Generic;

namespace SkillFramework
{
    /// <summary>推进 Buff 计时、叠层和片段生命周期。</summary>
    public sealed class BuffInstance
    {
        public BuffConfig Config { get; }
        public SkillContext Source { get; }
        public IBuffHost Target { get; }
        public int AgeFrames { get; private set; }
        public int RemainingFrames { get; private set; }
        public int Stacks { get; private set; } = 1;
        public bool IsActive { get; private set; } = true;

        internal object SourceKey { get; }
        private readonly List<BuffClip> clips = new();
        private readonly BuffContext context;

        internal BuffInstance(BuffConfig config, SkillContext source, object sourceKey, IBuffHost target, ISkillTarget formulaTarget)
        {
            Config = config;
            Source = source;
            SourceKey = sourceKey;
            Target = target;
            context = new BuffContext(this, formulaTarget);
            RemainingFrames = Math.Max(1, config.DurationFrames);

            foreach (BuffClipConfig clipConfig in config.Clips)
            {
                BuffClip clip = clipConfig?.CreateClip();
                if (clip != null)
                    clips.Add(clip);
            }
        }

        internal void Refresh()
        {
            if (Config.StackPolicy == BuffStackPolicy.Ignore)
                return;

            // 只重置到期倒计时，运行帧数和周期片段的触发节奏保持连续。
            RemainingFrames = Math.Max(1, Config.DurationFrames);
            if (Config.StackPolicy != BuffStackPolicy.StackAndRefresh || Stacks >= Math.Max(1, Config.MaxStacks))
                return;

            int previousStacks = Stacks++;
            foreach (BuffClip clip in clips)
            {
                if (!IsActive)
                    break;
                clip.NotifyStacksChanged(context, previousStacks);
            }
        }

        internal void Tick()
        {
            foreach (BuffClip clip in clips)
            {
                if (!IsActive)
                    return;
                clip.Tick(context);
            }

            if (!IsActive)
                return;

            AgeFrames++;
            RemainingFrames--;
            foreach (BuffClip clip in clips)
            {
                if (!IsActive)
                    break;
                clip.EndFrame(context);
            }
        }

        internal void Finish(BuffRemovalReason reason)
        {
            IsActive = false;
            List<Exception> errors = null;

            // 先结束仍活跃的持续片段，再触发对应移除原因的离场片段。
            foreach (BuffClip clip in clips)
            {
                try
                {
                    clip.Exit(context, reason);
                }
                catch (Exception error)
                {
                    (errors ??= new List<Exception>()).Add(error);
                }
            }

            BuffTrigger trigger = reason switch
            {
                BuffRemovalReason.Expired => BuffTrigger.Expired,
                BuffRemovalReason.Dispelled => BuffTrigger.Dispelled,
                _ => BuffTrigger.Removed
            };

            foreach (BuffClip clip in clips)
            {
                try
                {
                    clip.TriggerOnRemoval(context, trigger, reason);
                }
                catch (Exception error)
                {
                    (errors ??= new List<Exception>()).Add(error);
                }
            }

            if (errors != null)
                throw new AggregateException(errors);
        }
    }
}
