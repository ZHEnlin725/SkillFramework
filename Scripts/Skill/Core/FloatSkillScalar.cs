using System;
using UnityEngine;

namespace SkillFramework
{
    [Serializable]
    public sealed class FloatSkillScalar : ISkillScalar<float>
    {
        [SerializeField] private float value;

        public FloatSkillScalar() { }

        public FloatSkillScalar(float value)
        {
            this.value = value;
        }

        public float Value => value;
    }
}
