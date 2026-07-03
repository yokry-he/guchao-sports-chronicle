namespace GuchaoSportsChronicle.Rules
{
    /// <summary>
    /// 首发运动类型。枚举值会进入存档、埋点和服务端规则协议，后续新增时只追加不重排。
    /// </summary>
    public enum SportKind
    {
        Basketball = 0,
        Football = 1,
        Volleyball = 2,
        TrackAndField = 3
    }
}
