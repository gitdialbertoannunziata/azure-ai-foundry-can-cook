namespace GlobalAzure.Models;

public class User
{
    public int Id { get; set; }
    public required string Email { get; set; }

    public string? ConversationId { get; set; } // Store the conversation ID for Foundry Flow interactions

    public bool ConversationClosed { get; set; } = false; // Track if the conversation has been closed

    //public string? OTP { get; set; } // Store the OTP for user validation
    
    // Navigation property for User-Session relationship (many-to-many)
    public ICollection<UserSession> UserSessions { get; set; } = [];

    
}
