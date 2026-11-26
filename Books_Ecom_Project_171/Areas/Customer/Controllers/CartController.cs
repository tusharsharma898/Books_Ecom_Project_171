using Books_Ecom_Project_171.Services;
using Books_Ecom_Project_171_DataAccess.Repository.IRepository;
using Books_Ecom_Project_171_Models;
using Books_Ecom_Project_171_Models.ViewModel;
using Books_Ecom_Project_171_Utility;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Stripe;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;

namespace Books_Ecom_Project_171.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class CartController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private static bool IsEmailConfirm = false;
        private readonly IEmailSender _emailSender;
        private readonly UserManager<ApplicationUser> _userManager;
        //private readonly TwilioService _twilioService;
        public CartController(IUnitOfWork unitOfWork,IEmailSender emailSender,UserManager<ApplicationUser> userManager)//, TwilioService twilioService
        {
            _unitOfWork = unitOfWork;
            _emailSender = emailSender;
            _userManager = userManager;
            //_twilioService = twilioService;
        }
        [BindProperty]
        public ShoppingCartVM shoppingCartVM { get; set; }
        public IActionResult Index()
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimIdentity.FindFirst(ClaimTypes.NameIdentifier);
            if(claims == null)
            {
                shoppingCartVM = new ShoppingCartVM()
                {
                    ListCart = new List<ShoppingCart>()
                };
                return View(shoppingCartVM);
            }
            shoppingCartVM = new ShoppingCartVM()
            {
                ListCart = _unitOfWork.ShoppingCart.GetAll(sc => sc.ApplicationUserId == claims.Value, includeProperties: "Product"),
                OrderHeader = new OrderHeader()
            };
            shoppingCartVM.OrderHeader.OrderTotal = 0;
            shoppingCartVM.OrderHeader.ApplicationUser = _unitOfWork.ApplicationUser.FirstOrDefault(au => au.Id == claims.Value);
            foreach (var list in shoppingCartVM.ListCart)
            {
                list.Price = SD.GetPriceBasedOnQuantity(list.Count, list.Product.Price, list.Product.Price50, list.Product.Price100);
                shoppingCartVM.OrderHeader.OrderTotal += (list.Count * list.Price);
                if (list.Product.Description.Length > 100)
                {
                    list.Product.Description = list.Product.Description.Substring(0, 99) + "...";
                }
            }
           
            return View(shoppingCartVM);
        }
      
        public IActionResult plus(int id)
        {
            var cart = _unitOfWork.ShoppingCart.Get(id);
            cart.Count += 1;
            _unitOfWork.Save();
            return RedirectToAction("Index");
        }
        public IActionResult minus(int id)
        {
            var cart = _unitOfWork.ShoppingCart.Get(id);
            if (cart.Count > 1)
            {
                cart.Count -= 1;
                _unitOfWork.Save();
            }
            return RedirectToAction("Index");
        }
        public IActionResult summary(List<int> ids)
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimIdentity.FindFirst(ClaimTypes.NameIdentifier);
            if (claims == null) return NotFound();

            if (ids == null || !ids.Any())
            {
                TempData["error"] = "Please select at least one item.";
                return RedirectToAction(nameof(Index));
            }

            shoppingCartVM = new ShoppingCartVM()
            {
                ListCart = _unitOfWork.ShoppingCart.GetAll(sp => sp.ApplicationUserId == claims.Value && ids.Contains(sp.Id),includeProperties: "Product").ToList(),
                OrderHeader = new OrderHeader(),
                SelectedCartIds = ids
            };
            shoppingCartVM.OrderHeader.ApplicationUser = _unitOfWork.ApplicationUser.FirstOrDefault(a => a.Id == claims.Value);

            foreach (var list in shoppingCartVM.ListCart)
            {
                list.Price = SD.GetPriceBasedOnQuantity(list.Count, list.Product.Price, list.Product.Price50, list.Product.Price100);
                shoppingCartVM.OrderHeader.OrderTotal += (list.Price * list.Count);
                if (list.Product.Description.Length > 100)
                {
                    list.Product.Description = list.Product.Description.Substring(0, 99) + "...";
                }
            }
            shoppingCartVM.OrderHeader.Name = shoppingCartVM.OrderHeader.ApplicationUser.Name;
            shoppingCartVM.OrderHeader.StreetAddress = shoppingCartVM.OrderHeader.ApplicationUser.StreetAdress;
            shoppingCartVM.OrderHeader.City = shoppingCartVM.OrderHeader.ApplicationUser.City;
            shoppingCartVM.OrderHeader.State = shoppingCartVM.OrderHeader.ApplicationUser.State;
            shoppingCartVM.OrderHeader.PostalCode = shoppingCartVM.OrderHeader.ApplicationUser.PostalCode;
            shoppingCartVM.OrderHeader.PhoneNumber = shoppingCartVM.OrderHeader.ApplicationUser.PhoneNumber;

            if (!IsEmailConfirm)
            {
                ViewBag.EmailMessage = "Email Has been sent please Verify!!!";
                ViewBag.EmailCSS = "text-success";
                IsEmailConfirm = false;
            }
            else
            {
                ViewBag.EmailMessage = "Email must be confirm for authorized customer!!";
                ViewBag.EmailCSS = "text-danger";
            }
            return View(shoppingCartVM);
        }
        [HttpPost]
        [ActionName("summary")]
        public async Task<IActionResult> summaryPost(string paymentMethodId, string action)
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimIdentity.FindFirst(ClaimTypes.NameIdentifier);
            if (claims == null) return NotFound();

            // RESEND CONFIRMATION EMAIL
            if (action == "resendEmail")
            {
                var user = _unitOfWork.ApplicationUser.FirstOrDefault(au => au.Id == claims.Value);
                if (user == null) return NotFound();
                var userId = await _userManager.GetUserIdAsync(user);
                var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code)
                );
                var callbackUrl = Url.Page(
                    "/Account/ConfirmEmail",
                    pageHandler: null,
                    values: new
                    {
                        area = "Identity",
                        userId = userId,
                        code = code
                    },
                    protocol: Request.Scheme
                );

                await _emailSender.SendEmailAsync(
                    user.Email,"Confirm your email",$"Please confirm your account by " +
                    $"<a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>" + $"clicking here</a>."
                );
                TempData["success"] = "Confirmation email has been sent.";
                return RedirectToAction("summary", new
                {ids = shoppingCartVM.SelectedCartIds});
            }
           
            var ids = shoppingCartVM.SelectedCartIds;
            if (ids == null || !ids.Any()) return RedirectToAction(nameof(Index));

            if (shoppingCartVM.OrderHeader == null)
            {
                shoppingCartVM.OrderHeader = new OrderHeader();
            }
            shoppingCartVM.ListCart = _unitOfWork.ShoppingCart.GetAll(sc => sc.ApplicationUserId == claims.Value && ids.Contains(sc.Id),includeProperties: "Product").ToList();
            shoppingCartVM.OrderHeader.ApplicationUser =
                _unitOfWork.ApplicationUser
                    .FirstOrDefault(au => au.Id == claims.Value);

            shoppingCartVM.OrderHeader.OrderStatus = SD.OrderStatusPending;
            shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusPending;
            shoppingCartVM.OrderHeader.OrderDate = DateTime.Now;
            shoppingCartVM.OrderHeader.ApplicationUserId = claims.Value;

            _unitOfWork.OrderHeader.Add(shoppingCartVM.OrderHeader);
            _unitOfWork.Save();

            foreach (var list in shoppingCartVM.ListCart)
            {
                list.Price = SD.GetPriceBasedOnQuantity(
                    list.Count,
                    list.Product.Price,
                    list.Product.Price50,
                    list.Product.Price100);
                shoppingCartVM.OrderHeader.OrderTotal +=(list.Price * list.Count);
                OrderDetail orderDetail = new OrderDetail()
                {
                    OrderHeaderId = shoppingCartVM.OrderHeader.Id,
                    productId = list.ProductId,
                    Price = list.Price,
                    Count = list.Count
                };

                _unitOfWork.OrderDetail.Add(orderDetail);
                _unitOfWork.Save();
            }

            _unitOfWork.ShoppingCart.RemoveRange(shoppingCartVM.ListCart);
            _unitOfWork.Save();

            HttpContext.Session.SetInt32(SD.Ss_CartSessionCount,
                _unitOfWork.ShoppingCart.GetAll(sc => sc.ApplicationUserId == claims.Value).Count());

            if (paymentMethodId == null)
            {
                shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusDelayPayment;
                shoppingCartVM.OrderHeader.PaymentDueDate = DateTime.Now.AddDays(30);
                shoppingCartVM.OrderHeader.OrderStatus = SD.OrderStatusPending;
            }
            else
            {
                var options = new PaymentIntentCreateOptions
                {
                    Amount = Convert.ToInt64(shoppingCartVM.OrderHeader.OrderTotal * 100),
                    Currency = "usd",
                    PaymentMethod = paymentMethodId,
                    Confirm = true,
                    Description = "Order Id: " + shoppingCartVM.OrderHeader.Id
                };

                var service = new PaymentIntentService();
                PaymentIntent paymentIntent = service.Create(options);

                if (paymentIntent.Status == "succeeded")
                {
                    shoppingCartVM.OrderHeader.OrderStatus = SD.OrderStatusApproved;
                    shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusApproved;
                    shoppingCartVM.OrderHeader.TransactionId = paymentIntent.Id;
                    shoppingCartVM.OrderHeader.OrderDate = DateTime.Now;
                }
                else
                {
                    shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusRejected;
                }

            }
            // Save changes for both payment paths
            _unitOfWork.Save();
        

            // Send Order Confirmation Email
            var userEmail = shoppingCartVM.OrderHeader.ApplicationUser?.Email;

            if (!string.IsNullOrEmpty(userEmail) &&
                shoppingCartVM.OrderHeader.PaymentStatus != SD.PaymentStatusRejected)
            {
                await _emailSender.SendEmailAsync(
                    userEmail,
                    "Order Confirmation",
                    $@"
        <h2>Thank you for your order!</h2>
        <p>Your order has been placed successfully.</p>
        <p><strong>Order ID:</strong> {shoppingCartVM.OrderHeader.Id}</p>
        <p><strong>Order Total:</strong> {shoppingCartVM.OrderHeader.OrderTotal}</p>
        <p>Thank you for shopping with us!</p>
        "
                );
            }

            //        if (!string.IsNullOrEmpty(shoppingCartVM.OrderHeader.ApplicationUser.PhoneNumber))
            //        {
            //            _twilioService.SendOrderSms(shoppingCartVM.OrderHeader.ApplicationUser.PhoneNumber,shoppingCartVM.OrderHeader.Id);
            //        }
            //        if (!string.IsNullOrEmpty(
            //shoppingCartVM.OrderHeader.ApplicationUser.PhoneNumber))
            //        {
            //            _twilioService.MakeOrderCall(shoppingCartVM.OrderHeader.ApplicationUser.PhoneNumber,shoppingCartVM.OrderHeader.Id);
            //        }
            return RedirectToAction("OrderConfirmation","Cart",new { id = shoppingCartVM.OrderHeader.Id });
        }
        [HttpGet]
        [HttpPost]
        public IActionResult OrderCall(int orderId)
        {
            var response = new Twilio.TwiML.VoiceResponse();

            var gather = new Twilio.TwiML.Voice.Gather(
                numDigits: 1,
                action: new Uri(
                    "https://riverbed-squeegee-risotto.ngrok-free.dev/Customer/Cart/OrderCallResponse?orderId="+ orderId),
                method: Twilio.Http.HttpMethod.Post
            );
            gather.Say("Hello. Your order number " + orderId +" has been placed. " +"Press 1 to confirm your order. " +"Press 2 to cancel your order.");
            response.Append(gather);
            return Content(response.ToString(),"application/xml");
        }

        [HttpPost]
        public IActionResult OrderCallResponse(int orderId, string Digits)
        {
            var order = _unitOfWork.OrderHeader.Get(orderId);

            if (order == null)
                return NotFound();

            var response = new Twilio.TwiML.VoiceResponse();

            if (Digits == "1")
            {
                order.OrderStatus = SD.OrderStatusApproved;
                _unitOfWork.Save();

                response.Say("Thank you. Your order has been confirmed. Goodbye.");
            }
            else if (Digits == "2")
            {
                order.OrderStatus = SD.OrderStatusCancelled;
                _unitOfWork.Save();
                response.Say("Your order has been cancelled. Goodbye.");
            }
            else
            {
                response.Say("Sorry, that was not a valid choice. Goodbye.");
            }
            return Content(response.ToString(),"application/xml");
        }
        public IActionResult OrderConfirmation(int id)
        {
            var orderHeader = _unitOfWork.OrderHeader.Get(id);

            if (orderHeader == null)
            {
                return NotFound();
            }

            return View(orderHeader);
        }
        #region APIs
        public IActionResult delete(int id)
        {
            var cart = _unitOfWork.ShoppingCart.Get(id);
            if (cart == null)
                return Json(new { success = false, message = "not able to delete from cart!!" });
            _unitOfWork.ShoppingCart.Remove(cart);
            _unitOfWork.Save();
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var claim = claimIdentity.FindFirst(ClaimTypes.NameIdentifier);

            if (claim != null)
            {
                var count = _unitOfWork.ShoppingCart
                    .GetAll(sc => sc.ApplicationUserId == claim.Value)
                    .Count();

                HttpContext.Session.SetInt32(SD.Ss_CartSessionCount, count);
            }
            return Json(new { success = true, message = "item Deleted From Cart!!" });
        }
        #endregion
    }
}

