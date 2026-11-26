using System;
using System.Collections.Generic;
using System.Text;

namespace Books_Ecom_Project_171_Models.ViewModel
{
    public class ShoppingCartVM
    {
        public IEnumerable<ShoppingCart> ListCart { get; set; }
        public OrderHeader OrderHeader { get; set; }
        public List<int> SelectedCartIds { get; set; } = new List<int>();
    }
}
