using System;
using System.Collections.Generic;
using System.Globalization;
using TableroSimulador.Domain.Config;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Interfaces;
using TableroSimulador.Domain.Models;

namespace TableroSimulador.Domain.Services
{
    /// <summary>
    /// Suscriptor de telemetría desacoplado que observa a <see cref="ISimuladorCincoReglas"/>,
    /// administra la asistencia pedagógica y genera el reporte consolidado de desempeño de la sesión.
    /// </summary>
    public sealed class RegistradorTelemetriaSesion : IDisposable
    {
        private static readonly ReglaDeOro[] OrdenReglas = new ReglaDeOro[]
        {
            ReglaDeOro.CortarFuentesTension,
            ReglaDeOro.BloquearYSeñalizar,
            ReglaDeOro.VerificarAusenciaTension,
            ReglaDeOro.PonerATierraYEnCortocircuito,
            ReglaDeOro.DelimitarYSeñalizarZona
        };

        private readonly ISimuladorCincoReglas _simulador;
        private readonly MetadatosSesion _metadatos;
        private readonly IProveedorTiempo _proveedorTiempo;
        private readonly ConfiguracionEvaluacion _configuracion;
        private readonly List<EventoTelemetria> _lineaDeTiempo;
        private readonly Dictionary<ReglaDeOro, double> _tiemposPorRegla;
        private readonly Dictionary<ReglaDeOro, int> _infraccionesPorRegla;
        private readonly Dictionary<ReglaDeOro, int> _ayudasPorRegla;

        private DateTime _inicioUtc;
        private DateTime? _finUtc;
        private DateTime _ultimoHitoPasoUtc;
        private bool _registroIniciado;
        private bool _disposed;
        private int _totalAyudasSolicitadas;
        private int _totalIntentosAyudaBloqueados;

        /// <summary>
        /// Inicializa un registrador de telemetría conectado a los eventos del simulador.
        /// </summary>
        public RegistradorTelemetriaSesion(
            ISimuladorCincoReglas simulador,
            MetadatosSesion metadatos,
            IProveedorTiempo? proveedorTiempo = null,
            ConfiguracionEvaluacion? configuracion = null)
        {
            if (simulador == null)
            {
                throw new ArgumentNullException(nameof(simulador));
            }

            if (metadatos == null)
            {
                throw new ArgumentNullException(nameof(metadatos));
            }

            _simulador = simulador;
            _metadatos = metadatos;
            _proveedorTiempo = proveedorTiempo ?? new ProveedorTiempoSistema();
            _configuracion = configuracion ?? ConfiguracionEvaluacion.PorDefecto();

            _lineaDeTiempo = new List<EventoTelemetria>();
            _tiemposPorRegla = new Dictionary<ReglaDeOro, double>();
            _infraccionesPorRegla = new Dictionary<ReglaDeOro, int>();
            _ayudasPorRegla = new Dictionary<ReglaDeOro, int>();

            SuscribirEventos();
        }

        /// <summary>
        /// Inicia (o reinicia) la captura cronológica de telemetría para una nueva sesión.
        /// </summary>
        public void IniciarRegistro()
        {
            VerificarNoDisposed();

            _lineaDeTiempo.Clear();
            _tiemposPorRegla.Clear();
            _infraccionesPorRegla.Clear();
            _ayudasPorRegla.Clear();
            _totalAyudasSolicitadas = 0;
            _totalIntentosAyudaBloqueados = 0;
            _finUtc = null;

            _inicioUtc = _proveedorTiempo.UtcNow;
            _ultimoHitoPasoUtc = _inicioUtc;
            _registroIniciado = true;

            RegistrarEvento(
                _inicioUtc,
                TipoEventoTelemetria.InicioSesion,
                null,
                string.Format(
                    "Sesión iniciada en modo {0} sobre escenario '{1}'.",
                    _simulador.ModoActual,
                    _simulador.EscenarioActual.NombreEscenario));
        }

