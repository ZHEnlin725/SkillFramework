namespace SkillFramework
{
    public interface ISkillInputSource
    {
        /// <summary>查询当前逻辑帧的按下边沿。多次查询同一动作应得到相同结果。</summary>
        bool WasPressed(string actionId);
    }
}
