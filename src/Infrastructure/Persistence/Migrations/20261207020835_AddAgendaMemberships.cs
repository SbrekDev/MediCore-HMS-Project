using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAgendaMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AgendaProfessionals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgendaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProfessionalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgendaProfessionals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AgendaProfessionals_Agendas_AgendaId",
                        column: x => x.AgendaId,
                        principalTable: "Agendas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AgendaProfessionals_Professionals_ProfessionalId",
                        column: x => x.ProfessionalId,
                        principalTable: "Professionals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AgendaProfessionals_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AgendaTechnicians",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgendaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TechnicianId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgendaTechnicians", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AgendaTechnicians_Agendas_AgendaId",
                        column: x => x.AgendaId,
                        principalTable: "Agendas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AgendaTechnicians_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AgendaTechnicians_Technicians_TechnicianId",
                        column: x => x.TechnicianId,
                        principalTable: "Technicians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AgendaProfessionals_AgendaId_ProfessionalId",
                table: "AgendaProfessionals",
                columns: new[] { "AgendaId", "ProfessionalId" },
                unique: true,
                filter: "[ServiceId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AgendaProfessionals_AgendaId_ProfessionalId_ServiceId",
                table: "AgendaProfessionals",
                columns: new[] { "AgendaId", "ProfessionalId", "ServiceId" },
                unique: true,
                filter: "[ServiceId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AgendaProfessionals_ProfessionalId",
                table: "AgendaProfessionals",
                column: "ProfessionalId");

            migrationBuilder.CreateIndex(
                name: "IX_AgendaProfessionals_ServiceId",
                table: "AgendaProfessionals",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_AgendaTechnicians_AgendaId_TechnicianId",
                table: "AgendaTechnicians",
                columns: new[] { "AgendaId", "TechnicianId" },
                unique: true,
                filter: "[ServiceId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AgendaTechnicians_AgendaId_TechnicianId_ServiceId",
                table: "AgendaTechnicians",
                columns: new[] { "AgendaId", "TechnicianId", "ServiceId" },
                unique: true,
                filter: "[ServiceId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AgendaTechnicians_ServiceId",
                table: "AgendaTechnicians",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_AgendaTechnicians_TechnicianId",
                table: "AgendaTechnicians",
                column: "TechnicianId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgendaProfessionals");

            migrationBuilder.DropTable(
                name: "AgendaTechnicians");
        }
    }
}
