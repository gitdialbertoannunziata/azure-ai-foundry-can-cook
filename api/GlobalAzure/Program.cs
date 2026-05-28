using Microsoft.EntityFrameworkCore;
using GlobalAzure.Data;
using GlobalAzure.Models;
using Azure.AI.Projects;
using Azure.AI.Projects.OpenAI;
using Azure.Identity;
using GlobalAzure.Utils;
using GlobalAzure.mcp;

var builder = WebApplication.CreateBuilder(args);
// Add services to the container.

// Add DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add CORS if needed
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Add Swagger/OpenAPI
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Version = "v1",
        Title = "Global Azure API",
        Description = "API for Global Azure conference app"
    });
});

builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// Apply pending migrations on startup
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.Migrate();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");

// Enable Swagger UI
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Global Azure API v1");
    options.RoutePrefix = string.Empty; // Set Swagger UI at the app root
});


// API: Verify OTP and authenticate user
app.MapPost("/api/otp/verify", async (VerifyOtpRequest request, ApplicationDbContext db) =>
{
    // Find the OTP
    var otp = await db.OneTimePasswords
        .Where(o => o.Code == request.Code && o.Email == request.Email)
        .FirstOrDefaultAsync();

    if (otp == null)
    {
        return Results.BadRequest(new { error = "Invalid OTP code" });
    }

    if (!otp.IsValid())
    {
        return Results.BadRequest(new { error = "OTP has expired or has already been used" });
    }

    // Mark OTP as used
    otp.IsUsed = true;
    otp.UsedAt = DateTime.UtcNow;
    db.OneTimePasswords.Update(otp);

    // Find or create user
    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
    if (user == null)
    {
        user = new User { Email = request.Email };
        db.Users.Add(user);
    }


    await db.SaveChangesAsync();

    return Results.Ok(new { userId = user.Id, email = user.Email, conversationId = user.ConversationId, message = "Authentication successful" });
})
.WithName("VerifyOtp")
.WithTags("Authentication")
.WithSummary("Verify OTP and authenticate user")
.WithDescription("Verifies the OTP code and creates/returns the user")
.Produces(200)
.Produces(400);

// API 1: Check if user exists by email
app.MapPost("/api/users/validate", async (ValidateUserRequest request, ApplicationDbContext db, IHostEnvironment env, IConfiguration config) =>
{
    var smtpHost = config["Smtp:Host"];
    var smtpPort = int.Parse(config["Smtp:Port"] ?? "587");
    var smtpUsername = config["Smtp:Username"];
    var smtpPassword = config["Smtp:Password"];
    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);


    if (user == null)
    {
        return Results.StatusCode(403); // Forbidden
    }

    if (user.ConversationClosed)
    {
        return Results.StatusCode(400); // Bad Request
    }
    if ( await db.OneTimePasswords
        .CountAsync(o => o.Email == request.Email) > 3)
    {
        return Results.StatusCode(429); // Too Many Requests - too many OTP requests for this email
    }


    // Generate a 6-digit OTP
    var otpCode = OtpGenerator.GenerateOtp();
    var otp = new OneTimePassword(request.Email, otpCode, expirationMinutes: 60);

    db.OneTimePasswords.Add(otp);
    await db.SaveChangesAsync();

    if (env.IsDevelopment())
    {
        Console.WriteLine($"Generated OTP for {request.Email}: {otpCode}");
    }
    else
    {
        // send mail via SMTP 
        var smtpClient = new System.Net.Mail.SmtpClient(smtpHost)
        {
            Port = smtpPort,
            Credentials = new System.Net.NetworkCredential(smtpUsername, smtpPassword),
            EnableSsl = true,
        };
        var mailMessage = new System.Net.Mail.MailMessage
        {
            From = new System.Net.Mail.MailAddress(smtpUsername),
            Subject = "Your OTP Code",
            Body = $"Your OTP code is: {otpCode}",
            IsBodyHtml = false,
        };
        mailMessage.To.Add(request.Email);
        await smtpClient.SendMailAsync(mailMessage);
    }

    return Results.Ok(new { userId = user.Id, email = user.Email, conversationId = user.ConversationId });
})
.WithName("ValidateUser")
.WithTags("Users")
.WithSummary("Validate user by email")
.WithDescription("Checks if a user exists by email and if their conversation is still open")
.Produces(200)
.Produces(400)
.Produces(403);


