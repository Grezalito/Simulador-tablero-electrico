#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using TableroSimulador.Domain.Config;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Interfaces;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Services;
using UnityEngine;

namespace TableroSimulador.Presentation
{
    public sealed class SimuladorTableroController : MonoBehaviour
    {
        [Header("Configuración de Evaluación")]
        [SerializeField] private int _puntajeInicial = ConfiguracionEvaluacion.PuntajeInicialPorDefecto;
        [SerializeField] private int _penalizacionErrorSecuencia = ConfiguracionEvaluacion.PenalizacionErrorSecuenciaPorDefecto;
        [SerializeField] private int _penalizacionAccionRepetida = ConfiguracionEvaluacion.PenalizacionAccionRepetidaPorDefecto;
        [SerializeField] private int _puntajeMinimoAprobacion = ConfiguracionEvaluacion.PuntajeMinimoAprobacionPorDefecto;
        [Header("Ciclo de Vida")]
        [SerializeField] private bool _iniciarAutomaticamenteEnStart = true;
        [SerializeField] private bool _registrarLogsEnConsola = true;
        [SerializeField] private FeedbackVisualTablero? _feedbackVisual;
        [SerializeField] private ExportadorTelemetriaLocal? _exportador;

        private ISimuladorCincoReglas? _simulador;
        private RegistradorTelemetriaSesion? _telemetria;
        private MetadatosSesion? _metadatos;
        private ConfiguracionEscenario _escenario = ConfiguracionEscenario.Estandar();
        private IReadOnlyList<FaseElectrica> _fasesVerificadas = Array.Empty<FaseElectrica>();
        private DateTime _inicioUtc;
        private bool _cierreProcesado;

        public ISimuladorCincoReglas? Simulador => _simulador;
        public bool SesionActiva => EstadoActual == EstadoSimulacion.EnProgreso && !_cierreProcesado;
        public EstadoSimulacion EstadoActual => _simulador?.EstadoActual ?? EstadoSimulacion.NoIniciada;
        public int PuntajeActual => _simulador?.PuntajeActual ?? _puntajeInicial;
        public int PuntajeInicial => _puntajeInicial;
        public ModoSimulacion ModoActual => _simulador?.ModoActual ?? ModoSimulacion.Guiado;
        public ConfiguracionEscenario EscenarioActual => _escenario;
        public ReglaDeOro? ProximaReglaEsperada => _simulador?.ProximaReglaEsperada;
        public bool CondicionInseguraDetectada => _simulador?.CondicionInseguraDetectada ?? false;
        public bool HayTensionEnBarras => _simulador?.HayTensionEnBarras ?? true;
        public bool SeccionadorAbierto => _simulador?.SeccionadorAbierto ?? false;
        public bool BloqueoColocado => _simulador?.BloqueoColocado ?? false;
        public bool AusenciaTensionVerificada => _simulador?.AusenciaTensionVerificada ?? false;
        public bool PuestaATierraColocada => _simulador?.PuestaATierraColocada ?? false;
        public bool ZonaDelimitada => _simulador?.ZonaDelimitada ?? false;
        public IReadOnlyList<FaseElectrica> FasesVerificadas => _fasesVerificadas;
        public double SegundosTranscurridos => UltimoReporte?.DuracionTotalSegundos
            ?? (SesionActiva ? Math.Max(0, (DateTime.UtcNow - _inicioUtc).TotalSeconds) : 0);
        public ReporteTelemetriaSesion? UltimoReporte { get; private set; }
        public string UltimaRutaJson { get; private set; } = string.Empty;
        public string UltimoErrorExportacion { get; private set; } = string.Empty;
        public bool PuedeAbrirCarpetaTelemetria => _exportador != null && _exportador.PuedeAbrirCarpeta;

        public event Action<ReglaDeOro>? OnPasoCompletado;
        public event Action<RegistroInfraccion>? OnErrorSecuencia;
        public event Action<RegistroAccidente>? OnAccidenteOcurrido;
        public event Action<ResultadoVerificacionFase>? OnFaseVerificada;
        public event Action<ResultadoVerificacionFase>? OnTensionDetectadaEnFase;
        public event Action<ResultadoEvaluacion>? OnSimulacionFinalizada;
        public event Action? OnSimulacionReiniciada;
        public event Action? OnEstadoActualizado;
        public event Action<GuiaPaso>? OnAyudaMostrada;
        public event Action<string>? OnAyudaBloqueada;
        public event Action<ReporteTelemetriaSesion, string>? OnReporteTelemetriaGenerado;

        private void Awake()
        {
            if (_exportador == null) _exportador = GetComponent<ExportadorTelemetriaLocal>();
            if (_exportador == null) _exportador = gameObject.AddComponent<ExportadorTelemetriaLocal>();
        }

        private void Start()
        {
            if (_iniciarAutomaticamenteEnStart && _simulador == null)
                IniciarNuevaSesion(new MetadatosSesion(), ConfiguracionEscenario.Estandar());
        }

