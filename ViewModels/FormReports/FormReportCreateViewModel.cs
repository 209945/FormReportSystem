//115.01.17 新增檔案上傳

using System.ComponentModel.DataAnnotations;
using FormReportSystem.Models;

namespace FormReportSystem.ViewModels.FormReports
{
    /// <summary>
    /// 新增表單用的 ViewModel（含檔案上傳）
    /// </summary>
    public class FormReportCreateViewModel
    {
        [Required(ErrorMessage = "標題為必填")]
        [StringLength(100)]
        [Display(Name = "表單標題")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "內容為必填")]
        [Display(Name = "表單內容")]
        public string Content { get; set; } = string.Empty;

        [Required(ErrorMessage = "填報人為必填")]
        [StringLength(50)]
        [Display(Name = "填報人")]
        public string Reporter { get; set; } = string.Empty;

        [Display(Name = "填報日期")]
        [DataType(DataType.Date)]
        public DateTime ReportDate { get; set; } = DateTime.Today;

        [Display(Name = "狀態")]
        public ReportStatus Status { get; set; } = ReportStatus.Draft;

        [Display(Name = "備註")]
        [StringLength(500)]
        public string? Remarks { get; set; }

        [Display(Name = "附件檔案")]
        public List<IFormFile>? Attachments { get; set; }
    }
}