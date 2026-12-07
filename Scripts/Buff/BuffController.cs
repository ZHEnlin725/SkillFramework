using System;
using System.Collections.Generic;

namespace SkillFramework
{
    /// <summary>管理单个目标的 Buff，由战斗逻辑每帧调用 Tick 推进。</summary>
    public sealed class BuffController
    {
        private readonly IBuffHost host;
        private readonly List<BuffInstance> active = new();
        private readonly List<BuffInstance> tickBuffer = new();
        private bool ticking;
        private bool clearing;

        public BuffController(IBuffHost host)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
        }

        public IReadOnlyList<BuffInstance> Active => active;

        /// <summary>按配置和来源查找已有实例，未匹配时创建从第 0 帧开始的实例。</summary>
        public BuffInstance Apply(BuffConfig config, SkillContext source, object sourceKey = null, ISkillTarget formulaTarget = null)
        {
            if (config == null || clearing)
                return null;

            // 项目可传入稳定的实体标识。未指定时优先按技能持有者区分来源。
            sourceKey ??= (object)source?.Owner ?? source;
            foreach (BuffInstance instance in active)
            {
                bool sameBuff = config.BuffId == 0 ? instance.Config == config : instance.Config.BuffId == config.BuffId;
                if (sameBuff && (config.ShareStacksAcrossSources || Equals(instance.SourceKey, sourceKey)))
                {
                    instance.Refresh();
                    return instance;
                }
            }

            BuffInstance applied = new(config, source, sourceKey, host, formulaTarget);
            active.Add(applied);
            return applied;
        }

        public void Tick()
        {
            if (ticking)
                throw new InvalidOperationException("BuffController.Tick cannot be called recursively.");

            ticking = true;
            // 回调可能施加或移除 Buff。只处理本帧开始时已存在且仍生效的实例。
            tickBuffer.AddRange(active);
            try
            {
                foreach (BuffInstance instance in tickBuffer)
                {
                    if (!instance.IsActive)
                        continue;

                    try
                    {
                        instance.Tick();
                    }
                    finally
                    {
                        if (instance.IsActive && instance.RemainingFrames == 0)
                            Remove(instance, BuffRemovalReason.Expired);
                    }
                }
            }
            finally
            {
                tickBuffer.Clear();
                ticking = false;
            }
        }

        public bool Remove(BuffInstance instance, BuffRemovalReason reason = BuffRemovalReason.Dispelled)
        {
            // 先从列表摘除，再执行清理和回调，避免同一实例被重复移除。
            if (!active.Remove(instance))
                return false;

            instance.Finish(reason);
            return true;
        }

        public void Clear()
        {
            if (clearing)
                return;

            // 清空期间拒绝回调中新增的 Buff，并在尝试清理所有实例后汇总异常。
            clearing = true;
            List<Exception> errors = null;
            try
            {
                while (active.Count > 0)
                {
                    try
                    {
                        Remove(active[0], BuffRemovalReason.Removed);
                    }
                    catch (Exception error)
                    {
                        (errors ??= new List<Exception>()).Add(error);
                    }
                }
            }
            finally
            {
                clearing = false;
            }

            if (errors != null)
                throw new AggregateException(errors);
        }
    }
}
