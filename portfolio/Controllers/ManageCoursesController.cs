using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

// EDITOR side: add, edit and delete courses.
// [Authorize] = every page here refuses visitors who are signed out (they are sent to the sign-in page).
[Authorize]
public class ManageCoursesController : Controller
{
    private readonly CourseRepository _courses;

    public ManageCoursesController(CourseRepository courses)
    {
        _courses = courses;
    }

    // GET /ManageCourses
    public async Task<IActionResult> Index()
    {
        return View(await _courses.GetAllAsync());
    }

    // GET /ManageCourses/Create
    public IActionResult Create()
    {
        return View(new Course { SchoolYear = "2026-2027" });
    }

    // POST /ManageCourses/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Course course)
    {
        if (!ModelState.IsValid)
        {
            return View(course);
        }
        try
        {
            await _courses.AddAsync(course);
        }
        catch (PostgresException ex)
        {
            if (!ShowDatabaseRefusal(ex)) throw;   // a refusal I do not know: friendly error page
            return View(course);                   // the message is now under the right box
        }
        TempData["Done"] = $"Course {course.Code} was added.";
        return RedirectToAction(nameof(Index));
    }

    // GET /ManageCourses/Edit/5
    public async Task<IActionResult> Edit(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    // POST /ManageCourses/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, Course course)
    {
        if (id != course.CourseId)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View(course);
        }
        try
        {
            bool saved = await _courses.UpdateAsync(course);
            if (!saved)
            {
                return NotFound();       // someone deleted it in the meantime
            }
        }
        catch (PostgresException ex)
        {
            if (!ShowDatabaseRefusal(ex)) throw;
            return View(course);
        }
        TempData["Done"] = $"Course {course.Code} was saved.";
        return RedirectToAction(nameof(Index));
    }

    // GET /ManageCourses/Delete/5 : "Are you sure?"
    public async Task<IActionResult> Delete(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    // POST /ManageCourses/Delete/5 : the delete was confirmed.
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        try
        {
            await _courses.DeleteAsync(id);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            // 23503: project_course_fk is ON DELETE RESTRICT, so a course with projects stays.
            var course = await _courses.GetByIdAsync(id);
            if (course == null)
            {
                return NotFound();
            }
            ViewBag.Error = $"{course.Code} still has {course.ProjectCount} project(s), so the database will not delete it. Delete or move its projects first.";
            return View("Delete", course);
        }
        TempData["Done"] = "The course was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // Turns a refusal from the database into a message under the right box.
    // Returns true when it knew the refusal, false otherwise
    // (then the catch re-throws it and the friendly error page is shown).
    private bool ShowDatabaseRefusal(PostgresException ex)
    {
        if (ex.SqlState == PostgresErrorCodes.UniqueViolation)            // 23505
        {
            ModelState.AddModelError("Code", "Another course already uses this code.");
            return true;
        }
        if (ex.SqlState == PostgresErrorCodes.CheckViolation)             // 23514
        {
            if (ex.ConstraintName == "course_school_year_ck")
                ModelState.AddModelError("SchoolYear", "The database refused this school year: the second year must be the first year + 1, like 2026-2027.");
            else if (ex.ConstraintName == "course_code_ck")
                ModelState.AddModelError("Code", "The database refused this code. Use capital letters then a number, like DBMWEB1.");
            else
                ModelState.AddModelError("", $"The database refused a value ({ex.ConstraintName}).");
            return true;
        }
        return false;
    }
}
