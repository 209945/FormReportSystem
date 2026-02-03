//115.01.17 新增檔案上傳

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FormReportSystem.Models
{
    /// <summary>
    /// 表單附件模型
    /// </summary>
    public class FormReportAttachment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "儲存檔名")]
        [StringLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "原始檔名")]
        [StringLength(255)]
        public string OriginalFileName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "檔案路徑")]
        [StringLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [Display(Name = "檔案大小(Bytes)")]
        public long FileSize { get; set; }

        [Display(Name = "檔案類型")]
        [StringLength(100)]
        public string ContentType { get; set; } = string.Empty;

        [Display(Name = "上傳時間")]
        public DateTime UploadedAt { get; set; } = DateTime.Now;

        // 外鍵：關聯到 FormReport
        [Required]
        public int FormReportId { get; set; }

        [ForeignKey("FormReportId")]
        public virtual FormReport? FormReport { get; set; }
    }
}