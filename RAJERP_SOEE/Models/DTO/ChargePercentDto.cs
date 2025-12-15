using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace RAJERP_SOEE.Models.DTO
{
    public class ChargePercentDto
    {
        public decimal RislPercent { get; set; }     // Percentage AS RislPercent
        public decimal CgstPercent { get; set; }
        public decimal SgstPercent { get; set; }
        public int ChargeSlabID { get; set; }
        public DateTime EffectiveFrom { get; set; }

        

    }
}