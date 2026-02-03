using System.ComponentModel.DataAnnotations;

namespace FormReportSystem.ViewModels.Account
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "請輸入電子郵件")]
        [EmailAddress(ErrorMessage = "電子郵件格式不正確")]
        [Display(Name = "電子郵件")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "請輸入姓名")]
        [StringLength(50)]
        [Display(Name = "姓名")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "部門")]
        public string? Department { get; set; }

        [Required(ErrorMessage = "請輸入密碼")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "密碼長度至少 6 個字元")]
        [DataType(DataType.Password)]
        [Display(Name = "密碼")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "確認密碼")]
        [Compare("Password", ErrorMessage = "密碼與確認密碼不相符")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}