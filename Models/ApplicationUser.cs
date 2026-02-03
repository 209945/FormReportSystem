using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace FormReportSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(50)]
        [Display(Name = "姓名")]
        public string? FullName { get; set; }

        [Display(Name = "部門")]
        [StringLength(50)]
        public string? Department { get; set; }

        [Display(Name = "建立時間")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}