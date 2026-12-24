using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PrintFlow.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddItemPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MinimumPrice",
                table: "Orders",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "Cost_CalculatedAtUtc",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_Electricity",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_ElectricityPricePerKwh",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_Extra",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_FailureRisk",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_FailureRiskPercent",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_Labor",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_LaborRatePerHour",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_Markup",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_MarkupPercent",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_Material",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_MaterialPricePerKg",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_PrinterHourlyRate",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Cost_PrinterPowerWatts",
                table: "OrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_PrinterTime",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost_WastePercent",
                table: "OrderItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ExtraCostPerUnit",
                table: "OrderItems",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "LaborMinutesPerUnit",
                table: "OrderItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PrinterId",
                table: "OrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_PrinterId",
                table: "OrderItems",
                column: "PrinterId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItems_Printers_PrinterId",
                table: "OrderItems",
                column: "PrinterId",
                principalTable: "Printers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_Printers_PrinterId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_PrinterId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "MinimumPrice",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Cost_CalculatedAtUtc",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_Electricity",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_ElectricityPricePerKwh",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_Extra",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_FailureRisk",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_FailureRiskPercent",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_Labor",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_LaborRatePerHour",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_Markup",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_MarkupPercent",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_Material",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_MaterialPricePerKg",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_PrinterHourlyRate",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_PrinterPowerWatts",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_PrinterTime",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "Cost_WastePercent",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "ExtraCostPerUnit",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "LaborMinutesPerUnit",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "PrinterId",
                table: "OrderItems");
        }
    }
}
