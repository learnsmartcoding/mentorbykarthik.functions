using MentorByKarthik.Functions.Entities;
using MentorByKarthik.Functions.Interface;
using MentorByKarthik.Functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MentorByKarthik.Functions.Functions;

public class ReminderFunction
{
    private readonly ILogger _logger;
    private readonly IEmailNotification emailNotification;
    private readonly IEmailTemplateBuilder emailTemplateBuilder;

    public ReminderFunction(ILoggerFactory loggerFactory, IEmailNotification emailNotification, IEmailTemplateBuilder emailTemplateBuilder)
    {
        _logger = loggerFactory.CreateLogger<ReminderFunction>();
        this.emailNotification = emailNotification;
        this.emailTemplateBuilder = emailTemplateBuilder;
    }

    [Function("ReminderFunction")]
    public async Task Run([TimerTrigger("*/5 * * * * *")] TimerInfo myTimer)
    {
        var _db = emailNotification.GetDbContext();
        _logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);

        if (myTimer.ScheduleStatus is not null)
        {
            _logger.LogInformation("Next timer schedule at: {nextSchedule}", myTimer.ScheduleStatus.Next);
        }

        _logger.LogInformation($"ReminderFunction executed at: {DateTime.UtcNow}");

        var nowUtc = DateTime.UtcNow;
        var next24Hours = nowUtc.AddHours(24);

        // Join query to fetch upcoming slots with user emails
        var upcomingRequests = await (from slot in _db.MentoringSlots
                                      join req in _db.MentoringSlotRequests
                                          on slot.SlotId equals req.SlotId
                                      join user in _db.UserProfiles
                                          on req.RequestedByUserId equals user.UserId
                                      where slot.SlotDateTime >= nowUtc
                                            && slot.SlotDateTime <= next24Hours
                                            && req.IsApproved == true
                                            && (req.CancelledOn == null)
                                            && (req.IsMeetingEmailSent != true)
                                      select new
                                      {
                                          user.UserId,
                                          user.Email,
                                          slot.SlotDateTime,
                                          req.RequestId,
                                          slot.SlotId,
                                          user.DisplayName,
                                      }).ToListAsync();



        foreach (var request in upcomingRequests)
        {
            var meetingInvite = _db.MeetingSlots.FirstOrDefault(m => m.SlotId == request.SlotId);
            if (meetingInvite != null)
            {
                // For now, placeholder subject/content (we’ll improve later)
                var subject = $"Reminder: Your mentoring slot is coming up!";
                var emailBody = emailTemplateBuilder.BuildMentoringReminderEmail(request.SlotDateTime, meetingInvite.MeetingLink, request.DisplayName);

                var emailRequest = new SendGridEmailRequest
                {
                    To = "learnsmartcoding@gmail.com",
                    Subject = subject,
                    Body = emailBody,
                    From = "learnsmartcoding@gmail.com"
                };

                var isAccepted = await emailNotification.SendEmail(emailRequest);
                if (isAccepted)
                {
                    _db.UserNotifications.Add(new UserNotification
                    {
                        UserId = request.UserId,
                        EmailSubject = subject,
                        EmailContent = emailBody,
                        NotificationSent = true,
                        CreatedOn = DateTime.UtcNow,
                        SentOn = DateTime.UtcNow
                    });

                    var userRequest = _db.MentoringSlotRequests
                        .FirstOrDefault(x => x.RequestId == request.RequestId);
                    if (userRequest != null)
                    {
                        userRequest.IsMeetingEmailSent = true;
                        _logger.LogInformation($"Reminder email sent for RequestId: {request.RequestId} to UserId: {request.UserId}");
                        _db.MentoringSlotRequests.Update(userRequest);
                    }
                }
            }
        }

        if (upcomingRequests.Any())
            await _db.SaveChangesAsync();
    }
}