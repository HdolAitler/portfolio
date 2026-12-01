using portfolio.Models;
using Npgsql;

namespace portfolio.Data;

// Every SQL statement about portfolio.course lives in this one class.
public class CourseRepository
{
    private readonly NpgsqlDataSource _dataSource;

    // ASP.NET Core hands in the data source that Program.cs registered.
    public CourseRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // Copies the current row into a Course.
    // Every SELECT below lists: course_id, code, title, description, school_year, project_count (0 to 5).
    private static Course ReadCourse(NpgsqlDataReader reader)
    {
        return new Course
        {
            CourseId     = reader.GetInt64(0),
            Code         = reader.GetString(1),
            Title        = reader.GetString(2),
            Description  = reader.IsDBNull(3) ? null : reader.GetString(3),   // NULL becomes null
            SchoolYear   = reader.GetString(4),
            ProjectCount = Convert.ToInt32(reader.GetInt64(5))
        };
    }

    // READ: every course with its number of projects.
    // LEFT JOIN + COUNT(p.project_id) keeps courses that have 0 projects.
    public async Task<List<Course>> GetAllAsync()
    {
        const string sql = @"
            SELECT c.course_id, c.code, c.title, c.description, c.school_year, COUNT(p.project_id)
            FROM portfolio.course c
            LEFT JOIN portfolio.project p ON p.course_id = c.course_id
            GROUP BY c.course_id
            ORDER BY c.code;";

        var courses = new List<Course>();
        await using var command = _dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            courses.Add(ReadCourse(reader));
        }
        return courses;
    }

    // READ: one course, or null when the id does not exist (the controller turns null into a 404).
    public async Task<Course?> GetByIdAsync(long id)
    {
        const string sql = @"
            SELECT c.course_id, c.code, c.title, c.description, c.school_year, COUNT(p.project_id)
            FROM portfolio.course c
            LEFT JOIN portfolio.project p ON p.course_id = c.course_id
            WHERE c.course_id = @course_id
            GROUP BY c.course_id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("course_id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCourse(reader) : null;
    }

    // CREATE. course_id is made by the database (GENERATED ALWAYS AS IDENTITY).
    public async Task AddAsync(Course course)
    {
        const string sql = @"
            INSERT INTO portfolio.course (code, title, description, school_year)
            VALUES (@code, @title, @description, @school_year);";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("code", course.Code);
        command.Parameters.AddWithValue("title", course.Title);
        command.Parameters.AddWithValue("description", (object?)course.Description ?? DBNull.Value);  // null becomes NULL
        command.Parameters.AddWithValue("school_year", course.SchoolYear);
        await command.ExecuteNonQueryAsync();
    }

    // UPDATE. Returns false when no row has that id.
    public async Task<bool> UpdateAsync(Course course)
    {
        const string sql = @"
            UPDATE portfolio.course
            SET code = @code, title = @title, description = @description, school_year = @school_year
            WHERE course_id = @course_id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("code", course.Code);
        command.Parameters.AddWithValue("title", course.Title);
        command.Parameters.AddWithValue("description", (object?)course.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("school_year", course.SchoolYear);
        command.Parameters.AddWithValue("course_id", course.CourseId);
        return await command.ExecuteNonQueryAsync() == 1;
    }

    // DELETE. The database refuses (23503) when the course still has projects:
    // project_course_fk is ON DELETE RESTRICT. The controller catches that.
    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.course WHERE course_id = @course_id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("course_id", id);
        await command.ExecuteNonQueryAsync();
    }
}
