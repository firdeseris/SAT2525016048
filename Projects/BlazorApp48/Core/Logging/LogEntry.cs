using System.ComponentModel.DataAnnotations;

namespace Logging;

public class LogEntry
{
    [Display(Name = "LogDate")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [Display(Name = "Level")]
    public string Level { get; init; } = "Information";

    [Display(Name = "Category")]
    public string Category { get; init; } = "Log";

    [Display(Name = "Operation")]
    public string Operation { get; init; } = "";

    [Display(Name = "Message")]
    public string Message { get; init; } = "";
}
