using LSC.MentorByKarthik.Infrastructure;
using MentorByKarthik.Functions.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MentorByKarthik.Functions.Interface
{
    public interface IEmailNotification
    {
        Task<bool> SendEmail(SendGridEmailRequest request);
        MentorByKarthikContext GetDbContext();
    }
}
