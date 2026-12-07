namespace SkillFramework
{
    public interface ISkillAnimationPlayer
    {
        void Play(SkillContext context, string animationName, bool loop, float speed = 1f);
        
        float GetAnimationDuration(string animationName);
    }
}
