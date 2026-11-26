
using Books_Ecom_Project_171_DataAccess.Repository.IRepository;
using Books_Ecom_Project_171_Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace Books_Ecom_Project_171.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize]
    public class OrderController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderController(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        public IActionResult MyOrders()
        {
            var userId = _userManager.GetUserId(User);

            var orderDetails = _unitOfWork.OrderDetail.GetAll(
                od => od.OrderHeader.ApplicationUserId == userId,
                includeProperties: "Product,OrderHeader"
            )
            .OrderByDescending(od => od.OrderHeader.OrderDate)
            .ToList();

            return View(orderDetails);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult OrderAgain(int orderDetailId)
        {
            var userId = _userManager.GetUserId(User);

            // Get the previously purchased book and verify its owner
            var orderDetail = _unitOfWork.OrderDetail.FirstOrDefault(
                od => od.Id == orderDetailId
            );

            if (orderDetail == null)
            {
                return NotFound();
            }

            var orderHeader = _unitOfWork.OrderHeader.FirstOrDefault(
                oh => oh.Id == orderDetail.OrderHeaderId
            );

            if (orderHeader == null || orderHeader.ApplicationUserId != userId)
            {
                return NotFound();
            }

            // Check whether this book is already in the customer's cart
            var cartItem = _unitOfWork.ShoppingCart.FirstOrDefault(
                c => c.ApplicationUserId == userId
                     && c.ProductId == orderDetail.productId
            );

            if (cartItem == null)
            {
                var shoppingCart = new ShoppingCart
                {
                    ProductId = orderDetail.productId,
                    ApplicationUserId = userId,
                    Count = orderDetail.Count
                };

                _unitOfWork.ShoppingCart.Add(shoppingCart);
            }
            else
            {
                cartItem.Count += orderDetail.Count;
                _unitOfWork.ShoppingCart.Update(cartItem);
            }

            _unitOfWork.Save();

            return RedirectToAction("Index", "Cart", new { area = "Customer" });
        }

    }
}
