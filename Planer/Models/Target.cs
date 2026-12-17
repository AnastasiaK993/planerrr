using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Planer.Models
{
    public class Target
    {
        public int IdTarget { get; set; }
        public bool Status { get; set; }
        public string? Text { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int IdProfile { get; set; }
    }
}
