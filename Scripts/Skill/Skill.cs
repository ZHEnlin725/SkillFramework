using System;
using System.Collections.Generic;

namespace SkillFramework
{
    public sealed class Skill
    {
        public SkillConfig Config { get; }
        public SkillContext Context { get; }
        public int CurrentFrameId { get; private set; }
        public bool IsPlaying { get; private set; }
        public int CooldownFrames { get; }
        public int RemainingCooldownFrames { get; private set; }
        public bool IsCoolingDown => RemainingCooldownFrames > 0;

        private readonly List<ISkillNode> nodes;
        private readonly int durationFrames;
        private bool stopping;

        public Skill(SkillConfig config, SkillContext context)
        {
            Config = config;
            Context = context;
            CooldownFrames = config != null ? config.CooldownFrames : 0;
            durationFrames = config != null && config.DurationFrames >= 1
                ? config.DurationFrames
                : 1;
            nodes = SkillNodeFactory.CreateNodes(config);
        }

        public bool CanUse()
        {
            return !IsPlaying && !IsCoolingDown && !stopping;
        }

        public void Play()
        {
            Reset();
            CurrentFrameId = 0;
            Context.CurrentFrameId = 0;
            Context.ClearNodeResults();
            IsPlaying = true;
            RemainingCooldownFrames = CooldownFrames;
        }

        public void Stop()
        {
            if (!IsPlaying)
                return;

            IsPlaying = false;
            stopping = true;
            try
            {
                foreach (ISkillNode node in nodes)
                    (node as SkillNode)?.Interrupt(Context);
            }
            finally
            {
                stopping = false;
            }
        }

        public void Reset()
        {
            if (stopping)
                return;

            Stop();
            CurrentFrameId = 0;
            Context.CurrentFrameId = 0;
            Context.HasPendingCombo = false;

            for (int i = 0; i < nodes.Count; i++)
            {
                nodes[i].Reset();
            }
        }

        public void Tick()
        {
            if (!IsPlaying) return;
            Context.CurrentFrameId = CurrentFrameId++;

            var allFinished = true;
            for (int i = 0; i < nodes.Count && IsPlaying; i++)
            {
                nodes[i].Tick(Context);
                if (!nodes[i].IsFinished)
                    allFinished = false;
            }

            if (allFinished || CurrentFrameId >= durationFrames)
            {
                Stop();
            }
        }

        public void UpdateCooldown()
        {
            if (!IsCoolingDown)
            {
                return;
            }

            RemainingCooldownFrames--;
            if (RemainingCooldownFrames <= 0 && !IsPlaying)
            {
                Reset();
            }
        }
    }
}