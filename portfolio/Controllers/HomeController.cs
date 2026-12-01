using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

// The viewer side's main page, plus the error pages.
public class HomeController : Controller
{
    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;

    public HomeController(CourseRepository courses, ProjectRepository projects)
    {
        _courses = courses;
        _projects = projects;
    }

    // GET / : the one-page portfolio (Home, About, Skills, Education, Courses, Projects, Contact).
    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            Courses = await _courses.GetAllAsync(),
            Projects = await _projects.GetAllAsync()
        };
        return View(model);
    }

    // GET /Home/Status/404 : shown for 404 and other status codes (see Program.cs).
    public IActionResult Status(int id)
    {
        Response.StatusCode = id;     // keep the real code, for example 404
        ViewBag.Code = id;
        return View();
    }

    // The friendly page for anything unexpected (see app.UseExceptionHandler in Program.cs).
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
