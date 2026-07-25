using System;
using System.Collections.Generic;

namespace Schedulix.V2.Infrastructure.Persistence.Entities;

public partial class VoteDetail
{
    public int VoteDetailId { get; set; }

    public int VoteId { get; set; }

    public int SlotId { get; set; }

    public int Availability { get; set; }

    public virtual TimeSlot Slot { get; set; } = null!;

    public virtual Vote Vote { get; set; } = null!;
}
