using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace RAJERP_SOEE.Models.ViewModels
{
    public class ProfileVM
    {
        public string Username { get; set; }
        public string FullName { get; set; }
        public bool IsActive { get; set; }
    }
}