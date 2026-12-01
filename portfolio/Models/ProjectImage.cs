namespace portfolio.Models;

// One row of portfolio.project_image: one picture of a project, stored as a public URL.
public class ProjectImage
{
    public long ImageId { get; set; }
    public long ProjectId { get; set; }
    public string ImageUrl { get; set; } = "";
    public int SortOrder { get; set; }
}
