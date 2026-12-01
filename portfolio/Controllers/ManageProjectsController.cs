using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

// EDITOR side: add, edit and delete projects and their images.
[Authorize]
public class ManageProjectsController : Controller
{
    private readonly ProjectRepository _projects;
    private readonly ProjectImageRepository _images;
    private readonly CourseRepository _courses;

    public ManageProjectsController(ProjectRepository projects, ProjectImageRepository images, CourseRepository courses)
    {
        _projects = projects;
        _images = images;
        _courses = courses;
    }

    // Fills the Course dropdown of the form from the database.
    private async Task FillCoursesAsync()
    {
        var courses = await _courses.GetAllAsync();
        ViewBag.Courses = new SelectList(
            courses.Select(c => new { c.CourseId, Label = $"{c.Code} — {c.Title}" }),
            "CourseId", "Label");
    }

    // Reads the textarea line by line. Every non-empty line must match the image URL pattern
    // (Regex.IsMatch). Wrong lines get a message under the box. Returns the clean list.
    private List<string> ReadImageLines(Project project)
    {
        var urls = new List<string>();
        string[] lines = (project.ImageUrlsText ?? "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();               // also removes the \r of Windows line ends
            if (line == "")
            {
                continue;                                // blank lines are allowed
            }
            if (!Regex.IsMatch(line, Project.ImageUrlPattern))
            {
                ModelState.AddModelError("ImageUrlsText", $"Line {i + 1} is not an image link that starts with https:// : {line}");
            }
            urls.Add(line);
            // Duplicates are NOT removed here on purpose: the database refuses them (23505),
            // and the transaction then rolls everything back. That is what the exam demo shows.
        }
        return urls;
    }

    // GET /ManageProjects
    public async Task<IActionResult> Index()
    {
        return View(await _projects.GetAllAsync());
    }

    // GET /ManageProjects/Create?courseId=2
    public async Task<IActionResult> Create(long? courseId)
    {
        await FillCoursesAsync();
        return View(new Project { CourseId = courseId });
    }

    // POST /ManageProjects/Create : the project and its images, in ONE transaction.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Project project)
    {
        List<string> imageUrls = ReadImageLines(project);
        if (ModelState.IsValid)
        {
            try
            {
                await _projects.AddWithImagesAsync(project, imageUrls);
                TempData["Done"] = $"Project \"{project.Title}\" was added with {imageUrls.Count} image(s).";
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex)
            {
                // Rolled back: nothing was saved. Put the message under the right box.
                if (!ShowDatabaseRefusal(ex)) throw;
            }
        }
        await FillCoursesAsync();
        return View(project);
    }

    // GET /ManageProjects/Edit/5
    public async Task<IActionResult> Edit(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        // Put the current images in the textarea, one per line.
        var images = await _images.GetByProjectAsync(id);
        project.ImageUrlsText = string.Join("\n", images.Select(i => i.ImageUrl));
        await FillCoursesAsync();
        return View(project);
    }

    // POST /ManageProjects/Edit/5 : the project and its new image list, in ONE transaction.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, Project project)
    {
        if (id != project.ProjectId)
        {
            return NotFound();
        }
        List<string> imageUrls = ReadImageLines(project);
        if (ModelState.IsValid)
        {
            try
            {
                bool saved = await _projects.UpdateWithImagesAsync(project, imageUrls);
                if (!saved)
                {
                    return NotFound();
                }
                TempData["Done"] = $"Project \"{project.Title}\" was saved with {imageUrls.Count} image(s).";
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex)
            {
                // Rolled back: the old values and the old images are still there.
                if (!ShowDatabaseRefusal(ex)) throw;
            }
        }
        await FillCoursesAsync();
        return View(project);
    }

    // GET /ManageProjects/Images/5 : the images of one project, each with a Delete button.
    public async Task<IActionResult> Images(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        project.Images = await _images.GetByProjectAsync(id);
        return View(project);
    }

    // POST /ManageProjects/DeleteImage/12
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(long id)
    {
        var image = await _images.GetByIdAsync(id);
        if (image == null)
        {
            return NotFound();
        }
        await _images.DeleteAsync(id);
        TempData["Done"] = "The image was deleted.";
        return RedirectToAction(nameof(Images), new { id = image.ProjectId });
    }

    // GET /ManageProjects/Delete/5
    public async Task<IActionResult> Delete(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        project.Images = await _images.GetByProjectAsync(id);
        return View(project);
    }

    // POST /ManageProjects/Delete/5 : its images go too (ON DELETE CASCADE).
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        await _projects.DeleteAsync(id);
        TempData["Done"] = "The project and its images were deleted.";
        return RedirectToAction(nameof(Index));
    }

    // Turns a refusal from the database into a message under the right box.
    private bool ShowDatabaseRefusal(PostgresException ex)
    {
        const string rolledBack = " Nothing was saved: the whole transaction was rolled back.";

        if (ex.SqlState == PostgresErrorCodes.UniqueViolation)              // 23505
        {
            if (ex.ConstraintName == "project_image_project_url_uq")
                ModelState.AddModelError("ImageUrlsText", "The same image URL appears more than once." + rolledBack);
            else
                ModelState.AddModelError("Title", "This course already has a project with this title." + rolledBack);
            return true;
        }
        if (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)          // 23503
        {
            ModelState.AddModelError("CourseId", "That course does not exist any more." + rolledBack);
            return true;
        }
        if (ex.SqlState == PostgresErrorCodes.CheckViolation)               // 23514
        {
            switch (ex.ConstraintName)
            {
                case "project_completed_on_ck":
                    ModelState.AddModelError("CompletedOn", "The database refused this date: a project cannot be completed before 2020." + rolledBack);
                    break;
                case "project_video_url_ck":
                    ModelState.AddModelError("VideoUrl", "The database only accepts YouTube links." + rolledBack);
                    break;
                case "project_summary_ck":
                    ModelState.AddModelError("Summary", "The summary needs at least 10 real characters." + rolledBack);
                    break;
                case "project_image_url_ck":
                    ModelState.AddModelError("ImageUrlsText", "Every image link must start with https://." + rolledBack);
                    break;
                default:
                    ModelState.AddModelError("", $"The database refused a value ({ex.ConstraintName})." + rolledBack);
                    break;
            }
            return true;
        }
        return false;
    }
}
