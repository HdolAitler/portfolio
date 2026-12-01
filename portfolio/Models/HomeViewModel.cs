namespace portfolio.Models;

// Everything the one-page home screen shows, gathered by HomeController.Index.
public class HomeViewModel
{
    public List<Course> Courses { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    public ContactMessage Contact { get; set; } = new();     // the empty Contact form
}
