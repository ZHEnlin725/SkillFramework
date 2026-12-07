using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace SkillFramework
{
    // 重复施加时，可忽略、重置剩余时间，或在层数上限内叠层并刷新。
    public enum BuffStackPolicy { Ignore, Refresh, StackAndRefresh }
    public enum BuffTrigger { Timeline, Expired, Dispelled, Removed }
    public enum BuffRemovalReason { Expired, Dispelled, Removed }

    [CreateAssetMenu(fileName = "BuffConfig", menuName = "SkillFramework/Buff Config")]
    public sealed class BuffConfig : ScriptableObject, ISerializationCallbackReceiver
    {
        public const string ClipsPropertyName = nameof(clipConfigs);

        // ID 为 0 时，按配置资产本身识别同一种 Buff。
        public int BuffId;
        [Min(1)] public int DurationFrames = 90;
        [Min(1)] public int MaxStacks = 1;
        public BuffStackPolicy StackPolicy;
        // 启用后，同一目标上来自不同来源的同种 Buff 共享层数和剩余时间。
        public bool ShareStacksAcrossSources;

        [SerializeReference] private List<BuffClipConfig> clipConfigs = new();

        public List<BuffClipConfig> Clips => clipConfigs;

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            clipConfigs ??= new List<BuffClipConfig>();
        }
    }
}
