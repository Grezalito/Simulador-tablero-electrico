#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Estado eléctrico real calculado para un borne del tablero monofásico 220 V.
    /// </summary>
    public sealed class EstadoElectricoBorne
    {
        public BorneMonofasicoId BorneId { get; }
        public bool TieneFase { get; internal set; }
        public bool TieneNeutro { get; internal set; }
        public bool EsTierra { get; internal set; }
        public double PotencialRespectoTierra { get; internal set; }
        public bool EstaFlotante { get; internal set; }

        public EstadoElectricoBorne(
            BorneMonofasicoId borneId,
            bool tieneFase,
            bool tieneNeutro,
            bool esTierra,
            double potencialRespectoTierra)
        {
            BorneId = borneId;
            Actualizar(tieneFase, tieneNeutro, esTierra, potencialRespectoTierra);
        }

        internal void Actualizar(bool tieneFase, bool tieneNeutro, bool esTierra, double potencialRespectoTierra)
        {
            TieneFase = tieneFase;
            TieneNeutro = tieneNeutro;
            EsTierra = esTierra;
            PotencialRespectoTierra = potencialRespectoTierra;
            EstaFlotante = !tieneFase && !tieneNeutro && !esTierra;
        }
    }

    /// <summary>
    /// Instantánea sin alocaciones (struct) del estado del esquema unifilar AEA 90364 / Flujo 220 V.
    /// </summary>
    public struct EstadoUnifilar220V
    {
        public bool AcometidaEnergizada;
        public EstadoLlave220V EstadoItmGeneral;
        public bool TramoGeneralADisyuntorEnergizado;
        public EstadoLlave220V EstadoDisyuntor;
        public bool BarraDistribucionEnergizada;
        public EstadoLlave220V EstadoTermicaC1;
        public EstadoLlave220V EstadoTermicaC2;
        public EstadoLlave220V EstadoTermicaC3;
        public bool SalidaFaseC1Energizada;
        public bool SalidaFaseC2Energizada;
        public bool SalidaFaseC3Energizada;
        public bool SalidaNeutroC2Abierta;
        public bool CargaC1Activa;
        public bool CargaC2Activa;
        public bool CargaC3Activa;
        public double CorrienteGeneralA;
        public double CorrienteC1A;
        public double CorrienteC2A;
        public double CorrienteC3A;
        public double CargaTermicaC2;
    }

    /// <summary>
    /// Resultado real de una medición con el multímetro digital entre dos bornes del tablero.
    /// </summary>
    public sealed class ResultadoMedicion
    {
        public ModoMultimetro Modo { get; }
        public BorneMonofasicoId BorneNegro { get; }
        public BorneMonofasicoId BorneRojo { get; }
        public double? VoltajeMedido { get; }
        public double? ResistenciaOhms { get; }
        public bool TieneContinuidad { get; }
        public bool SuenaBeep { get; }
        public bool BorneFlotante { get; }
        public bool FusibleQuemadoEnEstaMedicion { get; }
        public bool FusibleQuemadoActivo { get; }
        public RazonDiagnostico220V RazonDiagnostico { get; }
        public string TextoDisplay { get; }
        public string DescripcionTecnica { get; }

        public ResultadoMedicion(
            ModoMultimetro modo,
            BorneMonofasicoId borneNegro,
            BorneMonofasicoId borneRojo,
            double? voltajeMedido,
            double? resistenciaOhms,
            bool tieneContinuidad,
            bool suenaBeep,
            bool borneFlotante,
            bool fusibleQuemadoEnEstaMedicion,
            bool fusibleQuemadoActivo,
            string textoDisplay,
            string descripcionTecnica)
        {
            Modo = modo;
            BorneNegro = borneNegro;
            BorneRojo = borneRojo;
            VoltajeMedido = voltajeMedido;
            ResistenciaOhms = resistenciaOhms;
            TieneContinuidad = tieneContinuidad;
            SuenaBeep = suenaBeep;
            BorneFlotante = borneFlotante;
            FusibleQuemadoEnEstaMedicion = fusibleQuemadoEnEstaMedicion;
            FusibleQuemadoActivo = fusibleQuemadoActivo;
            if (fusibleQuemadoActivo || fusibleQuemadoEnEstaMedicion)
            {
                RazonDiagnostico = RazonDiagnostico220V.FusibleQuemado;
            }
            else if (modo == ModoMultimetro.Off)
            {
                RazonDiagnostico = RazonDiagnostico220V.TesterApagado;
            }
            else
            {
                RazonDiagnostico = RazonDiagnostico220V.MedicionNormal;
            }
            TextoDisplay = textoDisplay ?? string.Empty;
            DescripcionTecnica = descripcionTecnica ?? string.Empty;
        }
    }

    /// <summary>
    /// Estado actual del multímetro digital industrial.
    /// </summary>
    public sealed class EstadoMultimetro
    {
        public ModoMultimetro ModoActual { get; internal set; }
        public BorneMonofasicoId? PuntaNegraFijada { get; internal set; }
        public BorneMonofasicoId? PuntaRojaActual { get; internal set; }
        public bool FusibleQuemado { get; internal set; }
        public int VecesFusibleQuemado { get; internal set; }
        public int VecesFusibleReemplazado { get; internal set; }
        public ResultadoMedicion? UltimaMedicion { get; internal set; }

        public EstadoMultimetro()
        {
            ModoActual = ModoMultimetro.Off;
        }

        public void SoltarPuntas()
        {
            PuntaNegraFijada = null;
            PuntaRojaActual = null;
            UltimaMedicion = null;
        }

        public void Reiniciar()
        {
            ModoActual = ModoMultimetro.Off;
            PuntaNegraFijada = null;
            PuntaRojaActual = null;
            FusibleQuemado = false;
            VecesFusibleQuemado = 0;
            VecesFusibleReemplazado = 0;
            UltimaMedicion = null;
        }
    }

    /// <summary>
    /// Resultado de intentar reemplazar un módulo DIN del tablero.
    /// </summary>
    public sealed class ResultadoIntervencion220V
    {
        public ModuloTablero220V Modulo { get; }
        public bool Exito { get; }
        public bool OcurrioAccidenteFatal { get; }
        public bool InfraccionSinVerificarCeroVolts { get; }
        public bool PenalizacionCambiapiezas { get; }
        public bool FallaReparada { get; }
        public string Mensaje { get; }

        public ResultadoIntervencion220V(
            ModuloTablero220V modulo,
            bool exito,
            bool ocurrioAccidenteFatal,
            bool infraccionSinVerificarCeroVolts,
            bool penalizacionCambiapiezas,
            bool fallaReparada,
            string mensaje)
        {
            Modulo = modulo;
            Exito = exito;
            OcurrioAccidenteFatal = ocurrioAccidenteFatal;
            InfraccionSinVerificarCeroVolts = infraccionSinVerificarCeroVolts;
            PenalizacionCambiapiezas = penalizacionCambiapiezas;
            FallaReparada = fallaReparada;
            Mensaje = mensaje ?? string.Empty;
        }
    }

    /// <summary>
    /// Las 4 dimensiones de desempeño (0..100) del Módulo 1 (Tablero Monofásico 220 V).
    /// </summary>
    public sealed class DimensionesDesempeno220V
    {
        public double SeguridadCritica { get; }
        public double CriterioDiagnostico { get; }
        public double DominioInstrumental { get; }
        public double EficienciaOperativa { get; }

        public DimensionesDesempeno220V(
            double seguridadCritica,
            double criterioDiagnostico,
            double dominioInstrumental,
            double eficienciaOperativa)
        {
            Validar(seguridadCritica, nameof(seguridadCritica));
            Validar(criterioDiagnostico, nameof(criterioDiagnostico));
            Validar(dominioInstrumental, nameof(dominioInstrumental));
            Validar(eficienciaOperativa, nameof(eficienciaOperativa));

            SeguridadCritica = seguridadCritica;
            CriterioDiagnostico = criterioDiagnostico;
            DominioInstrumental = dominioInstrumental;
            EficienciaOperativa = eficienciaOperativa;
        }

        /// <summary>
        /// Proyecta las 4 dimensiones sobre el DTO contractual <see cref="DimensionesDesempeno"/> (schemaVersion 1.0).
        /// </summary>
        public DimensionesDesempeno ToDimensionesContrato()
        {
            return new DimensionesDesempeno(
                SeguridadCritica,
                CriterioDiagnostico,
                DominioInstrumental,
                EficienciaOperativa);
        }

        private static void Validar(double valor, string nombre)
        {
            if (double.IsNaN(valor) || double.IsInfinity(valor) || valor < 0.0 || valor > 100.0)
            {
                throw new ArgumentOutOfRangeException(nombre, "Cada dimensión debe estar entre 0 y 100.");
            }
        }
    }

    /// <summary>
    /// Reporte final consolidado de una sesión del Módulo 1 (Tablero Monofásico 220 V).
    /// </summary>
    public sealed class ResultadoEvaluacion220V
    {
        public EscenarioMonofasico220V Escenario { get; }
        public DictamenTecnico220V? DictamenEmitido { get; }
        public DictamenTecnico220V DictamenCorrecto { get; }
        public bool EsAprobado { get; }
        public bool OcurrioAccidenteFatal { get; }
        public int PuntajeFinal { get; }
        public DimensionesDesempeno220V Dimensiones220V { get; }
        public IReadOnlyList<string> HallazgosTecnicos { get; }
        public ReporteTelemetriaSesion ReporteTelemetria { get; }

        public ResultadoEvaluacion220V(
            EscenarioMonofasico220V escenario,
            DictamenTecnico220V? dictamenEmitido,
            DictamenTecnico220V dictamenCorrecto,
            bool esAprobado,
            bool ocurrioAccidenteFatal,
            int puntajeFinal,
            DimensionesDesempeno220V dimensiones220V,
            IEnumerable<string> hallazgosTecnicos,
            ReporteTelemetriaSesion reporteTelemetria)
        {
            if (dimensiones220V == null) throw new ArgumentNullException(nameof(dimensiones220V));
            if (hallazgosTecnicos == null) throw new ArgumentNullException(nameof(hallazgosTecnicos));
            if (reporteTelemetria == null) throw new ArgumentNullException(nameof(reporteTelemetria));

            Escenario = escenario;
            DictamenEmitido = dictamenEmitido;
            DictamenCorrecto = dictamenCorrecto;
            EsAprobado = esAprobado;
            OcurrioAccidenteFatal = ocurrioAccidenteFatal;
            PuntajeFinal = puntajeFinal;
            Dimensiones220V = dimensiones220V;
            HallazgosTecnicos = new ReadOnlyCollection<string>(new List<string>(hallazgosTecnicos));
            ReporteTelemetria = reporteTelemetria;
        }
    }

    /// <summary>
    /// Textos descriptivos oficiales de normativa argentina (AEA 90364 / IRAM 2183) y UI para el Módulo 1 (220 V ~ 50 Hz).
    /// </summary>
    public static class CatalogoTextosMonofasico220V
    {
        public const string SimuladorIdMonofasico = "tablero-monofasico-220v";

        /// <summary>
        /// Los 9 niveles curriculares ordenados progresivamente desde Nivel 0 hasta Nivel 7 (incluyendo Nivel 1B Obra Completa).
        /// </summary>
        public static readonly EscenarioMonofasico220V[] NivelesProgresivos = new EscenarioMonofasico220V[]
        {
            EscenarioMonofasico220V.Nivel0_ExploracionYFlujo,
            EscenarioMonofasico220V.Nivel1_EscuelaMultimetro,
            EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN,
            EscenarioMonofasico220V.Practica1_InspeccionYProtecciones,
            EscenarioMonofasico220V.Practica2_FugaTierraC2,
            EscenarioMonofasico220V.Practica4_CortocircuitoC3,
            EscenarioMonofasico220V.Practica5_NeutroCortadoC2,
            EscenarioMonofasico220V.Practica3_TermicaC1Danada,
            EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica
        };

        /// <summary>
        /// Las 7 opciones de dictamen mostradas en el modal de cierre de orden.
        /// </summary>
        public static readonly DictamenTecnico220V[] DictamenesModal = new DictamenTecnico220V[]
        {
            DictamenTecnico220V.TableroSanoYProteccionesVerificadas,
            DictamenTecnico220V.FugaATierraAisladaEnC2Tomas,
            DictamenTecnico220V.CortocircuitoAisladoEnC3Taller,
            DictamenTecnico220V.NeutroCortadoEnSalidaC2Tomas,
            DictamenTecnico220V.TermicaC1DanadaReemplazadaConCorteSeguro,
            DictamenTecnico220V.SobrecargaTermicaEnC2ExcesoConsumo,
            DictamenTecnico220V.DiferencialDefectuosoRequiereReemplazo
        };

        public static int ObtenerIndiceNivel(EscenarioMonofasico220V escenario)
        {
            for (int i = 0; i < NivelesProgresivos.Length; i++)
            {
                if (NivelesProgresivos[i] == escenario)
                {
                    return i;
                }
            }
            return 0;
        }

        public static EscenarioMonofasico220V? ObtenerSiguienteNivel(EscenarioMonofasico220V escenario)
        {
            int idx = ObtenerIndiceNivel(escenario);
            if (idx >= 0 && idx + 1 < NivelesProgresivos.Length)
            {
                return NivelesProgresivos[idx + 1];
            }
            return null;
        }

        public static string ObtenerNombreEscenario(EscenarioMonofasico220V escenario)
        {
            switch (escenario)
            {
                case EscenarioMonofasico220V.Nivel0_ExploracionYFlujo:
                    return "Nivel 0: Anatomía y Flujo 220 V (Sin Falla)";
                case EscenarioMonofasico220V.Nivel1_EscuelaMultimetro:
                    return "Nivel 1: Escuela de Multímetro Paso a Paso";
                case EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN:
                    return "Nivel 1B: Obra Completa DIN + Cableado AEA (3 Etapas)";
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return "Nivel 2: Inspección y Protecciones (Tablero Sano)";
                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return "Nivel 3: Salta el Disyuntor (Fuga a Tierra en C2 Tomas)";
                case EscenarioMonofasico220V.Practica4_CortocircuitoC3:
                    return "Nivel 4: Cortocircuito en C3 Taller (Disparo Térmica)";
                case EscenarioMonofasico220V.Practica5_NeutroCortadoC2:
                    return "Nivel 5: Neutro Cortado en C2 Tomas (Falla Peligrosa)";
                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return "Nivel 6: Falla Oculta en C1 e Intervención Segura";
                case EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica:
                    return "Nivel 7: Sobrecarga Térmica y Pinza Amperométrica (C2)";
                default:
                    return escenario.ToString();
            }
        }

        public static string ObtenerOrdenDeTrabajo(EscenarioMonofasico220V escenario)
        {
            switch (escenario)
            {
                case EscenarioMonofasico220V.Nivel0_ExploracionYFlujo:
                    return "NIVEL 0 · EXPLORACIÓN: Probá el corte de ITM General C25, selectividad de Térmica C1 y botón Test (T) del Disyuntor.";
                case EscenarioMonofasico220V.Nivel1_EscuelaMultimetro:
                    return "NIVEL 1 · MULTÍMETRO: Medí L–N (220 V~), L–PAT (220 V~), N–PAT (0 V~), bajá ITM General (0 V~) y medí Ω Continuidad segura.";
                case EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN:
                    return "NIVEL 1B · OBRA COMPLETA: Elegí calibres y armá el riel DIN, cableá con color IRAM y sección AEA 90364, energizá y probá Test (T).";
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return "NIVEL 2 · INSPECCIÓN: Verificá tensiones L–N, L–PAT y N–PAT, probá el botón Test (T) del Disyuntor, restablecé 3 circuitos y emití dictamen.";
                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return "NIVEL 3 · FUGA A TIERRA: Salta el Disyuntor al energizar. Aplicá método de descarte, aislá C2 Tomas, dejá C1 + C3 con 220 V y emití dictamen.";
                case EscenarioMonofasico220V.Practica4_CortocircuitoC3:
                    return "NIVEL 4 · CORTOCIRCUITO: Térmica C3 Taller disparó mientras C1 y C2 siguen con servicio. Comprobá la falla, aislá C3 y emití dictamen.";
                case EscenarioMonofasico220V.Practica5_NeutroCortadoC2:
                    return "NIVEL 5 · NEUTRO CORTADO: Todas las llaves están arriba pero C2 Tomas no enciende. Medí salida vs. PAT y entrada de C2 para diagnosticar.";
                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return "NIVEL 6 · FALLA OCULTA C1: Luces C1 está apagada con la llave arriba. Diagnosticá, bajá ITM General, verificá 0 V, reemplazá C1 y restablecé.";
                case EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica:
                    return "NIVEL 7 · SOBRECARGA C2: Medí corriente en C2 con [4] Pinza (A~), comprobá disparo térmico, reducí cargas <= 16 A ([C]), restablecé y dictaminá.";
                default:
                    return "ORDEN DE TRABAJO: Inspeccioná el tablero seccional monofásico 220 V y emití dictamen técnico.";
            }
        }

        public static string ObtenerTextoDictamen(DictamenTecnico220V dictamen)
        {
            switch (dictamen)
            {
                case DictamenTecnico220V.TableroSanoYProteccionesVerificadas:
                    return "Tablero sano y protecciones verificadas";
                case DictamenTecnico220V.FugaATierraAisladaEnC2Tomas:
                    return "Fuga a tierra aislada en C2 (Tomas)";
                case DictamenTecnico220V.TermicaC1DanadaReemplazadaConCorteSeguro:
                    return "Térmica C1 dañada reemplazada con corte y verificación segura";
                case DictamenTecnico220V.DiferencialDefectuosoRequiereReemplazo:
                    return "Disyuntor Diferencial defectuoso; requiere reemplazo";
                case DictamenTecnico220V.CortocircuitoAisladoEnC3Taller:
                    return "Cortocircuito aislado en C3 (Taller)";
                case DictamenTecnico220V.NeutroCortadoEnSalidaC2Tomas:
                    return "Neutro cortado/abierto en salida de C2 (Tomas)";
                case DictamenTecnico220V.SobrecargaEnCircuitoC3Taller:
                    return "Sobrecarga térmica en circuito C3 (Taller)";
                case DictamenTecnico220V.SobrecargaTermicaEnC2ExcesoConsumo:
                    return "Sobrecarga térmica en C2 por exceso de consumo (> 16 A)";
                default:
                    return dictamen.ToString();
            }
        }

        public static string ObtenerNombreModulo(ModuloTablero220V modulo)
        {
            switch (modulo)
            {
                case ModuloTablero220V.PiaGeneral: return "ITM General C25";
                case ModuloTablero220V.Diferencial: return "Disyuntor Diferencial (ID 40A / 30mA)";
                case ModuloTablero220V.PiaC1Iluminacion: return "Térmica C1 Iluminación (IUG C10)";
                case ModuloTablero220V.PiaC2Tomas: return "Térmica C2 Tomas (TUG C16)";
                case ModuloTablero220V.PiaC3Taller: return "Térmica C3 Taller (TUE C20)";
                default: return modulo.ToString();
            }
        }

        public static string ObtenerNombreBorne(BorneMonofasicoId borne)
        {
            switch (borne)
            {
                case BorneMonofasicoId.PiaGeneral_EntradaL: return "ITM General · Entrada L (lado línea · Marrón)";
                case BorneMonofasicoId.PiaGeneral_EntradaN: return "ITM General · Entrada N (lado línea · Celeste)";
                case BorneMonofasicoId.PiaGeneral_SalidaL: return "ITM General · Salida L (lado carga · Marrón)";
                case BorneMonofasicoId.PiaGeneral_SalidaN: return "ITM General · Salida N (lado carga · Celeste)";
                case BorneMonofasicoId.Diferencial_EntradaL: return "Disyuntor · Entrada L (Marrón)";
                case BorneMonofasicoId.Diferencial_EntradaN: return "Disyuntor · Entrada N (Celeste)";
                case BorneMonofasicoId.Diferencial_SalidaL: return "Disyuntor · Salida L (Marrón)";
                case BorneMonofasicoId.Diferencial_SalidaN: return "Disyuntor · Salida N (Celeste)";
                case BorneMonofasicoId.PiaC1_EntradaL: return "Térmica C1 Luces · Entrada L (Marrón)";
                case BorneMonofasicoId.PiaC1_EntradaN: return "Térmica C1 Luces · Entrada N (Celeste)";
                case BorneMonofasicoId.PiaC1_SalidaL: return "Térmica C1 Luces · Salida L (Marrón)";
                case BorneMonofasicoId.PiaC1_SalidaN: return "Térmica C1 Luces · Salida N (Celeste)";
                case BorneMonofasicoId.PiaC2_EntradaL: return "Térmica C2 Tomas · Entrada L (Marrón)";
                case BorneMonofasicoId.PiaC2_EntradaN: return "Térmica C2 Tomas · Entrada N (Celeste)";
                case BorneMonofasicoId.PiaC2_SalidaL: return "Térmica C2 Tomas · Salida L (Marrón)";
                case BorneMonofasicoId.PiaC2_SalidaN: return "Térmica C2 Tomas · Salida N (Celeste)";
                case BorneMonofasicoId.PiaC3_EntradaL: return "Térmica C3 Taller · Entrada L (Marrón)";
                case BorneMonofasicoId.PiaC3_EntradaN: return "Térmica C3 Taller · Entrada N (Celeste)";
                case BorneMonofasicoId.PiaC3_SalidaL: return "Térmica C3 Taller · Salida L (Marrón)";
                case BorneMonofasicoId.PiaC3_SalidaN: return "Térmica C3 Taller · Salida N (Celeste)";
                case BorneMonofasicoId.BarraPE: return "Bornera PAT / PE · Puesta a Tierra (Verde-Amarillo)";
                default: return borne.ToString();
            }
        }

        public static string ObtenerResumenCotidianoEscenario(EscenarioMonofasico220V escenario)
        {
            switch (escenario)
            {
                case EscenarioMonofasico220V.Nivel0_ExploracionYFlujo:
                    return "Primer contacto sin riesgo: conocé la ITM General C25, el Disyuntor Diferencial (ID 40A / 30mA) y los circuitos terminales IUG, TUG y TUE observando el Flujo 220 V y el Unifilar AEA.";
                case EscenarioMonofasico220V.Nivel1_EscuelaMultimetro:
                    return "Entrenamiento guiado del multímetro digital: medí 220 V~ en L–N y L–PAT, comprobá 0 V~ en N–PAT, bajá la ITM General C25 para verificar 0 V y medí Continuidad (Ω) sin quemar el fusible.";
                case EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN:
                    return "Desafío de obra real en 3 etapas (AEA 90364-7-770): elegí calibres y armá el riel DIN, cableá punto a punto con color IRAM 2183 y sección (1,5 / 2,5 / 4,0 mm²), energizá sin cortocircuitos y exportá la Radiografía JSON AI-Ready.";
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return "El cliente pide verificar su tablero seccional nuevo: comprobá con el tester que lleguen 220 V entre Fase, Neutro y Bornera PAT / PE, probá el botón azul Test (T) y dejá los 3 circuitos con energía.";
                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return "El cliente llama porque salta el Disyuntor Diferencial apenas sube las llaves. Aplicá el método de descarte bajando C1, C2 y C3 para aislar la fuga en C2 Tomas y dejar C1 y C3 con servicio.";
                case EscenarioMonofasico220V.Practica4_CortocircuitoC3:
                    return "En el taller saltó únicamente la Térmica C3 (TUE C20) mientras C1 y C2 siguen funcionando y el Disyuntor no cayó. Comprobá la selectividad del cortocircuito y dejá C3 aislada.";
                case EscenarioMonofasico220V.Practica5_NeutroCortadoC2:
                    return "Todas las llaves están arriba y ninguna saltó, pero Tomas C2 no tiene servicio. ¡Cuidado! Usá el tester entre Salida L, Bornera PAT y Entrada N de C2 para descubrir el neutro cortado.";
                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return "Las luces de C1 no encienden aunque la Térmica C1 está arriba. Comprobá 220 V en entrada y 0 V en salida, bajá la ITM General C25, verificá 0 V con el tester y reemplazá C1 de forma segura.";
                case EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica:
                    return "El cliente reclama que la Térmica C2 Tomas (TUG C16) salta a los pocos segundos cuando encienden el horno eléctrico y el caloventor juntos, sin disparar el Disyuntor. Medí con [4] Pinza Amperométrica (A~) y gestioná las cargas [C].";
                default:
                    return "Inspeccioná el tablero seccional monofásico 220 V y emití tu dictamen técnico.";
            }
        }

        public static string ObtenerDescripcionModo(ModoSimulacion modo)
        {
            if (modo == ModoSimulacion.Guiado)
            {
                return "MODO PRÁCTICA: Incluye checklist en vivo [✓], visión Flujo 220V [F], esquema Unifilar AEA [U] y botón 'Pista' con criterio de taller.";
            }

            return "MODO EVALUACIÓN: Sin pistas, sin checklist ni Flujo 220V; desempeño evaluado de forma autónoma para reporte JSON v1.0.";
        }

        public static string ObtenerFuncionPedagogicaModulo(ModuloTablero220V modulo)
        {
            switch (modulo)
            {
                case ModuloTablero220V.PiaGeneral:
                    return "ITM General C25 bipolar: desconecta Fase y Neutro de todo el lado carga del tablero.";
                case ModuloTablero220V.Diferencial:
                    return "Disyuntor Diferencial (ID 40A / 30mA): protege personas disparando ante fuga a tierra > 30 mA.";
                case ModuloTablero220V.PiaC1Iluminacion:
                    return "Térmica C1 Iluminación (IUG C10): protege contra sobrecarga y cortocircuito al circuito de luces.";
                case ModuloTablero220V.PiaC2Tomas:
                    return "Térmica C2 Tomas (TUG C16): protege el circuito terminal de tomacorrientes de uso general.";
                case ModuloTablero220V.PiaC3Taller:
                    return "Térmica C3 Taller (TUE C20): protege el circuito terminal de tomacorrientes de uso especial.";
                default:
                    return "Módulo DIN de protección eléctrica 220 V ~ 50 Hz (AEA 90364).";
            }
        }

        public static string ObtenerFuncionPedagogicaBorne(BorneMonofasicoId borne)
        {
            if (borne == BorneMonofasicoId.BarraPE)
            {
                return "Bornera de Puesta a Tierra (PAT / PE · 0 V): referencia segura verde-amarilla IRAM 2183.";
            }

            if (EvaluadorElectrico220V.EsBorneFase(borne))
            {
                return "Borne de Fase L (Marrón · IRAM 2183): conduce 220 V~ respecto a Neutro o PAT cuando está energizado.";
            }

            return "Borne de Neutro N (Celeste · IRAM 2183): retorno a ~0 V respecto a la Bornera PAT / PE.";
        }
    }
}
