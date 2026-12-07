using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SkillFramework
{
    public enum FormulaOperator
    {
        Add,
        Subtract,
        Multiply,
        Divide
    }

    [Serializable]
    [MovedFrom(true, "SkillFramework", "Assembly-CSharp", "SkillDamageExpression")]
    public abstract class FormulaExpression
    {
        public abstract float Evaluate(FormulaContext context);
    }

    [Serializable]
    [MovedFrom(true, "SkillFramework", "Assembly-CSharp", "SkillConstantExpression")]
    public sealed class FormulaConstantExpression : FormulaExpression
    {
        public float Value;

        public override float Evaluate(FormulaContext context)
        {
            return Value;
        }
    }

    [Serializable]
    [MovedFrom(true, "SkillFramework", "Assembly-CSharp", "SkillValueExpression")]
    public sealed class FormulaValueExpression : FormulaExpression
    {
        public SkillValueKey Key;

        public override float Evaluate(FormulaContext context)
        {
            return context.GetValue(Key);
        }
    }

    [Serializable]
    [MovedFrom(true, "SkillFramework", "Assembly-CSharp", "SkillBinaryExpression")]
    public sealed class FormulaBinaryExpression : FormulaExpression
    {
        public FormulaOperator Operator;

        [SerializeReference]
        public FormulaExpression Left;

        [SerializeReference]
        public FormulaExpression Right;

        public override float Evaluate(FormulaContext context)
        {
            float left = Left != null ? Left.Evaluate(context) : 0f;
            float right = Right != null ? Right.Evaluate(context) : 0f;

            return Operator switch
            {
                FormulaOperator.Add => left + right,
                FormulaOperator.Subtract => left - right,
                FormulaOperator.Multiply => left * right,
                FormulaOperator.Divide => Mathf.Approximately(right, 0f) ? 0f : left / right,
                _ => 0f
            };
        }
    }
}
