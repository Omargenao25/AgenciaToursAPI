using AgenciaToursAPI.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace AgenciaToursAPI.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261204221500_CentroAyudaTickets")]
public partial class CentroAyudaTickets : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TicketsSoporte",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ClienteUsuarioId = table.Column<int>(type: "int", nullable: false),
                ReservaId = table.Column<int>(type: "int", nullable: true),
                Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Asunto = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CreadoUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ActualizadoUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TicketsSoporte", x => x.Id);
                table.CheckConstraint("CK_TicketsSoporte_Tipo", "[Tipo] IN (N'Consulta', N'Reclamacion', N'Sugerencia')");
                table.CheckConstraint("CK_TicketsSoporte_Estado", "[Estado] IN (N'Abierta', N'EnRevision', N'Respondida', N'Cerrada')");
                table.ForeignKey("FK_TicketsSoporte_Usuarios_ClienteUsuarioId", x => x.ClienteUsuarioId, "Usuarios", "Id", onDelete: ReferentialAction.NoAction);
                table.ForeignKey("FK_TicketsSoporte_Reservas_ReservaId", x => x.ReservaId, "Reservas", "Id", onDelete: ReferentialAction.NoAction);
            });
        migrationBuilder.CreateTable(
            name: "MensajesSoporte",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TicketSoporteId = table.Column<int>(type: "int", nullable: false),
                AutorUsuarioId = table.Column<int>(type: "int", nullable: false),
                EsPersonal = table.Column<bool>(type: "bit", nullable: false),
                Contenido = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false),
                CreadoUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MensajesSoporte", x => x.Id);
                table.ForeignKey("FK_MensajesSoporte_TicketsSoporte_TicketSoporteId", x => x.TicketSoporteId, "TicketsSoporte", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_MensajesSoporte_Usuarios_AutorUsuarioId", x => x.AutorUsuarioId, "Usuarios", "Id", onDelete: ReferentialAction.NoAction);
            });
        migrationBuilder.CreateIndex("IX_TicketsSoporte_ClienteUsuarioId_CreadoUtc", "TicketsSoporte", new[] { "ClienteUsuarioId", "CreadoUtc" });
        migrationBuilder.CreateIndex("IX_TicketsSoporte_Estado_ActualizadoUtc", "TicketsSoporte", new[] { "Estado", "ActualizadoUtc" });
        migrationBuilder.CreateIndex("IX_TicketsSoporte_ReservaId", "TicketsSoporte", "ReservaId");
        migrationBuilder.CreateIndex("IX_MensajesSoporte_TicketSoporteId_CreadoUtc", "MensajesSoporte", new[] { "TicketSoporteId", "CreadoUtc" });
        migrationBuilder.CreateIndex("IX_MensajesSoporte_AutorUsuarioId", "MensajesSoporte", "AutorUsuarioId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("MensajesSoporte");
        migrationBuilder.DropTable("TicketsSoporte");
    }
}
