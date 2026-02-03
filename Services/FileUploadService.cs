//115.01.17 新增檔案上傳

namespace FormReportSystem.Services
{
    /// <summary>
    /// 檔案上傳服務介面
    /// </summary>
    public interface IFileUploadService
    {
        Task<(string savedFileName, string filePath)> UploadFileAsync(IFormFile file, string subFolder = "");
        void DeleteFile(string filePath);
        bool IsAllowedExtension(string fileName);
        string GetUploadPath(string subFolder = "");
        string[] GetAllowedExtensions();
        long GetMaxFileSize();
    }

    /// <summary>
    /// 檔案上傳服務實作
    /// </summary>
    public class FileUploadService : IFileUploadService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;
        private readonly string[] _allowedExtensions;
        private readonly long _maxFileSize;

        public FileUploadService(IWebHostEnvironment environment, IConfiguration configuration)
        {
            _environment = environment;
            _configuration = configuration;

            // 從設定檔讀取允許的副檔名
            _allowedExtensions = _configuration.GetSection("FileUpload:AllowedExtensions")
                .Get<string[]>() ?? new[] { ".pdf", ".doc", ".docx", ".odf", ".odt", ".ods", ".odp", ".xls", ".xlsx" };

            // 從設定檔讀取最大檔案大小（預設 10MB）
            _maxFileSize = _configuration.GetValue<long>("FileUpload:MaxFileSizeBytes", 10 * 1024 * 1024);
        }

        public string[] GetAllowedExtensions() => _allowedExtensions;
        public long GetMaxFileSize() => _maxFileSize;

        /// <summary>
        /// 取得上傳路徑，若不存在則建立
        /// </summary>
        public string GetUploadPath(string subFolder = "")
        {
            // 檔案存放路徑：wwwroot/uploads/attachments/{subFolder}
            var uploadPath = Path.Combine(_environment.WebRootPath, "uploads", "attachments", subFolder);

            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }

            return uploadPath;
        }

        /// <summary>
        /// 檢查副檔名是否允許
        /// </summary>
        public bool IsAllowedExtension(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return _allowedExtensions.Contains(extension);
        }

        /// <summary>
        /// 上傳檔案
        /// </summary>
        public async Task<(string savedFileName, string filePath)> UploadFileAsync(IFormFile file, string subFolder = "")
        {
            // 驗證檔案
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("檔案不可為空");
            }

            if (file.Length > _maxFileSize)
            {
                var maxSizeMB = _maxFileSize / 1024 / 1024;
                throw new ArgumentException($"檔案大小超過限制（最大 {maxSizeMB} MB）");
            }

            if (!IsAllowedExtension(file.FileName))
            {
                var allowedList = string.Join(", ", _allowedExtensions);
                throw new ArgumentException($"不支援的檔案格式，僅允許：{allowedList}");
            }

            // 取得上傳路徑
            var uploadPath = GetUploadPath(subFolder);

            // 產生唯一檔名（GUID + 原副檔名）
            var extension = Path.GetExtension(file.FileName);
            var savedFileName = $"{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(uploadPath, savedFileName);

            // 寫入檔案
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // 回傳相對路徑（用於儲存至資料庫）
            var relativePath = Path.Combine("uploads", "attachments", subFolder, savedFileName).Replace("\\", "/");
            return (savedFileName, relativePath);
        }

        /// <summary>
        /// 刪除檔案
        /// </summary>
        public void DeleteFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;

            var fullPath = Path.Combine(_environment.WebRootPath, filePath.Replace("/", Path.DirectorySeparatorChar.ToString()));

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
    }
}