using MentorByKarthik.Functions.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MentorByKarthik.Functions.Interface
{
    public interface IEmailTemplateBuilder
    {
        string BuildMeetingSlotEmail(MeetingSlotRequest request);

        string BuildAdminSlotApprovalEmail(UserSlotRequest userSlotRequest, string userDisplayName);
        string BuildMentoringReminderEmail(DateTime slotDateTime, string meetingInvite, string userDisplayName);
    }
}
