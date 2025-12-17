using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RAJERP_SOEE.Models.ViewModels
{
    public class SOEEItemVM
    {
        public int ItemID { get; set; }              // for edit scenarios
        public int? ServiceTypeID { get; set; }
        public string ServiceTypeName { get; set; }  // optional for display
        public string DescriptionOfWork { get; set; }
        public decimal Quantity { get; set; }
        public string Unit { get; set; } // optional, unused
        public decimal UnitCost { get; set; }
        public decimal TotalAmount { get; set; }     // Quantity * UnitCost

        public decimal RislRate { get; set; }
        public decimal RislAmount { get; set; }
        public decimal CgstRate { get; set; }
        public decimal CgstAmount { get; set; }
        public decimal SgstRate { get; set; }
        public decimal SgstAmount { get; set; }
        public decimal GrandTotal { get; set; }
    }

    public class SOEEVM
    {
        public int SOEEID { get; set; }

        [Display(Name = "Reference No.")]
        public string RefNo { get; set; }

        [Required]
        public DateTime Date { get; set; } = DateTime.Now;

        [Required]
        public int ProjectID { get; set; }
        public int? CustomerID { get; set; }
        public string CustomerName { get; set; }
        public string MarkTo { get; set; }
        public string Subject { get; set; }
        public string ReferenceText { get; set; }
        public string Content { get; set; }

        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Draft";

        
        public SOEE SOEE { get; set; }
        public List<SOEEItemVM> SOEEItems { get; set; } = new List<SOEEItemVM>();
        public string ProjectName { get; set; }
    }

}