        /// <summary>
        /// Solicita orientación pedagógica para la regla esperada actual.
        /// En modo <see cref="ModoSimulacion.Guiado"/> devuelve la guía; en <see cref="ModoSimulacion.Evaluacion"/> la bloquea y registra el intento.
        /// </summary>
        public GuiaPaso? SolicitarAyuda()
        {
            VerificarNoDisposed();
            AsegurarRegistroIniciado();

            if (_simulador.EstadoActual != EstadoSimulacion.EnProgreso)
            {
                return null;
            }

            ReglaDeOro reglaActual = _simulador.ProximaReglaEsperada ?? ReglaDeOro.VerificarAusenciaTension;
            DateTime ahora = _proveedorTiempo.UtcNow;

            if (_simulador.ModoActual == ModoSimulacion.Evaluacion)
            {
                _totalIntentosAyudaBloqueados++;
                RegistrarEvento(
                    ahora,
                    TipoEventoTelemetria.AyudaBloqueada,
                    reglaActual,
                    string.Format("Intento de solicitar ayuda bloqueado en modo Evaluación durante {0}.", reglaActual));

                return null;
            }

            _totalAyudasSolicitadas++;
            IncrementarContador(_ayudasPorRegla, reglaActual);

            GuiaPaso guia = ProveedorGuiaCincoReglas.ObtenerGuia(reglaActual);
            RegistrarEvento(
                ahora,
                TipoEventoTelemetria.AyudaSolicitada,
                reglaActual,
                string.Format("Ayuda solicitada para {0}: {1}", reglaActual, guia.Titulo));

            return guia;
        }

        /// <summary>
        /// Delega al simulador el reporte de condición insegura y detención segura de la maniobra.
        /// </summary>
        public ResultadoAccion ReportarCondicionInsegura(string? observacion = null)
        {
            VerificarNoDisposed();
            AsegurarRegistroIniciado();
            return _simulador.ReportarCondicionInseguraYDetener(observacion);
        }

        /// <summary>
        /// Construye el reporte consolidado e inmutable con KPIs, métricas por regla y línea de tiempo.
        /// </summary>
        public ReporteTelemetriaSesion GenerarReporte()
        {
            VerificarNoDisposed();
            AsegurarRegistroIniciado();

            DateTime finUtc = _finUtc ?? _proveedorTiempo.UtcNow;
            double duracionTotalSegundos = Math.Round(Math.Max(0.0, (finUtc - _inicioUtc).TotalSeconds), 3);
            ResultadoEvaluacion evaluacion = _simulador.ObtenerEvaluacion();

            List<MetricaRegla> metricas = ConstruirMetricasPorRegla(evaluacion);
            DimensionesDesempeno dimensiones = CalcularDimensiones(evaluacion, duracionTotalSegundos);

            return new ReporteTelemetriaSesion(
                _metadatos,
                _inicioUtc,
                finUtc,
                duracionTotalSegundos,
                _totalAyudasSolicitadas,
                _totalIntentosAyudaBloqueados,
                dimensiones,
                evaluacion,
                metricas,
                _lineaDeTiempo);
        }

        /// <summary>
        /// Desuscribe todos los eventos del simulador de forma segura e idempotente.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            DesuscribirEventos();
            _disposed = true;
        }

        private void SuscribirEventos()
        {
            _simulador.OnPasoCompletado += ManejarPasoCompletado;
            _simulador.OnErrorSecuencia += ManejarErrorSecuencia;
            _simulador.OnAccidenteOcurrido += ManejarAccidenteOcurrido;
            _simulador.OnFaseVerificada += ManejarFaseVerificada;
            _simulador.OnTensionDetectadaEnFalla += ManejarTensionDetectadaEnFalla;
            _simulador.OnCondicionInseguraReportada += ManejarCondicionInseguraReportada;
            _simulador.OnSimulacionFinalizada += ManejarSimulacionFinalizada;
        }

        private void DesuscribirEventos()
        {
            _simulador.OnPasoCompletado -= ManejarPasoCompletado;
            _simulador.OnErrorSecuencia -= ManejarErrorSecuencia;
            _simulador.OnAccidenteOcurrido -= ManejarAccidenteOcurrido;
            _simulador.OnFaseVerificada -= ManejarFaseVerificada;
            _simulador.OnTensionDetectadaEnFalla -= ManejarTensionDetectadaEnFalla;
            _simulador.OnCondicionInseguraReportada -= ManejarCondicionInseguraReportada;
            _simulador.OnSimulacionFinalizada -= ManejarSimulacionFinalizada;
        }

