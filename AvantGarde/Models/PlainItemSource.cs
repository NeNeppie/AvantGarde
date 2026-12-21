using AvantGarde.Utilities;

namespace AvantGarde.Models;

public abstract class PlainItemSource(SourceType sourceType)
{
    public SourceType SourceType { get; protected init; } = sourceType;
    public uint Icon { get; protected init; }

    public abstract string GetInfo();
    public virtual string? GetTooltip() => null;
    public virtual void OnClick() { }
}
