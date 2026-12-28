namespace Pulsebar.Core.Measurements;

public sealed record Component
{
    public Component(ComponentKind kind, string id, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Kind = kind;
        Id = id;
        Name = name;
    }

    public ComponentKind Kind { get; }

    public string Id { get; }

    public string Name { get; }
}
