using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class MeetingState
{
    public int StateId { get; set; }

    public string StateName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<Meeting> Meetings { get; set; } = new List<Meeting>();
}
