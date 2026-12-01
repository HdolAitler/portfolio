using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

// One row of portfolio.course.
// The validation attributes match the columns in sql/schema.sql and are
// checked twice: in the browser (jQuery validation) and on the server (ModelState).
public class Course
{
    public long CourseId { get; set; }

    // Regular expression 1 (my choice): 4-8 capital letters then 1-2 digits, like DBMWEB1.
    [Required(ErrorMessage = "Enter the course code.")]
    [StringLength(12, ErrorMessage = "A code has at most 12 characters.")]
    [RegularExpression(@"^[A-Z]{4,8}[0-9]{1,2}$",
        ErrorMessage = "Use capital letters then a number, like DBMWEB1.")]
    [Display(Name = "Course code")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Enter the course title.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "The title has 3 to 120 characters.")]
    public string Title { get; set; } = "";

    [StringLength(1000, ErrorMessage = "The description has at most 1000 characters.")]
    public string? Description { get; set; }          // NULL in the database becomes null here

    // The form checks the shape 0000-0000. The database also checks that the
    // years are consecutive (course_school_year_ck), so 2026-2028 is refused there.
    [Required(ErrorMessage = "Enter the school year.")]
    [RegularExpression(@"^[0-9]{4}-[0-9]{4}$", ErrorMessage = "Write the school year like 2026-2027.")]
    [Display(Name = "School year")]
    public string SchoolYear { get; set; } = "";

    // Not a column: counted with LEFT JOIN and COUNT(project_id), so zeros are kept.
    public int ProjectCount { get; set; }
}
