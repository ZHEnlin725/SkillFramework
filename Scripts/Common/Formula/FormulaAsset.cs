using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SkillFramework
{
    [CreateAssetMenu(
        fileName = "Formula",
        menuName = "SkillFramework/Formula",
        order = 0)]
    [MovedFrom(true, "SkillFramework", "Assembly-CSharp", "SkillDamageFormulaAsset")]
    public sealed class FormulaAsset : ScriptableObject, IFormula
    {
        [SerializeReference]
        private FormulaExpression rootExpression;

        public FormulaExpression RootExpression
        {
            get => rootExpression;
            set => rootExpression = value;
        }

        public float Calculate(FormulaContext context)
        {
            return rootExpression != null ? rootExpression.Evaluate(context) : 0f;
        }
    }
}
