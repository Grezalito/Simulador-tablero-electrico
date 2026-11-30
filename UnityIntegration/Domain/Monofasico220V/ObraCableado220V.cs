#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Requerimiento reglamentario AEA 90364-7-770 para un circuito terminal de la ficha de vivienda.
    /// </summary>
    public sealed class EspecificacionCircuitoObra220V
    {
        public ModuloTablero220V Modulo { get; }
        public string CodigoCircuito { get; }
        public string TipoCircuitoAEA { get; }
        public string Descripcion { get; }
        public int CantidadBocas { get; }
        public CalibreTermica220V CalibreRequerido { get; }
        public SeccionConductorMm2 SeccionMinima { get; }
        public double CorrienteAdmisibleMinimaA { get; }

        public EspecificacionCircuitoObra220V(
            ModuloTablero220V modulo,
            string codigoCircuito,
            string tipoCircuitoAEA,
            string descripcion,
            int cantidadBocas,
            CalibreTermica220V calibreRequerido,
            SeccionConductorMm2 seccionMinima)
        {
            Modulo = modulo;
            CodigoCircuito = codigoCircuito ?? string.Empty;
            TipoCircuitoAEA = tipoCircuitoAEA ?? string.Empty;
            Descripcion = descripcion ?? string.Empty;
            CantidadBocas = cantidadBocas;
            CalibreRequerido = calibreRequerido;
            SeccionMinima = seccionMinima;
            CorrienteAdmisibleMinimaA = ValidadorCableadoAEA.ObtenerCorrienteAdmisible(seccionMinima);
        }
    }

    /// <summary>
    /// Ficha técnica de obra domiciliaria bajo AEA 90364-7-770 (Vivienda Grado de Electrificación Medio).
    /// </summary>
    public sealed class EspecificacionObra220V
    {
        public string TituloObra { get; }
        public string NormativaReferencia { get; }
        public CalibreTermica220V CalibreGeneralRequerido { get; }
        public SeccionConductorMm2 SeccionMinimaGeneral { get; }
        public SeccionConductorMm2 SeccionMinimaPAT { get; }
        public IReadOnlyList<EspecificacionCircuitoObra220V> Circuitos { get; }

        public EspecificacionObra220V(
            string tituloObra,
            string normativaReferencia,
            CalibreTermica220V calibreGeneralRequerido,
            SeccionConductorMm2 seccionMinimaGeneral,
            SeccionConductorMm2 seccionMinimaPAT,
            IEnumerable<EspecificacionCircuitoObra220V> circuitos)
        {
            if (circuitos == null) throw new ArgumentNullException(nameof(circuitos));

            TituloObra = tituloObra ?? string.Empty;
            NormativaReferencia = normativaReferencia ?? string.Empty;
            CalibreGeneralRequerido = calibreGeneralRequerido;
            SeccionMinimaGeneral = seccionMinimaGeneral;
            SeccionMinimaPAT = seccionMinimaPAT;
            Circuitos = new ReadOnlyCollection<EspecificacionCircuitoObra220V>(new List<EspecificacionCircuitoObra220V>(circuitos));
        }

        public static EspecificacionObra220V CrearViviendaGradoMedioAEA()
        {
            List<EspecificacionCircuitoObra220V> circuitos = new List<EspecificacionCircuitoObra220V>(3)
            {
                new EspecificacionCircuitoObra220V(
                    ModuloTablero220V.PiaC1Iluminacion,
                    "C1",
                    "IUG",
                    "Iluminación de Uso General (10 bocas)",
                    10,
                    CalibreTermica220V.C10,
                    SeccionConductorMm2.Seccion1_5),
                new EspecificacionCircuitoObra220V(
                    ModuloTablero220V.PiaC2Tomas,
                    "C2",
                    "TUG",
                    "Tomacorrientes de Uso General (12 bocas)",
                    12,
                    CalibreTermica220V.C16,
                    SeccionConductorMm2.Seccion2_5),
                new EspecificacionCircuitoObra220V(
                    ModuloTablero220V.PiaC3Taller,
                    "C3",
                    "TUE",
                    "Aire Acondicionado / Taller 20 A (1 boca)",
                    1,
                    CalibreTermica220V.C20,
                    SeccionConductorMm2.Seccion4_0)
            };

            return new EspecificacionObra220V(
                "Vivienda Unifamiliar · Grado de Electrificación Medio",
                "AEA 90364-7-770 / IRAM 2183",
                CalibreTermica220V.C25,
                SeccionConductorMm2.Seccion4_0,
                SeccionConductorMm2.Seccion2_5,
                circuitos);
        }

        public CalibreTermica220V ObtenerCalibreRequerido(ModuloTablero220V modulo)
        {
            if (modulo == ModuloTablero220V.PiaGeneral)
            {
                return CalibreGeneralRequerido;
            }

            for (int i = 0; i < Circuitos.Count; i++)
            {
                if (Circuitos[i].Modulo == modulo)
                {
                    return Circuitos[i].CalibreRequerido;
                }
            }

            return CalibreTermica220V.C16;
        }

        public SeccionConductorMm2 ObtenerSeccionMinimaCircuito(ModuloTablero220V modulo)
        {
            if (modulo == ModuloTablero220V.PiaGeneral)
            {
                return SeccionMinimaGeneral;
            }

            for (int i = 0; i < Circuitos.Count; i++)
            {
                if (Circuitos[i].Modulo == modulo)
                {
                    return Circuitos[i].SeccionMinima;
                }
            }

            return SeccionConductorMm2.Seccion2_5;
        }
    }

    /// <summary>
    /// Conexión eléctrica tendida por el alumno entre dos bornes del tablero con color IRAM 2183 y sección normalizada.
    /// </summary>
    public sealed class ConexionCable220V
    {
        public int Id { get; }
        public PuntoConexionObra220V Origen { get; }
        public PuntoConexionObra220V Destino { get; }
        public ColorConductorIRAM Color { get; }
        public SeccionConductorMm2 Seccion { get; }

        public ConexionCable220V(
            int id,
            PuntoConexionObra220V origen,
            PuntoConexionObra220V destino,
            ColorConductorIRAM color,
            SeccionConductorMm2 seccion)
        {
            Id = id;
            Origen = origen;
            Destino = destino;
            Color = color;
            Seccion = seccion;
        }
    }

    /// <summary>
    /// Hallazgo estructurado de auditoría eléctrica y normativa (AEA 90364 / IRAM 2183) apto para feedback y Tutor IA.
    /// </summary>
    public sealed class HallazgoCableadoAEA
    {
        public CodigoHallazgoCableadoAEA Codigo { get; }
        public SeveridadHallazgoAEA Severidad { get; }
        public string DescripcionTecnica { get; }
        public IReadOnlyList<string> BornesAfectados { get; }

        public HallazgoCableadoAEA(
            CodigoHallazgoCableadoAEA codigo,
            SeveridadHallazgoAEA severidad,
            string descripcionTecnica,
            IEnumerable<string> bornesAfectados)
        {
            if (bornesAfectados == null) throw new ArgumentNullException(nameof(bornesAfectados));

            Codigo = codigo;
            Severidad = severidad;
            DescripcionTecnica = descripcionTecnica ?? string.Empty;
            BornesAfectados = new ReadOnlyCollection<string>(new List<string>(bornesAfectados));
        }
    }

    /// <summary>
    /// Resultado eléctrico físico y normativo completo de la evaluación del cableado de Obra 1B.
    /// </summary>
    public sealed class ResultadoValidacionCableado220V
    {
        public bool EsNormativamenteAprobado { get; }
        public bool HayCortocircuito { get; }
        public ModuloTablero220V? ModuloDisparadoPorCorto { get; }
        public bool TieneBypassDiferencial { get; }
        public bool TienePuestaATierraCompleta { get; }
        public bool[] CircuitosEnergizados { get; }
        public bool[] CircuitosProtegidosPorDiferencial { get; }
        public IReadOnlyList<HallazgoCableadoAEA> HallazgosAEA { get; }
        public string ResumenTecnico { get; }

        public ResultadoValidacionCableado220V(
            bool esNormativamenteAprobado,
            bool hayCortocircuito,
            ModuloTablero220V? moduloDisparadoPorCorto,
            bool tieneBypassDiferencial,
            bool tienePuestaATierraCompleta,
            bool[] circuitosEnergizados,
            bool[] circuitosProtegidosPorDiferencial,
            IEnumerable<HallazgoCableadoAEA> hallazgosAEA,
            string resumenTecnico)
        {
            if (circuitosEnergizados == null) throw new ArgumentNullException(nameof(circuitosEnergizados));
            if (circuitosProtegidosPorDiferencial == null) throw new ArgumentNullException(nameof(circuitosProtegidosPorDiferencial));
            if (hallazgosAEA == null) throw new ArgumentNullException(nameof(hallazgosAEA));

            EsNormativamenteAprobado = esNormativamenteAprobado;
            HayCortocircuito = hayCortocircuito;
            ModuloDisparadoPorCorto = moduloDisparadoPorCorto;
            TieneBypassDiferencial = tieneBypassDiferencial;
            TienePuestaATierraCompleta = tienePuestaATierraCompleta;
            CircuitosEnergizados = new bool[3]
            {
                circuitosEnergizados.Length > 0 && circuitosEnergizados[0],
                circuitosEnergizados.Length > 1 && circuitosEnergizados[1],
                circuitosEnergizados.Length > 2 && circuitosEnergizados[2]
            };
            CircuitosProtegidosPorDiferencial = new bool[3]
            {
                circuitosProtegidosPorDiferencial.Length > 0 && circuitosProtegidosPorDiferencial[0],
                circuitosProtegidosPorDiferencial.Length > 1 && circuitosProtegidosPorDiferencial[1],
                circuitosProtegidosPorDiferencial.Length > 2 && circuitosProtegidosPorDiferencial[2]
            };
            HallazgosAEA = new ReadOnlyCollection<HallazgoCableadoAEA>(new List<HallazgoCableadoAEA>(hallazgosAEA));
            ResumenTecnico = resumenTecnico ?? string.Empty;
        }
    }

    /// <summary>
    /// Validador físico y normativo de cableado punto a punto según AEA 90364-7-770 e IRAM 2183.
    /// Evalúa cortocircuitos reales (L-N / L-PAT), bypass del Disyuntor Diferencial, coordinación térmica In &lt;= Iz,
    /// código de colores IRAM 2183, continuidad de alimentación y puesta a tierra (PAT / PE).
    /// </summary>
    public static class ValidadorCableadoAEA
    {
        public const int TotalPuntosConexion = 24;

        public static double ObtenerCorrienteAdmisible(SeccionConductorMm2 seccion)
        {
            switch (seccion)
            {
                case SeccionConductorMm2.Seccion1_5: return 15.0;
                case SeccionConductorMm2.Seccion2_5: return 21.0;
                case SeccionConductorMm2.Seccion4_0: return 28.0;
                default: return 15.0;
            }
        }

        public static double ObtenerSeccionMm2(SeccionConductorMm2 seccion)
        {
            switch (seccion)
            {
                case SeccionConductorMm2.Seccion1_5: return 1.5;
                case SeccionConductorMm2.Seccion2_5: return 2.5;
                case SeccionConductorMm2.Seccion4_0: return 4.0;
                default: return 1.5;
            }
        }

        public static string ObtenerEtiquetaSeccion(SeccionConductorMm2 seccion)
        {
            switch (seccion)
            {
                case SeccionConductorMm2.Seccion1_5: return "1,5 mm²";
                case SeccionConductorMm2.Seccion2_5: return "2,5 mm²";
                case SeccionConductorMm2.Seccion4_0: return "4,0 mm²";
                default: return "1,5 mm²";
            }
        }

        public static string ObtenerEtiquetaColorIRAM(ColorConductorIRAM color)
        {
            switch (color)
            {
                case ColorConductorIRAM.MarronFase: return "Marrón (Fase L)";
                case ColorConductorIRAM.CelesteNeutro: return "Celeste (Neutro N)";
                case ColorConductorIRAM.VerdeAmarilloPAT: return "Verde-Amarillo (PAT / PE)";
                default: return "Marrón (Fase L)";
            }
        }

        public static string ObtenerCodigoModuloArgentino(ModuloTablero220V modulo)
        {
            switch (modulo)
            {
                case ModuloTablero220V.PiaGeneral: return "ITM_General";
                case ModuloTablero220V.Diferencial: return "Disyuntor_ID";
                case ModuloTablero220V.PiaC1Iluminacion: return "Termica_C1";
                case ModuloTablero220V.PiaC2Tomas: return "Termica_C2";
                case ModuloTablero220V.PiaC3Taller: return "Termica_C3";
                default: return "Modulo_DIN";
            }
        }

        public static string ObtenerCodigoBorneArgentino(PuntoConexionObra220V punto)
        {
            switch (punto)
            {
                case PuntoConexionObra220V.ItmGeneral_EntradaL: return "ITM_General.EntradaL";
                case PuntoConexionObra220V.ItmGeneral_EntradaN: return "ITM_General.EntradaN";
                case PuntoConexionObra220V.ItmGeneral_SalidaL: return "ITM_General.SalidaL";
                case PuntoConexionObra220V.ItmGeneral_SalidaN: return "ITM_General.SalidaN";
                case PuntoConexionObra220V.Disyuntor_EntradaL: return "Disyuntor_ID.EntradaL";
                case PuntoConexionObra220V.Disyuntor_EntradaN: return "Disyuntor_ID.EntradaN";
                case PuntoConexionObra220V.Disyuntor_SalidaL: return "Disyuntor_ID.SalidaL";
                case PuntoConexionObra220V.Disyuntor_SalidaN: return "Disyuntor_ID.SalidaN";
                case PuntoConexionObra220V.TermicaC1_EntradaL: return "Termica_C1.EntradaL";
                case PuntoConexionObra220V.TermicaC1_EntradaN: return "Termica_C1.EntradaN";
                case PuntoConexionObra220V.TermicaC1_SalidaL: return "Termica_C1.SalidaL";
                case PuntoConexionObra220V.TermicaC1_SalidaN: return "Termica_C1.SalidaN";
                case PuntoConexionObra220V.TermicaC2_EntradaL: return "Termica_C2.EntradaL";
                case PuntoConexionObra220V.TermicaC2_EntradaN: return "Termica_C2.EntradaN";
                case PuntoConexionObra220V.TermicaC2_SalidaL: return "Termica_C2.SalidaL";
                case PuntoConexionObra220V.TermicaC2_SalidaN: return "Termica_C2.SalidaN";
                case PuntoConexionObra220V.TermicaC3_EntradaL: return "Termica_C3.EntradaL";
                case PuntoConexionObra220V.TermicaC3_EntradaN: return "Termica_C3.EntradaN";
                case PuntoConexionObra220V.TermicaC3_SalidaL: return "Termica_C3.SalidaL";
                case PuntoConexionObra220V.TermicaC3_SalidaN: return "Termica_C3.SalidaN";
                case PuntoConexionObra220V.BorneraPAT: return "Bornera_PAT";
                case PuntoConexionObra220V.SalidaPAT_C1: return "SalidaPAT_C1";
                case PuntoConexionObra220V.SalidaPAT_C2: return "SalidaPAT_C2";
                case PuntoConexionObra220V.SalidaPAT_C3: return "SalidaPAT_C3";
                default: return "Borne_Desconocido";
            }
        }

        public static bool EsPuntoFase(PuntoConexionObra220V p)
        {
            return p == PuntoConexionObra220V.ItmGeneral_EntradaL
                || p == PuntoConexionObra220V.ItmGeneral_SalidaL
                || p == PuntoConexionObra220V.Disyuntor_EntradaL
                || p == PuntoConexionObra220V.Disyuntor_SalidaL
                || p == PuntoConexionObra220V.TermicaC1_EntradaL
                || p == PuntoConexionObra220V.TermicaC1_SalidaL
                || p == PuntoConexionObra220V.TermicaC2_EntradaL
                || p == PuntoConexionObra220V.TermicaC2_SalidaL
                || p == PuntoConexionObra220V.TermicaC3_EntradaL
                || p == PuntoConexionObra220V.TermicaC3_SalidaL;
        }

        public static bool EsPuntoNeutro(PuntoConexionObra220V p)
        {
            return p == PuntoConexionObra220V.ItmGeneral_EntradaN
                || p == PuntoConexionObra220V.ItmGeneral_SalidaN
                || p == PuntoConexionObra220V.Disyuntor_EntradaN
                || p == PuntoConexionObra220V.Disyuntor_SalidaN
                || p == PuntoConexionObra220V.TermicaC1_EntradaN
                || p == PuntoConexionObra220V.TermicaC1_SalidaN
                || p == PuntoConexionObra220V.TermicaC2_EntradaN
                || p == PuntoConexionObra220V.TermicaC2_SalidaN
                || p == PuntoConexionObra220V.TermicaC3_EntradaN
                || p == PuntoConexionObra220V.TermicaC3_SalidaN;
        }

        public static bool EsPuntoPAT(PuntoConexionObra220V p)
        {
            return p == PuntoConexionObra220V.BorneraPAT
                || p == PuntoConexionObra220V.SalidaPAT_C1
                || p == PuntoConexionObra220V.SalidaPAT_C2
                || p == PuntoConexionObra220V.SalidaPAT_C3;
        }

        public static List<ConexionCable220V> CrearCableadoNormativoCanonico()
        {
            return new List<ConexionCable220V>(11)
            {
                new ConexionCable220V(1, PuntoConexionObra220V.ItmGeneral_SalidaL, PuntoConexionObra220V.Disyuntor_EntradaL, ColorConductorIRAM.MarronFase, SeccionConductorMm2.Seccion4_0),
                new ConexionCable220V(2, PuntoConexionObra220V.ItmGeneral_SalidaN, PuntoConexionObra220V.Disyuntor_EntradaN, ColorConductorIRAM.CelesteNeutro, SeccionConductorMm2.Seccion4_0),
                new ConexionCable220V(3, PuntoConexionObra220V.Disyuntor_SalidaL, PuntoConexionObra220V.TermicaC1_EntradaL, ColorConductorIRAM.MarronFase, SeccionConductorMm2.Seccion1_5),
                new ConexionCable220V(4, PuntoConexionObra220V.Disyuntor_SalidaN, PuntoConexionObra220V.TermicaC1_EntradaN, ColorConductorIRAM.CelesteNeutro, SeccionConductorMm2.Seccion1_5),
                new ConexionCable220V(5, PuntoConexionObra220V.Disyuntor_SalidaL, PuntoConexionObra220V.TermicaC2_EntradaL, ColorConductorIRAM.MarronFase, SeccionConductorMm2.Seccion2_5),
                new ConexionCable220V(6, PuntoConexionObra220V.Disyuntor_SalidaN, PuntoConexionObra220V.TermicaC2_EntradaN, ColorConductorIRAM.CelesteNeutro, SeccionConductorMm2.Seccion2_5),
                new ConexionCable220V(7, PuntoConexionObra220V.Disyuntor_SalidaL, PuntoConexionObra220V.TermicaC3_EntradaL, ColorConductorIRAM.MarronFase, SeccionConductorMm2.Seccion4_0),
                new ConexionCable220V(8, PuntoConexionObra220V.Disyuntor_SalidaN, PuntoConexionObra220V.TermicaC3_EntradaN, ColorConductorIRAM.CelesteNeutro, SeccionConductorMm2.Seccion4_0),
                new ConexionCable220V(9, PuntoConexionObra220V.BorneraPAT, PuntoConexionObra220V.SalidaPAT_C1, ColorConductorIRAM.VerdeAmarilloPAT, SeccionConductorMm2.Seccion2_5),
                new ConexionCable220V(10, PuntoConexionObra220V.BorneraPAT, PuntoConexionObra220V.SalidaPAT_C2, ColorConductorIRAM.VerdeAmarilloPAT, SeccionConductorMm2.Seccion2_5),
                new ConexionCable220V(11, PuntoConexionObra220V.BorneraPAT, PuntoConexionObra220V.SalidaPAT_C3, ColorConductorIRAM.VerdeAmarilloPAT, SeccionConductorMm2.Seccion2_5)
            };
        }

        public static ResultadoValidacionCableado220V Evaluar(
            IReadOnlyList<ConexionCable220V>? cables,
            EspecificacionObra220V? especificacion,
            IReadOnlyDictionary<ModuloTablero220V, CalibreTermica220V>? calibresSeleccionados = null)
        {
            EspecificacionObra220V esp = especificacion ?? EspecificacionObra220V.CrearViviendaGradoMedioAEA();
            IReadOnlyList<ConexionCable220V> lista = cables ?? (IReadOnlyList<ConexionCable220V>)new List<ConexionCable220V>();
            List<HallazgoCableadoAEA> hallazgos = new List<HallazgoCableadoAEA>();

            // 0. Validar calibres seleccionados contra la especificación de vivienda si fueron informados
            if (calibresSeleccionados != null)
            {
                ValidarCalibresObra(esp, calibresSeleccionados, hallazgos);
            }

            // 1. Verificar cortocircuitos físicos directos o indirectos (Fase L contra Neutro N o PAT)
            bool hayCorto = false;
            ModuloTablero220V? moduloCorto = null;
            List<string> bornesCorto = new List<string>();

            for (int i = 0; i < lista.Count; i++)
            {
                ConexionCable220V c = lista[i];
                bool aL = EsPuntoFase(c.Origen);
                bool bL = EsPuntoFase(c.Destino);
                bool aNoL = EsPuntoNeutro(c.Origen) || EsPuntoPAT(c.Origen);
                bool bNoL = EsPuntoNeutro(c.Destino) || EsPuntoPAT(c.Destino);

                if ((aL && bNoL) || (bL && aNoL))
                {
                    hayCorto = true;
                    bornesCorto.Add(ObtenerCodigoBorneArgentino(c.Origen));
                    bornesCorto.Add(ObtenerCodigoBorneArgentino(c.Destino));
                }
            }

            int[] ufTodoCerrado = ConstruirUnionFind(lista, true, true, true, true, true);
            bool cortoPorCaminoLN = MismoGrupo(ufTodoCerrado, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.ItmGeneral_EntradaN);
            bool cortoPorCaminoLPAT = MismoGrupo(ufTodoCerrado, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.BorneraPAT)
                || MismoGrupo(ufTodoCerrado, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.SalidaPAT_C1)
                || MismoGrupo(ufTodoCerrado, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.SalidaPAT_C2)
                || MismoGrupo(ufTodoCerrado, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.SalidaPAT_C3);

            if (cortoPorCaminoLN || cortoPorCaminoLPAT)
            {
                hayCorto = true;
            }

            if (hayCorto)
            {
                int[] ufSoloCabecera = ConstruirUnionFind(lista, true, true, false, false, false);
                bool cortoEnCabecera = MismoGrupo(ufSoloCabecera, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.ItmGeneral_EntradaN)
                    || MismoGrupo(ufSoloCabecera, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.BorneraPAT);

                if (cortoEnCabecera)
                {
                    moduloCorto = ModuloTablero220V.PiaGeneral;
                }
                else
                {
                    moduloCorto = DeterminarTermicaTerminalEnCorto(lista) ?? ModuloTablero220V.PiaGeneral;
                }

                if (bornesCorto.Count == 0)
                {
                    bornesCorto.Add(ObtenerCodigoBorneArgentino(PuntoConexionObra220V.ItmGeneral_SalidaL));
                    bornesCorto.Add(ObtenerCodigoBorneArgentino(cortoPorCaminoLN ? PuntoConexionObra220V.ItmGeneral_SalidaN : PuntoConexionObra220V.BorneraPAT));
                }

                hallazgos.Add(new HallazgoCableadoAEA(
                    CodigoHallazgoCableadoAEA.CortocircuitoPorCableado,
                    SeveridadHallazgoAEA.CriticoSeguridad,
                    "¡CORTOCIRCUITO POR CABLEADO! Existe camino cerrado entre Fase (L) y Neutro (N) o Puesta a Tierra (PAT). Al energizar dispara "
                        + CatalogoTextosMonofasico220V.ObtenerNombreModulo(moduloCorto.Value) + ".",
                    bornesCorto));
            }

            // 2. Detectar Bypass del Disyuntor Diferencial (alimentación directa desde salida ITM General saltando ID 30 mA)
            int[] ufSinDisyuntor = ConstruirUnionFind(lista, true, false, false, false, false);
            bool tieneBypass = false;
            bool[] energizados = new bool[3];
            bool[] protegidosDiff = new bool[3];

            PuntoConexionObra220V[] entradasL = new PuntoConexionObra220V[]
            {
                PuntoConexionObra220V.TermicaC1_EntradaL,
                PuntoConexionObra220V.TermicaC2_EntradaL,
                PuntoConexionObra220V.TermicaC3_EntradaL
            };
            PuntoConexionObra220V[] entradasN = new PuntoConexionObra220V[]
            {
                PuntoConexionObra220V.TermicaC1_EntradaN,
                PuntoConexionObra220V.TermicaC2_EntradaN,
                PuntoConexionObra220V.TermicaC3_EntradaN
            };
            string[] nombresCircuitos = new string[] { "C1 Iluminación", "C2 Tomas", "C3 Taller" };

            int[] ufConDisyuntor = ConstruirUnionFind(lista, true, true, false, false, false);
            bool diffRecibeL = MismoGrupo(ufSinDisyuntor, PuntoConexionObra220V.ItmGeneral_SalidaL, PuntoConexionObra220V.Disyuntor_EntradaL);
            bool diffRecibeN = MismoGrupo(ufSinDisyuntor, PuntoConexionObra220V.ItmGeneral_SalidaN, PuntoConexionObra220V.Disyuntor_EntradaN);

            if (!diffRecibeL || !diffRecibeN)
            {
                List<string> faltantesCabecera = new List<string>();
                if (!diffRecibeL) faltantesCabecera.Add(ObtenerCodigoBorneArgentino(PuntoConexionObra220V.Disyuntor_EntradaL));
                if (!diffRecibeN) faltantesCabecera.Add(ObtenerCodigoBorneArgentino(PuntoConexionObra220V.Disyuntor_EntradaN));

                hallazgos.Add(new HallazgoCableadoAEA(
                    CodigoHallazgoCableadoAEA.CircuitoSinAlimentar,
                    SeveridadHallazgoAEA.ErrorNormativo,
                    "Falta cablear la cabecera: conectá la salida (lado carga) de ITM General C25 hacia la entrada (lado línea) del Disyuntor Diferencial (L Marrón y N Celeste).",
                    faltantesCabecera));
            }

            for (int c = 0; c < 3; c++)
            {
                bool bypassL = MismoGrupo(ufSinDisyuntor, PuntoConexionObra220V.ItmGeneral_SalidaL, entradasL[c]);
                bool bypassN = MismoGrupo(ufSinDisyuntor, PuntoConexionObra220V.ItmGeneral_SalidaN, entradasN[c]);
                bool recibeL = !hayCorto && MismoGrupo(ufConDisyuntor, PuntoConexionObra220V.ItmGeneral_SalidaL, entradasL[c]);
                bool recibeN = !hayCorto && MismoGrupo(ufConDisyuntor, PuntoConexionObra220V.ItmGeneral_SalidaN, entradasN[c]);

                energizados[c] = recibeL && recibeN;

                if (bypassL || bypassN)
                {
                    tieneBypass = true;
                    protegidosDiff[c] = false;
                    List<string> bBypass = new List<string>();
                    if (bypassL) bBypass.Add(ObtenerCodigoBorneArgentino(entradasL[c]));
                    if (bypassN) bBypass.Add(ObtenerCodigoBorneArgentino(entradasN[c]));

                    hallazgos.Add(new HallazgoCableadoAEA(
                        CodigoHallazgoCableadoAEA.BypassDiferencial,
                        SeveridadHallazgoAEA.CriticoSeguridad,
                        "Infracción crítica AEA 90364: circuito " + nombresCircuitos[c]
                            + " sin protección diferencial 30 mA (se alimentó desde ITM General salteando el Disyuntor Diferencial).",
                        bBypass));
                }
                else
                {
                    protegidosDiff[c] = energizados[c];
                    if (!recibeL || !recibeN)
                    {
                        List<string> bSinAlim = new List<string>();
                        if (!recibeL) bSinAlim.Add(ObtenerCodigoBorneArgentino(entradasL[c]));
                        if (!recibeN) bSinAlim.Add(ObtenerCodigoBorneArgentino(entradasN[c]));

                        string faltante = (!recibeL && !recibeN) ? "Fase (L) y Neutro (N)"
                            : (!recibeL ? "Fase (L)" : "Neutro (N)");

                        hallazgos.Add(new HallazgoCableadoAEA(
                            CodigoHallazgoCableadoAEA.CircuitoSinAlimentar,
                            SeveridadHallazgoAEA.ErrorNormativo,
                            "Circuito " + nombresCircuitos[c] + " sin alimentar: falta continuidad de " + faltante
                                + " desde la salida del Disyuntor Diferencial.",
                            bSinAlim));
                    }
                }
            }

            // 3. Verificar Puesta a Tierra (PAT / PE) hacia los 3 circuitos terminales
            int[] ufSoloCables = ConstruirUnionFind(lista, false, false, false, false, false);
            PuntoConexionObra220V[] salidasPat = new PuntoConexionObra220V[]
            {
                PuntoConexionObra220V.SalidaPAT_C1,
                PuntoConexionObra220V.SalidaPAT_C2,
                PuntoConexionObra220V.SalidaPAT_C3
            };
            List<string> patFaltantes = new List<string>();
            for (int c = 0; c < 3; c++)
            {
                if (!MismoGrupo(ufSoloCables, PuntoConexionObra220V.BorneraPAT, salidasPat[c]))
                {
                    patFaltantes.Add(ObtenerCodigoBorneArgentino(salidasPat[c]));
                }
            }

            bool patCompleta = patFaltantes.Count == 0;
            if (!patCompleta)
            {
                hallazgos.Add(new HallazgoCableadoAEA(
                    CodigoHallazgoCableadoAEA.FaltaPuestaATierra,
                    SeveridadHallazgoAEA.CriticoSeguridad,
                    "Falta Puesta a Tierra (PAT / PE) en " + patFaltantes.Count
                        + " circuito(s): conectá la Bornera PAT / PE hacia las bajadas PAT de C1, C2 y C3 con conductor Verde-Amarillo (>= 2,5 mm²).",
                    patFaltantes));
            }

            // 4. Evaluar color IRAM 2183 y coordinación térmica In <= Iz por cada cable tendido
            for (int i = 0; i < lista.Count; i++)
            {
                ConexionCable220V cable = lista[i];
                EvaluarColorIRAMCable(cable, hallazgos);
                EvaluarCoordinacionTermicaCable(cable, i, lista, esp, calibresSeleccionados, hallazgos);
            }

            bool aprobado = !hayCorto && hallazgos.Count == 0;
            string resumen = aprobado
                ? "✓ Cableado normativo AEA 90364 / IRAM 2183 aprobado: cabecera 4,0 mm², protección diferencial 30 mA en C1/C2/C3, secciones coordinadas y PAT completa."
                : hallazgos[0].DescripcionTecnica;

            return new ResultadoValidacionCableado220V(
                aprobado,
                hayCorto,
                moduloCorto,
                tieneBypass,
                patCompleta,
                energizados,
                protegidosDiff,
                hallazgos,
                resumen);
        }

        private static void ValidarCalibresObra(
            EspecificacionObra220V esp,
            IReadOnlyDictionary<ModuloTablero220V, CalibreTermica220V> calibres,
            List<HallazgoCableadoAEA> hallazgos)
        {
            ModuloTablero220V[] verificar = new ModuloTablero220V[]
            {
                ModuloTablero220V.PiaGeneral,
                ModuloTablero220V.PiaC1Iluminacion,
                ModuloTablero220V.PiaC2Tomas,
                ModuloTablero220V.PiaC3Taller
            };

            for (int i = 0; i < verificar.Length; i++)
            {
                ModuloTablero220V mod = verificar[i];
                CalibreTermica220V requerido = esp.ObtenerCalibreRequerido(mod);
                if (calibres.TryGetValue(mod, out CalibreTermica220V elegido) && elegido != requerido)
                {
                    hallazgos.Add(new HallazgoCableadoAEA(
                        CodigoHallazgoCableadoAEA.CalibreProteccionInadecuado,
                        SeveridadHallazgoAEA.ErrorNormativo,
                        "Calibre fuera de especificación AEA 90364 en " + CatalogoTextosMonofasico220V.ObtenerNombreModulo(mod)
                            + ": elegiste " + elegido + " cuando la ficha de vivienda exige " + requerido + ".",
                        new string[] { ObtenerCodigoModuloArgentino(mod) }));
                }
            }
        }

        private static void EvaluarColorIRAMCable(ConexionCable220V cable, List<HallazgoCableadoAEA> hallazgos)
        {
            bool aL = EsPuntoFase(cable.Origen);
            bool bL = EsPuntoFase(cable.Destino);
            bool aN = EsPuntoNeutro(cable.Origen);
            bool bN = EsPuntoNeutro(cable.Destino);
            bool aPat = EsPuntoPAT(cable.Origen);
            bool bPat = EsPuntoPAT(cable.Destino);

            string[] bornes = new string[]
            {
                ObtenerCodigoBorneArgentino(cable.Origen),
                ObtenerCodigoBorneArgentino(cable.Destino)
            };

            if (aL && bL && cable.Color != ColorConductorIRAM.MarronFase)
            {
                hallazgos.Add(new HallazgoCableadoAEA(
                    CodigoHallazgoCableadoAEA.ColorIramIncorrecto,
                    SeveridadHallazgoAEA.Observacion,
                    "Norma IRAM 2183: el tramo de Fase (L) entre " + bornes[0] + " y " + bornes[1]
                        + " usa color " + ObtenerEtiquetaColorIRAM(cable.Color) + " en lugar de Marrón (Fase L).",
                    bornes));
            }
            else if (aN && bN && cable.Color != ColorConductorIRAM.CelesteNeutro)
            {
                hallazgos.Add(new HallazgoCableadoAEA(
                    CodigoHallazgoCableadoAEA.ColorIramIncorrecto,
                    SeveridadHallazgoAEA.Observacion,
                    "Norma IRAM 2183: el tramo de Neutro (N) entre " + bornes[0] + " y " + bornes[1]
                        + " usa color " + ObtenerEtiquetaColorIRAM(cable.Color) + " en lugar de Celeste (Neutro N).",
                    bornes));
            }
            else if ((aPat || bPat) && !(aL || bL) && cable.Color != ColorConductorIRAM.VerdeAmarilloPAT)
            {
                hallazgos.Add(new HallazgoCableadoAEA(
                    CodigoHallazgoCableadoAEA.ColorIramIncorrecto,
                    SeveridadHallazgoAEA.ErrorNormativo,
                    "Norma IRAM 2183: todo conductor de Puesta a Tierra (PAT / PE) entre " + bornes[0] + " y " + bornes[1]
                        + " debe ser exclusivamente Verde-Amarillo.",
                    bornes));
            }
        }

        private static void EvaluarCoordinacionTermicaCable(
            ConexionCable220V cable,
            int indiceCable,
            IReadOnlyList<ConexionCable220V> todos,
            EspecificacionObra220V esp,
            IReadOnlyDictionary<ModuloTablero220V, CalibreTermica220V>? calibres,
            List<HallazgoCableadoAEA> hallazgos)
        {
            // Si es un cable en cortocircuito directo L-N o L-PAT ya fue reportado como CortocircuitoPorCableado
            if ((EsPuntoFase(cable.Origen) && (EsPuntoNeutro(cable.Destino) || EsPuntoPAT(cable.Destino)))
                || (EsPuntoFase(cable.Destino) && (EsPuntoNeutro(cable.Origen) || EsPuntoPAT(cable.Origen))))
            {
                return;
            }

            string[] bornes = new string[]
            {
                ObtenerCodigoBorneArgentino(cable.Origen),
                ObtenerCodigoBorneArgentino(cable.Destino)
            };

            // 1. Tramo PAT / PE (AEA 90364-7-770 exige sección mínima 2,5 mm²)
            if (EsPuntoPAT(cable.Origen) && EsPuntoPAT(cable.Destino))
            {
                if (cable.Seccion < esp.SeccionMinimaPAT)
                {
                    hallazgos.Add(new HallazgoCableadoAEA(
                        CodigoHallazgoCableadoAEA.CoordinacionTermicaInvalida,
                        SeveridadHallazgoAEA.ErrorNormativo,
                        "Sección insuficiente en conductor PAT / PE (" + ObtenerEtiquetaSeccion(cable.Seccion)
                            + "): AEA 90364-7-770 exige al menos " + ObtenerEtiquetaSeccion(esp.SeccionMinimaPAT) + " para Puesta a Tierra.",
                        bornes));
                }
                return;
            }

            // 2. Determinar calibre nominal de protección (In) y sección mínima normativa para este tramo
            int calibreNominalA = 0;
            SeccionConductorMm2 seccionMinima = SeccionConductorMm2.Seccion1_5;
            string etiquetaProteccion = string.Empty;

            bool tocaCabecera = EsPuntoCabeceraGeneralODisyuntorEntrada(cable.Origen)
                || EsPuntoCabeceraGeneralODisyuntorEntrada(cable.Destino);

            if (tocaCabecera)
            {
                CalibreTermica220V calGen = ObtenerCalibreEfectivo(ModuloTablero220V.PiaGeneral, esp, calibres);
                calibreNominalA = (int)calGen;
                seccionMinima = esp.SeccionMinimaGeneral;
                etiquetaProteccion = "ITM General " + calGen;
            }
            else
            {
                // Determinar qué circuitos terminales C1/C2/C3 toca o alimenta este cable (soporta estrella y guirnalda)
                bool[] depende = ObtenerCircuitosAfectadosPorCable(cable, indiceCable, todos);
                ModuloTablero220V[] mods = new ModuloTablero220V[]
                {
                    ModuloTablero220V.PiaC1Iluminacion,
                    ModuloTablero220V.PiaC2Tomas,
                    ModuloTablero220V.PiaC3Taller
                };
                string[] etiquetas = new string[] { "Térmica C1", "Térmica C2", "Térmica C3" };

                for (int c = 0; c < 3; c++)
                {
                    if (!depende[c]) continue;
                    CalibreTermica220V calC = ObtenerCalibreEfectivo(mods[c], esp, calibres);
                    SeccionConductorMm2 secC = esp.ObtenerSeccionMinimaCircuito(mods[c]);
                    if ((int)calC > calibreNominalA)
                    {
                        calibreNominalA = (int)calC;
                        etiquetaProteccion = etiquetas[c] + " (" + calC + ")";
                    }
                    if (secC > seccionMinima)
                    {
                        seccionMinima = secC;
                    }
                }

                if (calibreNominalA == 0)
                {
                    CalibreTermica220V calGen = ObtenerCalibreEfectivo(ModuloTablero220V.PiaGeneral, esp, calibres);
                    calibreNominalA = (int)calGen;
                    seccionMinima = esp.SeccionMinimaGeneral;
                    etiquetaProteccion = "ITM General " + calGen;
                }
            }

            double izCable = ObtenerCorrienteAdmisible(cable.Seccion);
            if (calibreNominalA > izCable || cable.Seccion < seccionMinima)
            {
                hallazgos.Add(new HallazgoCableadoAEA(
                    CodigoHallazgoCableadoAEA.CoordinacionTermicaInvalida,
                    SeveridadHallazgoAEA.ErrorNormativo,
                    "Coordinación térmica inválida (AEA 90364) en " + bornes[0] + " ↔ " + bornes[1]
                        + ": conductor de " + ObtenerEtiquetaSeccion(cable.Seccion) + " (Iz = " + izCable + " A) "
                        + "subdimensionado para " + etiquetaProteccion + " (requiere >= " + ObtenerEtiquetaSeccion(seccionMinima)
                        + "); existe riesgo de sobrecalentamiento e incendio del conductor.",
                    bornes));
            }
        }

        private static bool[] ObtenerCircuitosAfectadosPorCable(
            ConexionCable220V cable,
            int indiceCable,
            IReadOnlyList<ConexionCable220V> todos)
        {
            bool[] afectados = new bool[3];
            MarcarSiTocaCircuito(cable.Origen, afectados);
            MarcarSiTocaCircuito(cable.Destino, afectados);

            // Prueba de corte: si quitar este cable desconecta un circuito de la salida del Disyuntor o ITM General,
            // entonces este cable actúa como troncal/guirnalda para ese circuito y debe soportar su sección.
            bool esFase = EsPuntoFase(cable.Origen) && EsPuntoFase(cable.Destino);
            bool esNeutro = EsPuntoNeutro(cable.Origen) && EsPuntoNeutro(cable.Destino);
            if (!esFase && !esNeutro)
            {
                return afectados;
            }

            PuntoConexionObra220V fuente = esFase ? PuntoConexionObra220V.ItmGeneral_SalidaL : PuntoConexionObra220V.ItmGeneral_SalidaN;
            PuntoConexionObra220V[] entradas = esFase
                ? new PuntoConexionObra220V[] { PuntoConexionObra220V.TermicaC1_EntradaL, PuntoConexionObra220V.TermicaC2_EntradaL, PuntoConexionObra220V.TermicaC3_EntradaL }
                : new PuntoConexionObra220V[] { PuntoConexionObra220V.TermicaC1_EntradaN, PuntoConexionObra220V.TermicaC2_EntradaN, PuntoConexionObra220V.TermicaC3_EntradaN };

            int[] ufCon = ConstruirUnionFindExcluyendo(todos, -1, true, true);
            int[] ufSin = ConstruirUnionFindExcluyendo(todos, indiceCable, true, true);

            for (int c = 0; c < 3; c++)
            {
                if (MismoGrupo(ufCon, fuente, entradas[c]) && !MismoGrupo(ufSin, fuente, entradas[c]))
                {
                    afectados[c] = true;
                }
            }

            return afectados;
        }

        private static void MarcarSiTocaCircuito(PuntoConexionObra220V p, bool[] afectados)
        {
            int id = (int)p;
            if (id >= 8 && id <= 11) afectados[0] = true;
            else if (id >= 12 && id <= 15) afectados[1] = true;
            else if (id >= 16 && id <= 19) afectados[2] = true;
        }

        private static bool EsPuntoCabeceraGeneralODisyuntorEntrada(PuntoConexionObra220V p)
        {
            return p == PuntoConexionObra220V.ItmGeneral_EntradaL
                || p == PuntoConexionObra220V.ItmGeneral_EntradaN
                || p == PuntoConexionObra220V.ItmGeneral_SalidaL
                || p == PuntoConexionObra220V.ItmGeneral_SalidaN
                || p == PuntoConexionObra220V.Disyuntor_EntradaL
                || p == PuntoConexionObra220V.Disyuntor_EntradaN;
        }

        private static CalibreTermica220V ObtenerCalibreEfectivo(
            ModuloTablero220V modulo,
            EspecificacionObra220V esp,
            IReadOnlyDictionary<ModuloTablero220V, CalibreTermica220V>? calibres)
        {
            if (calibres != null && calibres.TryGetValue(modulo, out CalibreTermica220V cal))
            {
                return cal;
            }

            return esp.ObtenerCalibreRequerido(modulo);
        }

        private static ModuloTablero220V? DeterminarTermicaTerminalEnCorto(IReadOnlyList<ConexionCable220V> cables)
        {
            bool cortoC1 = ExisteCortoConSubconjunto(cables, true, false, false);
            bool cortoC2 = ExisteCortoConSubconjunto(cables, false, true, false);
            bool cortoC3 = ExisteCortoConSubconjunto(cables, false, false, true);

            int cantidad = (cortoC1 ? 1 : 0) + (cortoC2 ? 1 : 0) + (cortoC3 ? 1 : 0);
            if (cantidad == 1)
            {
                if (cortoC1) return ModuloTablero220V.PiaC1Iluminacion;
                if (cortoC2) return ModuloTablero220V.PiaC2Tomas;
                if (cortoC3) return ModuloTablero220V.PiaC3Taller;
            }

            return ModuloTablero220V.PiaGeneral;
        }

        private static bool ExisteCortoConSubconjunto(IReadOnlyList<ConexionCable220V> cables, bool c1, bool c2, bool c3)
        {
            int[] uf = ConstruirUnionFind(cables, true, true, c1, c2, c3);
            return MismoGrupo(uf, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.ItmGeneral_EntradaN)
                || MismoGrupo(uf, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.BorneraPAT);
        }

        private static int[] ConstruirUnionFind(
            IReadOnlyList<ConexionCable220V> cables,
            bool generalCerrada,
            bool disyuntorCerrado,
            bool c1Cerrada,
            bool c2Cerrada,
            bool c3Cerrada)
        {
            int[] padre = new int[TotalPuntosConexion];
            for (int i = 0; i < TotalPuntosConexion; i++) padre[i] = i;

            if (generalCerrada)
            {
                Unir(padre, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.ItmGeneral_SalidaL);
                Unir(padre, PuntoConexionObra220V.ItmGeneral_EntradaN, PuntoConexionObra220V.ItmGeneral_SalidaN);
            }
            if (disyuntorCerrado)
            {
                Unir(padre, PuntoConexionObra220V.Disyuntor_EntradaL, PuntoConexionObra220V.Disyuntor_SalidaL);
                Unir(padre, PuntoConexionObra220V.Disyuntor_EntradaN, PuntoConexionObra220V.Disyuntor_SalidaN);
            }
            if (c1Cerrada)
            {
                Unir(padre, PuntoConexionObra220V.TermicaC1_EntradaL, PuntoConexionObra220V.TermicaC1_SalidaL);
                Unir(padre, PuntoConexionObra220V.TermicaC1_EntradaN, PuntoConexionObra220V.TermicaC1_SalidaN);
            }
            if (c2Cerrada)
            {
                Unir(padre, PuntoConexionObra220V.TermicaC2_EntradaL, PuntoConexionObra220V.TermicaC2_SalidaL);
                Unir(padre, PuntoConexionObra220V.TermicaC2_EntradaN, PuntoConexionObra220V.TermicaC2_SalidaN);
            }
            if (c3Cerrada)
            {
                Unir(padre, PuntoConexionObra220V.TermicaC3_EntradaL, PuntoConexionObra220V.TermicaC3_SalidaL);
                Unir(padre, PuntoConexionObra220V.TermicaC3_EntradaN, PuntoConexionObra220V.TermicaC3_SalidaN);
            }

            for (int i = 0; i < cables.Count; i++)
            {
                Unir(padre, cables[i].Origen, cables[i].Destino);
            }

            return padre;
        }

        private static int[] ConstruirUnionFindExcluyendo(
            IReadOnlyList<ConexionCable220V> cables,
            int indiceExcluido,
            bool generalCerrada,
            bool disyuntorCerrado)
        {
            int[] padre = new int[TotalPuntosConexion];
            for (int i = 0; i < TotalPuntosConexion; i++) padre[i] = i;

            if (generalCerrada)
            {
                Unir(padre, PuntoConexionObra220V.ItmGeneral_EntradaL, PuntoConexionObra220V.ItmGeneral_SalidaL);
                Unir(padre, PuntoConexionObra220V.ItmGeneral_EntradaN, PuntoConexionObra220V.ItmGeneral_SalidaN);
            }
            if (disyuntorCerrado)
            {
                Unir(padre, PuntoConexionObra220V.Disyuntor_EntradaL, PuntoConexionObra220V.Disyuntor_SalidaL);
                Unir(padre, PuntoConexionObra220V.Disyuntor_EntradaN, PuntoConexionObra220V.Disyuntor_SalidaN);
            }

            for (int i = 0; i < cables.Count; i++)
            {
                if (i == indiceExcluido) continue;
                Unir(padre, cables[i].Origen, cables[i].Destino);
            }

            return padre;
        }

        private static int BuscarRaiz(int[] padre, int x)
        {
            while (padre[x] != x)
            {
                padre[x] = padre[padre[x]];
                x = padre[x];
            }
            return x;
        }

        private static void Unir(int[] padre, PuntoConexionObra220V a, PuntoConexionObra220V b)
        {
            int ra = BuscarRaiz(padre, (int)a);
            int rb = BuscarRaiz(padre, (int)b);
            if (ra != rb)
            {
                padre[ra] = rb;
            }
        }

        private static bool MismoGrupo(int[] padre, PuntoConexionObra220V a, PuntoConexionObra220V b)
        {
            return BuscarRaiz(padre, (int)a) == BuscarRaiz(padre, (int)b);
        }
    }
}
