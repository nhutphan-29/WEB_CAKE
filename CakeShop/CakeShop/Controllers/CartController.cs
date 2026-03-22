using CakeShop.Data;
using CakeShop.Helpers;
using CakeShop.ModelsView;
using CakeShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Globalization;
using System.Transactions;
using Web.Helpers;
using X.PagedList;
using System.Globalization;


namespace CakeShop.Controllers {
    public class CartController : Controller {
        public readonly CakeshopContext db;
        private readonly IVnPayService _vnPayservice;
        private readonly PaypalClient _paypalClient;
        private readonly ILogger<CartController> _logger;

        public CartController(CakeshopContext context, IVnPayService vnPayservice, PaypalClient paypalClient, ILogger<CartController> logger = null)
        {
            db = context;
            _vnPayservice = vnPayservice;
            _paypalClient = paypalClient;
            _logger = logger;
        }

        public List<CartItem> Cart => HttpContext.Session.Get<List<CartItem>>(MySetting.CART_KEY) ?? new List<CartItem>();

        public IActionResult Index()
        {
            return View(Cart);
        }

        public IActionResult AddToCart(int id, int quantity = 1)
        {
            if (quantity <= 0)
            {
                quantity = 1;
            }
            var gioHang = Cart;
            var item = gioHang.SingleOrDefault(p => p.MaHh == id);
            if (item == null)
            {
                var hangHoa = db.HangHoas.SingleOrDefault(p => p.MaHh == id);
                if (hangHoa == null)
                {
                    TempData["Message"] = $"Không tìm thấy hàng hóa có mã {id}";
                    return Redirect("/404");
                }
                item = new CartItem {
                    MaHh = hangHoa.MaHh,
                    TenHH = hangHoa.TenHh,
                    DonGia = hangHoa.DonGia,
                    Hinh = hangHoa.Hinh ?? string.Empty,
                    GiamGia = hangHoa.GiamGia,
                    SoLuong = quantity
                };
                gioHang.Add(item);
            }
            else
            {
                item.SoLuong += quantity;
            }

            HttpContext.Session.Set(MySetting.CART_KEY, gioHang);
            return RedirectToAction("Index");
        }

        public IActionResult AddQuantity(int id)
        {
            var gioHang = Cart;
            var item = gioHang.SingleOrDefault(p => p.MaHh == id);
            if (item != null && item.SoLuong >= 0 && item.SoLuong < 99)
            {
                item.SoLuong += 1;
            }
            HttpContext.Session.Set(MySetting.CART_KEY, gioHang);
            return RedirectToAction("Index");
        }

        public IActionResult MinusQuantity(int id)
        {
            var gioHang = Cart;
            var item = gioHang.SingleOrDefault(p => p.MaHh == id);
            if (item != null && item.SoLuong >= 0 && item.SoLuong < 99)
            {
                if (item.SoLuong > 1)
                    item.SoLuong -= 1;
                else if (item.SoLuong == 1)
                {
                    gioHang.Remove(item);
                }
            }
            HttpContext.Session.Set(MySetting.CART_KEY, gioHang);
            return RedirectToAction("Index");
        }

        public IActionResult RemoveCart(int id)
        {
            var gioHang = Cart;
            var item = gioHang.SingleOrDefault(p => p.MaHh == id);
            if (item != null)
            {
                gioHang.Remove(item);
                HttpContext.Session.Set(MySetting.CART_KEY, gioHang);
            }
            return RedirectToAction("Index");
        }

