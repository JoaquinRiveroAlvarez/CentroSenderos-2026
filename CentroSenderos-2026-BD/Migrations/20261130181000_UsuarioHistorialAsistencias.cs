using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CentroSenderos_2026_BD.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261130181000_UsuarioHistorialAsistencias")]
public sealed class UsuarioHistorialAsistencias : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE "TurnoAsistenciaHistorial" ADD COLUMN "UsuarioId" text;
            CREATE OR REPLACE FUNCTION senderos_historial_asistencia() RETURNS trigger LANGUAGE plpgsql AS $$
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
                    ("TurnoId", "PacienteId", "AsistenciaAnterior", "AsistenciaNueva", "Origen", "UsuarioId")
                VALUES (turno, paciente, anterior, nueva, origen,
                    CASE WHEN origen = 'Automatico' THEN NULL
                    ELSE nullif(current_setting('senderos.usuario_id', true), '') END);
                RETURN NULL;
            END;
            $$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE OR REPLACE FUNCTION senderos_historial_asistencia() RETURNS trigger LANGUAGE plpgsql AS $$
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
            ALTER TABLE "TurnoAsistenciaHistorial" DROP COLUMN "UsuarioId";
            """);
    }
}