// API 2: Start Foundry Flow (placeholder implementation)
app.MapPost("/api/foundry/start", async (ValidateUserRequest request, ApplicationDbContext db, IConfiguration config) =>
{
    var projectEndpoint = config["Foundry:Endpoint"]!;
    var agentName = config["Foundry:Agent"];
    var agentVersion = config["Foundry:Version"];
    const string userMessage = "Hi scelta-sale";

    if (db.Users.All(u => u.Email != request.Email))
    {
        return Results.BadRequest(new { error = "User not found" });
    }
    if (db.OneTimePasswords.Any(o => o.Email == request.Email && o.ExpiresAt > DateTime.UtcNow) == false)
    {
        return Results.Unauthorized();
    }
    if (db.Users.First(x => x.Email == request.Email).ConversationClosed)
    {
        return Results.BadRequest(new { error = "Conversation is closed" });
    }

    // Connect to your project using the endpoint from your project page
    AIProjectClient projectClient = new(endpoint: new Uri(projectEndpoint), tokenProvider: new DefaultAzureCredential());

    ProjectConversation conversation = projectClient.OpenAI.Conversations.CreateProjectConversation();
    db.Users.First(x => x.Email == request.Email).ConversationId = conversation.Id;
    await db.SaveChangesAsync();
    AgentReference agentReference = new(name: agentName, version: agentVersion);
    ProjectResponsesClient responseClient = projectClient.OpenAI.GetProjectResponsesClientForAgent(agentReference, conversation.Id);

    var response = responseClient.CreateResponse(userMessage);
    var markDown = OutputHelper.PrintResponse(response);
    var html = Markdig.Markdown.ToHtml(markDown);

    return Results.Ok(new
    {
        conversationId = response.Value.ConversationOptions.ConversationId,
        message = html
    });
})
.WithName("StartFoundryFlow")
.WithTags("Foundry")
.WithSummary("Start a new Foundry conversation")
.WithDescription("Initializes a new conversation with the Azure AI Foundry agent")
.Produces(200);

app.MapPost("/api/foundry/message", async (MessageRequest request, ApplicationDbContext db, IConfiguration config) =>
{
    var projectEndpoint = config["Foundry:Endpoint"]!;
    var agentName = config["Foundry:Agent"];
    var agentVersion = config["Foundry:Version"];

    if (string.IsNullOrEmpty(request.ConversationId))
    {
        return Results.BadRequest(new { error = "Conversation ID is required" });
    }
    if (db.Users.All(u => u.ConversationId != request.ConversationId))
    {
        return Results.BadRequest(new { error = "Invalid Conversation ID" });
    }
    var user = db.Users.First(x => x.ConversationId == request.ConversationId);
    if (user.ConversationClosed)
    {
        return Results.BadRequest(new { error = "Conversation is closed" });
    }
    if (db.OneTimePasswords.Any(o => o.Email == user.Email && o.ExpiresAt > DateTime.UtcNow) == false)
    {
        return Results.Unauthorized();
    }

    // Connect to your project using the endpoint from your project page
    AIProjectClient projectClient = new(endpoint: new Uri(projectEndpoint), tokenProvider: new DefaultAzureCredential());

    ProjectConversation conversation = projectClient.OpenAI.Conversations.GetProjectConversation(request.ConversationId);
    AgentReference agentReference = new(name: agentName, version: agentVersion);
    ProjectResponsesClient responseClient = projectClient.OpenAI.GetProjectResponsesClientForAgent(agentReference, conversation.Id);

    var response = responseClient.CreateResponse(request.Message);
    var markDown = OutputHelper.PrintResponse(response);
    var html = Markdig.Markdown.ToHtml(markDown);

    await Task.Delay(500); // let the user see the message before closing the conversation
    var converation = await db.Users.AsNoTracking().FirstAsync(x => x.ConversationId == request.ConversationId, cancellationToken: CancellationToken.None);
    return Results.Ok(new
    {
        conversationId = request.ConversationId,
        message = html,
        done = converation.ConversationClosed
    });
})
.WithName("SendMessageToFoundryFlow")
.WithTags("Foundry")
.WithSummary("Send a message to Foundry conversation")
.WithDescription("Sends a user message to an existing Foundry conversation and returns the agent's response")
.Produces(200);



// app.MapPost("/api/foundry/check-message", async (CheckResponseRequest request) =>
// {
//     const string projectEndpoint = "https://aannunziata-7740-resource.services.ai.azure.com/api/projects/aannunziata-7740";
//     const string agentName = "scelta-sale";
//     const string agentVersion = "61";

//     // Connect to your project using the endpoint from your project page
//     AIProjectClient projectClient = new(endpoint: new Uri(projectEndpoint), tokenProvider: new DefaultAzureCredential(includeInteractiveCredentials: true));

