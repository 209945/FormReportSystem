using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using FormReportSystem.Models;

namespace FormReportSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<FormReport> FormReports { get; set; }

        // ★115.01.17 新增檔案上傳 新增：附件 DbSet
        public DbSet<FormReportAttachment> FormReportAttachments { get; set; }

        // ★115.01.25 新增：修改歷史記錄 DbSet
        public DbSet<FormReportHistory> FormReportHistories { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // 設定 FormReport 索引
            builder.Entity<FormReport>()
                .HasIndex(f => f.ReportDate);

            builder.Entity<FormReport>()
                .HasIndex(f => f.Status);

            // ★115.01.17 新增檔案上傳 新增：設定 FormReportAttachment 一對多關聯
            builder.Entity<FormReportAttachment>()
                .HasOne(a => a.FormReport)
                .WithMany(f => f.Attachments)
                .HasForeignKey(a => a.FormReportId)
                .OnDelete(DeleteBehavior.Cascade); // 刪除表單時一併刪除附件

            // ★115.01.25 新增：設定 FormReportHistory 一對多關聯
            builder.Entity<FormReportHistory>()
                .HasOne(h => h.FormReport)
                .WithMany(f => f.Histories)
                .HasForeignKey(h => h.FormReportId)
                .OnDelete(DeleteBehavior.Cascade);

            // 設定歷史記錄索引（加快查詢速度）
            builder.Entity<FormReportHistory>()
                .HasIndex(h => h.FormReportId);

            builder.Entity<FormReportHistory>()
                .HasIndex(h => h.ModifiedAt);

            builder.Entity<FormReportHistory>()
                .HasIndex(h => h.ModifiedByUserId);
        }
    }
}