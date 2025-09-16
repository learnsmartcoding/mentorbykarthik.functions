using LSC.MentorByKarthik.Infrastructure;
using MentorByKarthik.Functions.Entities;
using MentorByKarthik.Functions.Interface;
using MentorByKarthik.Functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Sql;
using Microsoft.DurableTask.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Configuration;

namespace MentorByKarthik.Functions.Functions;

public class MentoringSlotRequestTrigger
{
    private readonly ILogger _logger;
    private readonly IConfiguration configuration;
    private readonly IEmailNotification emailNotification;

    public MentoringSlotRequestTrigger(ILoggerFactory loggerFactory, IConfiguration configuration,
        IEmailNotification emailNotification)
    {
        _logger = loggerFactory.CreateLogger<MentoringSlotRequestTrigger>();
        this.configuration = configuration;
        this.emailNotification = emailNotification;
    }

    // Visit https://aka.ms/sqltrigger to learn how to use this trigger binding
    [Function("MentoringSlotRequestTrigger")]
    public async Task Run(
        [SqlTrigger("[dbo].[MentoringSlotRequest]", "SqlConnectionString")] IReadOnlyList<SqlChange<MentoringSlotRequest>> changes,
            FunctionContext context, [DurableClient] DurableTaskClient durableClient)
    {
        var dbContext = emailNotification.GetDbContext();

        _logger.LogInformation("SQL Changes: " + JsonConvert.SerializeObject(changes));
        foreach (var change in changes)
        {
            if (change.Operation == SqlChangeOperation.Insert)
            {
                var entity = change.Item;
                _logger.LogInformation($"New MentoringSlotRequest inserted: {entity.RequestId}");

                var modelToSend = new UserSlotRequest()
                {
                    RequestId = entity.RequestId,
                    ApprovedOn = entity.ApprovedOn,
                    CancelledOn = entity.CancelledOn,
                    CreatedOn = entity.CreatedOn,
                    IsApproved = entity.IsApproved,
                    Purpose = entity.Purpose,
                    RequestedByUserId = entity.RequestedByUserId,
                    SlotId = entity.SlotId,
                    Status = entity.Status
                };
                var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
                    "StartSlotApprovalWorkflow",
                    modelToSend);

                var entityToUpdate = dbContext.MentoringSlotRequests.Find(entity.RequestId);
                if(entityToUpdate != null)
                {
                    entityToUpdate.OrchestrationInstanceId = instanceId;
                    dbContext.MentoringSlotRequests.Update(entityToUpdate);
                    await dbContext.SaveChangesAsync();
                }
                else
                {
                    _logger.LogError($"MentoringSlotRequest with ID {entity.RequestId} not found for update.");
                }
            }
        }

    }

    
}
