using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class UserAccount
{
    public int UserId { get; set; }

    public string Username { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string? Email { get; set; }

    public string? DisplayName { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? LastLoginDate { get; set; }

    public string? Status { get; set; }

    public string? ConcurrencyToken { get; set; }

    public virtual ICollection<Meeting> Meetings { get; set; } = new List<Meeting>();

    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();
}