        [Authorize]
        [HttpGet]
        public IActionResult Checkout(int id)
        {
            if (Cart.Count == 0)
            {
                return Redirect("/");
            }

            ViewBag.PaypalClientid = _paypalClient.ClientId;
            return View(Cart);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Checkout(CheckoutVM model, string payment)
        {
            if (!ModelState.IsValid)
            {
                return View(Cart);
            }

            // Xử lý VNPay - chuyển hướng mà không lưu database
            if (payment == "Thanh toán trực tuyến VNPay")
            {
                var vnPayModel = new VnPaymentRequestModel {
                    Amount = Cart.Sum(p => p.ThanhTien),
                    CreatedDate = DateTime.Now,
                    Description = $"{model.HoTen} {model.DienThoai}",
                    FullName = model.HoTen,
                    OrderId = new Random().Next(1000, 100000)
                };
                return Redirect(_vnPayservice.CreatePaymentUrl(HttpContext, vnPayModel));
            }

            // Xử lý COD và PayPal - lưu database với transaction
            return await ProcessOrderWithTransaction(model, payment);
        }

        private async Task<IActionResult> ProcessOrderWithTransaction(CheckoutVM model, string payment)
        {
            var customerId = HttpContext.User.Claims.SingleOrDefault(p => p.Type == MySetting.CLAIM_CUSTOMERID)?.Value;
            if (string.IsNullOrEmpty(customerId))
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin khách hàng";
                return View(Cart);
            }

            var khachHang = await db.KhachHangs.SingleOrDefaultAsync(kh => kh.MaKh == customerId);
            if (khachHang == null)
            {
                TempData["ErrorMessage"] = "Khách hàng không tồn tại";
                return View(Cart);
            }

            // Tạo đơn hàng
            var hoadon = new HoaDon {
                MaKh = customerId,
                HoTen = model.HoTen ?? khachHang.HoTen,
                DiaChi = model.DiaChi ?? khachHang.DiaChi,
                DienThoai = model.DienThoai ?? khachHang.DienThoai,
                NgayDat = DateTime.Now,
                NgayCan = DateTime.Now.AddDays(1),
                NgayGiao = DateTime.Now.AddDays(5),
                CachThanhToan = payment,
                CachVanChuyen = "J&T Express",
                MaTrangThai = 0,
                GhiChu = model.GhiChu ?? "",
            };

            // Sử dụng transaction với using để đảm bảo luôn được dispose đúng cách
            using (var transaction = await db.Database.BeginTransactionAsync())
            {
                try
                {
                    // Thêm hóa đơn
                    await db.HoaDons.AddAsync(hoadon);
                    await db.SaveChangesAsync();

                    // Thêm chi tiết hóa đơn
                    var cthds = new List<ChiTietHd>();
                    foreach (var item in Cart)
                    {
                        cthds.Add(new ChiTietHd {
                            MaHd = hoadon.MaHd,
                            SoLuong = item.SoLuong,
                            DonGia = item.DonGia,
                            MaHh = item.MaHh,
                            GiamGia = item.GiamGia,
                        });
                    }

                    await db.ChiTietHds.AddRangeAsync(cthds);
                    await db.SaveChangesAsync();

                    // Commit transaction - tất cả đều thành công
                    await transaction.CommitAsync();

                    // Xóa giỏ hàng sau khi commit thành công
                    HttpContext.Session.Set<List<CartItem>>(MySetting.CART_KEY, new List<CartItem>());

                    // Gửi email (nằm ngoài transaction)
                    try
                    {
                        await SendOrderEmailAsync(hoadon, cthds, khachHang, payment);
                    }
                    catch (Exception emailEx)
                    {
                        // Log lỗi email nhưng không ảnh hưởng đến đơn hàng
                        _logger?.LogWarning(emailEx, "Không thể gửi email cho đơn hàng {OrderId}", hoadon.MaHd);
                    }

                    TempData["Message"] = "Đặt hàng thành công";
                    return Redirect("/ThongBao");
                }
                catch (Exception ex)
                {
                    // Transaction sẽ tự động rollback khi thoát khỏi using block
                    // Không cần gọi Rollback() thủ công

                    _logger?.LogError(ex, "Lỗi khi xử lý đơn hàng cho khách hàng {CustomerId}", customerId);

                    TempData["ErrorMessage"] = "Có lỗi xảy ra khi đặt hàng. Vui lòng thử lại!";
                    return View(Cart);
                }
                // Transaction sẽ tự động dispose ở đây
            }
        }

        private async Task SendOrderEmailAsync(HoaDon hoadon, List<ChiTietHd> cthds, KhachHang khachHang, string payment)
        {
            string htmlBody = "<h3>HÓA ĐƠN MUA HÀNG:</h3></br>";
            htmlBody += $"<p>Mã Khách Hàng: {hoadon.MaKh}</p></br>";
            htmlBody += $"<p>Họ và tên: {hoadon.HoTen}</p></br>";
            htmlBody += $"<p>Địa chỉ nhận hàng: {hoadon.DiaChi}</p></br>";
            htmlBody += $"<p>Thông tin liên lạc: {hoadon.DienThoai}</p></br>";
            htmlBody += $"<p>Phương thức thanh toán: {payment}</p></br>";
            htmlBody += $"<p>Ngày đặt hàng: {hoadon.NgayDat:dd/MM/yyyy hh:mm tt}</p></br>";
            htmlBody += $"<p>Ngày giao hàng: {hoadon.NgayGiao?.ToString("dd/MM/yyyy hh:mm tt")}</p></br>";

            htmlBody += "<h3>Chi tiết hóa đơn:</h3></br>";
            htmlBody += "<table border='1' style='border-collapse: collapse; width: 100%;'>";
            htmlBody += "<tr><th style='padding: 8px;'>Mã sản phẩm</th><th style='padding: 8px;'>Số lượng</th><th style='padding: 8px;'>Đơn giá</th><th style='padding: 8px;'>Giảm giá</th><th style='padding: 8px;'>Thành tiền</th></tr>";

            foreach (var cthd in cthds)
            {
                var thanhTien = cthd.SoLuong * cthd.DonGia * (1 - cthd.GiamGia / 100);
                htmlBody += "<tr>";
                htmlBody += $"<td style='padding: 8px;'>{cthd.MaHh}</td>";
                htmlBody += $"<td style='padding: 8px; text-align: center;'>{cthd.SoLuong}</td>";
                htmlBody += $"<td style='padding: 8px; text-align: right;'>{cthd.DonGia:N0} đ</td>";
                htmlBody += $"<td style='padding: 8px; text-align: center;'>{cthd.GiamGia}%</td>";
                htmlBody += $"<td style='padding: 8px; text-align: right;'>{thanhTien:N0} đ</td>";
                htmlBody += "</tr>";
            }

            htmlBody += "</table>";

            // Tính tổng tiền
            var tongTien = cthds.Sum(ct => ct.SoLuong * ct.DonGia * (1 - ct.GiamGia / 100));
            htmlBody += $"<h4 style='margin-top: 20px;'>Tổng cộng: {tongTien:N0} đ</h4>";

            // Gửi email (chạy bất đồng bộ)
            await Task.Run(() => {
                GmailService.sendGmail("nhutagile123@gmail.com", "ESSENCE SHOP",
                                     khachHang.Email, "Hóa Đơn mua hàng", htmlBody);
            });
        }

