using System.ComponentModel.DataAnnotations;

namespace FormReportSystem.Models
{
    public class FormReport
    {
        [Key]
        public int Id { get; set; }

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
        public DateTime ReportDate { get; set; } = DateTime.Now;

        [Display(Name = "狀態")]
        public ReportStatus Status { get; set; } = ReportStatus.Draft;

        [Display(Name = "備註")]
        [StringLength(500)]
        public string? Remarks { get; set; }

        [Display(Name = "建立時間")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "更新時間")]
        public DateTime? UpdatedAt { get; set; }

        // 關聯到使用者
        public string? UserId { get; set; }

        // ★115.01.17 新增檔案上傳  新增：附件導航屬性 
        public virtual ICollection<FormReportAttachment> Attachments { get; set; } = new List<FormReportAttachment>();

        // ★115.01.25 新增：修改歷史記錄導航屬性
        public virtual ICollection<FormReportHistory> Histories { get; set; } = new List<FormReportHistory>();
    }

    public enum ReportStatus
    {
        [Display(Name = "草稿")]
        Draft = 0,
        [Display(Name = "已提交")]
        Submitted = 1,
        [Display(Name = "已審核")]
        Approved = 2,
        [Display(Name = "已退回")]
        Rejected = 3
    }
}