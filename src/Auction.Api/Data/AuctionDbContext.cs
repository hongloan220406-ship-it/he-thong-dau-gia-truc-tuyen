
using Auction.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Auction.Api.Data;

public class AuctionDbContext : DbContext
{
    public AuctionDbContext(
        DbContextOptions<AuctionDbContext> options)
        : base(options)
    {
    }

    // Khai báo các bảng dữ liệu
    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();

    public DbSet<PhienDauGia> PhienDauGias => Set<PhienDauGia>();

    public DbSet<LuotTraGia> LuotTraGias => Set<LuotTraGia>();

    public DbSet<NhatKyDauGia> NhatKyDauGias => Set<NhatKyDauGia>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ==========================
        // BẢNG NGƯỜI DÙNG
        // ==========================

        modelBuilder.Entity<NguoiDung>(entity =>
        {
            entity.ToTable("nguoi_dung");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.HoTen)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.Email)
                .IsRequired()
                .HasMaxLength(255);

            entity.HasIndex(x => x.Email)
                .IsUnique();

            entity.Property(x => x.MatKhauHash)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(x => x.VaiTro)
                .HasMaxLength(30);
        });

        // ==========================
        // BẢNG PHIÊN ĐẤU GIÁ
        // ==========================

        modelBuilder.Entity<PhienDauGia>(entity =>
        {
            entity.ToTable("phien_dau_gia");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.TenSanPham)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.MoTa)
                .HasMaxLength(2000);

            entity.Property(x => x.HinhAnhUrl)
                .HasMaxLength(1000);

            entity.Property(x => x.GiaKhoiDiem)
                .HasPrecision(18, 0);

            entity.Property(x => x.GiaHienTai)
                .HasPrecision(18, 0);

            entity.Property(x => x.BuocGiaToiThieu)
                .HasPrecision(18, 0);

            entity.HasOne<NguoiDung>()
                .WithMany()
                .HasForeignKey(x => x.NguoiTaoId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<NguoiDung>()
                .WithMany()
                .HasForeignKey(x => x.NguoiThangId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.TrangThai);

            entity.HasIndex(x => x.ThoiGianKetThuc);
        });

        // ==========================
        // BẢNG LƯỢT TRẢ GIÁ
        // ==========================

        modelBuilder.Entity<LuotTraGia>(entity =>
        {
            entity.ToTable("luot_tra_gia");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.SoTien)
                .HasPrecision(18, 0);

            entity.HasOne<PhienDauGia>()
                .WithMany()
                .HasForeignKey(x => x.PhienDauGiaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<NguoiDung>()
                .WithMany()
                .HasForeignKey(x => x.NguoiDungId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.PhienDauGiaId,
                x.ThoiGianTraGia
            });

            // Không ghi nhận trùng một yêu cầu
            entity.HasIndex(x => new
            {
                x.PhienDauGiaId,
                x.NguoiDungId,
                x.MaYeuCau
            }).IsUnique();
        });

        // ==========================
        // BẢNG NHẬT KÝ ĐẤU GIÁ
        // ==========================

        modelBuilder.Entity<NhatKyDauGia>(entity =>
        {
            entity.ToTable("nhat_ky_dau_gia");

            entity.HasKey(x => x.Id);

            // ID được cung cấp từ sự kiện RabbitMQ
            entity.Property(x => x.Id)
                .ValueGeneratedNever();

            entity.Property(x => x.LoaiSuKien)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.NoiDung)
                .IsRequired()
                .HasColumnType("text");

            entity.HasIndex(x => new
            {
                x.PhienDauGiaId,
                x.ThoiGian
            });
        });
    }
}
