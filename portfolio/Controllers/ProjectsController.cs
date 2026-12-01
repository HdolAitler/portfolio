using Microsoft.AspNetCore.Mvc;
using portfolio.Data;

namespace portfolio.Controllers;

// VIEWER side, read-only: search the projects, and one project with its images and video.
public class ProjectsController : Controller
{
    private readonly ProjectRepository _projects;
    private readonly ProjectImageRepository _images;

    public ProjectsController(ProjectRepository projects, ProjectImageRepository images)
    {
        _projects = projects;
        _images = images;
    }

    // GET /Projects?search=sql : every project, or only those that match the search word.
    public async Task<IActionResult> Index(string? search)
    {
        ViewBag.Search = search;
        return View(await _projects.GetAllAsync(search));
    }

    // GET /Projects/Details/5
    public async Task<IActionResult> Details(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        project.Images = await _images.GetByProjectAsync(id);
        return View(project);
    }
}
