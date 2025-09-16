using Azure.Core;

using MentorByKarthik.Functions.Interface;
using MentorByKarthik.Functions.Models;
using Microsoft.Extensions.Configuration;

namespace MentorByKarthik.Functions.Services
{
    public class EmailTemplateBuilder : IEmailTemplateBuilder
    {
        private readonly IConfiguration configuration;

        public EmailTemplateBuilder(IConfiguration configuration)
        {
            this.configuration = configuration;
        }
        public string BuildAdminSlotApprovalEmail(UserSlotRequest request, string userDisplayName)
        {
            var runningAppBaseUrl = configuration["AppBaseDomainUrl"] ?? "";
            var approvalFunctionKey = configuration["ApprovalFunctionKey"] ?? "";
            var cancelFunctionKey = configuration["CancelFunctionKey"] ?? "";
            var approveUrl = $"{runningAppBaseUrl}/api/ApproveMentoringRequest/{request.OrchestrationInstanceId}?code={approvalFunctionKey}";
            var rejectUrl = $"{runningAppBaseUrl}/api/RejectMentoringRequest/{request.OrchestrationInstanceId}?code={cancelFunctionKey}";

            var emailBody = $@"
                    <!DOCTYPE html>
                    <html lang='en'>
                    <head>
                        <meta charset='UTF-8' />
                        <meta name='viewport' content='width=device-width, initial-scale=1.0' />
                        <title>Mentoring Slot Request Approval</title>
                    </head>
                    <body style='margin:0; padding:0; font-family: Arial, sans-serif; background-color:#f4f4f7;'>
                        <table role='presentation' border='0' cellpadding='0' cellspacing='0' width='100%'>
                            <tr>
                                <td align='center' style='padding: 20px 10px;'>
                                    <table role='presentation' border='0' cellpadding='0' cellspacing='0' width='600' style='background:#ffffff; border-radius: 8px; box-shadow: 0 2px 5px rgba(0,0,0,0.1);'>
                                        <tr>
                                            <td style='padding: 30px; text-align: center; border-bottom: 1px solid #eaeaea;'>
                                                <h2 style='color:#333333; margin:0;'>New Mentoring Slot Request Pending Approval</h2>
                                            </td>
                                        </tr>
                                        <tr>
                                            <td style='padding: 20px 30px; color:#555555; font-size: 16px; line-height: 1.5;'>
                                                <p><strong>Requested By User Name (ID):</strong>{userDisplayName} ({request.RequestedByUserId})</p>
                                                <p><strong>Slot ID:</strong> {request.SlotId}</p>
                                                <p><strong>Purpose:</strong> {request.Purpose}</p>
                                                <p><strong>Requested On:</strong> {request.CreatedOn:f}</p>
                                            </td>
                                        </tr>
                                        <tr>
                                            <td style='padding: 20px 30px; text-align: center;'>
                                                <a href='{approveUrl}' 
                                                   style='background-color: #28a745; color: #ffffff; padding: 12px 25px; margin-right: 10px; border-radius: 5px; text-decoration: none; font-weight: bold; display: inline-block;'>
                                                   Approve
                                                </a>
                                                <a href='{rejectUrl}' 
                                                   style='background-color: #dc3545; color: #ffffff; padding: 12px 25px; border-radius: 5px; text-decoration: none; font-weight: bold; display: inline-block;'>
                                                   Reject
                                                </a>
                                            </td>
                                        </tr>
                                        <tr>
                                            <td style='padding: 20px 30px; font-size: 12px; color: #999999; text-align: center;'>
                                                <p style='margin:0;'>If you did not expect this email, please ignore it.</p>
                                            </td>
                                        </tr>
                                    </table>
                                </td>
                            </tr>
                        </table>
                    </body>
                    </html>";

            return emailBody;
        }


