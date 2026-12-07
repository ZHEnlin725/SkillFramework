using System;
using SkillFramework;

[Serializable]
public abstract class SkillRangeDetectorConfig
{
    public virtual ISkillRangeDetector CreateDetector() => null;
}
