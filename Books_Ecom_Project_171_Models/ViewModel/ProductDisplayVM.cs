using System;
using System.Collections.Generic;
using System.Text;

namespace Books_Ecom_Project_171_Models.ViewModel
{
    public class ProductDisplayVM
    {
        public IEnumerable<Product> Product { get; set; }
        public IEnumerable<OrderDetail> OrderDetails { get; set; }
    }
}
