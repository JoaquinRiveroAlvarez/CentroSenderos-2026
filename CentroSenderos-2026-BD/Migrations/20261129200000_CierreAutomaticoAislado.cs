using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CentroSenderos_2026_BD.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261129200000_CierreAutomaticoAislado")]
public sealed class CierreAutomaticoAislado : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE "CierresAutomaticosTurno" (
                "TurnoId" integer PRIMARY KEY REFERENCES "Turnos"("Id") ON DELETE CASCADE,
                "IntervencionManual" boolean NOT NULL DEFAULT false,
                "EstadoManual" boolean NOT NULL DEFAULT false,
                "CerradoUtc" timestamptz,
                "PacientesAutomaticos" integer[] NOT NULL DEFAULT ARRAY[]::integer[]
            );

            CREATE FUNCTION senderos_registrar_estado_turno() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF current_setting('senderos.cierre_automatico', true) IS DISTINCT FROM 'on' THEN
                    INSERT INTO "CierresAutomaticosTurno" ("TurnoId", "IntervencionManual", "EstadoManual")
                    VALUES (NEW."Id", true, true)
                    ON CONFLICT ("TurnoId") DO UPDATE SET "IntervencionManual" = true, "EstadoManual" = true;
                END IF;
                RETURN NEW;
            END;
            $$;

            CREATE FUNCTION senderos_registrar_asistencia_turno() RETURNS trigger LANGUAGE plpgsql AS $$
            DECLARE
                turno integer;
                paciente integer;
            BEGIN
                IF current_setting('senderos.cierre_automatico', true) = 'on' THEN
                    RETURN NULL;
                END IF;

                IF TG_OP = 'DELETE' THEN
                    IF OLD."Asistencia" IS NULL THEN RETURN NULL; END IF;
                    turno := OLD."TurnoId";
                    paciente := OLD."PacienteId";
                ELSIF TG_OP = 'INSERT' THEN
                    IF NEW."Asistencia" IS NULL THEN RETURN NULL; END IF;
                    turno := NEW."TurnoId";
                    paciente := NEW."PacienteId";
                ELSE
                    IF OLD."Asistencia" IS NOT DISTINCT FROM NEW."Asistencia" THEN RETURN NULL; END IF;
                    turno := NEW."TurnoId";
                    paciente := NEW."PacienteId";
                END IF;

                INSERT INTO "CierresAutomaticosTurno" ("TurnoId", "IntervencionManual")
                SELECT "Id", true FROM "Turnos" WHERE "Id" = turno
                ON CONFLICT ("TurnoId") DO UPDATE SET "IntervencionManual" = true,
                    "PacientesAutomaticos" = array_remove("CierresAutomaticosTurno"."PacientesAutomaticos", paciente);
                RETURN NULL;
            END;
            $$;

            CREATE TRIGGER senderos_registrar_estado_turno
            AFTER UPDATE OF "EstadoTurno" ON "Turnos" FOR EACH ROW
            WHEN (OLD."EstadoTurno" IS DISTINCT FROM NEW."EstadoTurno")
            EXECUTE FUNCTION senderos_registrar_estado_turno();

            CREATE TRIGGER senderos_registrar_asistencia_turno
            AFTER INSERT OR UPDATE OF "Asistencia" OR DELETE ON "TurnoPaciente" FOR EACH ROW
            EXECUTE FUNCTION senderos_registrar_asistencia_turno();

            CREATE FUNCTION senderos_cerrar_turnos(desde timestamptz, limite timestamptz) RETURNS integer
            LANGUAGE plpgsql SET senderos.cierre_automatico = 'on' AS $$
            DECLARE
                turno integer;
                pacientes integer[];
                cerrados integer := 0;
            BEGIN
                FOR turno IN
                    SELECT t."Id" FROM "Turnos" t
                    WHERE t."EstadoRegistro" = 1 AND t."EstadoTurno" = 2
                        AND t."FechaInicio" >= desde AND t."FechaFin" <= limite
                        AND NOT EXISTS (SELECT 1 FROM "CierresAutomaticosTurno" c
                            WHERE c."TurnoId" = t."Id" AND (c."IntervencionManual" OR c."CerradoUtc" IS NOT NULL))
                        AND NOT EXISTS (SELECT 1 FROM "TurnoPaciente" p
                            WHERE p."TurnoId" = t."Id" AND p."EstadoRegistro" = 1 AND p."Asistencia" IS NOT NULL)
                    ORDER BY t."FechaFin", t."Id"
                    LIMIT 100
                    FOR UPDATE OF t SKIP LOCKED
                LOOP
                    BEGIN
                        PERFORM 1 FROM "TurnoPaciente" p WHERE p."TurnoId" = turno FOR UPDATE NOWAIT;
                    EXCEPTION WHEN lock_not_available THEN
                        CONTINUE;
                    END;

                    IF EXISTS (SELECT 1 FROM "CierresAutomaticosTurno" c WHERE c."TurnoId" = turno AND c."IntervencionManual")
                        OR EXISTS (SELECT 1 FROM "TurnoPaciente" p WHERE p."TurnoId" = turno
                            AND p."EstadoRegistro" = 1 AND p."Asistencia" IS NOT NULL) THEN
                        CONTINUE;
                    END IF;

                    UPDATE "Turnos" SET "EstadoTurno" = 3 WHERE "Id" = turno;
                    WITH actualizados AS (
                        UPDATE "TurnoPaciente" SET "Asistencia" = 1
                        WHERE "TurnoId" = turno AND "EstadoRegistro" = 1
                        RETURNING "PacienteId"
                    )
                    SELECT coalesce(array_agg("PacienteId"), ARRAY[]::integer[]) INTO pacientes FROM actualizados;

                    INSERT INTO "CierresAutomaticosTurno" ("TurnoId", "CerradoUtc", "PacientesAutomaticos")
                    VALUES (turno, clock_timestamp(), pacientes);
                    cerrados := cerrados + 1;
                END LOOP;
                RETURN cerrados;
            END;
            $$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP FUNCTION senderos_cerrar_turnos(timestamptz, timestamptz);
            DROP TRIGGER senderos_registrar_asistencia_turno ON "TurnoPaciente";
            DROP TRIGGER senderos_registrar_estado_turno ON "Turnos";
            DROP FUNCTION senderos_registrar_asistencia_turno();
            DROP FUNCTION senderos_registrar_estado_turno();
            DROP TABLE "CierresAutomaticosTurno";
            """);
    }
}
