using Microsoft.AspNetCore.Mvc;
using portfolio.Data;

namespace portfolio.Controllers;

// VIEWER side, read-only: one course and its projects.
public class CoursesController : Controller
{
    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;

    public CoursesController(CourseRepository courses, ProjectRepository projects)
    {
        _courses = courses;
        _projects = projects;
    }

    // GET /Courses : the list is on the home page, so go there.
    public IActionResult Index()
    {
        return Redirect("/#courses");
    }

    // GET /Courses/Details/5
    public async Task<IActionResult> Details(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();          // no course has this id: show the 404 page
        }
        ViewBag.Projects = await _projects.GetByCourseAsync(id);
        return View(course);
    }
}
