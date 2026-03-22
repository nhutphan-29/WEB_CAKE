using CakeShop.Data; // Phải dùng Data vì model YeuThich nằm ở đây
using CakeShop.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CakeShop.Controllers {
    public class WishlistController : Controller {
        private readonly CakeshopContext _context;

        public WishlistController(CakeshopContext context)
        {
            _context = context;
        }

        [Authorize]
        public IActionResult Index()
        {
            var customerId = User.Claims.SingleOrDefault(p => p.Type == MySetting.CLAIM_CUSTOMERID)?.Value;
            if (string.IsNullOrEmpty(customerId)) return RedirectToAction("DangNhap", "KhachHang");

            // Lưu ý: Dùng MaHhNavigation và NgayChon cho đúng với file YeuThich.cs của bạn
            var favorites = _context.YeuThiches
                .Where(y => y.MaKh == customerId)
                .Include(y => y.MaHhNavigation)
                .OrderByDescending(y => y.NgayChon)
                .Select(y => new {
                    y.MaYt, // Dùng MaYt thay vì Id
                    MaHh = y.MaHh,
                    TenHh = y.MaHhNavigation.TenHh,
                    DonGia = y.MaHhNavigation.DonGia,
                    Hinh = y.MaHhNavigation.Hinh,
                    GiamGia = y.MaHhNavigation.GiamGia,
                    NgayThem = y.NgayChon
                })
                .ToList();

            return View(favorites);
        }

        [Authorize]
        [HttpPost]
        public IActionResult Toggle(int productId)
        {
            var customerId = User.Claims.SingleOrDefault(p => p.Type == MySetting.CLAIM_CUSTOMERID)?.Value;
            if (string.IsNullOrEmpty(customerId))
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });

            var existing = _context.YeuThiches
                .FirstOrDefault(y => y.MaKh == customerId && y.MaHh == productId);

            if (existing != null)
            {
                _context.YeuThiches.Remove(existing);
                _context.SaveChanges();
                var count = _context.YeuThiches.Count(y => y.MaKh == customerId);
                return Json(new { success = true, isLiked = false, count = count, message = "Đã bỏ yêu thích" });
            }
            else
            {
                var favorite = new YeuThich // Không dùng Models.YeuThich nữa
                {
                    MaKh = customerId,
                    MaHh = productId,
                    NgayChon = DateTime.Now // Dùng NgayChon
                };
                _context.YeuThiches.Add(favorite);
                _context.SaveChanges();
                var count = _context.YeuThiches.Count(y => y.MaKh == customerId);
                return Json(new { success = true, isLiked = true, count = count, message = "Đã thêm vào yêu thích" });
            }
        }

        [Authorize]
        public IActionResult GetCount()
        {
            var customerId = User.Claims.SingleOrDefault(p => p.Type == MySetting.CLAIM_CUSTOMERID)?.Value;
            var count = string.IsNullOrEmpty(customerId) ? 0 : _context.YeuThiches.Count(y => y.MaKh == customerId);
            return Json(new { count = count });
        }

        [Authorize]
        public IActionResult Check(int productId)
        {
            var customerId = User.Claims.SingleOrDefault(p => p.Type == MySetting.CLAIM_CUSTOMERID)?.Value;
            var isLiked = !string.IsNullOrEmpty(customerId) && _context.YeuThiches.Any(y => y.MaKh == customerId && y.MaHh == productId);
            return Json(new { isLiked = isLiked });
        }
    }
}