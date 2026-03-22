using System.Text;
using System.Text.RegularExpressions;

namespace Web.Helpers {
    public static class SlugHelper {
        public static string GenerateSlug(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            // Chuyển về chữ thường và trim
            text = text.ToLowerInvariant().Trim();

            // Bỏ dấu tiếng Việt
            text = RemoveVietnameseTones(text);

            // Loại bỏ ký tự đặc biệt, chỉ giữ a-z, 0-9, khoảng trắng và dấu gạch ngang
            text = Regex.Replace(text, @"[^a-z0-9\s-]", "");

            // Thay nhiều khoảng trắng liên tiếp thành 1 dấu gạch ngang
            text = Regex.Replace(text, @"\s+", "-");

            // Thay nhiều dấu gạch ngang liên tiếp thành 1 dấu gạch ngang
            text = Regex.Replace(text, @"-+", "-");

            // Loại bỏ dấu gạch ngang ở đầu và cuối
            return text.Trim('-');
        }

        private static string RemoveVietnameseTones(string text)
        {
            var regex = new[]
            {
                ("[áàảãạâấầẩẫậăắằẳẵặ]", "a"),
                ("[ÁÀẢÃẠÂẤẦẨẪẬĂẮẰẲẴẶ]", "A"),
                ("[éèẻẽẹêếềểễệ]", "e"),
                ("[ÉÈẺẼẸÊẾỀỂỄỆ]", "E"),
                ("[íìỉĩị]", "i"),
                ("[ÍÌỈĨỊ]", "I"),
                ("[óòỏõọôốồổỗộơớờởỡợ]", "o"),
                ("[ÓÒỎÕỌÔỐỒỔỖỘƠỚỜỞỠỢ]", "O"),
                ("[úùủũụưứừửữự]", "u"),
                ("[ÚÙỦŨỤƯỨỪỬỮỰ]", "U"),
                ("[ýỳỷỹỵ]", "y"),
                ("[ÝỲỶỸỴ]", "Y"),
                ("[đ]", "d"),
                ("[Đ]", "D")
            };

            foreach (var (pattern, replacement) in regex)
            {
                text = Regex.Replace(text, pattern, replacement);
            }

            return text;
        }
    }
}