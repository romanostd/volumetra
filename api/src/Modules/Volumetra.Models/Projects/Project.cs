using Volumetra.Models.Importing;

namespace Volumetra.Models.Projects;

internal sealed class Project
{
    public const int MaxModels = 10;
    public const int MaxNameLength = 100;

    private Project()
    {
    }

    public Project(Guid id, Guid visitorId) => (Id, VisitorId) = (id, visitorId);

    public Guid Id { get; private set; }
    public Guid VisitorId { get; private set; }
    public string Name { get; private set; } = "";
    public List<Guid> ModelIds { get; private set; } = [];
    public bool CountRepetitions { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }

    public void Define(string name, IReadOnlyList<Import> models, bool countRepetitions)
    {
        if (models.Count is 0 or > MaxModels)
        {
            throw new ArgumentOutOfRangeException(nameof(models), models.Count, null);
        }

        Name = name;
        ModelIds = [.. models.Select(model => model.Id)];
        CountRepetitions = countRepetitions;
        ExpiresAt = models.Min(model => model.ExpiresAt);
    }
}
