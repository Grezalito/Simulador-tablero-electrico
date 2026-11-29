#nullable enable
using System;
using System.Collections.Generic;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Instantánea de métricas operativas de una sesión del Módulo 1 usada para calcular las 4 dimensiones y el reporte JSON v1.0.
    /// </summary>
    public sealed class ContextoEvaluacion220V
    {
        public EscenarioMonofasico220V Escenario { get; set; }
        public MetadatosSesion Metadatos { get; set; } = null!;
        public DateTime InicioUtc { get; set; }
        public DateTime FinUtc { get; set; }
        public DictamenTecnico220V? DictamenEmitido { get; set; }
        public bool OcurrioAccidenteFatal { get; set; }
        public RegistroAccidente? Accidente { get; set; }
        public bool FallaReparada { get; set; }
        public bool CargaC1Activa { get; set; }
        public bool CargaC2Activa { get; set; }
        public bool CargaC3Activa { get; set; }
        public EstadoLlave220V EstadoPiaC2 { get; set; }
        public bool MidioFaseNeutro220V { get; set; }
        public bool MidioFaseTierra220V { get; set; }
        public bool MidioNeutroTierra0V { get; set; }
        public bool ProboBotonTestDiferencial { get; set; }
        public bool AplicoMetodoDescarte { get; set; }
        public int IntentosRearmeSinDescarte { get; set; }
        public bool DiagnosticoC1ConTester { get; set; }
        public bool VerificoCeroVoltsAntesDeReemplazar { get; set; }
        public int VecesIntervencionSinVerificarCeroVolts { get; set; }
        public int VecesCambiapiezas { get; set; }
        public int VecesFusibleQuemado { get; set; }
        public int TotalMedicionesValidas { get; set; }
        public int TotalAyudasSolicitadas { get; set; }
        public int TotalIntentosAyudaBloqueados { get; set; }
        public IReadOnlyList<RegistroInfraccion> Infracciones { get; set; } = new List<RegistroInfraccion>();
        public IReadOnlyList<EventoTelemetria> LineaDeTiempo { get; set; } = new List<EventoTelemetria>();
    }

    /// <summary>
    /// Evaluador de desempeño en 4 dimensiones (0..100) y constructor del contrato <see cref="ReporteTelemetriaSesion"/> v1.0
    /// para el Módulo 1 (<c>simuladorId: "tablero-monofasico-220v"</c>).
    /// </summary>
    public static class EvaluadorTelemetria220V
    {
        public const int PuntajeMinimoAprobacion = 70;
        public const double TiempoObjetivoSegundos = 150.0;

        public static DictamenTecnico220V ObtenerDictamenCorrecto(EscenarioMonofasico220V escenario)
        {
            switch (escenario)
            {
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return DictamenTecnico220V.TableroSanoYProteccionesVerificadas;
                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return DictamenTecnico220V.FugaATierraAisladaEnC2Tomas;
                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return DictamenTecnico220V.TermicaC1DanadaReemplazadaConCorteSeguro;
                default:
                    throw new ArgumentOutOfRangeException(nameof(escenario));
            }
        }

        public static ResultadoEvaluacion220V Evaluar(ContextoEvaluacion220V ctx)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (ctx.Metadatos == null) throw new ArgumentNullException(nameof(ctx.Metadatos));

            DictamenTecnico220V dictamenCorrecto = ObtenerDictamenCorrecto(ctx.Escenario);
            double duracionSegundos = Math.Max(0.0, (ctx.FinUtc - ctx.InicioUtc).TotalSeconds);
            bool dictamenAcierto = ctx.DictamenEmitido.HasValue && ctx.DictamenEmitido.Value == dictamenCorrecto;
            bool servicioCorrecto = EvaluarEstadoServicioFinal(ctx);

            List<string> hallazgos = new List<string>();
            double seguridad;
            double criterio;
            double instrumental;
            double eficiencia;
            int puntajeFinal;
            bool aprobado;
            EstadoSimulacion estadoFinal;
            string veredicto;

            if (ctx.OcurrioAccidenteFatal)
            {
                seguridad = 0.0;
                criterio = 0.0;
                instrumental = Math.Max(0.0, 100.0 - ctx.VecesFusibleQuemado * 40.0);
                eficiencia = 0.0;
                puntajeFinal = 0;
                aprobado = false;
                estadoFinal = EstadoSimulacion.FallidaPorAccidente;
                veredicto = "REPROBADO · ACCIDENTE ELÉCTRICO (Intervención con tensión activa)";
                hallazgos.Add("CRÍTICO: Se intentó reemplazar un módulo DIN con 220 V activos en su entrada.");
            }
            else
            {
                // 1. Seguridad Crítica (0..100)
                seguridad = 100.0;
                if (ctx.VecesIntervencionSinVerificarCeroVolts > 0)
                {
                    seguridad -= 45.0 * ctx.VecesIntervencionSinVerificarCeroVolts;
                    hallazgos.Add("Infracción grave: Intervención en módulo sin verificar previamente 0 V con el multímetro tras el corte.");
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica3_TermicaC1Danada && ctx.VerificoCeroVoltsAntesDeReemplazar)
                {
                    hallazgos.Add("Seguridad verificada: Corte de PIA General y comprobación de 0 V con multímetro antes de intervenir.");
                }

                if (ctx.VecesFusibleQuemado > 0)
                {
                    seguridad -= 35.0 * ctx.VecesFusibleQuemado;
                    hallazgos.Add("Alerta instrumental/seguridad: Se quemó el fusible del multímetro (" + ctx.VecesFusibleQuemado + "x) al medir continuidad con tensión viva.");
                }

                // 2. Criterio Diagnóstico (0..100)
                criterio = 100.0;
                if (!dictamenAcierto)
                {
                    criterio -= 50.0;
                    string emitido = ctx.DictamenEmitido.HasValue
                        ? CatalogoTextosMonofasico220V.ObtenerTextoDictamen(ctx.DictamenEmitido.Value)
                        : "Sin dictamen";
                    hallazgos.Add("Dictamen incorrecto: Emitiste \"" + emitido + "\" en lugar de \""
                        + CatalogoTextosMonofasico220V.ObtenerTextoDictamen(dictamenCorrecto) + "\".");
                }
                else
                {
                    hallazgos.Add("Diagnóstico correcto: \"" + CatalogoTextosMonofasico220V.ObtenerTextoDictamen(dictamenCorrecto) + "\".");
                }

                if (ctx.VecesCambiapiezas > 0)
                {
                    criterio -= 30.0 * ctx.VecesCambiapiezas;
                    hallazgos.Add("Criterio penalizado ('cambiapiezas'): Se reemplazó " + ctx.VecesCambiapiezas + " módulo(s) que estaban sanos.");
                }

                if (ctx.Escenario == EscenarioMonofasico220V.Practica1_InspeccionYProtecciones)
                {
                    if (!ctx.ProboBotonTestDiferencial)
                    {
                        criterio -= 25.0;
                        hallazgos.Add("Pendiente: No se comprobó el disparo real del botón Test (T) del diferencial.");
                    }
                    else
                    {
                        hallazgos.Add("Protección diferencial comprobada correctamente con el botón Test (T).");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica2_FugaTierraC2)
                {
                    if (ctx.IntentosRearmeSinDescarte > 0)
                    {
                        criterio -= Math.Min(45.0, 15.0 * ctx.IntentosRearmeSinDescarte);
                        hallazgos.Add("Método mejorable: Se intentó rearmar el diferencial " + ctx.IntentosRearmeSinDescarte + " vez/veces con todas las seccionales arriba.");
                    }

                    if (ctx.AplicoMetodoDescarte)
                    {
                        hallazgos.Add("Método de descarte ordenado aplicado: se bajaron seccionales antes de rearmar el diferencial.");
                    }
                    else
                    {
                        criterio -= 15.0;
                        hallazgos.Add("No se completó el protocolo de descarte bajando las llaves seccionales antes de rearmar.");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica3_TermicaC1Danada)
                {
                    if (!ctx.DiagnosticoC1ConTester)
                    {
                        criterio -= 20.0;
                        hallazgos.Add("No se registró seguimiento de tensión entrada/salida en C1 antes de intervenir.");
                    }
                    else
                    {
                        hallazgos.Add("Falla oculta en C1 confirmada con multímetro (220 V en entrada / 0 V en salida).");
                    }

                    if (!ctx.FallaReparada)
                    {
                        criterio -= 35.0;
                        hallazgos.Add("La térmica C1 dañada no fue reemplazada antes de cerrar la orden.");
                    }
                }

                if (!servicioCorrecto)
                {
                    criterio -= 25.0;
                    hallazgos.Add("Estado final del tablero incompleto: no todos los circuitos sanos quedaron con servicio o la falla no quedó aislada.");
                }
                else
                {
                    hallazgos.Add("Entrega operativa correcta: circuitos sanos con servicio activo 220 V.");
                }

                // 3. Dominio Instrumental (0..100)
                instrumental = 100.0;
                if (ctx.VecesFusibleQuemado > 0)
                {
                    instrumental -= 40.0 * ctx.VecesFusibleQuemado;
                }

                if (ctx.Escenario == EscenarioMonofasico220V.Practica1_InspeccionYProtecciones)
                {
                    if (!ctx.MidioFaseNeutro220V)
                    {
                        instrumental -= 20.0;
                        hallazgos.Add("Faltó medir tensión Fase-Neutro (L-N = 220 V~).");
                    }
                    if (!ctx.MidioFaseTierra220V)
                    {
                        instrumental -= 20.0;
                        hallazgos.Add("Faltó medir tensión Fase-Tierra (L-PE = 220 V~).");
                    }
                    if (!ctx.MidioNeutroTierra0V)
                    {
                        instrumental -= 20.0;
                        hallazgos.Add("Faltó medir tensión Neutro-Tierra (N-PE = 0 V~).");
                    }
                    if (ctx.MidioFaseNeutro220V && ctx.MidioFaseTierra220V && ctx.MidioNeutroTierra0V)
                    {
                        hallazgos.Add("Mediciones normativas completas con multímetro: L-N (220 V~), L-PE (220 V~) y N-PE (0 V~).");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica3_TermicaC1Danada)
                {
                    if (!ctx.DiagnosticoC1ConTester) instrumental -= 30.0;
                    if (!ctx.VerificoCeroVoltsAntesDeReemplazar) instrumental -= 25.0;
                }

                // 4. Eficiencia Operativa (0..100)
                if (duracionSegundos <= TiempoObjetivoSegundos)
                {
                    eficiencia = 100.0;
                }
                else
                {
                    double exceso = duracionSegundos - TiempoObjetivoSegundos;
                    eficiencia = Math.Max(40.0, 100.0 - (exceso / 10.0) * 4.0);
                }

                if (!servicioCorrecto)
                {
                    eficiencia -= 30.0;
                }

                seguridad = Limitar(seguridad);
                criterio = Limitar(criterio);
                instrumental = Limitar(instrumental);
                eficiencia = Limitar(eficiencia);

                puntajeFinal = (int)Math.Round(
                    0.35 * seguridad + 0.30 * criterio + 0.20 * instrumental + 0.15 * eficiencia,
                    MidpointRounding.AwayFromZero);

                aprobado = dictamenAcierto
                    && servicioCorrecto
                    && seguridad >= 60.0
                    && puntajeFinal >= PuntajeMinimoAprobacion;

                estadoFinal = aprobado
                    ? EstadoSimulacion.CompletadaConExito
                    : EstadoSimulacion.EnProgreso;

                veredicto = aprobado
                    ? "APROBADO · " + CatalogoTextosMonofasico220V.ObtenerTextoDictamen(dictamenCorrecto)
                    : "NO APROBADO · Revisá los hallazgos técnicos y de seguridad";
            }

            DimensionesDesempeno220V dim220 = new DimensionesDesempeno220V(
                Math.Round(seguridad, 1),
                Math.Round(criterio, 1),
                Math.Round(instrumental, 1),
                Math.Round(eficiencia, 1));

            // Asegurar metadatos contractuales v1.0 con simuladorId específico del Módulo 1
            MetadatosSesion metadatosContrato = new MetadatosSesion(
                sesionId: ctx.Metadatos.SesionId,
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                schemaVersion: MetadatosSesion.SchemaVersionPorDefecto,
                nombreOperario: ctx.Metadatos.NombreOperario,
                identificadorOperario: ctx.Metadatos.IdentificadorOperario,
                institucionOEmpresa: ctx.Metadatos.InstitucionOEmpresa,
                cohorteOCurso: ctx.Metadatos.CohorteOCurso,
                modo: ctx.Metadatos.Modo,
                escenario: CatalogoTextosMonofasico220V.ObtenerNombreEscenario(ctx.Escenario),
                plataforma: ctx.Metadatos.Plataforma,
                versionSimulador: ctx.Metadatos.VersionSimulador);

            ResultadoEvaluacion evaluacionContrato = new ResultadoEvaluacion(
                estadoFinal: estadoFinal,
                puntajeInicial: 100,
                puntajeFinal: puntajeFinal,
                puntajeMinimoAprobacion: PuntajeMinimoAprobacion,
                pasosCompletados: ConstruirHitosContrato(ctx),
                fasesVerificadas: new List<FaseElectrica>(),
                infracciones: ctx.Infracciones,
                accidente: ctx.Accidente,
                veredictoFinal: veredicto);

            ReporteTelemetriaSesion reporteContrato = new ReporteTelemetriaSesion(
                metadatos: metadatosContrato,
                inicioUtc: ctx.InicioUtc,
                finUtc: ctx.FinUtc,
                duracionTotalSegundos: Math.Round(duracionSegundos, 3),
                totalAyudasSolicitadas: ctx.TotalAyudasSolicitadas,
                totalIntentosAyudaBloqueados: ctx.TotalIntentosAyudaBloqueados,
                dimensiones: dim220.ToDimensionesContrato(),
                evaluacion: evaluacionContrato,
                metricasPorRegla: new List<MetricaRegla>(),
                lineaDeTiempo: ctx.LineaDeTiempo);

            return new ResultadoEvaluacion220V(
                escenario: ctx.Escenario,
                dictamenEmitido: ctx.DictamenEmitido,
                dictamenCorrecto: dictamenCorrecto,
                esAprobado: aprobado,
                ocurrioAccidenteFatal: ctx.OcurrioAccidenteFatal,
                puntajeFinal: puntajeFinal,
                dimensiones220V: dim220,
                hallazgosTecnicos: hallazgos,
                reporteTelemetria: reporteContrato);
        }

        private static bool EvaluarEstadoServicioFinal(ContextoEvaluacion220V ctx)
        {
            switch (ctx.Escenario)
            {
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return ctx.CargaC1Activa && ctx.CargaC2Activa && ctx.CargaC3Activa;

                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return ctx.EstadoPiaC2 == EstadoLlave220V.Abajo
                        && ctx.CargaC1Activa
                        && !ctx.CargaC2Activa
                        && ctx.CargaC3Activa;

                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return ctx.FallaReparada
                        && ctx.CargaC1Activa
                        && ctx.CargaC2Activa
                        && ctx.CargaC3Activa;

                default:
                    return false;
            }
        }

        private static List<ReglaDeOro> ConstruirHitosContrato(ContextoEvaluacion220V ctx)
        {
            List<ReglaDeOro> hitos = new List<ReglaDeOro>();
            if (ctx.VerificoCeroVoltsAntesDeReemplazar || ctx.MidioFaseNeutro220V)
            {
                hitos.Add(ReglaDeOro.VerificarAusenciaTension);
            }
            if (ctx.FallaReparada || ctx.AplicoMetodoDescarte || ctx.ProboBotonTestDiferencial)
            {
                hitos.Add(ReglaDeOro.CortarFuentesTension);
            }
            return hitos;
        }

        private static double Limitar(double valor)
        {
            if (valor < 0.0) return 0.0;
            if (valor > 100.0) return 100.0;
            return valor;
        }
    }
}
