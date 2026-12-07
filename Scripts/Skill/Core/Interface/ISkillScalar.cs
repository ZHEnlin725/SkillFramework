namespace SkillFramework
{
    public interface ISkillScalar
    {
    }

    public interface ISkillScalar<out T> : ISkillScalar
    {
        T Value { get; }
    }
}
