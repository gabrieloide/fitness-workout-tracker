using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workout_Tracker.Migrations
{
    /// <inheritdoc />
    public partial class AddHotQueryIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkoutSets_WorkoutId",
                table: "WorkoutSets");

            migrationBuilder.DropIndex(
                name: "IX_Workouts_userId",
                table: "Workouts");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutSets_WorkoutId_ExerciseId",
                table: "WorkoutSets",
                columns: new[] { "WorkoutId", "ExerciseId" });

            migrationBuilder.CreateIndex(
                name: "IX_Workouts_userId_DateStart",
                table: "Workouts",
                columns: new[] { "userId", "DateStart" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkoutSets_WorkoutId_ExerciseId",
                table: "WorkoutSets");

            migrationBuilder.DropIndex(
                name: "IX_Workouts_userId_DateStart",
                table: "Workouts");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutSets_WorkoutId",
                table: "WorkoutSets",
                column: "WorkoutId");

            migrationBuilder.CreateIndex(
                name: "IX_Workouts_userId",
                table: "Workouts",
                column: "userId");
        }
    }
}
