# portfolio

My web portfolio for **DBMWEB1 · Database Management and Web Systems**, Final Examination (Laboratory).
It shows the courses I have taken and the projects I made in them, the way I built the Library System:
**ASP.NET Core MVC + Npgsql + PostgreSQL on Supabase**, with a violet cyberpunk design and an
interactive companion character, Viola, on the right side of the screen.

- **Viewer side** (read-only): home page with About, Skills, Education, Courses, Projects and Contact;
  a page for each course with its projects; a page for each project with its images and YouTube video;
  a project search.
- **Editor side** (sign-in required): add, edit and delete courses, projects and images; read and delete
  messages from the contact form. The **◑ Editor mode / ◐ Viewer mode** link in the menu switches sides.
- Images and videos are stored as **public URLs**, never as files.

## Database · schema `portfolio`

| Table | What it holds |
|---|---|
| `course` | a course I have taken. `code` is UNIQUE and must look like `DBMWEB1` (CHECK). |
| `project` | a project made in a course. FK to `course` (ON DELETE RESTRICT), optional YouTube `video_url`. |
| `project_image` | the images of a project, one row per URL. FK to `project` (ON DELETE CASCADE); a URL cannot repeat in one project (UNIQUE). |
| `contact_message` | messages sent from the Contact form. |

Every constraint is named. Scripts: [`sql/schema.sql`](sql/schema.sql) then [`sql/seed.sql`](sql/seed.sql).

### Business rules

| # | ENTITY 1 | may / must | verb | number | ENTITY 2 |
|---|---|---|---|---|---|
| 1 | COURSE | may | contain | many | PROJECT |
| 2 | PROJECT | must | belong to | one | COURSE |
| 3 | PROJECT | may | show | many | PROJECT_IMAGE |
| 4 | PROJECT_IMAGE | must | belong to | one | PROJECT |

CONTACT_MESSAGE is not related to the other entities.

### ERD

![ERD](docs/erd.svg)

## How the exam requirements are met

| Requirement | Where |
|---|---|
| COURSE 1─< PROJECT, unique code | `sql/schema.sql`: `project_course_fk`, `course_code_uq` |
| Images in their own table, video link on PROJECT | `project_image`, `project.video_url` |
| At least one UNIQUE and one CHECK, all named | `course_code_uq`, `project_image_project_url_uq`, `course_school_year_ck`, … |
| One repository per table, registered in Program.cs, no SQL in controllers or views | `Data/*Repository.cs`, `Program.cs` |
| Viewer screens (read-only) | `HomeController`, `CoursesController`, `ProjectsController` |
| Editor screens (add, edit, delete) | `ManageCoursesController`, `ManageProjectsController` |
| Link that switches viewer ↔ editor | `Views/Shared/_Layout.cshtml` (`mode-switch`) |
| Project + images in ONE transaction | `ProjectRepository.AddWithImagesAsync` / `UpdateWithImagesAsync` |
| Image URLs one per line, checked with `Regex.IsMatch` | `ManageProjectsController.ReadImageLines` |
| 3+ regular expressions, browser and server | image URL, YouTube link, course code (`Models/Project.cs`, `Models/Course.cs`) |
| 23503, 23505, 23514 shown as messages | `ManageCoursesController`, `ManageProjectsController` (`ShowDatabaseRefusal`) |
| 404 for a missing id, friendly page for the unexpected | `NotFound()` + `Views/Home/Status.cshtml`, `Views/Shared/Error.cshtml` |
| Creativity | Violet/red cyberpunk theme, animated polygon background, interactive companion, contact form, project search |
| Extra credit: editor sign-in, password not in the repository | `AccountController`, `[Authorize]`, password in User Secrets |

## Run it

1. Run `sql/schema.sql` and then `sql/seed.sql` in the Supabase SQL Editor.
2. In the project folder:
   ```
   dotnet user-secrets set "ConnectionStrings:Portfolio" "Host=...;Port=6543;Database=postgres;Username=postgres.xxxx;Password=...;SSL Mode=Require;Trust Server Certificate=true;No Reset On Close=true"
   dotnet user-secrets set "Editor:Password" "choose-a-password"
   dotnet run
   ```
3. Open the address shown in the terminal (for example `https://localhost:7xxx`).

The connection string and the editor password live in **User Secrets**, outside this folder, so they are never committed.

## Demo: the rollback

On the editor side, add a project and type the **same image URL on two lines**. The form comes back with
*"The same image URL appears more than once. Nothing was saved"*, and the project list is unchanged:
the INSERT of the project was rolled back together with the images.

## Credits

Built by Hyden L. Daogas. Viola, the companion, is an original character drawn in SVG for this project.
