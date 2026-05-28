namespace GlobalAzure.Models;

public class Speaker
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Photo { get; set; }
    
    // Navigation property
    public ICollection<Session> Sessions { get; set; } = [];
}
