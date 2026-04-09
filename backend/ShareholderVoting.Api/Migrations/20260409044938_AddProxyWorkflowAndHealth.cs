using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShareholderVoting.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddProxyWorkflowAndHealth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CheckIns_Meetings_MeetingId",
                table: "CheckIns");

            migrationBuilder.DropForeignKey(
                name: "FK_CheckIns_ShareholderSnapshots_SnapshotId",
                table: "CheckIns");

            migrationBuilder.DropForeignKey(
                name: "FK_CheckIns_Tickets_TicketId",
                table: "CheckIns");

            migrationBuilder.DropForeignKey(
                name: "FK_ImportBatches_Meetings_MeetingId",
                table: "ImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_QuorumSnapshots_Meetings_MeetingId",
                table: "QuorumSnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_ResolutionOptions_Resolutions_ResolutionId",
                table: "ResolutionOptions");

            migrationBuilder.DropForeignKey(
                name: "FK_Resolutions_Meetings_MeetingId",
                table: "Resolutions");

            migrationBuilder.DropForeignKey(
                name: "FK_ShareholderSnapshots_ImportBatches_ImportBatchId",
                table: "ShareholderSnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_ShareholderSnapshots_Meetings_MeetingId",
                table: "ShareholderSnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_Tickets_Meetings_MeetingId",
                table: "Tickets");

            migrationBuilder.DropForeignKey(
                name: "FK_Tickets_ShareholderSnapshots_SnapshotId",
                table: "Tickets");

            migrationBuilder.DropForeignKey(
                name: "FK_VoteSelections_ResolutionOptions_ResolutionOptionId",
                table: "VoteSelections");

            migrationBuilder.DropForeignKey(
                name: "FK_VoteSelections_Votes_VoteId",
                table: "VoteSelections");

            migrationBuilder.CreateTable(
                name: "ProxyAuthorizations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MeetingId = table.Column<long>(type: "bigint", nullable: false),
                    GrantorSnapshotId = table.Column<long>(type: "bigint", nullable: false),
                    DelegateName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DelegateNationalIdMasked = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DelegateEmail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DelegatePhoneMasked = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Scope = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveToUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    RevokedReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProxyAuthorizations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProxyAuthorizations_Meetings_MeetingId",
                        column: x => x.MeetingId,
                        principalTable: "Meetings",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProxyAuthorizations_ShareholderSnapshots_GrantorSnapshotId",
                        column: x => x.GrantorSnapshotId,
                        principalTable: "ShareholderSnapshots",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProxyAuthorizations_GrantorSnapshotId",
                table: "ProxyAuthorizations",
                column: "GrantorSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_ProxyAuthorizations_MeetingId_GrantorSnapshotId_Status",
                table: "ProxyAuthorizations",
                columns: new[] { "MeetingId", "GrantorSnapshotId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ProxyAuthorizations_MeetingId_Status_EffectiveFromUtc",
                table: "ProxyAuthorizations",
                columns: new[] { "MeetingId", "Status", "EffectiveFromUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_CheckIns_Meetings_MeetingId",
                table: "CheckIns",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CheckIns_ShareholderSnapshots_SnapshotId",
                table: "CheckIns",
                column: "SnapshotId",
                principalTable: "ShareholderSnapshots",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CheckIns_Tickets_TicketId",
                table: "CheckIns",
                column: "TicketId",
                principalTable: "Tickets",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ImportBatches_Meetings_MeetingId",
                table: "ImportBatches",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_QuorumSnapshots_Meetings_MeetingId",
                table: "QuorumSnapshots",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ResolutionOptions_Resolutions_ResolutionId",
                table: "ResolutionOptions",
                column: "ResolutionId",
                principalTable: "Resolutions",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Resolutions_Meetings_MeetingId",
                table: "Resolutions",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ShareholderSnapshots_ImportBatches_ImportBatchId",
                table: "ShareholderSnapshots",
                column: "ImportBatchId",
                principalTable: "ImportBatches",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ShareholderSnapshots_Meetings_MeetingId",
                table: "ShareholderSnapshots",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Tickets_Meetings_MeetingId",
                table: "Tickets",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Tickets_ShareholderSnapshots_SnapshotId",
                table: "Tickets",
                column: "SnapshotId",
                principalTable: "ShareholderSnapshots",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_VoteSelections_ResolutionOptions_ResolutionOptionId",
                table: "VoteSelections",
                column: "ResolutionOptionId",
                principalTable: "ResolutionOptions",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_VoteSelections_Votes_VoteId",
                table: "VoteSelections",
                column: "VoteId",
                principalTable: "Votes",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CheckIns_Meetings_MeetingId",
                table: "CheckIns");

            migrationBuilder.DropForeignKey(
                name: "FK_CheckIns_ShareholderSnapshots_SnapshotId",
                table: "CheckIns");

            migrationBuilder.DropForeignKey(
                name: "FK_CheckIns_Tickets_TicketId",
                table: "CheckIns");

            migrationBuilder.DropForeignKey(
                name: "FK_ImportBatches_Meetings_MeetingId",
                table: "ImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_QuorumSnapshots_Meetings_MeetingId",
                table: "QuorumSnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_ResolutionOptions_Resolutions_ResolutionId",
                table: "ResolutionOptions");

            migrationBuilder.DropForeignKey(
                name: "FK_Resolutions_Meetings_MeetingId",
                table: "Resolutions");

            migrationBuilder.DropForeignKey(
                name: "FK_ShareholderSnapshots_ImportBatches_ImportBatchId",
                table: "ShareholderSnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_ShareholderSnapshots_Meetings_MeetingId",
                table: "ShareholderSnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_Tickets_Meetings_MeetingId",
                table: "Tickets");

            migrationBuilder.DropForeignKey(
                name: "FK_Tickets_ShareholderSnapshots_SnapshotId",
                table: "Tickets");

            migrationBuilder.DropForeignKey(
                name: "FK_VoteSelections_ResolutionOptions_ResolutionOptionId",
                table: "VoteSelections");

            migrationBuilder.DropForeignKey(
                name: "FK_VoteSelections_Votes_VoteId",
                table: "VoteSelections");

            migrationBuilder.DropTable(
                name: "ProxyAuthorizations");

            migrationBuilder.AddForeignKey(
                name: "FK_CheckIns_Meetings_MeetingId",
                table: "CheckIns",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CheckIns_ShareholderSnapshots_SnapshotId",
                table: "CheckIns",
                column: "SnapshotId",
                principalTable: "ShareholderSnapshots",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CheckIns_Tickets_TicketId",
                table: "CheckIns",
                column: "TicketId",
                principalTable: "Tickets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ImportBatches_Meetings_MeetingId",
                table: "ImportBatches",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_QuorumSnapshots_Meetings_MeetingId",
                table: "QuorumSnapshots",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ResolutionOptions_Resolutions_ResolutionId",
                table: "ResolutionOptions",
                column: "ResolutionId",
                principalTable: "Resolutions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Resolutions_Meetings_MeetingId",
                table: "Resolutions",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ShareholderSnapshots_ImportBatches_ImportBatchId",
                table: "ShareholderSnapshots",
                column: "ImportBatchId",
                principalTable: "ImportBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ShareholderSnapshots_Meetings_MeetingId",
                table: "ShareholderSnapshots",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Tickets_Meetings_MeetingId",
                table: "Tickets",
                column: "MeetingId",
                principalTable: "Meetings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Tickets_ShareholderSnapshots_SnapshotId",
                table: "Tickets",
                column: "SnapshotId",
                principalTable: "ShareholderSnapshots",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_VoteSelections_ResolutionOptions_ResolutionOptionId",
                table: "VoteSelections",
                column: "ResolutionOptionId",
                principalTable: "ResolutionOptions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_VoteSelections_Votes_VoteId",
                table: "VoteSelections",
                column: "VoteId",
                principalTable: "Votes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