        #region Paypal payment
        [Authorize]
        [HttpPost("/Cart/create-Paypal-order")]
        public async Task<IActionResult> CreatePaypalOrder(CancellationToken cancellationToken)
        {
            try
            {
                var tongtien = Cart.Sum(p => p.ThanhTien)
                    .ToString("0.00", CultureInfo.InvariantCulture);
                var donViTienTe = "USD";
                var maDonHangThamChieu = "DH" + DateTime.Now.ToString("yyyyMMddHHmmss");

                var response = await _paypalClient.CreateOrder(tongtien, donViTienTe, maDonHangThamChieu);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Lỗi khi tạo đơn hàng PayPal");
                var error = new { ex.GetBaseException().Message };
                return BadRequest(error);
            }
        }

        [Authorize]
        [HttpPost("/Cart/capture-Paypal-order")]
        public async Task<IActionResult> CapturePaypalOrder(string orderID, [FromBody] CheckoutVM model)
        {
            try
            {
                // Capture payment từ PayPal
                var response = await _paypalClient.CaptureOrder(orderID);

                // Lưu đơn hàng vào database sau khi thanh toán thành công
                await ProcessOrderWithTransaction(model, "Thanh toán trực tuyến PayPal");

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Lỗi khi capture đơn hàng PayPal {OrderId}", orderID);
                var error = new { message = ex.GetBaseException().Message };
                return BadRequest(error);
            }
        }
        #endregion

        [Authorize]
        public IActionResult PaymentSuccess()
        {
            return View("Success");
        }

        [Authorize]
        public IActionResult PaymentFail()
        {
            return View();
        }

        [Authorize]
        public IActionResult PaymentCallBack()
        {
            try
            {
                var response = _vnPayservice.PaymentExecute(Request.Query);

                if (response == null || response.VnPayResponseCode != "00")
                {
                    TempData["Message"] = $"Lỗi thanh toán VNPay: {response?.VnPayResponseCode}";
                    return RedirectToAction("PaymentFail");
                }

                // TODO: Lưu đơn hàng vào database cho VNPay
                // Cần thêm logic xử lý đơn hàng VNPay tại đây
                // Có thể lưu thông tin từ response.VnPayResponseCode, response.OrderId, v.v.

                TempData["Message"] = $"Thanh toán VNPay thành công";
                return RedirectToAction("PaymentSuccess");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Lỗi khi xử lý callback VNPay");
                TempData["Message"] = "Có lỗi xảy ra khi xử lý thanh toán";
                return RedirectToAction("PaymentFail");
            }
        }

        [Authorize]
        public IActionResult HistoryBill(int? page)
        {
            var customerId = User.FindFirst(MySetting.CLAIM_CUSTOMERID)?.Value;
            if (string.IsNullOrEmpty(customerId))
            {
                TempData["Message"] = "Vui lòng đăng nhập để xem lịch sử đơn hàng";
                return RedirectToAction("Index", "Home");
            }

            var khachHang = db.KhachHangs.SingleOrDefault(kh => kh.MaKh == customerId);
            if (khachHang == null)
            {
                TempData["Message"] = "Không tìm thấy thông tin khách hàng";
                return RedirectToAction("Index", "Home");
            }

            int pageSize = 4;
            int pageNumber = page ?? 1;
            var cakeshopContext = db.HoaDons
                .Where(x => x.MaKh == khachHang.MaKh)
                .OrderByDescending(x => x.NgayDat)
                .ToPagedList(pageNumber, pageSize);

            return View(cakeshopContext);
        }
    }
}