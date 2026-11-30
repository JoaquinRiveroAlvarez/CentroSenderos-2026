using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CentroSenderos_2026_BD.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261130182000_ProtegerCierreAutomaticoTurnosLiquidados")]
public sealed class ProtegerCierreAutomaticoTurnosLiquidados : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE FUNCTION senderos_turno_tiene_liquidacion_activa(turno_id integer) RETURNS boolean
            LANGUAGE sql STABLE AS $$
                SELECT EXISTS (
                    SELECT 1 FROM "DetalleLiquidacionTurnos" dt
                    JOIN "DetalleLiquidaciones" d ON d."Id" = dt."DetalleLiquidacionId"
                    JOIN "Liquidaciones" l ON l."Id" = d."LiquidacionId"
                    WHERE dt."TurnoId" = turno_id AND dt."EstadoRegistro" = 1
                        AND d."EstadoRegistro" = 1 AND l."EstadoRegistro" = 1
                ) OR EXISTS (
                    SELECT 1 FROM "Turnos" t
                    JOIN "Liquidaciones" l ON l."Id" = t."LiquidacionId"
                    WHERE t."Id" = turno_id AND l."EstadoRegistro" = 1
                ) OR EXISTS (
                    SELECT 1 FROM "Turnos" t
                    JOIN "DetalleLiquidaciones" d ON d."Id" = t."DetalleLiquidacionId"
                    JOIN "Liquidaciones" l ON l."Id" = d."LiquidacionId"
                    WHERE t."Id" = turno_id AND d."EstadoRegistro" = 1 AND l."EstadoRegistro" = 1
                );
            $$;
            CREATE OR REPLACE FUNCTION senderos_cerrar_turnos(desde timestamptz, limite timestamptz) RETURNS integer
            LANGUAGE plpgsql AS $$
            DECLARE
                turno integer;
                pacientes integer[];
                cerrados integer := 0;
            BEGIN
                FOR turno IN
                    SELECT t."Id" FROM "Turnos" t
                    WHERE t."EstadoRegistro" = 1 AND t."EstadoTurno" = 2
                        AND t."FechaInicio" >= desde AND t."FechaFin" <= limite
                        AND NOT senderos_turno_tiene_liquidacion_activa(t."Id")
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

                    IF senderos_turno_tiene_liquidacion_activa(turno)
                        OR EXISTS (SELECT 1 FROM "CierresAutomaticosTurno" c WHERE c."TurnoId" = turno AND c."IntervencionManual")
                        OR EXISTS (SELECT 1 FROM "TurnoPaciente" p WHERE p."TurnoId" = turno
                            AND p."EstadoRegistro" = 1 AND p."Asistencia" IS NOT NULL) THEN
                        CONTINUE;
                    END IF;

                    INSERT INTO "CierresAutomaticosTurno" ("TurnoId", "CerradoUtc", "TransaccionCierre")
                    VALUES (turno, clock_timestamp(), pg_current_xact_id());

                    UPDATE "Turnos" SET "EstadoTurno" = 3 WHERE "Id" = turno;
                    WITH actualizados AS (
                        UPDATE "TurnoPaciente" SET "Asistencia" = 1
                        WHERE "TurnoId" = turno AND "EstadoRegistro" = 1
                        RETURNING "PacienteId"
                    )
                    SELECT coalesce(array_agg("PacienteId"), ARRAY[]::integer[]) INTO pacientes FROM actualizados;

                    UPDATE "CierresAutomaticosTurno"
                    SET "PacientesAutomaticos" = pacientes, "TransaccionCierre" = NULL
                    WHERE "TurnoId" = turno;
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
            CREATE OR REPLACE FUNCTION senderos_cerrar_turnos(desde timestamptz, limite timestamptz) RETURNS integer
            LANGUAGE plpgsql AS $$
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

                    INSERT INTO "CierresAutomaticosTurno" ("TurnoId", "CerradoUtc", "TransaccionCierre")
                    VALUES (turno, clock_timestamp(), pg_current_xact_id());

                    UPDATE "Turnos" SET "EstadoTurno" = 3 WHERE "Id" = turno;
                    WITH actualizados AS (
                        UPDATE "TurnoPaciente" SET "Asistencia" = 1
                        WHERE "TurnoId" = turno AND "EstadoRegistro" = 1
                        RETURNING "PacienteId"
                    )
                    SELECT coalesce(array_agg("PacienteId"), ARRAY[]::integer[]) INTO pacientes FROM actualizados;

                    UPDATE "CierresAutomaticosTurno"
                    SET "PacientesAutomaticos" = pacientes, "TransaccionCierre" = NULL
                    WHERE "TurnoId" = turno;
                    cerrados := cerrados + 1;
                END LOOP;
                RETURN cerrados;
            END;
            $$;
            DROP FUNCTION senderos_turno_tiene_liquidacion_activa(integer);
            """);
    }
}