//     ProjectConversation conversation = projectClient.OpenAI.Conversations.GetProjectConversation(request.ConversationId);
//     AgentReference agentReference = new(name: agentName, version: agentVersion);
//     ProjectResponsesClient responseClient = projectClient.OpenAI.GetProjectResponsesClientForAgent(agentReference, conversation.Id);
//     var response = responseClient.GetProjectResponses(agent: agentReference, conversationId: request.ConversationId, 1, after: request.ResponseId);
//     if (response.Any() == false)
//     {
//         return Results.NotFound(new { error = "No responses found for this conversation" });
//     }
//     var markDown = OutputHelper.PrintResponse(response.First());
//     var html = Markdig.Markdown.ToHtml(markDown);   


//     return Results.Ok(new
//     {
//         conversationId = request.ConversationId,
//         message = html
//     });
// })
// .WithName("CheckMessageInFoundryFlow")
// .WithTags("Foundry")
// .WithSummary("Check a message in Foundry conversation")
// .WithDescription("Checks a user message in an existing Foundry conversation and returns the agent's response")
// .Produces(200);


// // Helper endpoints for CRUD operations

// // Get all users
// app.MapGet("/api/users", async (ApplicationDbContext db) =>
//     await db.Users.ToListAsync())
// .WithName("GetUsers")
// .WithTags("Users")
// .WithSummary("Get all users")
// .WithDescription("Retrieves a list of all registered users")
// .Produces<List<User>>(200);

// // Create user
// app.MapPost("/api/users", async (CreateUserRequest request, ApplicationDbContext db) =>
// {
//     var existingUser = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
//     if (existingUser != null)
//     {
//         return Results.BadRequest(new { error = "User with this email already exists" });
//     }

//     var user = new User { Email = request.Email };
//     db.Users.Add(user);
//     await db.SaveChangesAsync();

//     return Results.Created($"/api/users/{user.Id}", user);
// })
// .WithName("CreateUser")
// .WithTags("Users")
// .WithSummary("Create a new user")
// .WithDescription("Creates a new user with the specified email address")
// .Produces<User>(201)
// .Produces(400);

// // Get all sessions
// app.MapGet("/api/sessions", async (ApplicationDbContext db) =>
//     await db.Sessions.Include(s => s.Speaker).ToListAsync())
// .WithName("GetSessions")
// .WithTags("Sessions")
// .WithSummary("Get all sessions")
// .WithDescription("Retrieves a list of all conference sessions with speaker details")
// .Produces<List<Session>>(200);

// // Create session
// app.MapPost("/api/sessions", async (CreateSessionRequest request, ApplicationDbContext db) =>
// {
//     var speakerExists = await db.Speakers.AnyAsync(s => s.Id == request.SpeakerId);
//     if (!speakerExists)
//     {
//         return Results.BadRequest(new { error = "Speaker not found" });
//     }

//     var session = new Session 
//     { 
//         Name = request.Name,
//         SpeakerId = request.SpeakerId
//     };
//     db.Sessions.Add(session);
//     await db.SaveChangesAsync();

//     return Results.Created($"/api/sessions/{session.Id}", session);
// })
// .WithName("CreateSession")
// .WithTags("Sessions")
// .WithSummary("Create a new session")
// .WithDescription("Creates a new conference session for a speaker")
// .Produces<Session>(201)
// .Produces(400);

// // Get all speakers
// app.MapGet("/api/speakers", async (ApplicationDbContext db) =>
//     await db.Speakers.ToListAsync())
// .WithName("GetSpeakers")
// .WithTags("Speakers")
// .WithSummary("Get all speakers")
// .WithDescription("Retrieves a list of all conference speakers")
// .Produces<List<Speaker>>(200);

// // Create speaker
// app.MapPost("/api/speakers", async (CreateSpeakerRequest request, ApplicationDbContext db) =>
// {
//     var speaker = new Speaker 
//     { 
//         Name = request.Name,
//         Photo = request.Photo
//     };
//     db.Speakers.Add(speaker);
//     await db.SaveChangesAsync();

//     return Results.Created($"/api/speakers/{speaker.Id}", speaker);
// })
// .WithName("CreateSpeaker")
// .WithTags("Speakers")
// .WithSummary("Create a new speaker")
// .WithDescription("Creates a new conference speaker")
// .Produces<Speaker>(201);

app.MapEndpoints(); // Map custom endpoints from the Endpoints class

app.MapMcp(pattern: "api/mcp");

app.Run();

// Request/Response DTOs
record ValidateUserRequest(string Email);
record StartFoundryRequest(string FlowName, Dictionary<string, object>? Parameters);
record CreateUserRequest(string Email);
record CreateSessionRequest(string Name, int SpeakerId);
record CreateSpeakerRequest(string Name, string? Photo);
record MessageRequest(string Message, string ConversationId);
record CheckResponseRequest(string ConversationId, string ResponseId);
record VerifyOtpRequest(string Email, string Code);


