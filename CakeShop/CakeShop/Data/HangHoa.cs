using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CakeShop.Data;

public partial class HangHoa
{
    [DisplayName("Mã hàng hóa")]
    public int MaHh { get; set; }

    [DisplayName("Tên hàng hóa")]
    [Required(ErrorMessage = "Tên hàng hóa không được để trống")]
    [StringLength(255, MinimumLength = 3, ErrorMessage = "Tên hàng hóa phải từ 3-255 ký tự")]
    public string TenHh { get; set; } = null!;

    [DisplayName("Slug URL")]
    [StringLength(300, ErrorMessage = "Slug không quá 300 ký tự")]
    [RegularExpression(@"^[a-z0-9\-]+$", ErrorMessage = "Slug chỉ chứa chữ thường, số và dấu gạch ngang")]
    public string? Slug { get; set; }

    [DisplayName("Tên loại Alias")]
    [StringLength(100)]
    public string? TenAlias { get; set; }

    [DisplayName("Mã loại")]
    public int MaLoai { get; set; }

    [DisplayName("Kích thước")]
    [StringLength(200)]
    public string? MoTaDonVi { get; set; }

    [DisplayName("Đơn giá")]
    [Range(0, double.MaxValue, ErrorMessage = "Đơn giá phải lớn hơn 0")]
    public double DonGia { get; set; }

    [DisplayName("Hình ảnh")]
    [Required(ErrorMessage = "Hình ảnh không được để trống")]
    public string Hinh { get; set; } = null!;

    [DisplayName("Ngày sản xuất")]
    public DateTime NgaySx { get; set; }

    [DisplayName("Giảm giá")]
    [Range(0, 100, ErrorMessage = "Giảm giá từ 0-100%")]
    public double GiamGia { get; set; }

    [DisplayName("Số lượt xem")]
    public int SoLanXem { get; set; }
    
    [DisplayName("Mô tả")]
    [DataType(DataType.MultilineText)]
    public string? MoTa { get; set; }

    [DisplayName("Mã nhà cung cấp")]
    public string MaNcc { get; set; } = null!;

    public virtual ICollection<BanBe>? BanBes { get; set; } = new List<BanBe>();

    public virtual ICollection<ChiTietHd>? ChiTietHds { get; set; } = new List<ChiTietHd>();

    public virtual ICollection<HinhanhSp>? HinhanhSps { get; set; } = new List<HinhanhSp>();

    public string MaHhTenHh => $"{MaHh} ~ {TenHh}";

    [DisplayName("Mã thể loại")]
    public virtual Loai? MaLoaiNavigation { get; set; } 

    [DisplayName("Mã nhà cung")]
    public virtual NhaCungCap? MaNccNavigation { get; set; } 

    public virtual ICollection<YeuThich>? YeuThiches { get; set; } = new List<YeuThich>();
}
