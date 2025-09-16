using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MentorByKarthik.Functions.Entities;

[Table("MeetingSlot")]
public partial class MeetingSlot
{
    [Key]
    public int MeetingSlotId { get; set; }

    public int SlotId { get; set; }

    [StringLength(500)]
    public string MeetingLink { get; set; } = null!;

    public bool? IsUsed { get; set; }

    public DateTime CreatedOn { get; set; }

    [ForeignKey("SlotId")]
    [InverseProperty("MeetingSlots")]
    public virtual MentoringSlot Slot { get; set; } = null!;
}
