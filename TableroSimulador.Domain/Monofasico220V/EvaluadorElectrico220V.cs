#nullable enable
using System;
using System.Collections.Generic;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Evaluador eléctrico físico real de la topología monofásica 220 V ~ 50 Hz (AEA 90364 / IRAM 2183).
    /// Propaga Fase (220 V), Neutro (0 V) y Puesta a Tierra (PAT / PE 0 V) desde entrada (lado línea) hacia salida (lado carga),
    /// resuelve disparos instantáneos del Disyuntor por fuga a tierra, disparos magnéticos selectivos de Térmica C3 por cortocircuito,
    /// fallas de neutro cortado en C2 y contacto interno abierto en C1, además del grafo real de continuidad.
    /// </summary>
    public sealed class EvaluadorElectrico220V
    {
        public const double TensionNominalFaseVolts = 220.0;
        public const int TotalBornes = 21;

        private readonly EstadoElectricoBorne[] _estadosBornes = new EstadoElectricoBorne[TotalBornes];
        private readonly int[] _bufferUnionFind = new int[TotalBornes];

        public bool UltimoDisparoDiferencial { get; private set; }
        public bool UltimoDisparoCortocircuitoC3 { get; private set; }

        public EvaluadorElectrico220V()
        {
            for (int i = 0; i < TotalBornes; i++)
            {
                _estadosBornes[i] = new EstadoElectricoBorne((BorneMonofasicoId)i, false, false, false, 0.0);
            }
        }

        /// <summary>
        /// Evalúa la propagación eléctrica real del tablero sin asignar memoria en el heap.
        /// Devuelve <c>true</c> si se produjo un disparo automático (Disyuntor por fuga a tierra o Térmica C3 por cortocircuito).
        /// </summary>
        public bool Evaluar(
            Dictionary<ModuloTablero220V, EstadoLlave220V> llaves,
            TipoFalla220V fallaActiva,
            bool fallaReparada)
        {
            if (llaves == null) throw new ArgumentNullException(nameof(llaves));

            UltimoDisparoDiferencial = false;
            UltimoDisparoCortocircuitoC3 = false;

            // 1. Acometida de red (siempre 220 V L / 0 V N en entrada de ITM General) y Bornera PAT / PE física (siempre 0 V)
            EstablecerBorne(BorneMonofasicoId.PiaGeneral_EntradaL, true, false, false);
            EstablecerBorne(BorneMonofasicoId.PiaGeneral_EntradaN, false, true, false);
            EstablecerBorne(BorneMonofasicoId.BarraPE, false, false, true);

            // 2. ITM General C25
            bool generalArriba = llaves[ModuloTablero220V.PiaGeneral] == EstadoLlave220V.Arriba;
            EstablecerBorne(BorneMonofasicoId.PiaGeneral_SalidaL, generalArriba, false, false);
            EstablecerBorne(BorneMonofasicoId.PiaGeneral_SalidaN, false, generalArriba, false);

            // 3. Cableado ITM General -> Entrada Disyuntor Diferencial
            bool diffInL = generalArriba;
            bool diffInN = generalArriba;
            EstablecerBorne(BorneMonofasicoId.Diferencial_EntradaL, diffInL, false, false);
            EstablecerBorne(BorneMonofasicoId.Diferencial_EntradaN, false, diffInN, false);

            // 4. Disyuntor Diferencial (ID 40A / 30mA): disparo instantáneo si hay fuga a tierra activa en C2
            bool diffArriba = llaves[ModuloTablero220V.Diferencial] == EstadoLlave220V.Arriba;
            bool c2Arriba = llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Arriba;

            if (fallaActiva == TipoFalla220V.FugaTierraC2 && !fallaReparada
                && diffInL && diffInN && diffArriba && c2Arriba)
            {
                llaves[ModuloTablero220V.Diferencial] = EstadoLlave220V.Disparada;
                diffArriba = false;
                UltimoDisparoDiferencial = true;
            }

            // 5. Salida Disyuntor Diferencial y peine de distribución hacia C1, C2 y C3
            bool busSupL = diffArriba && diffInL;
            bool busSupN = diffArriba && diffInN;

            EstablecerBorne(BorneMonofasicoId.Diferencial_SalidaL, busSupL, false, false);
            EstablecerBorne(BorneMonofasicoId.Diferencial_SalidaN, false, busSupN, false);

            EstablecerBorne(BorneMonofasicoId.PiaC1_EntradaL, busSupL, false, false);
            EstablecerBorne(BorneMonofasicoId.PiaC1_EntradaN, false, busSupN, false);
            EstablecerBorne(BorneMonofasicoId.PiaC2_EntradaL, busSupL, false, false);
            EstablecerBorne(BorneMonofasicoId.PiaC2_EntradaN, false, busSupN, false);
            EstablecerBorne(BorneMonofasicoId.PiaC3_EntradaL, busSupL, false, false);
            EstablecerBorne(BorneMonofasicoId.PiaC3_EntradaN, false, busSupN, false);

            // 6. Térmica C1 Iluminación (IUG C10): si tiene contacto interno de fase abierto, SalidaL queda en 0 V
            bool c1Arriba = llaves[ModuloTablero220V.PiaC1Iluminacion] == EstadoLlave220V.Arriba;
            bool c1ContactoFaseSano = !(fallaActiva == TipoFalla220V.TermicaC1Danada && !fallaReparada);
            EstablecerBorne(BorneMonofasicoId.PiaC1_SalidaL, c1Arriba && c1ContactoFaseSano && busSupL, false, false);
            EstablecerBorne(BorneMonofasicoId.PiaC1_SalidaN, false, c1Arriba && busSupN, false);

            // 7. Térmica C2 Tomas (TUG C16): si el neutro está cortado en salida, SalidaL tiene 220 V pero SalidaN queda flotante
            bool c2NeutroSano = !(fallaActiva == TipoFalla220V.NeutroCortadoC2 && !fallaReparada);
            EstablecerBorne(BorneMonofasicoId.PiaC2_SalidaL, c2Arriba && busSupL, false, false);
            EstablecerBorne(BorneMonofasicoId.PiaC2_SalidaN, false, c2Arriba && c2NeutroSano && busSupN, false);

            // 8. Térmica C3 Taller (TUE C20): ante cortocircuito franco dispara instantáneamente solo C3 (Disyuntor NO salta)
            bool c3Arriba = llaves[ModuloTablero220V.PiaC3Taller] == EstadoLlave220V.Arriba;
            if (fallaActiva == TipoFalla220V.CortocircuitoC3 && !fallaReparada
                && busSupL && busSupN && c3Arriba)
            {
                llaves[ModuloTablero220V.PiaC3Taller] = EstadoLlave220V.Disparada;
                c3Arriba = false;
                UltimoDisparoCortocircuitoC3 = true;
            }

            EstablecerBorne(BorneMonofasicoId.PiaC3_SalidaL, c3Arriba && busSupL, false, false);
            EstablecerBorne(BorneMonofasicoId.PiaC3_SalidaN, false, c3Arriba && busSupN, false);

            return UltimoDisparoDiferencial || UltimoDisparoCortocircuitoC3;
        }

        public EstadoElectricoBorne ObtenerEstadoBorne(BorneMonofasicoId borne)
        {
            int indice = (int)borne;
            if (indice < 0 || indice >= TotalBornes)
            {
                throw new ArgumentOutOfRangeException(nameof(borne), "El borne indicado no existe en el tablero.");
            }

            return _estadosBornes[indice];
        }

        /// <summary>
        /// Calcula la diferencia de potencial alterna real (en V~) entre dos bornes del tablero.
        /// </summary>
        public double CalcularDiferenciaPotencial(BorneMonofasicoId borneA, BorneMonofasicoId borneB)
        {
            EstadoElectricoBorne eA = ObtenerEstadoBorne(borneA);
            EstadoElectricoBorne eB = ObtenerEstadoBorne(borneB);

            bool hay220V =
                (eA.TieneFase && (eB.TieneNeutro || eB.EsTierra))
                || (eB.TieneFase && (eA.TieneNeutro || eA.EsTierra));

            return hay220V ? TensionNominalFaseVolts : 0.0;
        }

        public bool CargaC1Activa
        {
            get
            {
                return ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_SalidaL).TieneFase
                    && ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_SalidaN).TieneNeutro;
            }
        }

        public bool CargaC2Activa
        {
            get
            {
                return ObtenerEstadoBorne(BorneMonofasicoId.PiaC2_SalidaL).TieneFase
                    && ObtenerEstadoBorne(BorneMonofasicoId.PiaC2_SalidaN).TieneNeutro;
            }
        }

        public bool CargaC3Activa
        {
            get
            {
                return ObtenerEstadoBorne(BorneMonofasicoId.PiaC3_SalidaL).TieneFase
                    && ObtenerEstadoBorne(BorneMonofasicoId.PiaC3_SalidaN).TieneNeutro;
            }
        }

        /// <summary>
        /// Calcula si existe un camino metálico cerrado real entre dos bornes (usado por el modo Continuidad sin tensión).
        /// </summary>
        public bool ExisteCaminoContinuidad(
            BorneMonofasicoId borneA,
            BorneMonofasicoId borneB,
            Dictionary<ModuloTablero220V, EstadoLlave220V> llaves,
            TipoFalla220V fallaActiva,
            bool fallaReparada)
        {
            if (borneA == borneB)
            {
                return true;
            }

            int[] padre = _bufferUnionFind;
            for (int i = 0; i < TotalBornes; i++)
            {
                padre[i] = i;
            }

            // Puentes y peines fijos del cableado interno del tablero
            Unir(padre, BorneMonofasicoId.PiaGeneral_SalidaL, BorneMonofasicoId.Diferencial_EntradaL);
            Unir(padre, BorneMonofasicoId.PiaGeneral_SalidaN, BorneMonofasicoId.Diferencial_EntradaN);

            Unir(padre, BorneMonofasicoId.Diferencial_SalidaL, BorneMonofasicoId.PiaC1_EntradaL);
            Unir(padre, BorneMonofasicoId.Diferencial_SalidaL, BorneMonofasicoId.PiaC2_EntradaL);
            Unir(padre, BorneMonofasicoId.Diferencial_SalidaL, BorneMonofasicoId.PiaC3_EntradaL);

            Unir(padre, BorneMonofasicoId.Diferencial_SalidaN, BorneMonofasicoId.PiaC1_EntradaN);
            Unir(padre, BorneMonofasicoId.Diferencial_SalidaN, BorneMonofasicoId.PiaC2_EntradaN);
            Unir(padre, BorneMonofasicoId.Diferencial_SalidaN, BorneMonofasicoId.PiaC3_EntradaN);

            // Contactos internos de las llaves cuando están cerradas (Arriba)
            if (llaves[ModuloTablero220V.PiaGeneral] == EstadoLlave220V.Arriba)
            {
                Unir(padre, BorneMonofasicoId.PiaGeneral_EntradaL, BorneMonofasicoId.PiaGeneral_SalidaL);
                Unir(padre, BorneMonofasicoId.PiaGeneral_EntradaN, BorneMonofasicoId.PiaGeneral_SalidaN);
            }

            if (llaves[ModuloTablero220V.Diferencial] == EstadoLlave220V.Arriba)
            {
                Unir(padre, BorneMonofasicoId.Diferencial_EntradaL, BorneMonofasicoId.Diferencial_SalidaL);
                Unir(padre, BorneMonofasicoId.Diferencial_EntradaN, BorneMonofasicoId.Diferencial_SalidaN);
            }

            if (llaves[ModuloTablero220V.PiaC1Iluminacion] == EstadoLlave220V.Arriba)
            {
                Unir(padre, BorneMonofasicoId.PiaC1_EntradaN, BorneMonofasicoId.PiaC1_SalidaN);
                bool c1ContactoFaseSano = !(fallaActiva == TipoFalla220V.TermicaC1Danada && !fallaReparada);
                if (c1ContactoFaseSano)
                {
                    Unir(padre, BorneMonofasicoId.PiaC1_EntradaL, BorneMonofasicoId.PiaC1_SalidaL);
                }
            }

            if (llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Arriba)
            {
                Unir(padre, BorneMonofasicoId.PiaC2_EntradaL, BorneMonofasicoId.PiaC2_SalidaL);
                bool c2NeutroSano = !(fallaActiva == TipoFalla220V.NeutroCortadoC2 && !fallaReparada);
                if (c2NeutroSano)
                {
                    Unir(padre, BorneMonofasicoId.PiaC2_EntradaN, BorneMonofasicoId.PiaC2_SalidaN);
                }
            }

            if (llaves[ModuloTablero220V.PiaC3Taller] == EstadoLlave220V.Arriba)
            {
                Unir(padre, BorneMonofasicoId.PiaC3_EntradaL, BorneMonofasicoId.PiaC3_SalidaL);
                Unir(padre, BorneMonofasicoId.PiaC3_EntradaN, BorneMonofasicoId.PiaC3_SalidaN);
            }

            // En cortocircuito franco en C3, el lado carga de C3 presenta camino directo entre Salida L y Salida N
            if (fallaActiva == TipoFalla220V.CortocircuitoC3 && !fallaReparada)
            {
                Unir(padre, BorneMonofasicoId.PiaC3_SalidaL, BorneMonofasicoId.PiaC3_SalidaN);
            }

            return BuscarRaiz(padre, (int)borneA) == BuscarRaiz(padre, (int)borneB);
        }

        public static BorneMonofasicoId ObtenerBorneEntradaL(ModuloTablero220V modulo)
        {
            switch (modulo)
            {
                case ModuloTablero220V.PiaGeneral: return BorneMonofasicoId.PiaGeneral_EntradaL;
                case ModuloTablero220V.Diferencial: return BorneMonofasicoId.Diferencial_EntradaL;
                case ModuloTablero220V.PiaC1Iluminacion: return BorneMonofasicoId.PiaC1_EntradaL;
                case ModuloTablero220V.PiaC2Tomas: return BorneMonofasicoId.PiaC2_EntradaL;
                case ModuloTablero220V.PiaC3Taller: return BorneMonofasicoId.PiaC3_EntradaL;
                default: throw new ArgumentOutOfRangeException(nameof(modulo));
            }
        }

        public static bool EsBorneFase(BorneMonofasicoId borne)
        {
            return borne == BorneMonofasicoId.PiaGeneral_EntradaL
                || borne == BorneMonofasicoId.PiaGeneral_SalidaL
                || borne == BorneMonofasicoId.Diferencial_EntradaL
                || borne == BorneMonofasicoId.Diferencial_SalidaL
                || borne == BorneMonofasicoId.PiaC1_EntradaL
                || borne == BorneMonofasicoId.PiaC1_SalidaL
                || borne == BorneMonofasicoId.PiaC2_EntradaL
                || borne == BorneMonofasicoId.PiaC2_SalidaL
                || borne == BorneMonofasicoId.PiaC3_EntradaL
                || borne == BorneMonofasicoId.PiaC3_SalidaL;
        }

        public static bool EsBorneNeutro(BorneMonofasicoId borne)
        {
            return borne == BorneMonofasicoId.PiaGeneral_EntradaN
                || borne == BorneMonofasicoId.PiaGeneral_SalidaN
                || borne == BorneMonofasicoId.Diferencial_EntradaN
                || borne == BorneMonofasicoId.Diferencial_SalidaN
                || borne == BorneMonofasicoId.PiaC1_EntradaN
                || borne == BorneMonofasicoId.PiaC1_SalidaN
                || borne == BorneMonofasicoId.PiaC2_EntradaN
                || borne == BorneMonofasicoId.PiaC2_SalidaN
                || borne == BorneMonofasicoId.PiaC3_EntradaN
                || borne == BorneMonofasicoId.PiaC3_SalidaN;
        }

        private void EstablecerBorne(BorneMonofasicoId borne, bool tieneFase, bool tieneNeutro, bool esTierra)
        {
            double potencial = tieneFase ? TensionNominalFaseVolts : 0.0;
            _estadosBornes[(int)borne].Actualizar(tieneFase, tieneNeutro, esTierra, potencial);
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

        private static void Unir(int[] padre, BorneMonofasicoId a, BorneMonofasicoId b)
        {
            int ra = BuscarRaiz(padre, (int)a);
            int rb = BuscarRaiz(padre, (int)b);
            if (ra != rb)
            {
                padre[ra] = rb;
            }
        }
    }
}
