using System.Data;
using Dapper;
using Microsoft.Data.Sqlite;
using ChrisCompanion.Models;

namespace ChrisCompanion.Services;

public class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService()
    {
        var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "companion.db");
        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        connection.Execute("""
            CREATE TABLE IF NOT EXISTS conversations (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                role TEXT NOT NULL,
                content TEXT NOT NULL,
                timestamp REAL NOT NULL,
                session_id TEXT NOT NULL DEFAULT 'default'
            )
        """);
    }

    private SqliteConnection CreateConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    public async Task<List<Message>> GetMessagesAsync(string sessionId = "default")
    {
        using var conn = CreateConnection();
        var messages = await conn.QueryAsync<Message>(
            "SELECT * FROM conversations WHERE session_id = @SessionId ORDER BY timestamp ASC",
            new { SessionId = sessionId });
        return messages.ToList();
    }

    public async Task SaveMessageAsync(string role, string content, double timestamp, string sessionId = "default")
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "INSERT INTO conversations (role, content, timestamp, session_id) VALUES (@Role, @Content, @Timestamp, @SessionId)",
            new { Role = role, Content = content, Timestamp = timestamp, SessionId = sessionId });
    }

    public async Task ClearMessagesAsync(string sessionId = "default")
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM conversations WHERE session_id = @SessionId",
            new { SessionId = sessionId });
    }

    public async Task<int> GetMessageCountAsync(string sessionId = "default")
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM conversations WHERE session_id = @SessionId",
            new { SessionId = sessionId });
    }
}