        private void OnDestroy()
        {
            LiberarSesion();
        }

        public void IniciarNuevaSesion(MetadatosSesion metadatos, ConfiguracionEscenario escenario)
        {
            if (metadatos == null) throw new ArgumentNullException(nameof(metadatos));
            if (escenario == null) throw new ArgumentNullException(nameof(escenario));
            if (metadatos.Escenario != escenario.NombreEscenario)
                throw new ArgumentException("El escenario de los metadatos debe coincidir con la simulación.", nameof(metadatos));

            LiberarSesion();
            _metadatos = metadatos;
            _escenario = escenario;
            _cierreProcesado = false;
            UltimoReporte = null;
            UltimaRutaJson = string.Empty;
            UltimoErrorExportacion = string.Empty;
            _fasesVerificadas = Array.Empty<FaseElectrica>();
            ConfiguracionEvaluacion configuracion = new ConfiguracionEvaluacion(
                _puntajeInicial, _penalizacionErrorSecuencia, _penalizacionAccionRepetida, _puntajeMinimoAprobacion);
            _simulador = new SimuladorTableroElectrico(configuracion, escenario: escenario, modo: metadatos.Modo);
            // El registrador debe recibir el cierre antes de que la UI solicite el reporte final.
            _telemetria = new RegistradorTelemetriaSesion(_simulador, metadatos, configuracion: configuracion);
            SuscribirEventosDominio();
            _inicioUtc = DateTime.UtcNow;
            _telemetria.IniciarRegistro();
            _simulador.IniciarSimulacion();
            if (_feedbackVisual != null) _feedbackVisual.SincronizarEstadoVisualInicial();
            OnSimulacionReiniciada?.Invoke();
            OnEstadoActualizado?.Invoke();
        }

        public void PrepararNuevaSesion()
        {
            LiberarSesion();
            _simulador = null;
            _metadatos = null;
            _fasesVerificadas = Array.Empty<FaseElectrica>();
            UltimoReporte = null;
            UltimaRutaJson = string.Empty;
            UltimoErrorExportacion = string.Empty;
            if (_feedbackVisual != null) _feedbackVisual.SincronizarEstadoVisualInicial();
            OnEstadoActualizado?.Invoke();
        }

        public void ReiniciarSimulacion()
        {
            if (_metadatos == null) return;
            MetadatosSesion anterior = _metadatos;
            MetadatosSesion nueva = new MetadatosSesion(
                simuladorId: anterior.SimuladorId, schemaVersion: anterior.SchemaVersion,
                nombreOperario: anterior.NombreOperario, identificadorOperario: anterior.IdentificadorOperario,
                institucionOEmpresa: anterior.InstitucionOEmpresa, cohorteOCurso: anterior.CohorteOCurso,
                modo: anterior.Modo, escenario: _escenario.NombreEscenario,
                plataforma: anterior.Plataforma, versionSimulador: anterior.VersionSimulador);
            IniciarNuevaSesion(nueva, _escenario);
        }

        public GuiaPaso? SolicitarAyuda()
        {
            if (!SesionActiva || _telemetria == null) return null;
            GuiaPaso? guia = _telemetria.SolicitarAyuda();
            if (guia != null) OnAyudaMostrada?.Invoke(guia);
            else OnAyudaBloqueada?.Invoke("Ayuda bloqueada en Evaluación. El intento quedó registrado.");
            return guia;
        }

        public bool EstaFaseVerificada(FaseElectrica fase)
        {
            for (int i = 0; i < _fasesVerificadas.Count; i++)
                if (_fasesVerificadas[i] == fase) return true;
            return false;
        }

        public void AbrirCarpetaTelemetria()
        {
            if (_exportador != null) _exportador.AbrirCarpeta();
        }

        public void EjecutarAccionPorElemento(TipoElementoTablero tipoElemento)
        {
            if (!SesionActiva) return;
            switch (tipoElemento)
            {
                case TipoElementoTablero.SeccionadorPrincipal: EjecutarRegla1_AbrirSeccionador(); break;
                case TipoElementoTablero.BloqueoCandado: EjecutarRegla2_BloquearYSeñalizar(); break;
                case TipoElementoTablero.PuntoMedicionL1: EjecutarRegla3_VerificarFase(FaseElectrica.L1); break;
                case TipoElementoTablero.PuntoMedicionL2: EjecutarRegla3_VerificarFase(FaseElectrica.L2); break;
                case TipoElementoTablero.PuntoMedicionL3: EjecutarRegla3_VerificarFase(FaseElectrica.L3); break;
                case TipoElementoTablero.PinzasPuestaATierra: EjecutarRegla4_PonerATierra(); break;
                case TipoElementoTablero.ValladoSeguridad: EjecutarRegla5_DelimitarZona(); break;
                case TipoElementoTablero.BarrasColectoras: TocarBarrasColectoras(); break;
            }
        }

