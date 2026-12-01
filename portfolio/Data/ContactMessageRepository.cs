using portfolio.Models;
using Npgsql;

namespace portfolio.Data;

// Every SQL statement about portfolio.contact_message lives in this class.
public class ContactMessageRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ContactMessageRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // READ: every message, newest first (for the editor's inbox).
    public async Task<List<ContactMessage>> GetAllAsync()
    {
        const string sql = @"
            SELECT message_id, sender_name, email, body, sent_at
            FROM portfolio.contact_message
            ORDER BY sent_at DESC;";

        var messages = new List<ContactMessage>();
        await using var command = _dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            messages.Add(new ContactMessage
            {
                MessageId  = reader.GetInt64(0),
                SenderName = reader.GetString(1),
                Email      = reader.GetString(2),
                Body       = reader.GetString(3),
                SentAt     = reader.GetDateTime(4)        // timestamptz arrives as UTC
            });
        }
        return messages;
    }

    // CREATE: a visitor sent a message. sent_at is filled by the database (DEFAULT now()).
    public async Task AddAsync(ContactMessage message)
    {
        const string sql = @"
            INSERT INTO portfolio.contact_message (sender_name, email, body)
            VALUES (@sender_name, @email, @body);";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("sender_name", message.SenderName);
        command.Parameters.AddWithValue("email", message.Email);
        command.Parameters.AddWithValue("body", message.Body);
        await command.ExecuteNonQueryAsync();
    }

    // DELETE one message.
    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.contact_message WHERE message_id = @message_id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("message_id", id);
        await command.ExecuteNonQueryAsync();
    }
}
