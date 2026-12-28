using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStudyAttribution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AppointmentId",
                table: "Studies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InsurerId",
                table: "Studies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProfessionalId",
                table: "Studies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ServiceId",
                table: "Studies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TechnicianId",
                table: "Studies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Studies_AppointmentId",
                table: "Studies",
                column: "AppointmentId",
                unique: true,
                filter: "[AppointmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Studies_InsurerId",
                table: "Studies",
                column: "InsurerId");

            migrationBuilder.CreateIndex(
                name: "IX_Studies_ProfessionalId",
                table: "Studies",
                column: "ProfessionalId");

            migrationBuilder.CreateIndex(
                name: "IX_Studies_ServiceId",
                table: "Studies",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Studies_TechnicianId",
                table: "Studies",
                column: "TechnicianId");

            migrationBuilder.AddForeignKey(
                name: "FK_Studies_Appointments_AppointmentId",
                table: "Studies",
                column: "AppointmentId",
                principalTable: "Appointments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Studies_Insurers_InsurerId",
                table: "Studies",
                column: "InsurerId",
                principalTable: "Insurers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Studies_Professionals_ProfessionalId",
                table: "Studies",
                column: "ProfessionalId",
                principalTable: "Professionals",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Studies_Services_ServiceId",
                table: "Studies",
                column: "ServiceId",
                principalTable: "Services",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Studies_Technicians_TechnicianId",
                table: "Studies",
                column: "TechnicianId",
                principalTable: "Technicians",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Studies_Appointments_AppointmentId",
                table: "Studies");

            migrationBuilder.DropForeignKey(
                name: "FK_Studies_Insurers_InsurerId",
                table: "Studies");

            migrationBuilder.DropForeignKey(
                name: "FK_Studies_Professionals_ProfessionalId",
                table: "Studies");

            migrationBuilder.DropForeignKey(
                name: "FK_Studies_Services_ServiceId",
                table: "Studies");

            migrationBuilder.DropForeignKey(
                name: "FK_Studies_Technicians_TechnicianId",
                table: "Studies");

            migrationBuilder.DropIndex(
                name: "IX_Studies_AppointmentId",
                table: "Studies");

            migrationBuilder.DropIndex(
                name: "IX_Studies_InsurerId",
                table: "Studies");

            migrationBuilder.DropIndex(
                name: "IX_Studies_ProfessionalId",
                table: "Studies");

            migrationBuilder.DropIndex(
                name: "IX_Studies_ServiceId",
                table: "Studies");

            migrationBuilder.DropIndex(
                name: "IX_Studies_TechnicianId",
                table: "Studies");

            migrationBuilder.DropColumn(
                name: "AppointmentId",
                table: "Studies");

            migrationBuilder.DropColumn(
                name: "InsurerId",
                table: "Studies");

            migrationBuilder.DropColumn(
                name: "ProfessionalId",
                table: "Studies");

            migrationBuilder.DropColumn(
                name: "ServiceId",
                table: "Studies");

            migrationBuilder.DropColumn(
                name: "TechnicianId",
                table: "Studies");
        }
    }
}
