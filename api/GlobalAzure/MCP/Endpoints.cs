using System;
using System.ComponentModel;
using GlobalAzure.Data;
using GlobalAzure.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;

namespace GlobalAzure.mcp;

[McpServerToolType]
public static class Endpoint
{
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/users/sessions-choice", Handler)
            .WithName("ChooseSessions")
            .WithTags("User Sessions")
            .WithSummary("Record user's sessions choice")
            .WithDescription("Records or increments the counter for sessions chosen by a user")
        .Produces(200)
        .Produces(404);

        return app;
    }

    [McpServerTool(Name = "set-sessions-by-conversation-id"), Description("Register or update user's sessions choice based on conversation ID")]
    private static async Task<IResult> Handler([FromServices] ApplicationDbContext db, [AsParameters] ChooseSessionRequest request, ILogger<Program> logger, CancellationToken token)
    {
        // Validate user exists
        logger.LogInformation("Received session choice request for ConversationId: {ConversationId} with Sessions: {Sessions}", request.ConversationId, string.Join(", ", request.Sessions));

        var userExists = await db.Users.AnyAsync(u => u.ConversationId == request.ConversationId, cancellationToken: token);
        var user = await db.Users.FirstOrDefaultAsync(u => u.ConversationId == request.ConversationId, cancellationToken: token) ?? await db.Users.FirstAsync(cancellationToken: token);
        
        user.ConversationClosed = true;

        foreach (var sessionId in request.Sessions)
        {
            // Validate session exists
            var sessionExists = await db.Sessions.AnyAsync(s => s.Id == sessionId, cancellationToken: token);
            if (!sessionExists)
            {
                return Results.NotFound(new { error = $"Session with ID {sessionId} not found" });
            }
            var userSession = await db.UserSessions
            .FirstOrDefaultAsync(us => us.UserId == user.Id && us.SessionId == sessionId, cancellationToken: token);

            if (userSession == null)
            {
                // Create new UserSession
                userSession = new UserSession
                {
                    UserId = user.Id,
                    SessionId = sessionId,
                    ChoiceCounter = 1
                };
                db.UserSessions.Add(userSession);
            }
            else
            {
                // Increment counter
                userSession.ChoiceCounter++;
            }
        }


        await db.SaveChangesAsync(token);

        return Results.Ok(new
        {
            userId = user.Id,
            message = "Sessions choice recorded successfully"
        });

    }


    public record ChooseSessionRequest(string ConversationId, List<int> Sessions);
}
