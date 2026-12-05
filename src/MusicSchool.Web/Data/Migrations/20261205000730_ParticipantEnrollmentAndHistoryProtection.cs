using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MusicSchool.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ParticipantEnrollmentAndHistoryProtection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EventParticipants_Students",
                table: "EventParticipants");

            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Enrollments",
                table: "Payments");

            migrationBuilder.AddColumn<int>(
                name: "EnrollmentId",
                table: "EventParticipants",
                type: "int",
                nullable: true);

            // Наявні участі прив'язуємо автоматично лише там, де програма однозначна:
            // у учня рівно один запис. Решта залишається NULL і потребує ручної звірки адміністратором.
            migrationBuilder.Sql(@"
UPDATE ep SET ep.EnrollmentId = e.Id
FROM EventParticipants ep
JOIN Enrollments e ON e.StudentId = ep.StudentId
WHERE ep.EnrollmentId IS NULL
  AND (SELECT COUNT(*) FROM Enrollments x WHERE x.StudentId = ep.StudentId) = 1;");

            migrationBuilder.AddUniqueConstraint(
                name: "UQ_Enrollments_Id_Student",
                table: "Enrollments",
                columns: new[] { "Id", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_EventParticipants_EnrollmentId_StudentId",
                table: "EventParticipants",
                columns: new[] { "EnrollmentId", "StudentId" });

            migrationBuilder.AddForeignKey(
                name: "FK_EventParticipants_Enrollments",
                table: "EventParticipants",
                columns: new[] { "EnrollmentId", "StudentId" },
                principalTable: "Enrollments",
                principalColumns: new[] { "Id", "StudentId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EventParticipants_Students",
                table: "EventParticipants",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Enrollments",
                table: "Payments",
                column: "EnrollmentId",
                principalTable: "Enrollments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EventParticipants_Enrollments",
                table: "EventParticipants");

            migrationBuilder.DropForeignKey(
                name: "FK_EventParticipants_Students",
                table: "EventParticipants");

            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Enrollments",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_EventParticipants_EnrollmentId_StudentId",
                table: "EventParticipants");

            migrationBuilder.DropUniqueConstraint(
                name: "UQ_Enrollments_Id_Student",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "EnrollmentId",
                table: "EventParticipants");

            migrationBuilder.AddForeignKey(
                name: "FK_EventParticipants_Students",
                table: "EventParticipants",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Enrollments",
                table: "Payments",
                column: "EnrollmentId",
                principalTable: "Enrollments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
