using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace SkillFramework
{
    [Serializable]
    [SkillNodeAlias("Movement")]
    public sealed class MovementSkillNodeConfig : SkillNodeConfig
    {
        [SerializeReference] private ISkillVector directionValue;
        [SerializeField, HideInInspector, FormerlySerializedAs("OffsetDirection")] private Vector3 legacyOffsetDirection;

        public ISkillVector OffsetDirection
        {
            get => directionValue ?? new UnitySkillVector(legacyOffsetDirection);
            set => directionValue = value;
        }

        [SerializeReference] private ISkillScalar distanceValue;
        [SerializeField, HideInInspector, FormerlySerializedAs("OffsetDistance")] private float legacyOffsetDistance;

        public ISkillScalar OffsetDistance
        {
            get => distanceValue ?? new FloatSkillScalar(legacyOffsetDistance);
            set => distanceValue = value;
        }
    }
}
