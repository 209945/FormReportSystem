using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using FormReportSystem.Data;
using FormReportSystem.Models;
//115.01.17 新增檔案上傳
using FormReportSystem.Services;
using FormReportSystem.ViewModels.FormReports;

namespace FormReportSystem.Controllers
{
    [Authorize]
    public class FormReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFileUploadService _fileUploadService;  // ★115.01.17 新增檔案上傳 新增
        private readonly IFormHistoryService _historyService;  // ★115.01.25 新增

        public FormReportsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
             IFileUploadService fileUploadService, // ★115.01.17 新增注入
            IFormHistoryService historyService)  // ★115.01.25 新增注入
        {
            _context = context;
            _userManager = userManager;
            _fileUploadService = fileUploadService;  // ★115.01.17 新增
            _historyService = historyService;  // ★115.01.25 新增
        }

        // ★115.01.25 新增：取得客戶端 IP（改良版）
        // 更完整的 IP 取得方式（支援反向代理）
        private string? GetClientIpAddress()
        {
            // 優先從 X-Forwarded-For 取得（反向代理情況）
            var forwardedFor = HttpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                // X-Forwarded-For 可能包含多個 IP，取第一個（原始客戶端）
                var ip = forwardedFor.Split(',').FirstOrDefault()?.Trim();
                if (!string.IsNullOrEmpty(ip))
                    return ip;
            }

            var remoteIp = HttpContext.Connection.RemoteIpAddress;

            if (remoteIp == null)
                return null;

            if (remoteIp.ToString() == "::1")
                return "localhost (本機)";

            if (remoteIp.IsIPv4MappedToIPv6)
                return remoteIp.MapToIPv4().ToString();

            return remoteIp.ToString();
        }

        // GET: FormReports
        public async Task<IActionResult> Index(string? searchString, ReportStatus? status)
        {
            var userId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            var query = _context.FormReports
                .Include(f => f.Attachments)  // ★115.01.17 新增：載入附件
                .AsQueryable();

            // 非管理員只能看自己的表單
            if (!isAdmin)
            {
                query = query.Where(f => f.UserId == userId);
            }

            // 搜尋篩選
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(f =>
                    f.Title.Contains(searchString) ||
                    f.Reporter.Contains(searchString));
            }

            // 狀態篩選
            if (status.HasValue)
            {
                query = query.Where(f => f.Status == status);
            }

            ViewBag.SearchString = searchString;
            ViewBag.StatusList = new SelectList(
                Enum.GetValues(typeof(ReportStatus))
                    .Cast<ReportStatus>()
                    .Select(s => new { Value = (int)s, Text = GetStatusDisplayName(s) }),
                "Value", "Text", status);

            var reports = await query
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            return View(reports);
        }

        // GET: FormReports/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var formReport = await _context.FormReports
                .Include(f => f.Attachments)  // ★115.01.17 新增：載入附件
                .FirstOrDefaultAsync(m => m.Id == id);

            if (formReport == null)
            {
                return NotFound();
            }

            // 檢查權限
            if (!CanAccessReport(formReport))
            {
                return Forbid();
            }

            return View(formReport);
        }

        // GET: FormReports/Create
        public IActionResult Create()
        {
            var user = _userManager.GetUserAsync(User).Result;
            //var model = new FormReport
            var model = new FormReportCreateViewModel  // ★115.01.17 改用 ViewModel
            {
                Reporter = user?.FullName ?? "",
                ReportDate = DateTime.Today
            };
            return View(model);
        }

        //// POST: FormReports/Create
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create([Bind("Title,Content,Reporter,ReportDate,Status,Remarks")] FormReport formReport)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        formReport.UserId = _userManager.GetUserId(User);
        //        formReport.CreatedAt = DateTime.Now;

        //        _context.Add(formReport);
        //        await _context.SaveChangesAsync();

        //        TempData["SuccessMessage"] = "表單建立成功！";
        //        return RedirectToAction(nameof(Index));
        //    }
        //    return View(formReport);
        //}

        // POST: FormReports/Create  ★115.01.17 完整改寫
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(FormReportCreateViewModel viewModel)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        // 建立 FormReport 實體
        //        var formReport = new FormReport
        //        {
        //            Title = viewModel.Title,
        //            Content = viewModel.Content,
        //            Reporter = viewModel.Reporter,
        //            ReportDate = viewModel.ReportDate,
        //            Status = viewModel.Status,
        //            Remarks = viewModel.Remarks,
        //            UserId = _userManager.GetUserId(User),
        //            CreatedAt = DateTime.Now
        //        };

        //        _context.Add(formReport);
        //        await _context.SaveChangesAsync();

        //        // 處理檔案上傳
        //        if (viewModel.Attachments != null && viewModel.Attachments.Any())
        //        {
        //            var uploadErrors = new List<string>();

        //            foreach (var file in viewModel.Attachments)
        //            {
        //                if (file.Length > 0)
        //                {
        //                    try
        //                    {
        //                        // 以 FormReport.Id 作為子資料夾
        //                        var (savedFileName, filePath) = await _fileUploadService
        //                            .UploadFileAsync(file, formReport.Id.ToString());

        //                        var attachment = new FormReportAttachment
        //                        {
        //                            FileName = savedFileName,
        //                            OriginalFileName = file.FileName,
        //                            FilePath = filePath,
        //                            FileSize = file.Length,
        //                            ContentType = file.ContentType,
        //                            FormReportId = formReport.Id,
        //                            UploadedAt = DateTime.Now
        //                        };

        //                        _context.FormReportAttachments.Add(attachment);
        //                    }
        //                    catch (ArgumentException ex)
        //                    {
        //                        uploadErrors.Add($"{file.FileName}: {ex.Message}");
        //                    }
        //                }
        //            }

        //            if (uploadErrors.Any())
        //            {
        //                TempData["WarningMessage"] = "部分檔案上傳失敗：" + string.Join("；", uploadErrors);
        //            }

        //            await _context.SaveChangesAsync();
        //        }

        //        TempData["SuccessMessage"] = "表單建立成功！";
        //        return RedirectToAction(nameof(Index));
        //    }
        //    return View(viewModel);
        //}

        // POST: FormReports/Create  ★115.01.25 修改：加入歷史記錄
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FormReportCreateViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                var userId = _userManager.GetUserId(User);

                var formReport = new FormReport
                {
                    Title = viewModel.Title,
                    Content = viewModel.Content,
                    Reporter = viewModel.Reporter,
                    ReportDate = viewModel.ReportDate,
                    Status = viewModel.Status,
                    Remarks = viewModel.Remarks,
                    UserId = userId,
                    CreatedAt = DateTime.Now
                };

                _context.Add(formReport);
                await _context.SaveChangesAsync();

                // ★115.01.25 記錄建立歷史
                await _historyService.RecordCreateAsync(formReport, userId!, GetClientIpAddress());

                // 處理檔案上傳
                if (viewModel.Attachments != null && viewModel.Attachments.Any())
                {
                    var uploadErrors = new List<string>();

                    foreach (var file in viewModel.Attachments)
                    {
                        if (file.Length > 0)
                        {
                            try
                            {
                                var (savedFileName, filePath) = await _fileUploadService
                                    .UploadFileAsync(file, formReport.Id.ToString());

                                var attachment = new FormReportAttachment
                                {
                                    FileName = savedFileName,
                                    OriginalFileName = file.FileName,
                                    FilePath = filePath,
                                    FileSize = file.Length,
                                    ContentType = file.ContentType,
                                    FormReportId = formReport.Id,
                                    UploadedAt = DateTime.Now
                                };

                                _context.FormReportAttachments.Add(attachment);

                                // ★115.01.25 記錄附件上傳歷史
                                await _historyService.RecordAttachmentAddedAsync(
                                    formReport.Id, file.FileName, userId!, GetClientIpAddress());
                            }
                            catch (ArgumentException ex)
                            {
                                uploadErrors.Add($"{file.FileName}: {ex.Message}");
                            }
                        }
                    }

                    if (uploadErrors.Any())
                    {
                        TempData["WarningMessage"] = "部分檔案上傳失敗：" + string.Join("；", uploadErrors);
                    }

                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = "表單建立成功！";
                return RedirectToAction(nameof(Index));
            }
            return View(viewModel);
        }

        // GET: FormReports/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // var formReport = await _context.FormReports.FindAsync(id);
            var formReport = await _context.FormReports
               .Include(f => f.Attachments)  // ★115.01.17  新增：載入附件
               .FirstOrDefaultAsync(f => f.Id == id);

            if (formReport == null)
            {
                return NotFound();
            }

            // 檢查權限
            if (!CanAccessReport(formReport))
            {
                return Forbid();
            }

            return View(formReport);
        }

        //// POST: FormReports/Edit/5     ★115.01.17 修改：支援新增附件
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        ////public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Content,Reporter,ReportDate,Status,Remarks,UserId,CreatedAt")] FormReport formReport)
        //public async Task<IActionResult> Edit(int id,
        //    [Bind("Id,Title,Content,Reporter,ReportDate,Status,Remarks,UserId,CreatedAt")] FormReport formReport,
        //    List<IFormFile>? newAttachments)
        //{
        //    if (id != formReport.Id)
        //    {
        //        return NotFound();
        //    }

        //    // 檢查權限
        //    //var existingReport = await _context.FormReports.AsNoTracking()
        //    //    .FirstOrDefaultAsync(f => f.Id == id);
        //    var existingReport = await _context.FormReports
        //        .Include(f => f.Attachments)
        //        .FirstOrDefaultAsync(f => f.Id == id);

        //    if (existingReport == null || !CanAccessReport(existingReport))
        //    {
        //        return Forbid();
        //    }

        //    if (ModelState.IsValid)
        //    {
        //        try
        //        {
        //            //formReport.UpdatedAt = DateTime.Now;
        //            //_context.Update(formReport);
        //            //await _context.SaveChangesAsync();
        //            //TempData["SuccessMessage"] = "表單更新成功！";

        //            //115.01.17 更新欄位
        //            existingReport.Title = formReport.Title;
        //            existingReport.Content = formReport.Content;
        //            existingReport.Reporter = formReport.Reporter;
        //            existingReport.ReportDate = formReport.ReportDate;
        //            existingReport.Status = formReport.Status;
        //            existingReport.Remarks = formReport.Remarks;
        //            existingReport.UpdatedAt = DateTime.Now;

        //            // ★115.01.17 處理新上傳的附件
        //            if (newAttachments != null && newAttachments.Any())
        //            {
        //                foreach (var file in newAttachments)
        //                {
        //                    if (file.Length > 0)
        //                    {
        //                        try
        //                        {
        //                            var (savedFileName, filePath) = await _fileUploadService
        //                                .UploadFileAsync(file, existingReport.Id.ToString());

        //                            var attachment = new FormReportAttachment
        //                            {
        //                                FileName = savedFileName,
        //                                OriginalFileName = file.FileName,
        //                                FilePath = filePath,
        //                                FileSize = file.Length,
        //                                ContentType = file.ContentType,
        //                                FormReportId = existingReport.Id,
        //                                UploadedAt = DateTime.Now
        //                            };

        //                            _context.FormReportAttachments.Add(attachment);
        //                        }
        //                        catch (ArgumentException ex)
        //                        {
        //                            ModelState.AddModelError("newAttachments", $"{file.FileName}: {ex.Message}");
        //                            return View(existingReport);  // ★ 有錯誤時返回頁面
        //                        }
        //                    }
        //                }
        //            }
        //            // ★★★115.01.17 這行是關鍵！必須儲存變更 ★★★
        //            await _context.SaveChangesAsync();

        //            TempData["SuccessMessage"] = "表單更新成功！";
        //        }
        //        catch (DbUpdateConcurrencyException)
        //        {
        //            if (!FormReportExists(formReport.Id))
        //            {
        //                return NotFound();
        //            }
        //            else
        //            {
        //                throw;
        //            }
        //        }
        //        return RedirectToAction(nameof(Index));
        //    }
        //    //return View(formReport);
        //    return View(existingReport);  // ★ 修正：返回 existingReport（含附件資料）
        //}

        // POST: FormReports/Edit/5  ★115.01.25 修改：加入歷史記錄
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,Title,Content,Reporter,ReportDate,Status,Remarks,UserId,CreatedAt")] FormReport formReport,
            List<IFormFile>? newAttachments)
        {
            if (id != formReport.Id)
            {
                return NotFound();
            }

            var existingReport = await _context.FormReports
                .Include(f => f.Attachments)
                .AsNoTracking()  // ★ 重要：避免追蹤衝突
                .FirstOrDefaultAsync(f => f.Id == id);

            if (existingReport == null || !CanAccessReport(existingReport))
            {
                return Forbid();
            }

            var userId = _userManager.GetUserId(User);

            if (ModelState.IsValid)
            {
                try
                {
                    // ★115.01.25 建立舊資料快照（用於歷史比對）
                    var oldReportSnapshot = new FormReport
                    {
                        Id = existingReport.Id,
                        Title = existingReport.Title,
                        Content = existingReport.Content,
                        Reporter = existingReport.Reporter,
                        ReportDate = existingReport.ReportDate,
                        Status = existingReport.Status,
                        Remarks = existingReport.Remarks
                    };

                    // 重新取得可追蹤的實體
                    var reportToUpdate = await _context.FormReports
                        .Include(f => f.Attachments)
                        .FirstOrDefaultAsync(f => f.Id == id);

                    if (reportToUpdate == null)
                    {
                        return NotFound();
                    }

                    // 更新欄位
                    reportToUpdate.Title = formReport.Title;
                    reportToUpdate.Content = formReport.Content;
                    reportToUpdate.Reporter = formReport.Reporter;
                    reportToUpdate.ReportDate = formReport.ReportDate;
                    reportToUpdate.Status = formReport.Status;
                    reportToUpdate.Remarks = formReport.Remarks;
                    reportToUpdate.UpdatedAt = DateTime.Now;

                    // ★115.01.25 記錄編輯歷史
                    await _historyService.RecordUpdateAsync(
                        oldReportSnapshot, reportToUpdate, userId!, GetClientIpAddress());

                    // 處理新上傳的附件
                    if (newAttachments != null && newAttachments.Any())
                    {
                        foreach (var file in newAttachments)
                        {
                            if (file.Length > 0)
                            {
                                try
                                {
                                    var (savedFileName, filePath) = await _fileUploadService
                                        .UploadFileAsync(file, reportToUpdate.Id.ToString());

                                    var attachment = new FormReportAttachment
                                    {
                                        FileName = savedFileName,
                                        OriginalFileName = file.FileName,
                                        FilePath = filePath,
                                        FileSize = file.Length,
                                        ContentType = file.ContentType,
                                        FormReportId = reportToUpdate.Id,
                                        UploadedAt = DateTime.Now
                                    };

                                    _context.FormReportAttachments.Add(attachment);

                                    // ★115.01.25 記錄附件上傳歷史
                                    await _historyService.RecordAttachmentAddedAsync(
                                        reportToUpdate.Id, file.FileName, userId!, GetClientIpAddress());
                                }
                                catch (ArgumentException ex)
                                {
                                    ModelState.AddModelError("newAttachments", $"{file.FileName}: {ex.Message}");
                                    return View(reportToUpdate);
                                }
                            }
                        }
                    }

                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "表單更新成功！";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FormReportExists(formReport.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }

            var reloadedReport = await _context.FormReports
                .Include(f => f.Attachments)
                .FirstOrDefaultAsync(f => f.Id == id);
            return View(reloadedReport);
        }

        //// ★115.01.17 新增：刪除附件
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> DeleteAttachment(int id)
        //{
        //    var attachment = await _context.FormReportAttachments
        //        .Include(a => a.FormReport)
        //        .FirstOrDefaultAsync(a => a.Id == id);

        //    if (attachment == null)
        //    {
        //        return NotFound();
        //    }

        //    // 檢查權限
        //    if (attachment.FormReport != null && !CanAccessReport(attachment.FormReport))
        //    {
        //        return Forbid();
        //    }

        //    var formReportId = attachment.FormReportId;

        //    // 刪除實體檔案
        //    _fileUploadService.DeleteFile(attachment.FilePath);

        //    // 刪除資料庫紀錄
        //    _context.FormReportAttachments.Remove(attachment);
        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "附件已刪除";
        //    return RedirectToAction(nameof(Edit), new { id = formReportId });
        //}

        // ★115.01.17  新增：下載附件
        public async Task<IActionResult> DownloadAttachment(int id)
        {
            var attachment = await _context.FormReportAttachments
                .Include(a => a.FormReport)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (attachment == null)
            {
                return NotFound();
            }

            // 檢查權限
            if (attachment.FormReport != null && !CanAccessReport(attachment.FormReport))
            {
                return Forbid();
            }

            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                attachment.FilePath.Replace("/", Path.DirectorySeparatorChar.ToString()));

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("檔案不存在");
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(fileBytes, attachment.ContentType, attachment.OriginalFileName);
        }

        //// GET: FormReports/Delete/5
        //public async Task<IActionResult> Delete(int? id)
        //{
        //    if (id == null)
        //    {
        //        return NotFound();
        //    }

        //    var formReport = await _context.FormReports
        //        .FirstOrDefaultAsync(m => m.Id == id);

        //    if (formReport == null)
        //    {
        //        return NotFound();
        //    }

        //    // 檢查權限
        //    if (!CanAccessReport(formReport))
        //    {
        //        return Forbid();
        //    }

        //    return View(formReport);
        //}

        //// POST: FormReports/Delete/5
        //[HttpPost, ActionName("Delete")]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> DeleteConfirmed(int id)
        //{
        //    //var formReport = await _context.FormReports.FindAsync(id);
        //    var formReport = await _context.FormReports
        //        .Include(f => f.Attachments)
        //        .FirstOrDefaultAsync(f => f.Id == id);

        //    if (formReport == null)
        //    {
        //        return NotFound();
        //    }

        //    // 檢查權限
        //    if (!CanAccessReport(formReport))
        //    {
        //        return Forbid();
        //    }

        //    // ★115.01.17 刪除所有附件檔案
        //    foreach (var attachment in formReport.Attachments)
        //    {
        //        _fileUploadService.DeleteFile(attachment.FilePath);
        //    }

        //    _context.FormReports.Remove(formReport);
        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "表單刪除成功！";
        //    return RedirectToAction(nameof(Index));
        //}

        // ★115.01.25 修改：刪除附件時記錄歷史
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttachment(int id)
        {
            var attachment = await _context.FormReportAttachments
                .Include(a => a.FormReport)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (attachment == null)
            {
                return NotFound();
            }

            if (attachment.FormReport != null && !CanAccessReport(attachment.FormReport))
            {
                return Forbid();
            }

            var formReportId = attachment.FormReportId;
            var fileName = attachment.OriginalFileName;
            var userId = _userManager.GetUserId(User);

            // 刪除實體檔案
            _fileUploadService.DeleteFile(attachment.FilePath);

            // 刪除資料庫紀錄
            _context.FormReportAttachments.Remove(attachment);
            await _context.SaveChangesAsync();

            // ★115.01.25 記錄刪除附件歷史
            await _historyService.RecordAttachmentDeletedAsync(
                formReportId, fileName, userId!, GetClientIpAddress());

            TempData["SuccessMessage"] = "附件已刪除";
            return RedirectToAction(nameof(Edit), new { id = formReportId });
        }

        // ★115.01.25 修改：刪除表單時記錄歷史
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var formReport = await _context.FormReports
                .Include(f => f.Attachments)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (formReport == null)
            {
                return NotFound();
            }

            if (!CanAccessReport(formReport))
            {
                return Forbid();
            }

            var userId = _userManager.GetUserId(User);

            // ★115.01.25 記錄刪除歷史（在實際刪除前）
            await _historyService.RecordDeleteAsync(formReport, userId!, GetClientIpAddress());

            // 刪除所有附件檔案
            foreach (var attachment in formReport.Attachments)
            {
                _fileUploadService.DeleteFile(attachment.FilePath);
            }

            _context.FormReports.Remove(formReport);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "表單已刪除";
            return RedirectToAction(nameof(Index));
        }

        // ★115.01.25 新增：查看修改歷史記錄
        public async Task<IActionResult> History(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var formReport = await _context.FormReports
                .FirstOrDefaultAsync(f => f.Id == id);

            if (formReport == null)
            {
                return NotFound();
            }

            if (!CanAccessReport(formReport))
            {
                return Forbid();
            }

            var histories = await _historyService.GetHistoryAsync(id.Value);

            ViewBag.FormReport = formReport;
            return View(histories);
        }

        private bool FormReportExists(int id)
        {
            return _context.FormReports.Any(e => e.Id == id);
        }

        private bool CanAccessReport(FormReport report)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            var userId = _userManager.GetUserId(User);
            return report.UserId == userId;
        }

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
    }
}