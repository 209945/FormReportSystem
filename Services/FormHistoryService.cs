using System.Text.Json;
using FormReportSystem.Data;
using FormReportSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FormReportSystem.Services
{
    /// <summary>
    /// 表單歷史記錄服務介面
    /// </summary>
    public interface IFormHistoryService
    {
        Task RecordCreateAsync(FormReport formReport, string userId, string? ipAddress = null);
        Task RecordUpdateAsync(FormReport oldReport, FormReport newReport, string userId, string? ipAddress = null);
        Task RecordStatusChangeAsync(FormReport report, ReportStatus oldStatus, ReportStatus newStatus, string userId, string? ipAddress = null);
        Task RecordAttachmentAddedAsync(int formReportId, string fileName, string userId, string? ipAddress = null);
        Task RecordAttachmentDeletedAsync(int formReportId, string fileName, string userId, string? ipAddress = null);
        Task RecordDeleteAsync(FormReport report, string userId, string? ipAddress = null);
        Task<List<FormReportHistory>> GetHistoryAsync(int formReportId);
    }

    /// <summary>
    /// 變更明細項目（用於易讀顯示）
    /// </summary>
    public class ChangeDetail
    {
        public string FieldName { get; set; } = string.Empty;   // 欄位中文名稱
        public string? OldValue { get; set; }                    // 修改前的值
        public string? NewValue { get; set; }                    // 修改後的值
    }

    /// <summary>
    /// 表單歷史記錄服務實作
    /// </summary>
    public class FormHistoryService : IFormHistoryService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public FormHistoryService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        /// <summary>
        /// 取得使用者資訊
        /// </summary>
        private async Task<(string userName, string role)> GetUserInfoAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return ("未知使用者", "未知");

            var userName = user.FullName ?? user.UserName ?? "未知使用者";
            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "User";

            // 角色中文顯示
            var roleDisplay = role switch
            {
                "Admin" => "管理員",
                "User" => "使用者",
                _ => role
            };

            return (userName, roleDisplay);
        }

        /// <summary>
        /// 將物件轉換為 JSON
        /// </summary>
        private string ToJson(object obj)
        {
            return JsonSerializer.Serialize(obj, new JsonSerializerOptions
            {
                WriteIndented = false,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
        }

        /// <summary>
        /// 取得狀態顯示名稱
        /// </summary>
        private static string GetStatusDisplayName(ReportStatus status)
        {
            return status switch
            {
                ReportStatus.Draft => "草稿",
                ReportStatus.Submitted => "已提交",
                ReportStatus.Approved => "已審核",
                ReportStatus.Rejected => "已退回",
                _ => status.ToString()
            };
        }

        /// <summary>
        /// 截斷過長內容
        /// </summary>
        private static string TruncateText(string? text, int maxLength = 100)
        {
            if (string.IsNullOrEmpty(text)) return "(空白)";
            return text.Length > maxLength ? text.Substring(0, maxLength) + "..." : text;
        }

        /// <summary>
        /// 建立表單時記錄
        /// </summary>
        public async Task RecordCreateAsync(FormReport formReport, string userId, string? ipAddress = null)
        {
            var (userName, role) = await GetUserInfoAsync(userId);

            // 建立時的初始內容（結構化）
            var createDetails = new List<ChangeDetail>
            {
                new() { FieldName = "表單標題", NewValue = formReport.Title },
                new() { FieldName = "填報人", NewValue = formReport.Reporter },
                new() { FieldName = "填報日期", NewValue = formReport.ReportDate.ToString("yyyy/MM/dd") },
                new() { FieldName = "狀態", NewValue = GetStatusDisplayName(formReport.Status) },
                new() { FieldName = "表單內容", NewValue = TruncateText(formReport.Content, 200) }
            };

            if (!string.IsNullOrEmpty(formReport.Remarks))
            {
                createDetails.Add(new() { FieldName = "備註", NewValue = TruncateText(formReport.Remarks, 200) });
            }

            var history = new FormReportHistory
            {
                FormReportId = formReport.Id,
                ModifiedByUserId = userId,
                ModifiedByUserName = userName,
                ModifiedByRole = role,
                ModifiedAt = DateTime.Now,
                ActionType = HistoryActionType.Created,
                Summary = $"建立表單「{formReport.Title}」",
                ChangedFields = ToJson(createDetails),  // 使用 ChangedFields 儲存結構化資料
                IpAddress = ipAddress
            };

            _context.FormReportHistories.Add(history);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// 編輯表單時記錄（結構化變更明細）
        /// </summary>
        public async Task RecordUpdateAsync(FormReport oldReport, FormReport newReport, string userId, string? ipAddress = null)
        {
            var (userName, role) = await GetUserInfoAsync(userId);
            var changeDetails = new List<ChangeDetail>();
            var summaryParts = new List<string>();

            // 比對各欄位，記錄易讀的變更明細
            if (oldReport.Title != newReport.Title)
            {
                changeDetails.Add(new ChangeDetail
                {
                    FieldName = "表單標題",
                    OldValue = oldReport.Title,
                    NewValue = newReport.Title
                });
                summaryParts.Add("標題");
            }

            if (oldReport.Content != newReport.Content)
            {
                changeDetails.Add(new ChangeDetail
                {
                    FieldName = "表單內容",
                    OldValue = TruncateText(oldReport.Content, 150),
                    NewValue = TruncateText(newReport.Content, 150)
                });
                summaryParts.Add("內容");
            }

            if (oldReport.Reporter != newReport.Reporter)
            {
                changeDetails.Add(new ChangeDetail
                {
                    FieldName = "填報人",
                    OldValue = oldReport.Reporter,
                    NewValue = newReport.Reporter
                });
                summaryParts.Add("填報人");
            }

            if (oldReport.ReportDate.Date != newReport.ReportDate.Date)
            {
                changeDetails.Add(new ChangeDetail
                {
                    FieldName = "填報日期",
                    OldValue = oldReport.ReportDate.ToString("yyyy/MM/dd"),
                    NewValue = newReport.ReportDate.ToString("yyyy/MM/dd")
                });
                summaryParts.Add("填報日期");
            }

            if (oldReport.Status != newReport.Status)
            {
                changeDetails.Add(new ChangeDetail
                {
                    FieldName = "狀態",
                    OldValue = GetStatusDisplayName(oldReport.Status),
                    NewValue = GetStatusDisplayName(newReport.Status)
                });
                summaryParts.Add("狀態");
            }

            if (oldReport.Remarks != newReport.Remarks)
            {
                changeDetails.Add(new ChangeDetail
                {
                    FieldName = "備註",
                    OldValue = string.IsNullOrEmpty(oldReport.Remarks) ? "(空白)" : TruncateText(oldReport.Remarks, 150),
                    NewValue = string.IsNullOrEmpty(newReport.Remarks) ? "(空白)" : TruncateText(newReport.Remarks, 150)
                });
                summaryParts.Add("備註");
            }

            // 如果沒有變更，不記錄
            if (!changeDetails.Any())
                return;

            var summary = $"修改了「{string.Join("」、「", summaryParts)}」";

            var history = new FormReportHistory
            {
                FormReportId = newReport.Id,
                ModifiedByUserId = userId,
                ModifiedByUserName = userName,
                ModifiedByRole = role,
                ModifiedAt = DateTime.Now,
                ActionType = HistoryActionType.Updated,
                Summary = summary,
                ChangedFields = ToJson(changeDetails),  // 儲存結構化的變更明細
                IpAddress = ipAddress
            };

            _context.FormReportHistories.Add(history);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// 狀態變更時記錄
        /// </summary>
        public async Task RecordStatusChangeAsync(FormReport report, ReportStatus oldStatus, ReportStatus newStatus, string userId, string? ipAddress = null)
        {
            var (userName, role) = await GetUserInfoAsync(userId);

            var changeDetails = new List<ChangeDetail>
            {
                new()
                {
                    FieldName = "狀態",
                    OldValue = GetStatusDisplayName(oldStatus),
                    NewValue = GetStatusDisplayName(newStatus)
                }
            };

            var history = new FormReportHistory
            {
                FormReportId = report.Id,
                ModifiedByUserId = userId,
                ModifiedByUserName = userName,
                ModifiedByRole = role,
                ModifiedAt = DateTime.Now,
                ActionType = HistoryActionType.StatusChanged,
                Summary = $"狀態：「{GetStatusDisplayName(oldStatus)}」→「{GetStatusDisplayName(newStatus)}」",
                ChangedFields = ToJson(changeDetails),
                IpAddress = ipAddress
            };

            _context.FormReportHistories.Add(history);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// 新增附件時記錄
        /// </summary>
        public async Task RecordAttachmentAddedAsync(int formReportId, string fileName, string userId, string? ipAddress = null)
        {
            var (userName, role) = await GetUserInfoAsync(userId);

            var history = new FormReportHistory
            {
                FormReportId = formReportId,
                ModifiedByUserId = userId,
                ModifiedByUserName = userName,
                ModifiedByRole = role,
                ModifiedAt = DateTime.Now,
                ActionType = HistoryActionType.AttachmentAdded,
                Summary = $"新增附件：「{fileName}」",
                IpAddress = ipAddress
            };

            _context.FormReportHistories.Add(history);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// 刪除附件時記錄
        /// </summary>
        public async Task RecordAttachmentDeletedAsync(int formReportId, string fileName, string userId, string? ipAddress = null)
        {
            var (userName, role) = await GetUserInfoAsync(userId);

            var history = new FormReportHistory
            {
                FormReportId = formReportId,
                ModifiedByUserId = userId,
                ModifiedByUserName = userName,
                ModifiedByRole = role,
                ModifiedAt = DateTime.Now,
                ActionType = HistoryActionType.AttachmentDeleted,
                Summary = $"刪除附件：「{fileName}」",
                IpAddress = ipAddress
            };

            _context.FormReportHistories.Add(history);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// 刪除表單時記錄
        /// </summary>
        public async Task RecordDeleteAsync(FormReport report, string userId, string? ipAddress = null)
        {
            var (userName, role) = await GetUserInfoAsync(userId);

            var history = new FormReportHistory
            {
                FormReportId = report.Id,
                ModifiedByUserId = userId,
                ModifiedByUserName = userName,
                ModifiedByRole = role,
                ModifiedAt = DateTime.Now,
                ActionType = HistoryActionType.Deleted,
                Summary = $"刪除表單「{report.Title}」",
                IpAddress = ipAddress
            };

            _context.FormReportHistories.Add(history);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// 取得表單的修改歷史記錄
        /// </summary>
        public async Task<List<FormReportHistory>> GetHistoryAsync(int formReportId)
        {
            return await _context.FormReportHistories
                .Where(h => h.FormReportId == formReportId)
                .OrderByDescending(h => h.ModifiedAt)
                .ToListAsync();
        }
    }
}