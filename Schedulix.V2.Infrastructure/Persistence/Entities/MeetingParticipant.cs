using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class MeetingParticipant
{
    public int Id { get; set; }

    public int MeetingId { get; set; }

    public int ParticipantId { get; set; }

    public string? Role { get; set; }

    public DateTime JoinedDate { get; set; }

    public virtual Meeting Meeting { get; set; } = null!;

    public virtual Participant Participant { get; set; } = null!;
}
