using MentorByKarthik.Functions.Interface;
using MentorByKarthik.Functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace MentorByKarthik.Functions.Functions;

public class MeetingSlotFunction
{
    private readonly ILogger<MeetingSlotFunction> _logger;
    private readonly IEmailNotification emailNotification;
    private readonly IEmailTemplateBuilder emailTemplateBuilder;

    public MeetingSlotFunction(ILogger<MeetingSlotFunction> logger,
        IEmailNotification emailNotification, IEmailTemplateBuilder emailTemplateBuilder)
    {
        _logger = logger;
        this.emailNotification = emailNotification;
        this.emailTemplateBuilder = emailTemplateBuilder;
    }

    [Function("SendMeetingSlotEmail")]
    public async Task<HttpResponseData> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req)
    {
        try
        {
            var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var request = JsonSerializer.Deserialize<MeetingSlotRequest>(
                            requestBody,
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                        );

            if (request is null || string.IsNullOrWhiteSpace(request.UserName))
            {
                var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await badResponse.WriteStringAsync("Invalid request payload.");
                return badResponse;
            }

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

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync("Meeting slot email sent successfully.");
            return response;

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while processing meeting slot email.");
            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteStringAsync("Something went wrong while sending the email.");
            return errorResponse;
        }
    }
}