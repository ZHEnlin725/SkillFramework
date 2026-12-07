namespace SkillFramework
{
    public interface ISkillVector
    {
    }

    public interface ISkillVector<out T> : ISkillVector
    {
        T Value { get; }
    }
}
