using portfolio.Models;
using Npgsql;

namespace portfolio.Data;

// Every SQL statement that only touches portfolio.project_image lives in this class.
// (Adding images together with their project is in ProjectRepository, inside its transaction.)
public class ProjectImageRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProjectImageRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    private static ProjectImage ReadImage(NpgsqlDataReader reader)
    {
        return new ProjectImage
        {
            ImageId   = reader.GetInt64(0),
            ProjectId = reader.GetInt64(1),
            ImageUrl  = reader.GetString(2),
            SortOrder = reader.GetInt32(3)
        };
    }

    // READ: the images of one project, in the order they were typed.
    public async Task<List<ProjectImage>> GetByProjectAsync(long projectId)
    {
        const string sql = @"
            SELECT image_id, project_id, image_url, sort_order
            FROM portfolio.project_image
            WHERE project_id = @project_id
            ORDER BY sort_order;";

        var images = new List<ProjectImage>();
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("project_id", projectId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            images.Add(ReadImage(reader));
        }
        return images;
    }

    // READ: one image, or null when the id does not exist.
    public async Task<ProjectImage?> GetByIdAsync(long id)
    {
        const string sql = @"
            SELECT image_id, project_id, image_url, sort_order
            FROM portfolio.project_image
            WHERE image_id = @image_id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("image_id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadImage(reader) : null;
    }

    // DELETE one image.
    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project_image WHERE image_id = @image_id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("image_id", id);
        await command.ExecuteNonQueryAsync();
    }
}
