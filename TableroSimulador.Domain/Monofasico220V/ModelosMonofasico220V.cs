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
        public bool TieneFase { get; }
        public bool TieneNeutro { get; }
        public bool EsTierra { get; }
        public double PotencialRespectoTierra { get; }
        public bool EstaFlotante { get; }

        public EstadoElectricoBorne(
            BorneMonofasicoId borneId,
            bool tieneFase,
            bool tieneNeutro,
            bool esTierra,
            double potencialRespectoTierra)
        {
            BorneId = borneId;
            TieneFase = tieneFase;
            TieneNeutro = tieneNeutro;
            EsTierra = esTierra;
            PotencialRespectoTierra = potencialRespectoTierra;
            EstaFlotante = !tieneFase && !tieneNeutro && !esTierra;
        }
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
    /// Textos descriptivos oficiales de normativa y UI para el Módulo 1 (220 V ~ 50 Hz).
    /// </summary>
    public static class CatalogoTextosMonofasico220V
    {
        public const string SimuladorIdMonofasico = "tablero-monofasico-220v";

        public static string ObtenerNombreEscenario(EscenarioMonofasico220V escenario)
        {
            switch (escenario)
            {
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return "Práctica 1: Inspección y Protecciones (Tablero Sano)";
                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return "Práctica 2: Salta el Disyuntor (Fuga a Tierra en C2)";
                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return "Práctica 3: Falla Oculta C1 e Intervención Segura";
                default:
                    return escenario.ToString();
            }
        }

        public static string ObtenerOrdenDeTrabajo(EscenarioMonofasico220V escenario)
        {
            switch (escenario)
            {
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return "ORDEN DE TRABAJO: Verificá tensiones L-N, L-PE y N-PE, probá el botón T del diferencial, restituí los 3 circuitos y emití dictamen.";
                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return "ORDEN DE TRABAJO: Salta el disyuntor apenas suben las llaves. Aislá la falla por descarte, restituí circuitos sanos y emití dictamen.";
                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return "ORDEN DE TRABAJO: Luces C1 no enciende aunque todas las llaves están arriba. Diagnosticá, reemplazá el módulo dañado con corte + 0 V y restituí servicio.";
                default:
                    return "ORDEN DE TRABAJO: Inspeccioná el tablero monofásico 220 V y emití dictamen técnico.";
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
                    return "Diferencial general defectuoso; requiere reemplazo";
                case DictamenTecnico220V.SobrecargaEnCircuitoC3Taller:
                    return "Sobrecarga térmica en circuito C3 (Taller)";
                default:
                    return dictamen.ToString();
            }
        }

        public static string ObtenerNombreModulo(ModuloTablero220V modulo)
        {
            switch (modulo)
            {
                case ModuloTablero220V.PiaGeneral: return "PIA General (C25)";
                case ModuloTablero220V.Diferencial: return "Diferencial (40A / 30mA)";
                case ModuloTablero220V.PiaC1Iluminacion: return "PIA C1 Iluminación (C10)";
                case ModuloTablero220V.PiaC2Tomas: return "PIA C2 Tomas (C16)";
                case ModuloTablero220V.PiaC3Taller: return "PIA C3 Taller (C20)";
                default: return modulo.ToString();
            }
        }

        public static string ObtenerNombreBorne(BorneMonofasicoId borne)
        {
            switch (borne)
            {
                case BorneMonofasicoId.PiaGeneral_EntradaL: return "PIA General · Entrada L (Marrón)";
                case BorneMonofasicoId.PiaGeneral_EntradaN: return "PIA General · Entrada N (Celeste)";
                case BorneMonofasicoId.PiaGeneral_SalidaL: return "PIA General · Salida L (Marrón)";
                case BorneMonofasicoId.PiaGeneral_SalidaN: return "PIA General · Salida N (Celeste)";
                case BorneMonofasicoId.Diferencial_EntradaL: return "Diferencial · Entrada L (Marrón)";
                case BorneMonofasicoId.Diferencial_EntradaN: return "Diferencial · Entrada N (Celeste)";
                case BorneMonofasicoId.Diferencial_SalidaL: return "Diferencial · Salida L (Marrón)";
                case BorneMonofasicoId.Diferencial_SalidaN: return "Diferencial · Salida N (Celeste)";
                case BorneMonofasicoId.PiaC1_EntradaL: return "C1 Luces · Entrada L (Marrón)";
                case BorneMonofasicoId.PiaC1_EntradaN: return "C1 Luces · Entrada N (Celeste)";
                case BorneMonofasicoId.PiaC1_SalidaL: return "C1 Luces · Salida L (Marrón)";
                case BorneMonofasicoId.PiaC1_SalidaN: return "C1 Luces · Salida N (Celeste)";
                case BorneMonofasicoId.PiaC2_EntradaL: return "C2 Tomas · Entrada L (Marrón)";
                case BorneMonofasicoId.PiaC2_EntradaN: return "C2 Tomas · Entrada N (Celeste)";
                case BorneMonofasicoId.PiaC2_SalidaL: return "C2 Tomas · Salida L (Marrón)";
                case BorneMonofasicoId.PiaC2_SalidaN: return "C2 Tomas · Salida N (Celeste)";
                case BorneMonofasicoId.PiaC3_EntradaL: return "C3 Taller · Entrada L (Marrón)";
                case BorneMonofasicoId.PiaC3_EntradaN: return "C3 Taller · Entrada N (Celeste)";
                case BorneMonofasicoId.PiaC3_SalidaL: return "C3 Taller · Salida L (Marrón)";
                case BorneMonofasicoId.PiaC3_SalidaN: return "C3 Taller · Salida N (Celeste)";
                case BorneMonofasicoId.BarraPE: return "Barra PE · Tierra (Verde-Amarillo)";
                default: return borne.ToString();
            }
        }

        public static string ObtenerResumenCotidianoEscenario(EscenarioMonofasico220V escenario)
        {
            switch (escenario)
            {
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return "El cliente pide verificar su tablero nuevo: comprobá con el tester que lleguen 220 V entre Fase, Neutro y Tierra, probá el botón azul T del disyuntor y dejá los 3 circuitos con luz.";
                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return "El cliente llama porque salta el disyuntor apenas sube las llaves. Encontrale qué circuito tiene la fuga y dejale el resto con luz.";
                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return "El cliente avisa que las luces C1 no prenden aunque todas las llaves están arriba. Encontrá la térmica fallada y cambiala cortando antes la general y verificando 0 V.";
                default:
                    return "Inspeccioná el tablero monofásico 220 V y emití tu dictamen técnico.";
            }
        }

        public static string ObtenerDescripcionModo(ModoSimulacion modo)
        {
            if (modo == ModoSimulacion.Guiado)
            {
                return "MODO PRÁCTICA: Incluye botón 'Pista' con razonamiento de taller en vivo y consulta libre de ayuda.";
            }

            return "MODO EVALUACIÓN: Sin pistas de criterio; desempeño evaluado de forma autónoma para reporte JSON v1.0.";
        }

        public static string ObtenerFuncionPedagogicaModulo(ModuloTablero220V modulo)
        {
            switch (modulo)
            {
                case ModuloTablero220V.PiaGeneral:
                    return "Corte general bipolar (25A): desconecta Fase y Neutro de todo el tablero.";
                case ModuloTablero220V.Diferencial:
                    return "Protege personas: dispara si detecta fuga a tierra > 30 mA.";
                case ModuloTablero220V.PiaC1Iluminacion:
                    return "Termomagnética C1 (10A): protege contra sobrecarga y cortocircuito en Luces.";
                case ModuloTablero220V.PiaC2Tomas:
                    return "Termomagnética C2 (16A): protege el circuito de Tomacorrientes Generales.";
                case ModuloTablero220V.PiaC3Taller:
                    return "Termomagnética C3 (20A): protege el circuito de Taller / Carga Especial.";
                default:
                    return "Módulo DIN de protección eléctrica 220 V ~ 50 Hz.";
            }
        }

        public static string ObtenerFuncionPedagogicaBorne(BorneMonofasicoId borne)
        {
            if (borne == BorneMonofasicoId.BarraPE)
            {
                return "Tierra física de protección (0 V): referencia segura verde-amarilla.";
            }

            if (EvaluadorElectrico220V.EsBorneFase(borne))
            {
                return "Borne de Fase L (Marrón · IRAM 2183): conduce 220 V~ respecto a Neutro o Tierra cuando está energizado.";
            }

            return "Borne de Neutro N (Celeste · IRAM 2183): retorno a ~0 V respecto a Tierra.";
        }
    }
}
