# Notes Backend (Personal Notes API)

A minimal ASP.NET Core (net8.0) REST API that provides CRUD operations for personal notes with SQLite persistence.

## Run

- Dev profile runs at http://localhost:3001
- Swagger UI available at: http://localhost:3001/docs
- OpenAPI JSON: http://localhost:3001/openapi.json

Use `dotnet run` from this directory if running locally.

## Endpoints

Base URL: `/api/notes`

- GET `/api/notes`
  - 200 OK: `[Note]`

- GET `/api/notes/{id}`
  - 200 OK: `Note`
  - 404 Not Found

- POST `/api/notes`
  - Body:
    ```
    { "title": "string (<=200 chars, required)", "content": "string (required)" }
    ```
  - 201 Created: `Note`
  - 400 Validation Problem

- PUT `/api/notes/{id}`
  - Body (partial update):
    ```
    { "title": "string (<=200 chars, optional)", "content": "string (optional)" }
    ```
  - 200 OK: `Note`
  - 404 Not Found
  - 400 Validation Problem

- DELETE `/api/notes/{id}`
  - 204 No Content
  - 404 Not Found

## Models

- Note: `{ id, title, content, createdAtUtc, updatedAtUtc }`
- CreateNoteRequest: `{ title, content }`
- UpdateNoteRequest: `{ title?, content? }`

## Persistence

- SQLite file `notes.db` created in the application directory automatically.
- Auto-creates table and seeds two sample notes if database is empty.

## CORS

- Fully open CORS policy for ease of local development and integration.

## Health

- GET `/` -> `{ "message": "Healthy" }`

```
Seeded example notes are available after first start and visible via GET /api/notes or Swagger UI.
```
