using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class AuditLog
{
    public int AuditId { get; set; }

    public int MeetingId { get; set; }

    public string? OldState { get; set; }

    public string? NewState { get; set; }

    public string? Action { get; set; }

    public int? PerformedBy { get; set; }

    public DateTime CreatedDate { get; set; }

    public virtual Meeting Meeting { get; set; } = null!;
}
