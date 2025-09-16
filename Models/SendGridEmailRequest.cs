using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MentorByKarthik.Functions.Models
{
    public class SendGridEmailRequest
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public string Subject { get; set; } = "Notification From MentorByKarthik";
        public string Body { get; set; }    
    }
}
