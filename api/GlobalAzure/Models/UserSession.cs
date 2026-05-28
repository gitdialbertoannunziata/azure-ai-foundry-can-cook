namespace GlobalAzure.Models;

// Junction table for many-to-many relationship between User and Session
// Also stores a counter for how many times a user has chosen a session
public class UserSession
{
    public int UserId { get; set; }
    public int SessionId { get; set; }
    public int ChoiceCounter { get; set; } = 0;
    
    // Navigation properties
    public User? User { get; set; }
    public Session? Session { get; set; }
}
