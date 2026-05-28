namespace GlobalAzure.Models;

public class Session
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int SpeakerId { get; set; }
    
    // Navigation properties
    public Speaker? Speaker { get; set; }
    public ICollection<UserSession> UserSessions { get; set; } = [];
}
