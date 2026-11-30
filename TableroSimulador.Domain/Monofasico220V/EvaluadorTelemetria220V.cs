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
        public EstadoLlave220V EstadoPiaC3 { get; set; }
        public bool BajoGeneralEnNivel0 { get; set; }
        public bool SubioGeneralTrasCorteEnNivel0 { get; set; }
        public bool ProboSelectividadC1EnNivel0 { get; set; }
        public bool VerificoCeroVoltsLadoCargaConGeneralBaja { get; set; }
        public bool MidioContinuidadConTableroEnCeroVolts { get; set; }
        public bool MidioFaseNeutro220V { get; set; }
        public bool MidioFaseTierra220V { get; set; }
        public bool MidioNeutroTierra0V { get; set; }
        public bool ProboBotonTestDiferencial { get; set; }
        public bool AplicoMetodoDescarte { get; set; }
        public int IntentosRearmeSinDescarte { get; set; }
        public bool ComproboTensionNormalEnC1C2OC3Entrada { get; set; }
        public bool VerificoComportamientoCortocircuitoC3 { get; set; }
        public bool MidioC2SalidaLContraPAT220V { get; set; }
        public bool MidioC2SalidaLContraSalidaN0V { get; set; }
        public bool MidioC2ConNeutroEntrada220V { get; set; }
        public bool DiagnosticoC1ConTester { get; set; }
        public bool VerificoCeroVoltsAntesDeReemplazar { get; set; }
        public int VecesIntervencionSinVerificarCeroVolts { get; set; }
        public int VecesCambiapiezas { get; set; }
        public int VecesFusibleQuemado { get; set; }
        public int TotalMedicionesValidas { get; set; }
        public int TotalAyudasSolicitadas { get; set; }
        public int TotalIntentosAyudaBloqueados { get; set; }
        public DictamenTecnico220V? DictamenEsperadoOverride { get; set; }
        public string? NombreEscenarioPersonalizado { get; set; }
        public bool ArmadoDinValidado { get; set; } = true;
        public int IntentosArmadoDinInvalidos { get; set; }
        public bool ModoObraCompleta1BActivo { get; set; }
        public bool CableadoObraValidado { get; set; } = true;
        public int IntentosCableadoInvalidos { get; set; }
        public int CortocircuitosPorCableado { get; set; }
        public bool MidioSobrecargaC2ConPinza { get; set; }
        public bool ObservoDisparoTermicoC2 { get; set; }
        public bool RedujoCargaC2ZonaSegura { get; set; }
        public bool VerificoC2EstableConPinza { get; set; }
        public bool SobrecargaActivaC2 { get; set; }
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
                case EscenarioMonofasico220V.Nivel0_ExploracionYFlujo:
                case EscenarioMonofasico220V.Nivel1_EscuelaMultimetro:
                case EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN:
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return DictamenTecnico220V.TableroSanoYProteccionesVerificadas;
                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return DictamenTecnico220V.FugaATierraAisladaEnC2Tomas;
                case EscenarioMonofasico220V.Practica4_CortocircuitoC3:
                    return DictamenTecnico220V.CortocircuitoAisladoEnC3Taller;
                case EscenarioMonofasico220V.Practica5_NeutroCortadoC2:
                    return DictamenTecnico220V.NeutroCortadoEnSalidaC2Tomas;
                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return DictamenTecnico220V.TermicaC1DanadaReemplazadaConCorteSeguro;
                case EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica:
                    return DictamenTecnico220V.SobrecargaTermicaEnC2ExcesoConsumo;
                default:
                    throw new ArgumentOutOfRangeException(nameof(escenario));
            }
        }

        public static ResultadoEvaluacion220V Evaluar(ContextoEvaluacion220V ctx)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (ctx.Metadatos == null) throw new ArgumentNullException(nameof(ctx.Metadatos));

            DictamenTecnico220V dictamenCorrecto = ctx.DictamenEsperadoOverride ?? ObtenerDictamenCorrecto(ctx.Escenario);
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
                hallazgos.Add("✕ CRÍTICO: Intentaste reemplazar un módulo DIN con 220 V activos en su entrada (lado línea).");
            }
            else
            {
                // 1. Seguridad Crítica (0..100)
                seguridad = 100.0;
                if (ctx.VecesIntervencionSinVerificarCeroVolts > 0)
                {
                    seguridad -= 45.0 * ctx.VecesIntervencionSinVerificarCeroVolts;
                    hallazgos.Add("✕ Infracción grave: Reemplazaste un módulo sin verificar 0 V con el multímetro tras bajar la ITM General C25.");
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica3_TermicaC1Danada && ctx.VerificoCeroVoltsAntesDeReemplazar)
                {
                    hallazgos.Add("✓ Bajaste la ITM General C25 y verificaste 0 V con el tester antes de cambiar Térmica C1.");
                }

                if (ctx.VecesFusibleQuemado > 0)
                {
                    seguridad -= 35.0 * ctx.VecesFusibleQuemado;
                    hallazgos.Add("✕ Quemaste " + ctx.VecesFusibleQuemado + " fusible(s) del multímetro midiendo continuidad (Ω) con 220 V vivos.");
                }

                // 2. Criterio Diagnóstico (0..100)
                criterio = 100.0;
                if (!dictamenAcierto)
                {
                    criterio -= 50.0;
                    string emitido = ctx.DictamenEmitido.HasValue
                        ? CatalogoTextosMonofasico220V.ObtenerTextoDictamen(ctx.DictamenEmitido.Value)
                        : "Sin dictamen";
                    hallazgos.Add("✕ Dictamen incorrecto: Emitiste \"" + emitido + "\" en lugar de \""
                        + CatalogoTextosMonofasico220V.ObtenerTextoDictamen(dictamenCorrecto) + "\".");
                }
                else
                {
                    hallazgos.Add("✓ Diagnóstico acertado: \"" + CatalogoTextosMonofasico220V.ObtenerTextoDictamen(dictamenCorrecto) + "\".");
                }

                if (ctx.VecesCambiapiezas > 0)
                {
                    criterio -= 30.0 * ctx.VecesCambiapiezas;
                    hallazgos.Add("✕ Penalización 'cambiapiezas': Reemplazaste " + ctx.VecesCambiapiezas + " módulo(s) que estaban sanos.");
                }

                if (ctx.Escenario == EscenarioMonofasico220V.Nivel0_ExploracionYFlujo)
                {
                    if (!ctx.BajoGeneralEnNivel0 || !ctx.SubioGeneralTrasCorteEnNivel0)
                    {
                        criterio -= 20.0;
                        hallazgos.Add("✕ Pendiente: Faltó probar el corte y retorno de tensión desde ITM General C25.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Comprobaste el corte general (0 V) y retorno de 220 V desde la ITM General C25.");
                    }

                    if (!ctx.ProboSelectividadC1EnNivel0)
                    {
                        criterio -= 15.0;
                        hallazgos.Add("✕ Pendiente: Faltó probar selectividad bajando únicamente Térmica C1.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Comprobaste la selectividad de circuitos terminales cortando solo Térmica C1.");
                    }

                    if (!ctx.ProboBotonTestDiferencial)
                    {
                        criterio -= 20.0;
                        hallazgos.Add("✕ Pendiente: Faltó presionar el botón azul Test (T) del Disyuntor Diferencial.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Probaste el botón Test (T) del Disyuntor Diferencial y restableciste el servicio.");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Nivel1_EscuelaMultimetro)
                {
                    if (!ctx.VerificoCeroVoltsLadoCargaConGeneralBaja)
                    {
                        criterio -= 20.0;
                        hallazgos.Add("✕ Faltó bajar ITM General C25 y comprobar 0 V~ en el lado carga.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Comprobaste ausencia de tensión (0 V~) en el lado carga con ITM General C25 baja.");
                    }

                    if (!ctx.MidioContinuidadConTableroEnCeroVolts)
                    {
                        criterio -= 20.0;
                        hallazgos.Add("✕ Faltó medir Ω Continuidad entre entrada y salida de una llave con tablero en 0 V.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Mediste Ω Continuidad sobre una llave desenergizada (0 V) sin dañar el fusible.");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN)
                {
                    if (!ctx.ArmadoDinValidado)
                    {
                        criterio -= 40.0;
                        seguridad -= 25.0;
                        hallazgos.Add("✕ No validaste el armado normativo del riel DIN (AEA 90364) antes de cerrar.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Armado normativo AEA 90364 sobre riel DIN aprobado correctamente.");
                    }

                    if (ctx.IntentosArmadoDinInvalidos > 0)
                    {
                        criterio -= Math.Min(25.0, 8.0 * ctx.IntentosArmadoDinInvalidos);
                        hallazgos.Add("✕ Registraste " + ctx.IntentosArmadoDinInvalidos + " intento(s) de armado fuera de norma AEA 90364 antes de corregir.");
                    }

                    if (ctx.ModoObraCompleta1BActivo)
                    {
                        if (!ctx.CableadoObraValidado)
                        {
                            criterio -= 35.0;
                            seguridad -= 25.0;
                            hallazgos.Add("✕ No aprobaste el cableado normativo AEA 90364 / IRAM 2183 en Etapa 2 antes de cerrar.");
                        }
                        else
                        {
                            hallazgos.Add("✓ Cableado interactivo AEA 90364 / IRAM 2183 aprobado sin cortocircuitos ni bypass diferencial.");
                        }

                        if (ctx.CortocircuitosPorCableado > 0)
                        {
                            seguridad -= Math.Min(30.0, 15.0 * ctx.CortocircuitosPorCableado);
                            hallazgos.Add("✕ Registraste " + ctx.CortocircuitosPorCableado + " cortocircuito(s) físico(s) por cableado antes de corregir.");
                        }
                        else if (ctx.IntentosCableadoInvalidos > 0)
                        {
                            criterio -= Math.Min(20.0, 6.0 * ctx.IntentosCableadoInvalidos);
                            hallazgos.Add("✕ Registraste " + ctx.IntentosCableadoInvalidos + " observación(es) normativa(s) de cableado antes de aprobar.");
                        }
                    }

                    if (!ctx.ProboBotonTestDiferencial)
                    {
                        criterio -= 25.0;
                        hallazgos.Add("✕ Pendiente: Faltó probar el disparo real del botón Test (T) del Disyuntor Diferencial tras energizar.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Comprobaste el disparo real del Disyuntor Diferencial usando el botón Test (T).");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica1_InspeccionYProtecciones)
                {
                    if (!ctx.ProboBotonTestDiferencial)
                    {
                        criterio -= 25.0;
                        hallazgos.Add("✕ Pendiente: Faltó probar el disparo real del botón Test (T) del Disyuntor Diferencial.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Comprobaste el disparo real del Disyuntor Diferencial usando el botón Test (T).");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica2_FugaTierraC2)
                {
                    if (ctx.IntentosRearmeSinDescarte > 0)
                    {
                        criterio -= Math.Min(45.0, 15.0 * ctx.IntentosRearmeSinDescarte);
                        hallazgos.Add("✕ Intentaste restablecer el Disyuntor " + ctx.IntentosRearmeSinDescarte + " vez/veces con las 3 térmicas terminales arriba.");
                    }

                    if (ctx.AplicoMetodoDescarte)
                    {
                        hallazgos.Add("✓ Aplicaste el método de descarte bajando las térmicas terminales antes de restablecer el Disyuntor.");
                    }
                    else
                    {
                        criterio -= 15.0;
                        hallazgos.Add("✕ No aplicaste el método de descarte ordenado antes de restablecer el Disyuntor.");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica4_CortocircuitoC3)
                {
                    if (!ctx.ComproboTensionNormalEnC1C2OC3Entrada)
                    {
                        criterio -= 15.0;
                        hallazgos.Add("✕ No verificaste con el tester la tensión de 220 V~ en C1/C2 o en la entrada de Térmica C3.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Confirmaste 220 V~ estables en la distribución y en C1 + C2 con el Disyuntor arriba.");
                    }

                    if (!ctx.VerificoComportamientoCortocircuitoC3)
                    {
                        criterio -= 15.0;
                        hallazgos.Add("✕ No verificaste la falla de cortocircuito en Térmica C3 antes de emitir dictamen.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Comprobaste el disparo magnético selectivo en Térmica C3 (cortocircuito sin caída del Disyuntor).");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica5_NeutroCortadoC2)
                {
                    if (!ctx.MidioC2SalidaLContraPAT220V)
                    {
                        criterio -= 20.0;
                        hallazgos.Add("✕ Faltó medir C2.SalidaL contra Bornera PAT / PE para descubrir que hay 220 V~ vivos.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Detectaste fase viva (220 V~) midiendo C2.SalidaL contra Bornera PAT / PE.");
                    }

                    if (!ctx.MidioC2SalidaLContraSalidaN0V)
                    {
                        criterio -= 20.0;
                        hallazgos.Add("✕ Faltó comprobar 0 V~ entre C2.SalidaL y C2.SalidaN (neutro flotante/abierto).");
                    }
                    else
                    {
                        hallazgos.Add("✓ Detectaste 0 V~ entre Salida L y Salida N de C2 confirmando neutro abierto.");
                    }

                    if (!ctx.MidioC2ConNeutroEntrada220V)
                    {
                        criterio -= 15.0;
                        hallazgos.Add("✕ Faltó confirmar 220 V~ contra C2.EntradaN para acotar la falla a la salida de C2.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Confirmaste neutro sano en entrada de C2 (220 V~), acotando el corte al borne de salida.");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica3_TermicaC1Danada)
                {
                    if (!ctx.DiagnosticoC1ConTester)
                    {
                        criterio -= 20.0;
                        hallazgos.Add("✕ No registraste el seguimiento de tensión entrada/salida en Térmica C1 antes de intervenir.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Confirmaste la falla oculta en Térmica C1 con el tester (220 V en entrada / 0 V en salida).");
                    }

                    if (!ctx.FallaReparada)
                    {
                        criterio -= 35.0;
                        hallazgos.Add("✕ La Térmica C1 dañada no fue reemplazada antes de cerrar la orden.");
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica)
                {
                    if (!ctx.MidioSobrecargaC2ConPinza)
                    {
                        criterio -= 20.0;
                        hallazgos.Add("✕ Faltó medir la sobrecarga (> 16 A) en C2 Tomas usando la Pinza Amperométrica (A~).");
                    }
                    else
                    {
                        hallazgos.Add("✓ Mediste con Pinza Amperométrica la sobrecarga real (> 16 A) en C2 Tomas.");
                    }

                    if (!ctx.ObservoDisparoTermicoC2)
                    {
                        criterio -= 15.0;
                        hallazgos.Add("✕ Faltó comprobar el disparo térmico progresivo de Térmica C2 manteniendo el Disyuntor arriba.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Comprobaste el disparo térmico progresivo selectivo de Térmica C2 sin caída del Disyuntor.");
                    }

                    if (!ctx.RedujoCargaC2ZonaSegura)
                    {
                        criterio -= 25.0;
                        hallazgos.Add("✕ No redujiste la demanda de artefactos en C2 Tomas por debajo de 16 A.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Redujiste la carga conectada en C2 Tomas dentro de la zona segura (<= 16 A).");
                    }

                    if (!ctx.VerificoC2EstableConPinza)
                    {
                        criterio -= 15.0;
                        hallazgos.Add("✕ Faltó confirmar con la Pinza Amperométrica que C2 quedó estable en <= 16 A tras restablecer.");
                    }
                    else
                    {
                        hallazgos.Add("✓ Confirmaste con Pinza Amperométrica corriente estable <= 16 A con los 3 circuitos en servicio.");
                    }
                }

                if (!servicioCorrecto)
                {
                    criterio -= 25.0;
                    hallazgos.Add("✕ Entrega incompleta: no todos los circuitos sanos quedaron con 220 V o la falla no quedó aislada.");
                }
                else
                {
                    hallazgos.Add("✓ Entrega operativa correcta: los circuitos sanos quedaron con servicio activo de 220 V.");
                }

                // 3. Dominio Instrumental (0..100)
                instrumental = 100.0;
                if (ctx.VecesFusibleQuemado > 0)
                {
                    instrumental -= 40.0 * ctx.VecesFusibleQuemado;
                }

                if (ctx.Escenario == EscenarioMonofasico220V.Practica1_InspeccionYProtecciones
                    || ctx.Escenario == EscenarioMonofasico220V.Nivel1_EscuelaMultimetro)
                {
                    if (!ctx.MidioFaseNeutro220V)
                    {
                        instrumental -= 20.0;
                        hallazgos.Add("✕ Faltó medir tensión Fase–Neutro (L–N = 220 V~).");
                    }
                    if (!ctx.MidioFaseTierra220V)
                    {
                        instrumental -= 20.0;
                        hallazgos.Add("✕ Faltó medir tensión Fase–PAT (L–PAT = 220 V~).");
                    }
                    if (!ctx.MidioNeutroTierra0V)
                    {
                        instrumental -= 20.0;
                        hallazgos.Add("✕ Faltó medir tensión Neutro–PAT (N–PAT = 0 V~).");
                    }
                    if (ctx.MidioFaseNeutro220V && ctx.MidioFaseTierra220V && ctx.MidioNeutroTierra0V)
                    {
                        hallazgos.Add("✓ Mediciones normativas completas: L–N (220 V~), L–PAT (220 V~) y N–PAT (0 V~).");
                    }
                    if (ctx.Escenario == EscenarioMonofasico220V.Nivel1_EscuelaMultimetro && !ctx.MidioContinuidadConTableroEnCeroVolts)
                    {
                        instrumental -= 20.0;
                    }
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica5_NeutroCortadoC2)
                {
                    if (!ctx.MidioC2SalidaLContraPAT220V) instrumental -= 25.0;
                    if (!ctx.MidioC2SalidaLContraSalidaN0V) instrumental -= 25.0;
                    if (!ctx.MidioC2ConNeutroEntrada220V) instrumental -= 20.0;
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Practica3_TermicaC1Danada)
                {
                    if (!ctx.DiagnosticoC1ConTester) instrumental -= 30.0;
                    if (!ctx.VerificoCeroVoltsAntesDeReemplazar) instrumental -= 25.0;
                }
                else if (ctx.Escenario == EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica)
                {
                    if (!ctx.MidioSobrecargaC2ConPinza) instrumental -= 35.0;
                    if (!ctx.VerificoC2EstableConPinza) instrumental -= 35.0;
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

            MetadatosSesion metadatosContrato = new MetadatosSesion(
                sesionId: ctx.Metadatos.SesionId,
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                schemaVersion: MetadatosSesion.SchemaVersionPorDefecto,
                nombreOperario: ctx.Metadatos.NombreOperario,
                identificadorOperario: ctx.Metadatos.IdentificadorOperario,
                institucionOEmpresa: ctx.Metadatos.InstitucionOEmpresa,
                cohorteOCurso: ctx.Metadatos.CohorteOCurso,
                modo: ctx.Metadatos.Modo,
                escenario: string.IsNullOrWhiteSpace(ctx.NombreEscenarioPersonalizado)
                    ? CatalogoTextosMonofasico220V.ObtenerNombreEscenario(ctx.Escenario)
                    : ctx.NombreEscenarioPersonalizado!,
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
                case EscenarioMonofasico220V.Nivel0_ExploracionYFlujo:
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return ctx.CargaC1Activa && ctx.CargaC2Activa && ctx.CargaC3Activa;

                case EscenarioMonofasico220V.Nivel1_EscuelaMultimetro:
                    return (ctx.CargaC1Activa && ctx.CargaC2Activa && ctx.CargaC3Activa)
                        || ctx.MidioContinuidadConTableroEnCeroVolts;

                case EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN:
                    return ctx.ArmadoDinValidado
                        && (!ctx.ModoObraCompleta1BActivo || ctx.CableadoObraValidado)
                        && ctx.CargaC1Activa
                        && ctx.CargaC2Activa
                        && ctx.CargaC3Activa;

                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return ctx.EstadoPiaC2 == EstadoLlave220V.Abajo
                        && ctx.CargaC1Activa
                        && !ctx.CargaC2Activa
                        && ctx.CargaC3Activa;

                case EscenarioMonofasico220V.Practica4_CortocircuitoC3:
                    return ctx.EstadoPiaC3 != EstadoLlave220V.Arriba
                        && ctx.CargaC1Activa
                        && ctx.CargaC2Activa
                        && !ctx.CargaC3Activa;

                case EscenarioMonofasico220V.Practica5_NeutroCortadoC2:
                    return ctx.CargaC1Activa
                        && !ctx.CargaC2Activa
                        && ctx.CargaC3Activa;

                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return ctx.FallaReparada
                        && ctx.CargaC1Activa
                        && ctx.CargaC2Activa
                        && ctx.CargaC3Activa;

                case EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica:
                    return ctx.CargaC1Activa
                        && ctx.CargaC2Activa
                        && ctx.CargaC3Activa
                        && !ctx.SobrecargaActivaC2;

                default:
                    return false;
            }
        }

        private static List<ReglaDeOro> ConstruirHitosContrato(ContextoEvaluacion220V ctx)
        {
            List<ReglaDeOro> hitos = new List<ReglaDeOro>();
            if (ctx.VerificoCeroVoltsAntesDeReemplazar || ctx.MidioFaseNeutro220V || ctx.MidioC2SalidaLContraPAT220V)
            {
                hitos.Add(ReglaDeOro.VerificarAusenciaTension);
            }
            if (ctx.FallaReparada || ctx.AplicoMetodoDescarte || ctx.ProboBotonTestDiferencial || ctx.VerificoComportamientoCortocircuitoC3)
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
