using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class ScheduleProposal
{
    public int ProposalId { get; set; }

    public int MeetingId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public int TotalScore { get; set; }

    public int Rank { get; set; }

    public DateTime CreatedDate { get; set; }

    public virtual Meeting Meeting { get; set; } = null!;
}
