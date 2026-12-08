using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PerformerAvailabilityBlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AvailabilityBlocks");

            migrationBuilder.CreateTable(
                name: "AgendaProfessionalBlocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgendaProfessionalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    Start = table.Column<TimeOnly>(type: "time", nullable: false),
                    End = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgendaProfessionalBlocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AgendaProfessionalBlocks_AgendaProfessionals_AgendaProfessionalId",
                        column: x => x.AgendaProfessionalId,
                        principalTable: "AgendaProfessionals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AgendaTechnicianBlocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgendaTechnicianId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    Start = table.Column<TimeOnly>(type: "time", nullable: false),
                    End = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgendaTechnicianBlocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AgendaTechnicianBlocks_AgendaTechnicians_AgendaTechnicianId",
                        column: x => x.AgendaTechnicianId,
                        principalTable: "AgendaTechnicians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AgendaProfessionalBlocks_AgendaProfessionalId_DayOfWeek_Start_End",
                table: "AgendaProfessionalBlocks",
                columns: new[] { "AgendaProfessionalId", "DayOfWeek", "Start", "End" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AgendaTechnicianBlocks_AgendaTechnicianId_DayOfWeek_Start_End",
                table: "AgendaTechnicianBlocks",
                columns: new[] { "AgendaTechnicianId", "DayOfWeek", "Start", "End" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgendaProfessionalBlocks");

            migrationBuilder.DropTable(
                name: "AgendaTechnicianBlocks");

            migrationBuilder.CreateTable(
                name: "AvailabilityBlocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgendaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    End = table.Column<TimeOnly>(type: "time", nullable: false),
                    Start = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvailabilityBlocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AvailabilityBlocks_Agendas_AgendaId",
                        column: x => x.AgendaId,
                        principalTable: "Agendas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AvailabilityBlocks_AgendaId_DayOfWeek_Start_End",
                table: "AvailabilityBlocks",
                columns: new[] { "AgendaId", "DayOfWeek", "Start", "End" },
                unique: true);
        }
    }
}
