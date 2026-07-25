using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class TimeSlot
{
    public int SlotId { get; set; }

    public int MeetingId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public virtual Meeting Meeting { get; set; } = null!;

    public virtual ICollection<VoteDetail> VoteDetails { get; set; } = new List<VoteDetail>();
}
