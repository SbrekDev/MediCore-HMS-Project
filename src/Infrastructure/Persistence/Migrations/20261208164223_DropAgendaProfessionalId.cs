using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropAgendaProfessionalId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Agendas_ProfessionalId",
                table: "Agendas");

            migrationBuilder.DropColumn(
                name: "ProfessionalId",
                table: "Agendas");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProfessionalId",
                table: "Agendas",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Agendas_ProfessionalId",
                table: "Agendas",
                column: "ProfessionalId",
                unique: true,
                filter: "[ProfessionalId] IS NOT NULL");
        }
    }
}
