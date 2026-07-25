using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class SystemLog
{
    public int LogId { get; set; }

    public string? Level { get; set; }

    public string? Message { get; set; }

    public string? Exception { get; set; }

    public string? StackTrace { get; set; }

    public DateTime CreatedDate { get; set; }

    public string? MachineName { get; set; }

    public string? ServiceName { get; set; }
}
