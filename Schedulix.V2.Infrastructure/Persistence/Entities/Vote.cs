using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class Vote
{
    public int VoteId { get; set; }

    public int MeetingId { get; set; }

    public int ParticipantId { get; set; }

    public DateTime SubmittedTime { get; set; }

    public DateTime? UpdatedTime { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Meeting Meeting { get; set; } = null!;

    public virtual Participant Participant { get; set; } = null!;

    public virtual ICollection<VoteDetail> VoteDetails { get; set; } = new List<VoteDetail>();
}