        public ResultadoAccion? EjecutarRegla1_AbrirSeccionador()
        {
            return SesionActiva && _simulador != null ? _simulador.AbrirSeccionadorPrincipal() : null;
        }

        public ResultadoAccion? EjecutarRegla2_BloquearYSeñalizar()
        {
            return SesionActiva && _simulador != null ? _simulador.ColocarBloqueoYSeñalizacion() : null;
        }

        public ResultadoVerificacionFase? EjecutarRegla3_VerificarFase(FaseElectrica fase)
        {
            if (!SesionActiva || _simulador == null) return null;
            ResultadoVerificacionFase resultado = _simulador.VerificarAusenciaTensionEnFase(fase);
            if (resultado.HayTension && !resultado.AccionBloqueada)
                OnTensionDetectadaEnFase?.Invoke(resultado);
            OnEstadoActualizado?.Invoke();
            return resultado;
        }

        public ResultadoAccion? EjecutarRegla4_PonerATierra()
        {
            return SesionActiva && _simulador != null ? _simulador.ColocarPuestaATierraYCortocircuito() : null;
        }

        public ResultadoAccion? EjecutarRegla5_DelimitarZona()
        {
            return SesionActiva && _simulador != null ? _simulador.DelimitarYSeñalizarZonaTrabajo() : null;
        }

        public ResultadoAccion? TocarBarrasColectoras()
        {
            return SesionActiva && _simulador != null ? _simulador.InteractuarConBarras() : null;
        }

        public ResultadoAccion? EjecutarReporteCondicionInsegura(string? observacion = null)
        {
            return SesionActiva && _simulador != null ? _simulador.ReportarCondicionInseguraYDetener(observacion) : null;
        }

        public ResultadoEvaluacion? ObtenerEvaluacionActual()
        {
            return _simulador?.ObtenerEvaluacion();
        }

        private void SuscribirEventosDominio()
        {
            if (_simulador == null) return;
            _simulador.OnPasoCompletado += ManejarPasoCompletado;
            _simulador.OnErrorSecuencia += ManejarErrorSecuencia;
            _simulador.OnAccidenteOcurrido += ManejarAccidenteOcurrido;
            _simulador.OnFaseVerificada += ManejarFaseVerificada;
            _simulador.OnSimulacionFinalizada += ManejarSimulacionFinalizada;
        }

        private void LiberarSesion()
        {
            if (_simulador != null)
            {
                _simulador.OnPasoCompletado -= ManejarPasoCompletado;
                _simulador.OnErrorSecuencia -= ManejarErrorSecuencia;
                _simulador.OnAccidenteOcurrido -= ManejarAccidenteOcurrido;
                _simulador.OnFaseVerificada -= ManejarFaseVerificada;
                _simulador.OnSimulacionFinalizada -= ManejarSimulacionFinalizada;
            }
            _telemetria?.Dispose();
            _telemetria = null;
        }

        private void ManejarPasoCompletado(ReglaDeOro regla)
        {
            OnPasoCompletado?.Invoke(regla);
            OnEstadoActualizado?.Invoke();
        }

        private void ManejarErrorSecuencia(RegistroInfraccion infraccion)
        {
            if (_registrarLogsEnConsola) Debug.LogWarning(infraccion.Descripcion, this);
            OnErrorSecuencia?.Invoke(infraccion);
            OnEstadoActualizado?.Invoke();
        }

        private void ManejarAccidenteOcurrido(RegistroAccidente accidente)
        {
            if (_registrarLogsEnConsola) Debug.LogWarning(accidente.Descripcion, this);
            OnAccidenteOcurrido?.Invoke(accidente);
        }

        private void ManejarFaseVerificada(ResultadoVerificacionFase resultado)
        {
            if (_simulador != null) _fasesVerificadas = _simulador.FasesVerificadas;
            OnFaseVerificada?.Invoke(resultado);
            OnEstadoActualizado?.Invoke();
        }

        private void ManejarSimulacionFinalizada(ResultadoEvaluacion evaluacion)
        {
            if (_cierreProcesado || _telemetria == null) return;
            _cierreProcesado = true;
            ReporteTelemetriaSesion reporte = _telemetria.GenerarReporte();
            UltimoReporte = reporte;
            try
            {
                if (_exportador == null) throw new InvalidOperationException("No hay exportador de telemetría asignado.");
                UltimaRutaJson = _exportador.Guardar(reporte);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is SecurityException)
            {
                UltimoErrorExportacion = error.Message;
                Debug.LogError("No se pudo guardar la telemetría: " + error.Message, this);
            }
            OnEstadoActualizado?.Invoke();
            OnSimulacionFinalizada?.Invoke(evaluacion);
            OnReporteTelemetriaGenerado?.Invoke(reporte, UltimaRutaJson);
        }
    }
}
