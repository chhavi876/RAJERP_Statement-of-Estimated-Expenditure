using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace RAJERP_SOEE.Models.ViewModels
{
    public class ProjectVM
    {
        public int ProjectID { get; set; }

        public string ProjectName { get; set; }

        public int CustomerID { get; set; }

        public decimal ProjectCost { get; set; }

        public string MarkTo { get; set; }
    }


}