        private void ManejarPasoCompletado(ReglaDeOro regla)
        {
            AsegurarRegistroIniciado();
            DateTime ahora = _proveedorTiempo.UtcNow;
            double segundosPaso = Math.Round(Math.Max(0.0, (ahora - _ultimoHitoPasoUtc).TotalSeconds), 3);
            _tiemposPorRegla[regla] = segundosPaso;
            _ultimoHitoPasoUtc = ahora;

            RegistrarEvento(
                ahora,
                TipoEventoTelemetria.PasoCompletado,
                regla,
                string.Format(
                    CultureInfo.InvariantCulture,
                    "Regla {0} completada en {1:0.###} s.",
                    regla,
                    segundosPaso));
        }

        private void ManejarFaseVerificada(ResultadoVerificacionFase resultado)
        {
            AsegurarRegistroIniciado();
            RegistrarEvento(
                _proveedorTiempo.UtcNow,
                TipoEventoTelemetria.FaseVerificada,
                ReglaDeOro.VerificarAusenciaTension,
                resultado.Mensaje);
        }

        private void ManejarTensionDetectadaEnFalla(ResultadoVerificacionFase resultado)
        {
            AsegurarRegistroIniciado();
            RegistrarEvento(
                _proveedorTiempo.UtcNow,
                TipoEventoTelemetria.TensionDetectadaEnFalla,
                ReglaDeOro.VerificarAusenciaTension,
                resultado.Mensaje);
        }

        private void ManejarCondicionInseguraReportada(string detalle)
        {
            AsegurarRegistroIniciado();
            RegistrarEvento(
                _proveedorTiempo.UtcNow,
                TipoEventoTelemetria.CondicionInseguraReportada,
                ReglaDeOro.VerificarAusenciaTension,
                detalle);
        }

        private void ManejarErrorSecuencia(RegistroInfraccion infraccion)
        {
            AsegurarRegistroIniciado();
            IncrementarContador(_infraccionesPorRegla, infraccion.PasoRelacionado);

            RegistrarEvento(
                infraccion.TimestampUtc,
                TipoEventoTelemetria.Infraccion,
                infraccion.PasoRelacionado,
                infraccion.Descripcion);
        }

        private void ManejarAccidenteOcurrido(RegistroAccidente accidente)
        {
            AsegurarRegistroIniciado();
            RegistrarEvento(
                accidente.TimestampUtc,
                TipoEventoTelemetria.AccidenteFatal,
                accidente.ReglaFaltante,
                accidente.Descripcion);
        }

        private void ManejarSimulacionFinalizada(ResultadoEvaluacion evaluacion)
        {
            AsegurarRegistroIniciado();
            DateTime ahora = _proveedorTiempo.UtcNow;
            _finUtc = ahora;

            RegistrarEvento(
                ahora,
                TipoEventoTelemetria.SimulacionFinalizada,
                null,
                evaluacion.VeredictoFinal);
        }

        private List<MetricaRegla> ConstruirMetricasPorRegla(ResultadoEvaluacion evaluacion)
        {
            HashSet<ReglaDeOro> completadasSet = new HashSet<ReglaDeOro>(evaluacion.PasosCompletados);
            List<MetricaRegla> metricas = new List<MetricaRegla>(OrdenReglas.Length);

            for (int i = 0; i < OrdenReglas.Length; i++)
            {
                ReglaDeOro regla = OrdenReglas[i];
                bool completada = completadasSet.Contains(regla);
                double? segundosParaCompletar = _tiemposPorRegla.TryGetValue(regla, out double segundos)
                    ? segundos
                    : (double?)null;

                int infracciones = _infraccionesPorRegla.TryGetValue(regla, out int infCount) ? infCount : 0;
                int ayudas = _ayudasPorRegla.TryGetValue(regla, out int ayCount) ? ayCount : 0;

                metricas.Add(new MetricaRegla(regla, completada, segundosParaCompletar, infracciones, ayudas));
            }

            return metricas;
        }

