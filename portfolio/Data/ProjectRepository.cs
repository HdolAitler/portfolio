using portfolio.Models;
using Npgsql;

namespace portfolio.Data;

// Every SQL statement about portfolio.project lives in this one class.
// Adding a project and editing its images also write to portfolio.project_image,
// inside ONE transaction, the same way BorrowAsync worked in Activity 11.
public class ProjectRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProjectRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // The columns every SELECT below returns, in this order (positions 0 to 9).
    // The last one is the first image of the project, for the cards.
    private const string SelectColumns = @"
        SELECT p.project_id, p.course_id, p.title, p.summary, p.technologies, p.video_url, p.completed_on,
               c.code, c.title,
               (SELECT i.image_url FROM portfolio.project_image i
                WHERE i.project_id = p.project_id ORDER BY i.sort_order LIMIT 1)
        FROM portfolio.project p
        JOIN portfolio.course c ON c.course_id = p.course_id";

    private static Project ReadProject(NpgsqlDataReader reader)
    {
        return new Project
        {
            ProjectId     = reader.GetInt64(0),
            CourseId      = reader.GetInt64(1),
            Title         = reader.GetString(2),
            Summary       = reader.GetString(3),
            Technologies  = reader.IsDBNull(4) ? null : reader.GetString(4),
            VideoUrl      = reader.IsDBNull(5) ? null : reader.GetString(5),
            CompletedOn   = reader.IsDBNull(6) ? null : reader.GetFieldValue<DateOnly>(6),
            CourseCode    = reader.GetString(7),
            CourseTitle   = reader.GetString(8),
            CoverImageUrl = reader.IsDBNull(9) ? null : reader.GetString(9)
        };
    }

    // READ: every project, newest first. With a search word, only the projects whose
    // title, summary, technologies or course code contain it (ILIKE ignores capitals).
    public async Task<List<Project>> GetAllAsync(string? search = null)
    {
        string sql = SelectColumns;
        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += @"
        WHERE p.title ILIKE @pattern OR p.summary ILIKE @pattern
           OR p.technologies ILIKE @pattern OR c.code ILIKE @pattern";
        }
        sql += @"
        ORDER BY p.completed_on DESC NULLS LAST, p.title;";

        var projects = new List<Project>();
        await using var command = _dataSource.CreateCommand(sql);
        if (!string.IsNullOrWhiteSpace(search))
        {
            // The word is a parameter, never glued into the SQL text.
            command.Parameters.AddWithValue("pattern", "%" + search.Trim() + "%");
        }
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(ReadProject(reader));
        }
        return projects;
    }

    // READ: the projects of one course.
    public async Task<List<Project>> GetByCourseAsync(long courseId)
    {
        string sql = SelectColumns + @"
        WHERE p.course_id = @course_id
        ORDER BY p.completed_on DESC NULLS LAST, p.title;";

        var projects = new List<Project>();
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("course_id", courseId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(ReadProject(reader));
        }
        return projects;
    }

    // READ: one project, or null when the id does not exist.
    public async Task<Project?> GetByIdAsync(long id)
    {
        string sql = SelectColumns + @"
        WHERE p.project_id = @project_id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("project_id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadProject(reader) : null;
    }

    // Puts the project's values into a command. Used by both INSERT and UPDATE.
    private static void AddProjectParameters(NpgsqlCommand command, Project project)
    {
        command.Parameters.AddWithValue("course_id", project.CourseId!.Value);
        command.Parameters.AddWithValue("title", project.Title);
        command.Parameters.AddWithValue("summary", project.Summary);
        command.Parameters.AddWithValue("technologies", (object?)project.Technologies ?? DBNull.Value);
        command.Parameters.AddWithValue("video_url", (object?)project.VideoUrl ?? DBNull.Value);
        command.Parameters.AddWithValue("completed_on", (object?)project.CompletedOn ?? DBNull.Value);
    }

    // Inserts the image URLs of one project, in order, on the open connection and transaction.
    // If two URLs are the same, project_image_project_url_uq refuses the second one (23505).
    private static async Task InsertImagesAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
                                                long projectId, List<string> imageUrls)
    {
        for (int i = 0; i < imageUrls.Count; i++)
        {
            await using var insertImage = new NpgsqlCommand(
                "INSERT INTO portfolio.project_image (project_id, image_url, sort_order) VALUES (@project_id, @image_url, @sort_order);",
                connection, transaction);
            insertImage.Parameters.AddWithValue("project_id", projectId);
            insertImage.Parameters.AddWithValue("image_url", imageUrls[i]);
            insertImage.Parameters.AddWithValue("sort_order", i + 1);      // line 1 is image 1
            await insertImage.ExecuteNonQueryAsync();
        }
    }

    // CREATE: the project and all its images in ONE transaction.
    // Either everything is saved (COMMIT), or nothing is (ROLLBACK).
    public async Task AddWithImagesAsync(Project project, List<string> imageUrls)
    {
        // 1. One connection, and one transaction on it.
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            // 2. Insert the project and get the id the database made for it.
            long projectId;
            await using (var insertProject = new NpgsqlCommand(@"
                INSERT INTO portfolio.project (course_id, title, summary, technologies, video_url, completed_on)
                VALUES (@course_id, @title, @summary, @technologies, @video_url, @completed_on)
                RETURNING project_id;", connection, transaction))
            {
                AddProjectParameters(insertProject, project);
                projectId = Convert.ToInt64(await insertProject.ExecuteScalarAsync());
            }

            // 3. Insert every image. A repeated URL throws here...
            await InsertImagesAsync(connection, transaction, projectId, imageUrls);

            // 4. ...so this line is only reached when every statement worked.
            await transaction.CommitAsync();
        }
        catch
        {
            // 5. Something failed: undo the project AND the images saved so far, then let the
            //    controller catch the PostgresException and show a message.
            await transaction.RollbackAsync();
            throw;
        }
    }

    // UPDATE: the project's columns, and its whole list of images, in ONE transaction.
    // The old images are deleted and the new list is inserted; if any image fails,
    // the old images and the old project values come back (ROLLBACK).
    // Returns false when no project has that id.
    public async Task<bool> UpdateWithImagesAsync(Project project, List<string> imageUrls)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            int changed;
            await using (var updateProject = new NpgsqlCommand(@"
                UPDATE portfolio.project
                SET course_id = @course_id, title = @title, summary = @summary,
                    technologies = @technologies, video_url = @video_url, completed_on = @completed_on
                WHERE project_id = @project_id;", connection, transaction))
            {
                AddProjectParameters(updateProject, project);
                updateProject.Parameters.AddWithValue("project_id", project.ProjectId);
                changed = await updateProject.ExecuteNonQueryAsync();
            }

            if (changed == 0)
            {
                await transaction.RollbackAsync();      // no such project: nothing to do
                return false;
            }

            await using (var deleteImages = new NpgsqlCommand(
                "DELETE FROM portfolio.project_image WHERE project_id = @project_id;", connection, transaction))
            {
                deleteImages.Parameters.AddWithValue("project_id", project.ProjectId);
                await deleteImages.ExecuteNonQueryAsync();
            }

            await InsertImagesAsync(connection, transaction, project.ProjectId, imageUrls);

            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // DELETE. Its images go too (project_image_project_fk is ON DELETE CASCADE).
    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project WHERE project_id = @project_id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("project_id", id);
        await command.ExecuteNonQueryAsync();
    }
}
