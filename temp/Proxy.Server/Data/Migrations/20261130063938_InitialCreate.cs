using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proxy.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Mcps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    Url = table.Column<string>(type: "TEXT", nullable: false),
                    Authentication = table.Column<string>(type: "TEXT", nullable: false),
                    RequiredRoles = table.Column<string>(type: "TEXT", nullable: false),
                    BearerToken = table.Column<string>(type: "TEXT", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    OAuth_AccessTokenExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    OAuth_ClientId = table.Column<string>(type: "TEXT", nullable: true),
                    OAuth_ClientSecret = table.Column<string>(type: "TEXT", nullable: true),
                    OAuth_Issuer = table.Column<string>(type: "TEXT", nullable: true),
                    OAuth_RefreshToken = table.Column<string>(type: "TEXT", nullable: true),
                    OAuth_Resource = table.Column<string>(type: "TEXT", nullable: true),
                    OAuth_Scope = table.Column<string>(type: "TEXT", nullable: true),
                    OAuth_TokenEndpoint = table.Column<string>(type: "TEXT", nullable: true),
                    Headers = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mcps", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PendingAuthorizations",
                columns: table => new
                {
                    State = table.Column<string>(type: "TEXT", nullable: false),
                    McpId = table.Column<int>(type: "INTEGER", nullable: false),
                    CodeVerifier = table.Column<string>(type: "TEXT", nullable: false),
                    Issuer = table.Column<string>(type: "TEXT", nullable: false),
                    TokenEndpoint = table.Column<string>(type: "TEXT", nullable: false),
                    Resource = table.Column<string>(type: "TEXT", nullable: false),
                    Scope = table.Column<string>(type: "TEXT", nullable: true),
                    RequireIss = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PendingAuthorizations", x => x.State);
                    table.ForeignKey(
                        name: "FK_PendingAuthorizations_Mcps_McpId",
                        column: x => x.McpId,
                        principalTable: "Mcps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PendingAuthorizations_McpId",
                table: "PendingAuthorizations",
                column: "McpId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PendingAuthorizations");

            migrationBuilder.DropTable(
                name: "Mcps");
        }
    }
}