        private DimensionesDesempeno CalcularDimensiones(ResultadoEvaluacion evaluacion, double duracionTotalSegundos)
        {
            bool huboAccidente = evaluacion.EstadoFinal == EstadoSimulacion.FallidaPorAccidente || evaluacion.Accidente != null;

            double seguridadCritica;
            if (huboAccidente)
            {
                seguridadCritica = 0.0;
            }
            else
            {
                int medicionesConTension = 0;
                int interaccionesSinDelimitacion = 0;

                for (int i = 0; i < evaluacion.Infracciones.Count; i++)
                {
                    TipoInfraccion tipo = evaluacion.Infracciones[i].Tipo;
                    if (tipo == TipoInfraccion.MedicionConTensionPresente)
                    {
                        medicionesConTension++;
                    }
                    else if (tipo == TipoInfraccion.InteraccionSinDelimitacion)
                    {
                        interaccionesSinDelimitacion++;
                    }
                }

                double puntajeSeguridad = 100.0 - (medicionesConTension * 25.0) - (interaccionesSinDelimitacion * 15.0);
                seguridadCritica = Math.Round(LimitarPorcentaje(puntajeSeguridad), 2);
            }

            int totalPenalizacionInfracciones = 0;
            for (int i = 0; i < evaluacion.Infracciones.Count; i++)
            {
                totalPenalizacionInfracciones += evaluacion.Infracciones[i].PenalizacionPuntos;
            }

            double disciplinaSecuencia;
            if (huboAccidente)
            {
                double basePasos = (evaluacion.PasosCompletados.Count / 5.0) * 100.0;
                disciplinaSecuencia = Math.Round(LimitarPorcentaje(basePasos - totalPenalizacionInfracciones), 2);
            }
            else
            {
                double puntajeDisciplina = 100.0 * Math.Max(0, evaluacion.PuntajeInicial - totalPenalizacionInfracciones) / evaluacion.PuntajeInicial;
                disciplinaSecuencia = Math.Round(LimitarPorcentaje(puntajeDisciplina), 2);
            }

            int totalEventosAyuda = _totalAyudasSolicitadas + _totalIntentosAyudaBloqueados;
            double autonomia = Math.Round(
                LimitarPorcentaje(100.0 - (totalEventosAyuda * _configuracion.PenalizacionPorAyuda)),
                2);

            double eficienciaOperativa;
            if (huboAccidente)
            {
                eficienciaOperativa = 0.0;
            }
            else if (duracionTotalSegundos <= _configuracion.TiempoObjetivoTotalSegundos)
            {
                eficienciaOperativa = 100.0;
            }
            else
            {
                double proporcion = 100.0 * (_configuracion.TiempoObjetivoTotalSegundos / duracionTotalSegundos);
                eficienciaOperativa = Math.Round(LimitarPorcentaje(proporcion), 2);
            }

            return new DimensionesDesempeno(
                seguridadCritica,
                disciplinaSecuencia,
                autonomia,
                eficienciaOperativa);
        }

        private void AsegurarRegistroIniciado()
        {
            if (!_registroIniciado)
            {
                IniciarRegistro();
            }
        }

        private void RegistrarEvento(
            DateTime timestampUtc,
            TipoEventoTelemetria tipo,
            ReglaDeOro? reglaRelacionada,
            string detalle)
        {
            double segundosDesdeInicio = Math.Round(Math.Max(0.0, (timestampUtc - _inicioUtc).TotalSeconds), 3);
            _lineaDeTiempo.Add(new EventoTelemetria(
                timestampUtc,
                segundosDesdeInicio,
                tipo,
                reglaRelacionada,
                detalle));
        }

        private static void IncrementarContador(Dictionary<ReglaDeOro, int> diccionario, ReglaDeOro regla)
        {
            int actual = diccionario.TryGetValue(regla, out int existente) ? existente : 0;
            diccionario[regla] = actual + 1;
        }

        private static double LimitarPorcentaje(double valor)
        {
            if (valor < 0.0)
            {
                return 0.0;
            }

            if (valor > 100.0)
            {
                return 100.0;
            }

            return valor;
        }

        private void VerificarNoDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(RegistradorTelemetriaSesion));
            }
        }
    }
}