        public string BuildMeetingSlotEmail(MeetingSlotRequest request)
        {
            var timeFormatted = request.MeetingSlotTime.ToString("f");

            string statusMessage = request.Status switch
            {
                SlotStatus.Approved => $@"
                <p>
                  Your meeting request has been <strong>approved</strong> by Karthik. 
                  You will receive a calendar invite <strong>one day prior</strong> to the meeting.
                </p>
                <p>
                  In case of any changes, we will notify you before the meeting starts.
                </p>",
                SlotStatus.Cancelled => $@"
                <p>
                  We regret to inform you that your meeting scheduled at <strong>{timeFormatted}</strong> 
                  has been <strong>cancelled</strong> by Karthik.
                </p>
                <p>
                  We apologize for any inconvenience. Please feel free to book another available slot.
                </p>",
                _ => ""
            };

            return $@"
        <html>
          <head>
            <style>
              body {{
                font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
                background-color: #f4f4f4;
                margin: 0;
                padding: 0;
              }}
              .container {{
                max-width: 600px;
                margin: 30px auto;
                background-color: #ffffff;
                border-radius: 10px;
                box-shadow: 0 0 10px rgba(0,0,0,0.1);
                padding: 30px;
              }}
              h2 {{
                color: #2c3e50;
                margin-bottom: 20px;
              }}
              p {{
                color: #34495e;
                font-size: 15px;
                line-height: 1.6;
              }}
              .highlight {{
                background-color: #ecf0f1;
                padding: 10px;
                border-radius: 5px;
                margin-top: 10px;
                font-weight: 500;
              }}
              .footer {{
                margin-top: 30px;
                font-size: 13px;
                color: #7f8c8d;
                text-align: center;
              }}
            </style>
          </head>
          <body>
            <div class='container'>
              <h2>Meeting Slot {(request.Status == SlotStatus.Cancelled ? "Cancellation" : "Confirmation")}</h2>
              <p>Hello <strong>{request.UserName}</strong>,</p>
              <p>Here are your meeting details:</p>

              <div class='highlight'>
                <p><strong>Meeting Time:</strong> {timeFormatted}</p>
                <p><strong>Purpose:</strong> {request.Purpose}</p>
              </div>

              {statusMessage}

              <div class='footer'>
                <p>Thanks,<br/>Learn Smart Coding Team</p>
              </div>
            </div>
          </body>
        </html>";
        }

        public string BuildMentoringReminderEmail(DateTime slotDateTime, string meetingInvite, string userDisplayName)
        {
            // Ensure UTC baseline
            var utc = slotDateTime.ToUniversalTime().ToString("u");

            // Convert to ET (Eastern Standard Time)
            var et = TimeZoneInfo.ConvertTimeFromUtc(slotDateTime.ToUniversalTime(),
                            TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time")).ToString("f");

            // Convert to IST (India Standard Time)
            var ist = TimeZoneInfo.ConvertTimeFromUtc(slotDateTime.ToUniversalTime(),
                            TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")).ToString("f");

            var emailBody = $@"
 <!DOCTYPE html>
 <html lang='en'>
 <head>
     <meta charset='UTF-8' />
     <meta name='viewport' content='width=device-width, initial-scale=1.0' />
     <title>Upcoming Mentoring Session Reminder</title>
 </head>
 <body style='margin:0; padding:0; font-family: Arial, sans-serif; background-color:#f4f4f7;'>
     <table role='presentation' border='0' cellpadding='0' cellspacing='0' width='100%'>
         <tr>
             <td align='center' style='padding: 20px 10px;'>
                 <table role='presentation' border='0' cellpadding='0' cellspacing='0' width='600' style='background:#ffffff; border-radius: 8px; box-shadow: 0 2px 5px rgba(0,0,0,0.1);'>
                     <tr>
                         <td style='padding: 30px; text-align: center; border-bottom: 1px solid #eaeaea;'>
                             <h2 style='color:#333333; margin:0;'>Your Mentoring Session is Coming Up!</h2>
                         </td>
                     </tr>
                     <tr>
                         <td style='padding: 20px 30px; color:#555555; font-size: 16px; line-height: 1.5;'>
                             <p>Hello <strong>{userDisplayName}</strong>,</p>
                             <p>This is a friendly reminder that your mentoring session is scheduled as follows:</p>
                             <ul style='padding-left: 20px;'>                                        
                                 <li><strong>Date & Time (UTC):</strong> {utc}</li>
                                 <li><strong>Date & Time (ET):</strong> {et}</li>
                                 <li><strong>Date & Time (IST):</strong> {ist}</li>
                                <li><strong>Meeting Invite:</strong> {meetingInvite}</li>
                             </ul>
                             <p>You can join your session using the link below:</p>
                         </td>
                     </tr>
                     <tr>
                         <td style='padding: 20px 30px; text-align: center;'>
                             <a href='{meetingInvite}' 
                                style='background-color: #007bff; color: #ffffff; padding: 12px 25px; border-radius: 5px; text-decoration: none; font-weight: bold; display: inline-block;'>
                                Join Session
                             </a>
                         </td>
                     </tr>
                     <tr>
                         <td style='padding: 20px 30px; font-size: 14px; color: #777777;'>
                             <p>Please ensure you have a stable internet connection before joining.</p>
                             <p>If you have any issues, feel free to reach out to your mentor or the support team.</p>
                         </td>
                     </tr>
                     <tr>
                         <td style='padding: 20px 30px; font-size: 12px; color: #999999; text-align: center; border-top: 1px solid #eaeaea;'>
                             <p style='margin:0;'>If you did not expect this email, please ignore it.</p>
                         </td>
                     </tr>
                 </table>
             </td>
         </tr>
     </table>
 </body>
 </html>";

            return emailBody;
        }

    }

}
