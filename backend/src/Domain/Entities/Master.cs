namespace DevMania.Domain.Entities;

public sealed record MasterTrait(string Icon, string Label);

public class Master
{
    private Master()
    {
    }

    public Master(int id, string name, string title, string description, string imageUrl, IEnumerable<MasterTrait> traits)
    {
        Id = id;
        Name = name;
        Title = title;
        Description = description;
        ImageUrl = imageUrl;
        Traits = traits.ToList();
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string ImageUrl { get; private set; } = string.Empty;
    public List<MasterTrait> Traits { get; private set; } = [];
}
