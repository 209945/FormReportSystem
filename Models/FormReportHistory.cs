using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FormReportSystem.Models
{
    /// <summary>
    /// 表單修改歷史記錄模型
    /// </summary>
    public class FormReportHistory
    {
        [Key]
        public int Id { get; set; }

        // 關聯到 FormReport
        [Required]
        public int FormReportId { get; set; }

        [ForeignKey("FormReportId")]
        public virtual FormReport? FormReport { get; set; }

        // 修改者資訊
        [Required]
        [Display(Name = "修改者ID")]
        public string ModifiedByUserId { get; set; } = string.Empty;

        [Display(Name = "修改者名稱")]
        [StringLength(100)]
        public string ModifiedByUserName { get; set; } = string.Empty;

        [Display(Name = "修改者角色")]
        [StringLength(50)]
        public string ModifiedByRole { get; set; } = string.Empty;

        // 修改時間
        [Display(Name = "修改時間")]
        public DateTime ModifiedAt { get; set; } = DateTime.Now;

        // 修改動作類型
        [Display(Name = "動作類型")]
        public HistoryActionType ActionType { get; set; }

        // 修改摘要描述
        [Display(Name = "修改摘要")]
        [StringLength(500)]
        public string? Summary { get; set; }

        // 修改前的完整內容（JSON 格式儲存）
        [Display(Name = "修改前內容")]
        public string? OldValues { get; set; }

        // 修改後的完整內容（JSON 格式儲存）
        [Display(Name = "修改後內容")]
        public string? NewValues { get; set; }

        // 變更的欄位清單（JSON 格式儲存）
        [Display(Name = "變更欄位")]
        public string? ChangedFields { get; set; }

        // IP 位址（可選，用於安全追蹤）
        [Display(Name = "IP位址")]
        [StringLength(50)]
        public string? IpAddress { get; set; }
    }

    /// <summary>
    /// 歷史記錄動作類型
    /// </summary>
    public enum HistoryActionType
    {
        [Display(Name = "建立")]
        Created = 0,

        [Display(Name = "編輯")]
        Updated = 1,

        [Display(Name = "狀態變更")]
        StatusChanged = 2,

        [Display(Name = "新增附件")]
        AttachmentAdded = 3,

        [Display(Name = "刪除附件")]
        AttachmentDeleted = 4,

        [Display(Name = "刪除")]
        Deleted = 5
    }
}