using System.ComponentModel.DataAnnotations;

namespace Logging;

public sealed class LogEntryTrigger
{
    public long Id { get; set; }
    [Display(Name = "LogDate")]
    public DateTime Timestamp { get; set; }
    [Display(Name = "Table")]
    [MaxLength(128)]
    public string TableName { get; set; } = "";
    [Display(Name = "Operation")]
    [MaxLength(6)]
    public string Operation { get; set; } = "";
    [Display(Name = "OldValue")]
    public string? OldValue { get; set; }
    [Display(Name = "NewValue")]
    public string? NewValue { get; set; }
}

