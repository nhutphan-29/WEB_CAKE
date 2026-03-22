using CakeShop.Data;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CakeShop.ModelsView
{
    public class HangHoaVM
    {
        public int MaHh { get; set; }

        [DisplayName("Tên hàng hóa")]
        public string TenHH { get; set; }

        [DisplayName("Slug URL")]
        public string Slug { get; set; }

        [DisplayName("Hình ảnh")]
        public string Hinh { get; set; }

        [DisplayName("Đơn giá")]
        [DisplayFormat(DataFormatString = "{0:#,##0} VNĐ")]
        public double DonGia { get; set; }

        [DisplayName("Mô tả ngắn")]
        public string MoTaNgan { get; set; }

        [DisplayName("Loại")]
        public string TenLoai { get; set; }

        [DisplayName("Giảm giá")]
        [DisplayFormat(DataFormatString = "{0:#,##0} VNĐ")]
        public double Giamgia { get; set; }

        [DisplayName("Giá sau giảm")]
        [DisplayFormat(DataFormatString = "{0:#,##0} VNĐ")]
        public double GiaSauGiam => DonGia - Giamgia;
    }

    public class ChiTietHangHoaVM
    {
        public int MaHh { get; set; }

        [DisplayName("Tên hàng hóa")]
        public string TenHH { get; set; }

        [DisplayName("Slug URL")]
        public string Slug { get; set; }

        [DisplayName("Hình ảnh chính")]
        public string Hinh { get; set; }

        [DisplayName("Đơn giá")]
        [DisplayFormat(DataFormatString = "{0:#,##0} VNĐ")]
        public double DonGia { get; set; }

        [DisplayName("Giảm giá")]
        [DisplayFormat(DataFormatString = "{0:#,##0} VNĐ")]
        public double GiamGia { get; set; }

        [DisplayName("Mô tả ngắn")]
        public string MoTaNgan { get; set; }

        [DisplayName("Mã loại")]
        public int MaLoai { get; set; }

        [DisplayName("Tên loại")]
        public string TenLoai { get; set; }

        [DisplayName("Chi tiết")]
        [DataType(DataType.MultilineText)]
        public string ChiTiet { get; set; }

        [DisplayName("Điểm đánh giá")]
        [Range(1, 5)]
        public int DiemDanhGia { get; set; }

        [DisplayName("Số lượng tồn")]
        public int SoLuongTon { get; set; }

        [DisplayName("Hình ảnh phụ")]
        public ICollection<HinhanhSp> HinhanhSps { get; set; } = new List<HinhanhSp>();

        // ========== THÊM PROPERTIES CHO SEO ==========
        [DisplayName("Giá sau giảm")]
        [DisplayFormat(DataFormatString = "{0:#,##0} VNĐ")]
        public double GiaSauGiam => DonGia - GiamGia;

        [DisplayName("URL đầy đủ")]
        public string FullUrl { get; set; }

        [DisplayName("URL hình ảnh đầy đủ")]
        public string FullImageUrl { get; set; }

        [DisplayName("Meta Title")]
        public string MetaTitle => $"{TenHH} - Bánh {TenLoai} chất lượng cao | Essence Bakery";

        [DisplayName("Meta Description")]
        public string MetaDescription {
            get {
                var desc = $"{MoTaNgan}. ";
                if (!string.IsNullOrEmpty(ChiTiet))
                {
                    desc += ChiTiet.Length > 120 ? ChiTiet.Substring(0, 120) + "..." : ChiTiet;
                }
                return desc;
            }
        }

        [DisplayName("Từ khóa")]
        public string Keywords => $"{TenHH}, bánh {TenLoai}, mua bánh online, Essence bakery";

        // Thêm property cho Schema.org structured data
        [DisplayName("Giá Schema.org")]
        public string SchemaPrice => GiaSauGiam.ToString("F0");
    }
}
