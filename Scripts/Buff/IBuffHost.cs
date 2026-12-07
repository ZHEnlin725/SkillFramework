namespace SkillFramework
{
    /// <summary>代表一个已注册的 Buff 片段资源，可撤销修改或回收表现。</summary>
    public interface IBuffClipHandle
    {
        void Release();
    }

    /// <summary>由项目实现，将 Buff 的执行结果接入目标的属性、战斗和表现系统。</summary>
    public interface IBuffHost
    {
        void Damage(BuffInstance buff, int amount);
        void Heal(BuffInstance buff, int amount);
        /// <summary>添加本次属性修改，返回能撤销该次修改的句柄。</summary>
        IBuffClipHandle AddAttribute(BuffInstance buff, string key, float amount);
        /// <summary>启动特效，返回能停止或回收该次特效的句柄。</summary>
        IBuffClipHandle PlayEffect(BuffInstance buff, string key);
        void OnEvent(BuffInstance buff, string key);
    }

    /// <summary>技能可通过此接口取得施法者或命中目标的 Buff 控制器。</summary>
    public interface IBuffReceiver
    {
        BuffController Buffs { get; }
    }
}
