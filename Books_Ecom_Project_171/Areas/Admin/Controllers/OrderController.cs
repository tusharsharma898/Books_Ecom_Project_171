using Books_Ecom_Project_171_DataAccess.Repository.IRepository;
using Books_Ecom_Project_171_Models;
using Books_Ecom_Project_171_Models.ViewModel;
using Humanizer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace Books_Ecom_Project_171.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class OrderController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderController(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        // Orders List
        public IActionResult Index()
        {
            return View();
        }


        // Get All Orders for DataTable
        #region APIs
        [HttpGet]
        public IActionResult GetAll(DateTime? fromDate, DateTime? toDate)
        {
            var query = _unitOfWork.OrderHeader.GetAll(
                includeProperties: "ApplicationUser"
            ).AsQueryable();

            if (fromDate.HasValue)
            {
                query = query.Where(o => o.OrderDate.Date >= fromDate.Value.Date);
            }

            if (toDate.HasValue)
            {
                query = query.Where(o => o.OrderDate.Date <= toDate.Value.Date);
            }

            var orders = query
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            var totalAmount = orders.Sum(o => o.OrderTotal);

            var orderList = orders.Select(o => new
            {
                id = o.Id,
                orderDate = o.OrderDate.ToString("dd/MM/yyyy"),
                userName = o.ApplicationUser.UserName,
                phoneNumber = o.PhoneNumber,
                email = o.ApplicationUser.Email,
                orderTotal = o.OrderTotal
            });

            return Json(new { data = orderList, total = totalAmount });
        }

        #endregion

        // Order Details
        public IActionResult Details(int id)
        {
            var order = _unitOfWork.OrderHeader.FirstOrDefault(
                o => o.Id == id,
                includeproperties: "ApplicationUser"
            );

            if (order == null)
            {
                return NotFound();
            }

            var orderDetails = _unitOfWork.OrderDetail.GetAll(
                od => od.OrderHeaderId == id,
                includeProperties: "Product"
            ).ToList();

            ViewBag.OrderDetails = orderDetails;
            ViewBag.AmountInWords = ((int)order.OrderTotal).ToWords();

            return View(order);
        }

        public IActionResult MonthlyReport()
        {
            var orders = _unitOfWork.OrderHeader.GetAll(includeProperties: "ApplicationUser").ToList();
            var grandTotal = orders.Sum(o => o.OrderTotal);
            var report = orders.GroupBy(o => new
                {
                    o.OrderDate.Year,
                    o.OrderDate.Month
                })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month).Select(g => new MonthlyOrderReportVM
                {
                    MonthYear = new DateTime(
                        g.Key.Year,
                        g.Key.Month,
                        1
                    ).ToString("MMMM yyyy"),
                    Orders = g.OrderBy(o => o.OrderDate).ToList(),
                    MonthlyTotal = g.Sum(o => o.OrderTotal),
                    GrandTotal = grandTotal}).ToList();
                 return View(report);
        }
       
        }
    }
