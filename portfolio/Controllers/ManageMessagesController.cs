using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using portfolio.Data;

namespace portfolio.Controllers;

// EDITOR side: read and delete the messages visitors sent from the Contact form.
[Authorize]
public class ManageMessagesController : Controller
{
    private readonly ContactMessageRepository _messages;

    public ManageMessagesController(ContactMessageRepository messages)
    {
        _messages = messages;
    }

    // GET /ManageMessages
    public async Task<IActionResult> Index()
    {
        return View(await _messages.GetAllAsync());
    }

    // POST /ManageMessages/Delete/3
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        await _messages.DeleteAsync(id);
        TempData["Done"] = "The message was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
