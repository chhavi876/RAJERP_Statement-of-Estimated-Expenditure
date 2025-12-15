using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace RAJERP_SOEE.Models.ViewModels
{
    public class SOEEListItemVM
    {
        public int SOEEID { get; set; }
        public string RefNo { get; set; }
        public DateTime Date { get; set; }
        public string ProjectName { get; set; }
        public string CustomerName { get; set; }
        public string MarkTo { get; set; }
        public decimal? TotalAmount { get; set; }
        public string Status { get; set; }
    }
}