using CakeShop.Data;
using CakeShop.Helpers;
using CakeShop.Models;
using CakeShop.ModelsView;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using Web.Helpers;
using X.PagedList;

namespace EcommerceWeb.Controllers {
    public class HangHoaController : Controller {
        private readonly CakeshopContext db;
        private const int PageSize = 6;

        public HangHoaController(CakeshopContext context)
        {
            db = context;
        }

        public IActionResult Index(int? loai, int? page)
        {
            var hangHoas = db.HangHoas.AsQueryable();

            if (loai.HasValue)
            {
                hangHoas = hangHoas.Where(p => p.MaLoai == loai.Value);
                ViewBag.Loai = loai;
            }

            var result = hangHoas.Select(p => new HangHoaVM {
                MaHh = p.MaHh,
                TenHH = p.TenHh,
                Slug = p.Slug ?? SlugHelper.GenerateSlug(p.TenHh),
                DonGia = p.DonGia,
                Hinh = p.Hinh ?? "",
                MoTaNgan = p.MoTaDonVi ?? "",
                TenLoai = p.MaLoaiNavigation.TenLoai,
                Giamgia = p.GiamGia,
            }).ToPagedList(page ?? 1, PageSize);

            return View(result);
        }

        public IActionResult Search(string? query, int? page)
        {
            var hangHoas = db.HangHoas.AsQueryable();

            if (!string.IsNullOrWhiteSpace(query))
            {
                hangHoas = hangHoas.Where(p => p.TenHh.Contains(query));
            }

            var result = hangHoas.Select(p => new HangHoaVM {
                MaHh = p.MaHh,
                TenHH = p.TenHh,
                Slug = p.Slug ?? SlugHelper.GenerateSlug(p.TenHh),
                DonGia = p.DonGia,
                Hinh = p.Hinh ?? "",
                MoTaNgan = p.MoTaDonVi ?? "",
                TenLoai = p.MaLoaiNavigation.TenLoai,
                Giamgia = p.GiamGia
            }).ToPagedList(page ?? 1, PageSize);

            return View(result);
        }

        [Route("san-pham/{slug}")]
        public IActionResult Detail(string slug)
        {
            // Tìm sản phẩm theo slug
            var data = db.HangHoas
                .Include(p => p.MaLoaiNavigation)
                .Include(p => p.HinhanhSps)
                .FirstOrDefault(p => p.Slug == slug);

            // Nếu không tìm thấy, thử tìm theo tên và tạo slug mới
            if (data == null)
            {
                data = db.HangHoas
                    .Include(p => p.MaLoaiNavigation)
                    .Include(p => p.HinhanhSps)
                    .FirstOrDefault(p => SlugHelper.GenerateSlug(p.TenHh) == slug);

                if (data == null)
                {
                    TempData["Message"] = "Không tìm thấy sản phẩm";
                    return Redirect("/404");
                }
            }

            // Tạo hoặc cập nhật slug nếu cần
            if (string.IsNullOrEmpty(data.Slug))
            {
                data.Slug = SlugHelper.GenerateSlug(data.TenHh);
                db.SaveChanges();
            }

            // Redirect nếu slug không khớp
            if (data.Slug != slug)
            {
                return RedirectToAction("Detail", new { slug = data.Slug });
            }

            var result = new ChiTietHangHoaVM {
                MaHh = data.MaHh,
                TenHH = data.TenHh,
                Slug = data.Slug,
                DonGia = data.DonGia,
                ChiTiet = data.MoTa ?? string.Empty,
                Hinh = data.Hinh ?? string.Empty,
                MoTaNgan = data.MoTaDonVi ?? string.Empty,
                MaLoai = data.MaLoai,
                GiamGia = data.GiamGia,
                TenLoai = data.MaLoaiNavigation.TenLoai,
                SoLuongTon = 10, // TODO: Tính từ database
                DiemDanhGia = 5, // TODO: Tính từ đánh giá thực tế
                HinhanhSps = data.HinhanhSps?.Select(h => new HinhanhSp {
                    Id = h.Id,
                    MaHh = h.MaHh,
                    HinhAnhPhu = h.HinhAnhPhu
                }).ToList() ?? new List<HinhanhSp>()
            };

            return View(result);
        }

        // Giữ lại route cũ để tương thích ngược (redirect sang URL mới)
        [Route("HangHoa/Detail/{id}")]
        public IActionResult DetailById(int id)
        {
            var product = db.HangHoas.Find(id);

            if (product == null)
            {
                TempData["Message"] = "Không tìm thấy sản phẩm";
                return Redirect("/404");
            }

            // Tạo slug nếu chưa có
            if (string.IsNullOrEmpty(product.Slug))
            {
                product.Slug = SlugHelper.GenerateSlug(product.TenHh);
                db.SaveChanges();
            }

            // Redirect sang URL mới với slug
            return RedirectToAction("Detail", new { slug = product.Slug });
        }
    }
}
