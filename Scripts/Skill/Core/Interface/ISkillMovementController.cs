namespace SkillFramework
{
    public interface ISkillMovementController
    {
        void Move(SkillContext context, SkillMoveRequest request);
    }
}
