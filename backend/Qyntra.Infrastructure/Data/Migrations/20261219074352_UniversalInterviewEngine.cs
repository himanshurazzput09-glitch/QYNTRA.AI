using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qyntra.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class UniversalInterviewEngine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CompanyType",
                table: "InterviewSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExperienceLevel",
                table: "InterviewSessions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "InterviewType",
                table: "InterviewSessions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "JobDescription",
                table: "InterviewSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JobRole",
                table: "InterviewSessions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RecommendationsJson",
                table: "InterviewSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SpecificSkills",
                table: "InterviewSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TopicTag",
                table: "InterviewQuestions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MissingPointsJson",
                table: "InterviewAnswers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MistakesJson",
                table: "InterviewAnswers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<double>(
                name: "ScoreOutOf10",
                table: "InterviewAnswers",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "SuggestionsJson",
                table: "InterviewAnswers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "InterviewCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InterviewRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    DefaultSkillsCsv = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsPopular = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewRoles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InterviewRoles_InterviewCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "InterviewCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InterviewCategories_Slug",
                table: "InterviewCategories",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InterviewRoles_CategoryId",
                table: "InterviewRoles",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_InterviewRoles_Slug",
                table: "InterviewRoles",
                column: "Slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InterviewRoles");

            migrationBuilder.DropTable(
                name: "InterviewCategories");

            migrationBuilder.DropColumn(
                name: "CompanyType",
                table: "InterviewSessions");

            migrationBuilder.DropColumn(
                name: "ExperienceLevel",
                table: "InterviewSessions");

            migrationBuilder.DropColumn(
                name: "InterviewType",
                table: "InterviewSessions");

            migrationBuilder.DropColumn(
                name: "JobDescription",
                table: "InterviewSessions");

            migrationBuilder.DropColumn(
                name: "JobRole",
                table: "InterviewSessions");

            migrationBuilder.DropColumn(
                name: "RecommendationsJson",
                table: "InterviewSessions");

            migrationBuilder.DropColumn(
                name: "SpecificSkills",
                table: "InterviewSessions");

            migrationBuilder.DropColumn(
                name: "TopicTag",
                table: "InterviewQuestions");

            migrationBuilder.DropColumn(
                name: "MissingPointsJson",
                table: "InterviewAnswers");

            migrationBuilder.DropColumn(
                name: "MistakesJson",
                table: "InterviewAnswers");

            migrationBuilder.DropColumn(
                name: "ScoreOutOf10",
                table: "InterviewAnswers");

            migrationBuilder.DropColumn(
                name: "SuggestionsJson",
                table: "InterviewAnswers");
        }
    }
}
