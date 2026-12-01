using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

// VIEWER side: the Contact form. Visitors may send me a message; it is saved in contact_message.
public class ContactController : Controller
{
    private readonly ContactMessageRepository _messages;

    public ContactController(ContactMessageRepository messages)
    {
        _messages = messages;
    }

    // GET /Contact : the form on a page of its own (the home page has the same form).
    public IActionResult Index()
    {
        return View(new ContactMessage());
    }

    // POST /Contact : the form was sent.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ContactMessage message)
    {
        if (!ModelState.IsValid)
        {
            return View(message);       // show the form again, with the messages under each box
        }

        try
        {
            await _messages.AddAsync(message);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            // The database refused a CHECK (23514): say which box is wrong.
            if (ex.ConstraintName == "contact_message_email_ck")
                ModelState.AddModelError("Email", "The database refused this email address.");
            else
                ModelState.AddModelError("Body", "The message is too short. Write at least 10 characters.");
            return View(message);
        }

        TempData["Sent"] = $"Thank you, {message.SenderName}! Your message was sent.";
        return RedirectToAction(nameof(Index));
    }
}
