namespace MDMS.Infrastructure.Email;

public class EmailSettings
{
    public const string SectionName = "Email";

    public string SmtpHost { get; set; } = string.Empty;

    public int SmtpPort { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public string SenderName { get; set; } = "MDMS";

    public string SenderEmail { get; set; } = "noreply@mdms.local";

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
