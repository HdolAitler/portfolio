using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

// One row of portfolio.project, plus what the pages need to show it.
public class Project
{
    // The patterns live here once, so the attributes and the controller use the same text.

    // Regular expression 2: a YouTube link (watch?v=, youtu.be/ or shorts/ followed by an 11-character id).
    public const string VideoUrlPattern =
        @"^https://(www\.|m\.)?(youtube\.com/watch\?v=|youtu\.be/|youtube\.com/shorts/)[A-Za-z0-9_-]{11}([?&#]\S*)?$";

    // Regular expression 3: ONE image URL. The controller checks the textarea line by line with Regex.IsMatch.
    public const string ImageUrlPattern = @"^https://[^\s/]+\.[^\s/]+/\S+$";

    // The same rule for the whole textarea, so the browser can check it before sending:
    // any number of image URLs separated by spaces or new lines.
    public const string ImageUrlListPattern = @"^\s*(https://[^\s/]+\.[^\s/]+/\S+\s*)*$";

    public long ProjectId { get; set; }

    [Required(ErrorMessage = "Choose the course this project belongs to.")]
    [Display(Name = "Course")]
    public long? CourseId { get; set; }

    [Required(ErrorMessage = "Enter the project title.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "The title has 3 to 150 characters.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Describe the project.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "The summary has 10 to 2000 characters.")]
    public string Summary { get; set; } = "";

    [StringLength(200, ErrorMessage = "At most 200 characters.")]
    public string? Technologies { get; set; }

    [StringLength(300, ErrorMessage = "At most 300 characters.")]
    [RegularExpression(VideoUrlPattern,
        ErrorMessage = "Paste a YouTube link, like https://www.youtube.com/watch?v=xxxxxxxxxxx or https://youtu.be/xxxxxxxxxxx")]
    [Display(Name = "YouTube video link")]
    public string? VideoUrl { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Completed on")]
    public DateOnly? CompletedOn { get; set; }

    // The form's textarea: one image URL per line. Not a column.
    [RegularExpression(ImageUrlListPattern,
        ErrorMessage = "Each line must be one image link that starts with https://")]
    [Display(Name = "Image URLs (one per line)")]
    public string? ImageUrlsText { get; set; }

    // Filled when reading, for the pages. Not columns of project.
    // They are nullable (string?) on purpose: the form does not send them, and a
    // non-nullable string would be treated as [Required] and make the form invalid.
    public string? CourseCode { get; set; }
    public string? CourseTitle { get; set; }
    public string? CoverImageUrl { get; set; }        // the first image, for cards
    public List<ProjectImage> Images { get; set; } = new();
}
