using MentorByKarthik.Functions.Entities;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace MentorByKarthik.Functions.Models
{
    public enum SlotStatus
    {
        Approved =1,
        Cancelled = 2
    }

    public class MeetingSlotRequest
    {
        public DateTime MeetingSlotTime { get; set; }
        public string UserName { get; set; } = "User";
        public int? UserId { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string UserEmailId { get; set; } = string.Empty;
        public SlotStatus Status { get; set; } = SlotStatus.Approved; // Default to approved
    }

    public class ApprovalResponseDto
    {
        public string InstanceId { get; set; }
        public string Status { get; set; } // e.g., "Approved" or "Rejected"
    }

    public class UserSlotRequest
    {
        public int RequestId { get; set; }

        public int SlotId { get; set; }

        public int RequestedByUserId { get; set; }

        [StringLength(1000)]
        public string Purpose { get; set; } = null!;

        public bool IsApproved { get; set; }

        public DateTime? ApprovedOn { get; set; }

        public DateTime? CancelledOn { get; set; }

        public DateTime CreatedOn { get; set; }

        [StringLength(20)]
        public string? Status { get; set; }
        public string? OrchestrationInstanceId { get; set; }

    }
}
