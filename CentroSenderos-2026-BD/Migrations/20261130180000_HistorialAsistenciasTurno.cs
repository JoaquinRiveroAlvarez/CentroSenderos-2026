using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CentroSenderos_2026_BD.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261130180000_HistorialAsistenciasTurno")]
public sealed class HistorialAsistenciasTurno : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE "TurnoAsistenciaHistorial" (
                "Id" bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                "TurnoId" integer NOT NULL,
                "PacienteId" integer NOT NULL,
                "AsistenciaAnterior" integer,
                "AsistenciaNueva" integer,
                "Origen" text NOT NULL CHECK ("Origen" IN ('Automatico', 'Manual', 'Estructural')),
                "FechaUtc" timestamptz NOT NULL DEFAULT clock_timestamp()
            );

            CREATE INDEX "IX_TurnoAsistenciaHistorial_Turno_Paciente_Fecha"
            ON "TurnoAsistenciaHistorial" ("TurnoId", "PacienteId", "FechaUtc", "Id");

            CREATE FUNCTION senderos_historial_asistencia() RETURNS trigger LANGUAGE plpgsql AS $$
            DECLARE
                turno integer;
                paciente integer;
                anterior integer;
                nueva integer;
                origen text;
            BEGIN
                IF TG_OP = 'UPDATE' THEN
                    IF OLD."Asistencia" IS NOT DISTINCT FROM NEW."Asistencia" THEN RETURN NULL; END IF;
                    turno := NEW."TurnoId";
                    paciente := NEW."PacienteId";
                    anterior := OLD."Asistencia";
                    nueva := NEW."Asistencia";
                    origen := 'Manual';
                ELSIF TG_OP = 'INSERT' THEN
                    IF NEW."Asistencia" IS NULL THEN RETURN NULL; END IF;
                    turno := NEW."TurnoId";
                    paciente := NEW."PacienteId";
                    nueva := NEW."Asistencia";
                    origen := 'Estructural';
                ELSE
                    IF OLD."Asistencia" IS NULL THEN RETURN NULL; END IF;
                    turno := OLD."TurnoId";
                    paciente := OLD."PacienteId";
                    anterior := OLD."Asistencia";
                    origen := 'Estructural';
                END IF;

                IF EXISTS (SELECT 1 FROM "CierresAutomaticosTurno" c
                    WHERE c."TurnoId" = turno
                    AND c."TransaccionCierre" = pg_current_xact_id_if_assigned()) THEN
                    origen := 'Automatico';
                END IF;

                INSERT INTO "TurnoAsistenciaHistorial"
                    ("TurnoId", "PacienteId", "AsistenciaAnterior", "AsistenciaNueva", "Origen")
                VALUES (turno, paciente, anterior, nueva, origen);
                RETURN NULL;
            END;
            $$;

            CREATE TRIGGER senderos_historial_asistencia
            AFTER INSERT OR UPDATE OF "Asistencia" OR DELETE ON "TurnoPaciente"
            FOR EACH ROW EXECUTE FUNCTION senderos_historial_asistencia();
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TRIGGER senderos_historial_asistencia ON "TurnoPaciente";
            DROP FUNCTION senderos_historial_asistencia();
            DROP TABLE "TurnoAsistenciaHistorial";
            """);
    }
}
