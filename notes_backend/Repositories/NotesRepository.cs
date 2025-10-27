using Microsoft.Data.Sqlite;
using NotesBackend.Models;

namespace NotesBackend.Repositories
{
    /// <summary>
    /// Repository for managing notes using SQLite.
    /// </summary>
    public interface INotesRepository
    {
        // PUBLIC_INTERFACE
        IEnumerable<Note> GetAll();
        // PUBLIC_INTERFACE
        Note? GetById(int id);
        // PUBLIC_INTERFACE
        Note Create(CreateNoteRequest request);
        // PUBLIC_INTERFACE
        Note? Update(int id, UpdateNoteRequest request);
        // PUBLIC_INTERFACE
        bool Delete(int id);
        // PUBLIC_INTERFACE
        void EnsureDatabase();
        // PUBLIC_INTERFACE
        void SeedIfEmpty();
    }

    /// <summary>
    /// SQLite implementation of notes repository.
    /// </summary>
    public class NotesRepository : INotesRepository
    {
        private readonly string _connectionString;

        public NotesRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void EnsureDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS notes (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    title TEXT NOT NULL,
                    content TEXT NOT NULL,
                    created_at_utc TEXT NOT NULL,
                    updated_at_utc TEXT NOT NULL
                );
            ";
            cmd.ExecuteNonQuery();
        }

        public void SeedIfEmpty()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using (var countCmd = connection.CreateCommand())
            {
                countCmd.CommandText = "SELECT COUNT(*) FROM notes;";
                var count = Convert.ToInt32(countCmd.ExecuteScalar());
                if (count > 0) return;
            }

            var now = DateTime.UtcNow;
            using var insertCmd = connection.CreateCommand();
            insertCmd.CommandText = @"
                INSERT INTO notes (title, content, created_at_utc, updated_at_utc)
                VALUES (@t1, @c1, @ca1, @ua1),
                       (@t2, @c2, @ca2, @ua2);
            ";
            insertCmd.Parameters.AddWithValue("@t1", "Welcome to Personal Notes");
            insertCmd.Parameters.AddWithValue("@c1", "This is your first note. Feel free to edit or delete it.");
            insertCmd.Parameters.AddWithValue("@ca1", now.ToString("o"));
            insertCmd.Parameters.AddWithValue("@ua1", now.ToString("o"));

            insertCmd.Parameters.AddWithValue("@t2", "Tips");
            insertCmd.Parameters.AddWithValue("@c2", "- Use the API to CRUD notes\n- Titles are limited to 200 characters");
            insertCmd.Parameters.AddWithValue("@ca2", now.ToString("o"));
            insertCmd.Parameters.AddWithValue("@ua2", now.ToString("o"));

            insertCmd.ExecuteNonQuery();
        }

        public IEnumerable<Note> GetAll()
        {
            var list = new List<Note>();
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT id, title, content, created_at_utc, updated_at_utc FROM notes ORDER BY updated_at_utc DESC;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(Map(reader));
            }
            return list;
        }

        public Note? GetById(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT id, title, content, created_at_utc, updated_at_utc FROM notes WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return Map(reader);
            }
            return null;
        }

        public Note Create(CreateNoteRequest request)
        {
            var now = DateTime.UtcNow;
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO notes (title, content, created_at_utc, updated_at_utc)
                VALUES (@title, @content, @created, @updated);
                SELECT last_insert_rowid();
            ";
            cmd.Parameters.AddWithValue("@title", request.Title);
            cmd.Parameters.AddWithValue("@content", request.Content);
            cmd.Parameters.AddWithValue("@created", now.ToString("o"));
            cmd.Parameters.AddWithValue("@updated", now.ToString("o"));
            var id = Convert.ToInt32(cmd.ExecuteScalar());

            return new Note
            {
                Id = id,
                Title = request.Title,
                Content = request.Content,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
        }

        public Note? Update(int id, UpdateNoteRequest request)
        {
            var existing = GetById(id);
            if (existing == null) return null;

            var title = request.Title ?? existing.Title;
            var content = request.Content ?? existing.Content;
            var updated = DateTime.UtcNow;

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE notes
                SET title = @title,
                    content = @content,
                    updated_at_utc = @updated
                WHERE id = @id;
            ";
            cmd.Parameters.AddWithValue("@title", title);
            cmd.Parameters.AddWithValue("@content", content);
            cmd.Parameters.AddWithValue("@updated", updated.ToString("o"));
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();

            existing.Title = title;
            existing.Content = content;
            existing.UpdatedAtUtc = updated;
            return existing;
        }

        public bool Delete(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM notes WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", id);
            var rows = cmd.ExecuteNonQuery();
            return rows > 0;
        }

        private static Note Map(Microsoft.Data.Sqlite.SqliteDataReader r)
        {
            return new Note
            {
                Id = r.GetInt32(0),
                Title = r.GetString(1),
                Content = r.GetString(2),
                CreatedAtUtc = DateTime.Parse(r.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind),
                UpdatedAtUtc = DateTime.Parse(r.GetString(4), null, System.Globalization.DateTimeStyles.RoundtripKind),
            };
        }
    }
}
