using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class Session
{
    public int SessionId { get; set; }

    public int? UserId { get; set; }

    public string? AccessToken { get; set; }

    public string? ClientType { get; set; }

    public DateTime CreatedTime { get; set; }

    public DateTime? LastHeartbeat { get; set; }

    public DateTime? ExpiredTime { get; set; }

    public string? Status { get; set; }

    public virtual UserAccount? User { get; set; }
}
