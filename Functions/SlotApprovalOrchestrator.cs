using Azure.Core;
using MentorByKarthik.Functions.Interface;
using MentorByKarthik.Functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MentorByKarthik.Functions.Functions;

public class SlotApprovalWorkflow
{
    private readonly IEmailNotification emailNotification;
    private readonly IEmailTemplateBuilder emailTemplateBuilder;

    public SlotApprovalWorkflow(IEmailNotification emailNotification, IEmailTemplateBuilder emailTemplateBuilder)
    {
        this.emailNotification = emailNotification;
        this.emailTemplateBuilder = emailTemplateBuilder;
    }

    [Function("StartSlotApprovalWorkflow")]
    public async Task RunOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        await context.CreateTimer(TimeSpan.FromMilliseconds(5000), CancellationToken.None); // Simulate some delay for demo purposes

        var slotRequest = context.GetInput<UserSlotRequest>();

        // Step 1: Send email to admin
        await context.CallActivityAsync("SendEmailToAdmin", slotRequest);

        // Step 2: Wait for approval/rejection from admin
        ApprovalResponseDto approval = await context.WaitForExternalEvent<ApprovalResponseDto>("ApprovalResponse");

        // Step 3: Update DB
        await context.CallActivityAsync("UpdateMentoringSlotRequestStatus", approval);

        // Step 4: Notify user
        await context.CallActivityAsync("SendEmailToUser", approval);
    }

    [Function("SendEmailToAdmin")]
    public async Task SendEmailToAdmin([ActivityTrigger] UserSlotRequest request, FunctionContext executionContext)
    {
        var logger = executionContext.GetLogger("SendEmailToAdmin");
        logger.LogInformation($"Sending admin approval email for SlotRequest {request.RequestId}");

        var dbContext = emailNotification.GetDbContext();
        var entity = await dbContext.MentoringSlotRequests.Include(f=>f.RequestedByUser).Include(s => s.Slot)
            .FirstOrDefaultAsync(x => x.RequestId == request.RequestId);
        request.OrchestrationInstanceId = entity?.OrchestrationInstanceId;

        var emailBody = emailTemplateBuilder.BuildAdminSlotApprovalEmail(request, entity?.RequestedByUser?.DisplayName);

        var emailRequest = new SendGridEmailRequest
        {
            To = "learnsmartcoding@gmail.com",
            Subject = "New Mentoring Slot Request Pending Approval",
            Body = emailBody,
            From = "learnsmartcoding@gmail.com"
        };

        await emailNotification.SendEmail(emailRequest);
    }

    [Function("UpdateMentoringSlotRequestStatus")]
    public async Task UpdateMentoringSlotRequestStatus([ActivityTrigger] ApprovalResponseDto approval, FunctionContext executionContext)
    {
        var logger = executionContext.GetLogger("UpdateMentoringSlotRequestStatus");
        logger.LogInformation($"Updating SlotRequest {approval.InstanceId} to {approval.Status}");
        var dbContext = emailNotification.GetDbContext();
        var entity = await dbContext.MentoringSlotRequests
            .FirstOrDefaultAsync(x => x.OrchestrationInstanceId == approval.InstanceId);
        if (entity != null)
        {
            entity.ApprovedOn = approval.Status == "Approved" ? DateTime.Now : null;
            entity.CancelledOn = approval.Status == "Cancelled" ? DateTime.Now : null;
            entity.IsApproved = approval.Status == "Approved";
            entity.Status = approval.Status;
            await dbContext.SaveChangesAsync();
        }
    }

    [Function("SendEmailToUser")]
    public async Task SendEmailToUser([ActivityTrigger] ApprovalResponseDto approval, FunctionContext executionContext)
    {
        var logger = executionContext.GetLogger("SendEmailToUser");
        logger.LogInformation($"Sending email to user about SlotRequest {approval.InstanceId} being {approval.Status}");

        var dbContext = emailNotification.GetDbContext();
        var entity = await dbContext.MentoringSlotRequests.Include(u => u.RequestedByUser).Include(s => s.Slot)
            .FirstOrDefaultAsync(x => x.OrchestrationInstanceId == approval.InstanceId);
        var userEmailId = entity.RequestedByUser.Email;

        var request = new MeetingSlotRequest()
        {
            Purpose = entity.Purpose,
            Status = entity.Status == "Approved" ? SlotStatus.Approved : SlotStatus.Cancelled,
            MeetingSlotTime = entity.Slot.SlotDateTime,
            UserEmailId = userEmailId,
            UserId = entity.RequestedByUserId,
            UserName = entity.RequestedByUser.DisplayName
        };

        var emailBody = emailTemplateBuilder.BuildMeetingSlotEmail(request);


        var subject = request.Status switch
        {
            SlotStatus.Cancelled => "Your Meeting Slot is Cancelled",
            _ => "Your Meeting Slot is Confirmed"
        };

        var emailRequest = new SendGridEmailRequest
        {
            To = request.UserEmailId,
            Subject = subject,
            Body = emailBody,
            From = "learnsmartcoding@gmail.com"
        };

        var result = await emailNotification.SendEmail(emailRequest);

    }
}
