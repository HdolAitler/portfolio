using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

// One row of portfolio.contact_message: a message sent from the Contact form.
public class ContactMessage
{
    public long MessageId { get; set; }

    [Required(ErrorMessage = "Enter your name.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Your name has 2 to 80 characters.")]
    [Display(Name = "Your name")]
    public string SenderName { get; set; } = "";

    [Required(ErrorMessage = "Enter your email.")]
    [StringLength(120)]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$", ErrorMessage = "Enter an email such as name@example.com.")]
    [Display(Name = "Your email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Write a message.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "The message has 10 to 2000 characters.")]
    [Display(Name = "Message")]
    public string Body { get; set; } = "";

    public DateTime SentAt { get; set; }
}
