using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Planer.Models
{
 
        public class UserProfile
        {
            public int IdProfile { get; set; }
            public int? IdPersona { get; set; }
         public string? Username { get; set; }
        public string Password { get; set; } = "";
            public int AllExperience { get; set; }
        }
    
}
