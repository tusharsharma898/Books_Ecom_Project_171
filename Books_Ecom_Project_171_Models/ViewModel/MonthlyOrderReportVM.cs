using System;
using System.Collections.Generic;
using System.Text;

namespace Books_Ecom_Project_171_Models.ViewModel
{
    public class MonthlyOrderReportVM
    {
        public string MonthYear { get; set; }

        public List<OrderHeader> Orders { get; set; }

        public double MonthlyTotal { get; set; }

        public double GrandTotal { get; set; }
    }
}
