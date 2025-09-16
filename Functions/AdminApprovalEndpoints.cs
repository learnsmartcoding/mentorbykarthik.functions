using System.Net;
using MentorByKarthik.Functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;

namespace MentorByKarthik.Functions.Functions;
public class AdminApprovalEndpoints
{
    private readonly ILogger<AdminApprovalEndpoints> _logger;

    public AdminApprovalEndpoints(ILogger<AdminApprovalEndpoints> logger)
    {
        _logger = logger;
    }

    [Function("ApproveMentoringRequest")]
    public async Task<HttpResponseData> ApproveMentoringRequest(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "ApproveMentoringRequest/{instanceId}")] HttpRequestData req,
        string instanceId,
        [DurableClient] DurableTaskClient client)
    {
        _logger.LogInformation($"Admin approved mentoring request for InstanceId: {instanceId}");


        // Check orchestration status first
        var status = await client.GetInstanceAsync(instanceId);

        if (status == null)
        {
            var notFoundResponse = req.CreateResponse(HttpStatusCode.NotFound);
            await notFoundResponse.WriteStringAsync($"No orchestration found with InstanceId: {instanceId}");
            return notFoundResponse;
        }

        if (status.RuntimeStatus != OrchestrationRuntimeStatus.Running &&
            status.RuntimeStatus != OrchestrationRuntimeStatus.Pending)
        {
            var conflictResponse = req.CreateResponse(HttpStatusCode.Conflict);
            await conflictResponse.WriteStringAsync($"Orchestration with InstanceId: {instanceId} is not running (current status: {status.RuntimeStatus}). Approval cannot be processed.");
            return conflictResponse;
        }


        var approvalDto = new ApprovalResponseDto
        {
            InstanceId = instanceId,
            Status = "Approved"
        };

        await client.RaiseEventAsync(instanceId, "ApprovalResponse", approvalDto);

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync("Request approved successfully.");
        return response;
    }

    [Function("RejectMentoringRequest")]
    public async Task<HttpResponseData> RejectMentoringRequest(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "RejectMentoringRequest/{instanceId}")] HttpRequestData req,
        string instanceId,
        [DurableClient] DurableTaskClient client)
    {
        _logger.LogInformation($"Admin rejected mentoring request for InstanceId: {instanceId}");
        
        var status = await client.GetInstanceAsync(instanceId);

        if (status == null)
        {
            var notFoundResponse = req.CreateResponse(HttpStatusCode.NotFound);
            await notFoundResponse.WriteStringAsync($"No orchestration found with InstanceId: {instanceId}");
            return notFoundResponse;
        }

        if (status.RuntimeStatus != OrchestrationRuntimeStatus.Running &&
            status.RuntimeStatus != OrchestrationRuntimeStatus.Pending)
        {
            var conflictResponse = req.CreateResponse(HttpStatusCode.Conflict);
            await conflictResponse.WriteStringAsync($"Orchestration with InstanceId: {instanceId} is not running (current status: {status.RuntimeStatus}). Rejection cannot be processed.");
            return conflictResponse;
        }

        var approvalDto = new ApprovalResponseDto
        {
            InstanceId = instanceId,
            Status = "Cancelled"
        };

        await client.RaiseEventAsync(instanceId, "ApprovalResponse", approvalDto);

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync("Request rejected successfully.");
        return response;
    }
}
