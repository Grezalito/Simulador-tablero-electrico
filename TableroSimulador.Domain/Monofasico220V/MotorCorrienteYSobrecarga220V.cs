#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Artefacto domiciliario conmutable asociado a uno de los 3 circuitos terminales (220 V ~ 50 Hz).
    /// </summary>
    public sealed class ArtefactoDomiciliario220V
    {
        public int Indice { get; }
        public string Id { get; }
        public ModuloTablero220V Circuito { get; }
        public string Nombre { get; }
        public double PotenciaWatts { get; }
        public double CorrienteAmperes { get; }
        public bool EncendidoPorDefecto { get; }

        public ArtefactoDomiciliario220V(
            int indice,
            string id,
            ModuloTablero220V circuito,
            string nombre,
            double potenciaWatts,
            double corrienteAmperes,
            bool encendidoPorDefecto)
        {
            Indice = indice;
            Id = id ?? string.Empty;
            Circuito = circuito;
            Nombre = nombre ?? string.Empty;
            PotenciaWatts = potenciaWatts;
            CorrienteAmperes = corrienteAmperes;
            EncendidoPorDefecto = encendidoPorDefecto;
        }
    }

    /// <summary>
    /// Catálogo oficial de cargas domiciliarias reales del Módulo 1 (220 V ~ 50 Hz · AEA 90364).
    /// </summary>
    public static class CatalogoCargas220V
    {
        public const int TotalArtefactos = 7;

        public const int IndiceC1LucesLed = 0;
        public const int IndiceC1ReflectoresPatio = 1;
        public const int IndiceC2Heladera = 2;
        public const int IndiceC2HornoElectrico = 3;
        public const int IndiceC2Caloventor = 4;
        public const int IndiceC3AmoladoraBanco = 5;
        public const int IndiceC3SoldadoraInverter = 6;

        public static readonly ArtefactoDomiciliario220V[] Artefactos = new ArtefactoDomiciliario220V[]
        {
            new ArtefactoDomiciliario220V(0, "c1_luces_led", ModuloTablero220V.PiaC1Iluminacion, "Luces LED Vivienda", 400.0, 1.8, true),
            new ArtefactoDomiciliario220V(1, "c1_reflectores_patio", ModuloTablero220V.PiaC1Iluminacion, "Reflectores Patio", 530.0, 2.4, false),
            new ArtefactoDomiciliario220V(2, "c2_heladera", ModuloTablero220V.PiaC2Tomas, "Heladera", 550.0, 2.5, true),
            new ArtefactoDomiciliario220V(3, "c2_horno_electrico", ModuloTablero220V.PiaC2Tomas, "Horno Eléctrico", 2310.0, 10.5, false),
            new ArtefactoDomiciliario220V(4, "c2_caloventor", ModuloTablero220V.PiaC2Tomas, "Caloventor", 1980.0, 9.0, false),
            new ArtefactoDomiciliario220V(5, "c3_amoladora_banco", ModuloTablero220V.PiaC3Taller, "Amoladora de Banco", 1210.0, 5.5, true),
            new ArtefactoDomiciliario220V(6, "c3_soldadora_inverter", ModuloTablero220V.PiaC3Taller, "Soldadora Inverter", 2970.0, 13.5, false)
        };

        public static double ObtenerCorrienteNominalProteccion(ModuloTablero220V modulo)
        {
            switch (modulo)
            {
                case ModuloTablero220V.PiaGeneral: return 25.0;
                case ModuloTablero220V.Diferencial: return 40.0;
                case ModuloTablero220V.PiaC1Iluminacion: return 10.0;
                case ModuloTablero220V.PiaC2Tomas: return 16.0;
                case ModuloTablero220V.PiaC3Taller: return 20.0;
                default: return 16.0;
            }
        }

        public static double ObtenerCorrienteNominalPuntoPinza(PuntoPinza220V punto)
        {
            switch (punto)
            {
                case PuntoPinza220V.CabeceraGeneral: return 25.0;
                case PuntoPinza220V.CircuitoC1: return 10.0;
                case PuntoPinza220V.CircuitoC2: return 16.0;
                case PuntoPinza220V.CircuitoC3: return 20.0;
                default: return 25.0;
            }
        }

        public static string ObtenerNombreTramoPinza(PuntoPinza220V punto)
        {
            switch (punto)
            {
                case PuntoPinza220V.CabeceraGeneral: return "Cabecera ITM General (C25)";
                case PuntoPinza220V.CircuitoC1: return "Salida C1 Iluminación (IUG C10)";
                case PuntoPinza220V.CircuitoC2: return "Salida C2 Tomas (TUG C16)";
                case PuntoPinza220V.CircuitoC3: return "Salida C3 Taller (TUE C20)";
                default: return "Cabecera ITM General (C25)";
            }
        }
    }

    /// <summary>
    /// Estado de corriente y potencia instantánea de un circuito terminal (struct Zero-GC).
    /// </summary>
    public struct EstadoCargaCircuito220V
    {
        public ModuloTablero220V Circuito;
        public double CorrienteAmperes;
        public double PotenciaWatts;
        public double CorrienteNominalAmperes;
        public double PorcentajeCarga;
        public bool EnSobrecarga;
    }

    /// <summary>
    /// Estado térmico instantáneo del bimetal de una llave termomagnética terminal (struct Zero-GC).
    /// </summary>
    public struct EstadoTermicoCircuito220V
    {
        public ModuloTablero220V Circuito;
        public double CargaTermica;
        public bool EnSobrecarga;
        public bool DisparoTermicoReciente;
        public double SegundosEstimadosParaDisparo;
    }

    /// <summary>
    /// Resultado de una lectura con la Pinza Amperométrica (A~) abrazando un tramo de Fase (L).
    /// </summary>
    public sealed class ResultadoPinzaAmperometrica
    {
        public PuntoPinza220V Punto { get; }
        public string NombreTramo { get; }
        public double CorrienteAmperes { get; }
        public double CorrienteNominalProteccion { get; }
        public double PorcentajeCarga { get; }
        public bool EnSobrecarga { get; }
        public double CargaTermicaActual { get; }
        public string TextoDisplay { get; }
        public string DescripcionTecnica { get; }

        public ResultadoPinzaAmperometrica(
            PuntoPinza220V punto,
            string nombreTramo,
            double corrienteAmperes,
            double corrienteNominalProteccion,
            double porcentajeCarga,
            bool enSobrecarga,
            double cargaTermicaActual,
            string textoDisplay,
            string descripcionTecnica)
        {
            Punto = punto;
            NombreTramo = nombreTramo ?? string.Empty;
            CorrienteAmperes = corrienteAmperes;
            CorrienteNominalProteccion = corrienteNominalProteccion;
            PorcentajeCarga = porcentajeCarga;
            EnSobrecarga = enSobrecarga;
            CargaTermicaActual = cargaTermicaActual;
            TextoDisplay = textoDisplay ?? string.Empty;
            DescripcionTecnica = descripcionTecnica ?? string.Empty;
        }
    }

    /// <summary>
    /// Motor físico Zero-GC de corrientes reales (Ley de Kirchhoff) y curva de calentamiento/disparo térmico progresivo
    /// para circuitos terminales C1, C2 y C3 (220 V ~ 50 Hz).
    /// </summary>
    public sealed class EvaluadorCorrienteYSobrecarga220V
    {
        // Referencia de calibración: a k = 22A / 16A = 1.375, dispara exactamente en 8.0 segundos
        private const double FactorReferenciaSobrecorriente = 1.375;
        private const double TiempoDisparoReferenciaSegundos = 8.0;
        private const double TiempoEnfriamientoTotalSegundos = 6.0;
        private const double DenominadorJouleReferencia = (FactorReferenciaSobrecorriente * FactorReferenciaSobrecorriente) - 1.0;

        private readonly bool[] _artefactosEncendidos = new bool[CatalogoCargas220V.TotalArtefactos];
        private readonly double[] _cargaTermica = new double[3];
        private readonly bool[] _disparoTermicoReciente = new bool[3];

        public double CorrienteC1Amperes { get; private set; }
        public double CorrienteC2Amperes { get; private set; }
        public double CorrienteC3Amperes { get; private set; }
        public double CorrienteDisyuntorAmperes { get; private set; }
        public double CorrienteGeneralAmperes { get; private set; }

        public EvaluadorCorrienteYSobrecarga220V()
        {
            InicializarParaEscenario(EscenarioMonofasico220V.Nivel0_ExploracionYFlujo);
        }

        public void InicializarParaEscenario(EscenarioMonofasico220V escenario)
        {
            for (int i = 0; i < _cargaTermica.Length; i++)
            {
                _cargaTermica[i] = 0.0;
                _disparoTermicoReciente[i] = false;
            }

            if (escenario == EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica)
            {
                // C1: 1,8 A | C2: 2,5 + 10,5 + 9,0 = 22,0 A (> 16 A sobrecarga) | C3: 0,0 A -> Cabecera 23,8 A <= 25 A
                _artefactosEncendidos[CatalogoCargas220V.IndiceC1LucesLed] = true;
                _artefactosEncendidos[CatalogoCargas220V.IndiceC1ReflectoresPatio] = false;
                _artefactosEncendidos[CatalogoCargas220V.IndiceC2Heladera] = true;
                _artefactosEncendidos[CatalogoCargas220V.IndiceC2HornoElectrico] = true;
                _artefactosEncendidos[CatalogoCargas220V.IndiceC2Caloventor] = true;
                _artefactosEncendidos[CatalogoCargas220V.IndiceC3AmoladoraBanco] = false;
                _artefactosEncendidos[CatalogoCargas220V.IndiceC3SoldadoraInverter] = false;
                return;
            }

            for (int i = 0; i < CatalogoCargas220V.TotalArtefactos; i++)
            {
                _artefactosEncendidos[i] = CatalogoCargas220V.Artefactos[i].EncendidoPorDefecto;
            }
        }

        public bool EstaArtefactoEncendido(int indice)
        {
            if (indice < 0 || indice >= _artefactosEncendidos.Length) return false;
            return _artefactosEncendidos[indice];
        }

        public bool EstablecerArtefacto(int indice, bool encendido)
        {
            if (indice < 0 || indice >= _artefactosEncendidos.Length) return false;
            _artefactosEncendidos[indice] = encendido;
            return true;
        }

        public double ObtenerSumaCorrienteConectadaCircuito(ModuloTablero220V circuito)
        {
            double suma = 0.0;
            for (int i = 0; i < CatalogoCargas220V.TotalArtefactos; i++)
            {
                if (_artefactosEncendidos[i] && CatalogoCargas220V.Artefactos[i].Circuito == circuito)
                {
                    suma += CatalogoCargas220V.Artefactos[i].CorrienteAmperes;
                }
            }
            return suma;
        }

        /// <summary>
        /// Recalcula corrientes exactas por Ley de Kirchhoff sin alocar memoria.
        /// Todo circuito desenergizado o con neutro abierto tiene estrictamente 0,0 A.
        /// </summary>
        public void RecalcularCorrientes(EvaluadorElectrico220V eval)
        {
            if (eval == null) throw new ArgumentNullException(nameof(eval));

            CorrienteC1Amperes = eval.CargaC1Activa ? ObtenerSumaCorrienteConectadaCircuito(ModuloTablero220V.PiaC1Iluminacion) : 0.0;
            CorrienteC2Amperes = eval.CargaC2Activa ? ObtenerSumaCorrienteConectadaCircuito(ModuloTablero220V.PiaC2Tomas) : 0.0;
            CorrienteC3Amperes = eval.CargaC3Activa ? ObtenerSumaCorrienteConectadaCircuito(ModuloTablero220V.PiaC3Taller) : 0.0;

            CorrienteDisyuntorAmperes = CorrienteC1Amperes + CorrienteC2Amperes + CorrienteC3Amperes;
            CorrienteGeneralAmperes = CorrienteDisyuntorAmperes;
        }

        public void NotificarLlaveSubida(ModuloTablero220V modulo)
        {
            int idx = ObtenerIndiceTermico(modulo);
            if (idx < 0) return;

            _disparoTermicoReciente[idx] = false;
            // Si venía de un disparo térmico (>= 1,0), queda tibio en 0,70 para permitir restablecer tras bajar carga
            if (_cargaTermica[idx] >= 1.0)
            {
                _cargaTermica[idx] = 0.70;
            }
        }

        /// <summary>
        /// Avanza la simulación térmica de los 3 circuitos terminales (Zero-GC).
        /// Devuelve true si alguna térmica terminal alcanzó CargaTermica >= 1,0 y disparó.
        /// </summary>
        public bool AvanzarTiempo(
            float deltaSegundos,
            Dictionary<ModuloTablero220V, EstadoLlave220V> llaves,
            EvaluadorElectrico220V eval,
            out ModuloTablero220V? moduloDisparado)
        {
            moduloDisparado = null;
            if (deltaSegundos <= 0f)
            {
                return false;
            }

            double dt = deltaSegundos;
            bool huboDisparo = false;

            huboDisparo |= ActualizarCircuitoTermico(0, ModuloTablero220V.PiaC1Iluminacion, CorrienteC1Amperes, dt, llaves, ref moduloDisparado);
            huboDisparo |= ActualizarCircuitoTermico(1, ModuloTablero220V.PiaC2Tomas, CorrienteC2Amperes, dt, llaves, ref moduloDisparado);
            huboDisparo |= ActualizarCircuitoTermico(2, ModuloTablero220V.PiaC3Taller, CorrienteC3Amperes, dt, llaves, ref moduloDisparado);

            if (huboDisparo)
            {
                eval.Evaluar(llaves, TipoFalla220V.Ninguna, false);
                RecalcularCorrientes(eval);
            }

            return huboDisparo;
        }

        public EstadoCargaCircuito220V ObtenerEstadoCargaCircuito(ModuloTablero220V circuito)
        {
            double corriente = ObtenerCorrienteCircuito(circuito);
            double nominal = CatalogoCargas220V.ObtenerCorrienteNominalProteccion(circuito);
            EstadoCargaCircuito220V estado = new EstadoCargaCircuito220V();
            estado.Circuito = circuito;
            estado.CorrienteAmperes = corriente;
            estado.PotenciaWatts = Math.Round(corriente * EvaluadorElectrico220V.TensionNominalFaseVolts, 1);
            estado.CorrienteNominalAmperes = nominal;
            estado.PorcentajeCarga = nominal > 0.0 ? (corriente / nominal) * 100.0 : 0.0;
            estado.EnSobrecarga = corriente > nominal + 1e-6;
            return estado;
        }

        public EstadoTermicoCircuito220V ObtenerEstadoTermicoCircuito(ModuloTablero220V circuito)
        {
            int idx = ObtenerIndiceTermico(circuito);
            EstadoTermicoCircuito220V est = new EstadoTermicoCircuito220V();
            est.Circuito = circuito;
            if (idx < 0)
            {
                est.CargaTermica = 0.0;
                est.EnSobrecarga = false;
                est.DisparoTermicoReciente = false;
                est.SegundosEstimadosParaDisparo = double.PositiveInfinity;
                return est;
            }

            double corriente = ObtenerCorrienteCircuito(circuito);
            double nominal = CatalogoCargas220V.ObtenerCorrienteNominalProteccion(circuito);
            double k = nominal > 0.0 ? corriente / nominal : 0.0;

            est.CargaTermica = _cargaTermica[idx];
            est.EnSobrecarga = k > 1.0 + 1e-6;
            est.DisparoTermicoReciente = _disparoTermicoReciente[idx];
            if (est.EnSobrecarga)
            {
                double tasa = CalcularTasaCalentamiento(k);
                est.SegundosEstimadosParaDisparo = tasa > 0.0 ? Math.Max(0.0, (1.0 - _cargaTermica[idx]) / tasa) : double.PositiveInfinity;
            }
            else
            {
                est.SegundosEstimadosParaDisparo = double.PositiveInfinity;
            }

            return est;
        }

        public ResultadoPinzaAmperometrica MedirConPinza(PuntoPinza220V punto)
        {
            double corriente;
            double cargaTermica = 0.0;
            switch (punto)
            {
                case PuntoPinza220V.CabeceraGeneral:
                    corriente = CorrienteGeneralAmperes;
                    cargaTermica = Math.Max(_cargaTermica[0], Math.Max(_cargaTermica[1], _cargaTermica[2]));
                    break;
                case PuntoPinza220V.CircuitoC1:
                    corriente = CorrienteC1Amperes;
                    cargaTermica = _cargaTermica[0];
                    break;
                case PuntoPinza220V.CircuitoC2:
                    corriente = CorrienteC2Amperes;
                    cargaTermica = _cargaTermica[1];
                    break;
                case PuntoPinza220V.CircuitoC3:
                    corriente = CorrienteC3Amperes;
                    cargaTermica = _cargaTermica[2];
                    break;
                default:
                    corriente = CorrienteGeneralAmperes;
                    break;
            }

            double nominal = CatalogoCargas220V.ObtenerCorrienteNominalPuntoPinza(punto);
            double porcentaje = nominal > 0.0 ? (corriente / nominal) * 100.0 : 0.0;
            bool sobrecarga = corriente > nominal + 1e-6;
            string tramo = CatalogoCargas220V.ObtenerNombreTramoPinza(punto);
            string textoA = FormatearAmperes(corriente);

            string desc = sobrecarga
                ? "¡SOBRECARGA TÉRMICA! " + tramo + " circula " + textoA + " superando el calibre nominal de " + nominal.ToString("0", CultureInfo.InvariantCulture) + " A (" + Math.Round(porcentaje).ToString("0", CultureInfo.InvariantCulture) + "%)."
                : (corriente > 0.01
                    ? tramo + ": consumo normal " + textoA + " dentro del calibre nominal " + nominal.ToString("0", CultureInfo.InvariantCulture) + " A (" + Math.Round(porcentaje).ToString("0", CultureInfo.InvariantCulture) + "%)."
                    : tramo + ": 0,0 A~ (sin consumo activo o circuito desenergizado).");

            return new ResultadoPinzaAmperometrica(
                punto,
                tramo,
                corriente,
                nominal,
                porcentaje,
                sobrecarga,
                cargaTermica,
                textoA,
                desc);
        }

        public static string FormatearAmperes(double amperes)
        {
            return amperes.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " A~";
        }

        private bool ActualizarCircuitoTermico(
            int idx,
            ModuloTablero220V modulo,
            double corriente,
            double dt,
            Dictionary<ModuloTablero220V, EstadoLlave220V> llaves,
            ref ModuloTablero220V? moduloDisparado)
        {
            bool llaveArriba = llaves[modulo] == EstadoLlave220V.Arriba;
            double nominal = CatalogoCargas220V.ObtenerCorrienteNominalProteccion(modulo);
            double k = nominal > 0.0 ? corriente / nominal : 0.0;

            if (llaveArriba && k > 1.0 + 1e-6)
            {
                double tasa = CalcularTasaCalentamiento(k);
                _cargaTermica[idx] = Math.Min(1.0, _cargaTermica[idx] + tasa * dt);
                if (_cargaTermica[idx] >= 1.0)
                {
                    llaves[modulo] = EstadoLlave220V.Disparada;
                    _disparoTermicoReciente[idx] = true;
                    if (!moduloDisparado.HasValue)
                    {
                        moduloDisparado = modulo;
                    }
                    return true;
                }
            }
            else if (_cargaTermica[idx] > 0.0)
            {
                _cargaTermica[idx] = Math.Max(0.0, _cargaTermica[idx] - (dt / TiempoEnfriamientoTotalSegundos));
            }

            return false;
        }

        private static double CalcularTasaCalentamiento(double k)
        {
            if (k <= 1.0) return 0.0;
            double num = (k * k) - 1.0;
            return (num / DenominadorJouleReferencia) * (1.0 / TiempoDisparoReferenciaSegundos);
        }

        private double ObtenerCorrienteCircuito(ModuloTablero220V circuito)
        {
            switch (circuito)
            {
                case ModuloTablero220V.PiaGeneral: return CorrienteGeneralAmperes;
                case ModuloTablero220V.Diferencial: return CorrienteDisyuntorAmperes;
                case ModuloTablero220V.PiaC1Iluminacion: return CorrienteC1Amperes;
                case ModuloTablero220V.PiaC2Tomas: return CorrienteC2Amperes;
                case ModuloTablero220V.PiaC3Taller: return CorrienteC3Amperes;
                default: return 0.0;
            }
        }

        private static int ObtenerIndiceTermico(ModuloTablero220V modulo)
        {
            if (modulo == ModuloTablero220V.PiaC1Iluminacion) return 0;
            if (modulo == ModuloTablero220V.PiaC2Tomas) return 1;
            if (modulo == ModuloTablero220V.PiaC3Taller) return 2;
            return -1;
        }
    }
}
