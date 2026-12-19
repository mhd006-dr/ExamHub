using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamHub.Migrations
{
    /// <inheritdoc />
    public partial class AddDefaultPointsToQuestionBankItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DefaultPoints",
                table: "QuestionBankItems",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefaultPoints",
                table: "QuestionBankItems");
        }
    }
}
