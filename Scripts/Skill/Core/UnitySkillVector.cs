using System;
using UnityEngine;

namespace SkillFramework
{
    [Serializable]
    public sealed class UnitySkillVector : ISkillVector<Vector3>
    {
        [SerializeField] private Vector3 value;

        public UnitySkillVector() { }

        public UnitySkillVector(Vector3 value)
        {
            this.value = value;
        }

        public Vector3 Value => value;
    }
}
