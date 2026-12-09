using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Auction.Api.Migrations
{
    /// <inheritdoc />
    public partial class KhoiTaoCoSoDuLieu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "nguoi_dung",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HoTen = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    MatKhauHash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    VaiTro = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    HoatDong = table.Column<bool>(type: "boolean", nullable: false),
                    NgayTao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nguoi_dung", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "nhat_ky_dau_gia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PhienDauGiaId = table.Column<Guid>(type: "uuid", nullable: false),
                    NguoiDungId = table.Column<Guid>(type: "uuid", nullable: true),
                    LoaiSuKien = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NoiDung = table.Column<string>(type: "text", nullable: false),
                    ThoiGian = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nhat_ky_dau_gia", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "phien_dau_gia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NguoiTaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenSanPham = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MoTa = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    HinhAnhUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    GiaKhoiDiem = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    GiaHienTai = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    BuocGiaToiThieu = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    SoLuotTraGia = table.Column<int>(type: "integer", nullable: false),
                    ThoiGianBatDau = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ThoiGianKetThuc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TrangThai = table.Column<int>(type: "integer", nullable: false),
                    NguoiThangId = table.Column<Guid>(type: "uuid", nullable: true),
                    NgayTao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phien_dau_gia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_phien_dau_gia_nguoi_dung_NguoiTaoId",
                        column: x => x.NguoiTaoId,
                        principalTable: "nguoi_dung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_phien_dau_gia_nguoi_dung_NguoiThangId",
                        column: x => x.NguoiThangId,
                        principalTable: "nguoi_dung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "luot_tra_gia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PhienDauGiaId = table.Column<Guid>(type: "uuid", nullable: false),
                    NguoiDungId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaYeuCau = table.Column<Guid>(type: "uuid", nullable: false),
                    SoTien = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    ThoiGianTraGia = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_luot_tra_gia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_luot_tra_gia_nguoi_dung_NguoiDungId",
                        column: x => x.NguoiDungId,
                        principalTable: "nguoi_dung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_luot_tra_gia_phien_dau_gia_PhienDauGiaId",
                        column: x => x.PhienDauGiaId,
                        principalTable: "phien_dau_gia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_luot_tra_gia_NguoiDungId",
                table: "luot_tra_gia",
                column: "NguoiDungId");

            migrationBuilder.CreateIndex(
                name: "IX_luot_tra_gia_PhienDauGiaId_NguoiDungId_MaYeuCau",
                table: "luot_tra_gia",
                columns: new[] { "PhienDauGiaId", "NguoiDungId", "MaYeuCau" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_luot_tra_gia_PhienDauGiaId_ThoiGianTraGia",
                table: "luot_tra_gia",
                columns: new[] { "PhienDauGiaId", "ThoiGianTraGia" });

            migrationBuilder.CreateIndex(
                name: "IX_nguoi_dung_Email",
                table: "nguoi_dung",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_nhat_ky_dau_gia_PhienDauGiaId_ThoiGian",
                table: "nhat_ky_dau_gia",
                columns: new[] { "PhienDauGiaId", "ThoiGian" });

            migrationBuilder.CreateIndex(
                name: "IX_phien_dau_gia_NguoiTaoId",
                table: "phien_dau_gia",
                column: "NguoiTaoId");

            migrationBuilder.CreateIndex(
                name: "IX_phien_dau_gia_NguoiThangId",
                table: "phien_dau_gia",
                column: "NguoiThangId");

            migrationBuilder.CreateIndex(
                name: "IX_phien_dau_gia_ThoiGianKetThuc",
                table: "phien_dau_gia",
                column: "ThoiGianKetThuc");

            migrationBuilder.CreateIndex(
                name: "IX_phien_dau_gia_TrangThai",
                table: "phien_dau_gia",
                column: "TrangThai");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "luot_tra_gia");

            migrationBuilder.DropTable(
                name: "nhat_ky_dau_gia");

            migrationBuilder.DropTable(
                name: "phien_dau_gia");

            migrationBuilder.DropTable(
                name: "nguoi_dung");
        }
    }
}
