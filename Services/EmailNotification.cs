using LSC.MentorByKarthik.Infrastructure;
using MentorByKarthik.Functions.Interface;
using MentorByKarthik.Functions.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace MentorByKarthik.Functions.Services
{
    public class EmailNotification : IEmailNotification
    {
        private readonly IConfiguration configuration;
        private readonly ILogger<EmailNotification> logger;

        public EmailNotification(IConfiguration configuration,
            ILogger<EmailNotification> logger)
        {
            this.configuration = configuration;
            this.logger = logger;
        }
        public async Task<bool> SendEmail(SendGridEmailRequest request)
        {
            var apiKey = configuration["SENDGRID_API_KEY"];
            var fromEmail = configuration["From"];
            var fromName = "Learn Smart Coding";//configuration["FromName"] ?? "Learn Smart Coding";

            var from = new EmailAddress(fromEmail, fromName);
            var to = new EmailAddress(request.To);
            var subject = request.Subject;
            var plainTextContent = request.Body; // or strip HTML if needed
            var htmlContent = request.Body;

            var msg = MailHelper.CreateSingleEmail(from, to, subject, plainTextContent, htmlContent);

            var client = new SendGridClient(apiKey);
            logger.LogInformation($"Sending email to {request.To} with subject: {subject}");

            var response = await client.SendEmailAsync(msg).ConfigureAwait(false);
            var responseBody = await response.Body.ReadAsStringAsync();

            logger.LogInformation($"Status Code: {response.StatusCode}");
            logger.LogInformation($"Response Body: {responseBody}");

            return response.StatusCode == System.Net.HttpStatusCode.Accepted;
        }

        public MentorByKarthikContext GetDbContext()
        {
            //Read connection string value from our local settings from project.
            string connectionString = configuration.GetConnectionString("DbContext");

            if (string.IsNullOrEmpty(connectionString))
            {
                logger.LogError("The connection string is null or empty.");
                throw new InvalidOperationException("The connection string has not been initialized.");
            }

            var optionsBuilder = new DbContextOptionsBuilder<MentorByKarthikContext>();
            optionsBuilder.UseSqlServer(connectionString);

            var onlineCourseDbContext = new MentorByKarthikContext(optionsBuilder.Options);
            return onlineCourseDbContext;
        }
    }
}
