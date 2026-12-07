using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace SkillFramework
{
    [Serializable]
    [SkillNodeAlias("Range Detection")]
    public sealed class RangeDetectionSkillNodeConfig : SkillNodeConfig
    {
        [SerializeReference] private ISkillVector offsetValue;
        [SerializeField, HideInInspector, FormerlySerializedAs("Offset")] private Vector3 legacyOffset;

        public ISkillVector Offset
        {
            get => offsetValue ?? new UnitySkillVector(legacyOffset);
            set => offsetValue = value;
        }

        [SerializeReference] private ISkillScalar radiusValue;
        [SerializeField, HideInInspector, FormerlySerializedAs("Radius")] private float legacyRadius;

        public ISkillScalar Radius
        {
            get => radiusValue ?? new FloatSkillScalar(legacyRadius);
            set => radiusValue = value;
        }

        public SkillTargetType TargetType = SkillTargetType.Enemy;

        [SerializeReference]
        public SkillRangeDetectorConfig RangeDetectorConfig;
    }
}
