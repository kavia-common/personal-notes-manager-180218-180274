using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using NotesBackend.Models;
using NotesBackend.Repositories;

var builder = WebApplication.CreateBuilder(args);

// App metadata for OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiDocument(config =>
{
    config.Title = "Personal Notes API";
    config.Version = "v1";
    config.Description = "REST API for creating, reading, updating, and deleting personal notes.";
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.SetIsOriginAllowed(_ => true)
              .AllowCredentials()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Configure SQLite connection string
// The DB file will be created in the application directory: notes.db
var dbPath = Path.Combine(AppContext.BaseDirectory, "notes.db");
var connectionString = $"Data Source={dbPath};Cache=Shared";

// Register repository as singleton
builder.Services.AddSingleton<INotesRepository>(_ => new NotesRepository(connectionString));

var app = builder.Build();

// Ensure DB exists and seed data
var repo = app.Services.GetRequiredService<INotesRepository>();
repo.EnsureDatabase();
repo.SeedIfEmpty();

// Use CORS
app.UseCors("AllowAll");

// Configure OpenAPI/Swagger
app.UseOpenApi();
app.UseSwaggerUi(config =>
{
    config.Path = "/docs";
});

// Health check endpoint
app.MapGet("/", () => Results.Ok(new { message = "Healthy" }))
   .WithTags("Health")
   .WithSummary("Health check")
   .WithDescription("Returns a simple healthy status payload.");

// Routes: Notes CRUD

// PUBLIC_INTERFACE
app.MapGet("/api/notes", (INotesRepository repository) =>
{
    /*
      Returns a list of notes.
      Response: 200 OK with array of Note objects.
    */
    var items = repository.GetAll();
    return Results.Ok(items);
})
.WithTags("Notes")
.WithSummary("List notes")
.WithDescription("Retrieve all notes, ordered by last updated descending.")
.Produces<IEnumerable<Note>>(StatusCodes.Status200OK);

// PUBLIC_INTERFACE
app.MapGet("/api/notes/{id:int}", (int id, INotesRepository repository) =>
{
    /*
      Returns a note by id.
      Params: id (int)
      Response: 200 OK with Note or 404 Not Found
    */
    var note = repository.GetById(id);
    return note is null ? Results.NotFound(new { message = $"Note {id} not found" }) : Results.Ok(note);
})
.WithTags("Notes")
.WithSummary("Get note by id")
.WithDescription("Retrieve a single note by its identifier.")
.Produces<Note>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

// PUBLIC_INTERFACE
app.MapPost("/api/notes", (CreateNoteRequest request, INotesRepository repository) =>
{
    /*
      Create a note.
      Body: CreateNoteRequest { title, content }
      Response: 201 Created with Note
    */
    // Basic validation
    if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 200)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["title"] = new [] { "Title is required and must be at most 200 characters." }
        });
    }
    if (string.IsNullOrWhiteSpace(request.Content))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["content"] = new [] { "Content is required." }
        });
    }

    var created = repository.Create(request);
    return Results.Created($"/api/notes/{created.Id}", created);
})
.WithTags("Notes")
.WithSummary("Create note")
.WithDescription("Create a new note with a title and content.")
.Produces<Note>(StatusCodes.Status201Created)
.ProducesValidationProblem();

// PUBLIC_INTERFACE
app.MapPut("/api/notes/{id:int}", (int id, UpdateNoteRequest request, INotesRepository repository) =>
{
    /*
      Update a note by id.
      Body: UpdateNoteRequest { title?, content? }
      Response: 200 OK with updated Note or 404 Not Found
    */
    if (request.Title is string t && t.Length > 200)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["title"] = new [] { "Title must be at most 200 characters." }
        });
    }

    var updated = repository.Update(id, request);
    return updated is null
        ? Results.NotFound(new { message = $"Note {id} not found" })
        : Results.Ok(updated);
})
.WithTags("Notes")
.WithSummary("Update note")
.WithDescription("Update an existing note's title and/or content by id.")
.Produces<Note>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.ProducesValidationProblem();

// PUBLIC_INTERFACE
app.MapDelete("/api/notes/{id:int}", (int id, INotesRepository repository) =>
{
    /*
      Delete a note by id.
      Response: 204 No Content or 404 Not Found
    */
    var deleted = repository.Delete(id);
    return deleted ? Results.NoContent() : Results.NotFound(new { message = $"Note {id} not found" });
})
.WithTags("Notes")
.WithSummary("Delete note")
.WithDescription("Delete a note by id.")
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound);

app.Run();