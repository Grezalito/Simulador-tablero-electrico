using System;
using TableroSimulador.Domain.Config;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Interfaces;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Services;
using UnityEngine;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Adaptador principal de Unity (MonoBehaviour) que instancia y administra la máquina de estados
    /// pura <see cref="ISimuladorCincoReglas"/>, exponiendo acciones limpias y reemitiendo eventos
    /// para desacoplar la lógica de dominio de la vista 3D, UI y entrada VR/Escritorio.
    /// </summary>
    public sealed class SimuladorTableroController : MonoBehaviour
    {
        [Header("Configuración de Evaluación")]
        [SerializeField]
        [Tooltip("Puntaje con el que comienza cada sesión de entrenamiento.")]
        private int _puntajeInicial = ConfiguracionEvaluacion.PuntajeInicialPorDefecto;

        [SerializeField]
        [Tooltip("Puntos descontados por cada error de secuencia u omisión de prerrequisitos.")]
        private int _penalizacionErrorSecuencia = ConfiguracionEvaluacion.PenalizacionErrorSecuenciaPorDefecto;

        [SerializeField]
        [Tooltip("Puntos descontados al repetir innecesariamente una regla o fase ya completada.")]
        private int _penalizacionAccionRepetida = ConfiguracionEvaluacion.PenalizacionAccionRepetidaPorDefecto;

        [SerializeField]
        [Tooltip("Puntaje mínimo requerido para aprobar al completar las 5 Reglas de Oro.")]
        private int _puntajeMinimoAprobacion = ConfiguracionEvaluacion.PuntajeMinimoAprobacionPorDefecto;

        [Header("Ciclo de Vida y Diagnóstico")]
        [SerializeField]
        [Tooltip("Si está activo, inicia automáticamente la simulación al ejecutarse Start().")]
        private bool _iniciarAutomaticamenteEnStart = true;

        [SerializeField]
        [Tooltip("Habilita el registro detallado de eventos y resultados en la consola de Unity.")]
        private bool _registrarLogsEnConsola = true;

        [Header("Referencia Visual Opcional")]
        [SerializeField]
        [Tooltip("Componente de feedback visual del tablero (puede suscribirse por eventos automáticamente).")]
        private FeedbackVisualTablero? _feedbackVisual;

        private ISimuladorCincoReglas? _simulador;

        /// <summary>Instancia de la máquina de estados del dominio administrada por este controlador.</summary>
        public ISimuladorCincoReglas? Simulador
        {
            get { return _simulador; }
        }

        /// <summary>Estado global actual de la simulación.</summary>
        public EstadoSimulacion EstadoActual
        {
            get { return _simulador != null ? _simulador.EstadoActual : EstadoSimulacion.NoIniciada; }
        }

        /// <summary>Puntaje acumulado actual.</summary>
        public int PuntajeActual
        {
            get { return _simulador != null ? _simulador.PuntajeActual : _puntajeInicial; }
        }

        /// <summary>Se dispara al completarse una de las 5 Reglas de Oro.</summary>
        public event Action<ReglaDeOro>? OnPasoCompletado;

        /// <summary>Se dispara ante un error de secuencia o acción repetida.</summary>
        public event Action<RegistroInfraccion>? OnErrorSecuencia;

        /// <summary>Se dispara ante un accidente eléctrico fatal.</summary>
        public event Action<RegistroAccidente>? OnAccidenteOcurrido;

        /// <summary>Se dispara al verificarse válidamente ausencia de tensión en una fase.</summary>
        public event Action<ResultadoVerificacionFase>? OnFaseVerificada;

        /// <summary>Se dispara cuando el detector informa presencia de tensión (seccionador cerrado).</summary>
        public event Action<ResultadoVerificacionFase>? OnTensionDetectadaEnFase;

        /// <summary>Se dispara al finalizar la simulación (éxito o accidente).</summary>
        public event Action<ResultadoEvaluacion>? OnSimulacionFinalizada;

        /// <summary>Se dispara cuando se reinicia la simulación.</summary>
        public event Action? OnSimulacionReiniciada;

        private void Awake()
        {
            ConfiguracionEvaluacion configuracion = new ConfiguracionEvaluacion(
                _puntajeInicial,
                _penalizacionErrorSecuencia,
                _penalizacionAccionRepetida,
                _puntajeMinimoAprobacion);

            _simulador = new SimuladorTableroElectrico(configuracion);
            SuscribirEventosDominio();
        }

        private void Start()
        {
            if (_iniciarAutomaticamenteEnStart && _simulador != null && _simulador.EstadoActual == EstadoSimulacion.NoIniciada)
            {
                _simulador.IniciarSimulacion();
                RegistrarLog("[Simulador] Simulación iniciada. Ejecute las 5 Reglas de Oro en orden estricto.");
            }

            if (_feedbackVisual != null)
            {
                _feedbackVisual.SincronizarEstadoVisualInicial();
            }
        }

        private void OnDestroy()
        {
            DesuscribirEventosDominio();
        }

        /// <summary>
        /// Despacha una interacción física del escenario 3D hacia el método de dominio correspondiente.
        /// </summary>
        public void EjecutarAccionPorElemento(TipoElementoTablero tipoElemento)
        {
            switch (tipoElemento)
            {
                case TipoElementoTablero.SeccionadorPrincipal:
                    EjecutarRegla1_AbrirSeccionador();
                    break;
                case TipoElementoTablero.BloqueoCandado:
                    EjecutarRegla2_BloquearYSeñalizar();
                    break;
                case TipoElementoTablero.PuntoMedicionL1:
                    EjecutarRegla3_VerificarFase(FaseElectrica.L1);
                    break;
                case TipoElementoTablero.PuntoMedicionL2:
                    EjecutarRegla3_VerificarFase(FaseElectrica.L2);
                    break;
                case TipoElementoTablero.PuntoMedicionL3:
                    EjecutarRegla3_VerificarFase(FaseElectrica.L3);
                    break;
                case TipoElementoTablero.PinzasPuestaATierra:
                    EjecutarRegla4_PonerATierra();
                    break;
                case TipoElementoTablero.ValladoSeguridad:
                    EjecutarRegla5_DelimitarZona();
                    break;
                case TipoElementoTablero.BarrasColectoras:
                    TocarBarrasColectoras();
                    break;
                default:
                    Debug.LogWarning("[Simulador] Tipo de elemento no reconocido: " + tipoElemento);
                    break;
            }
        }

        /// <summary>Regla 1: Abre el seccionador principal para cortar las fuentes de tensión.</summary>
        public ResultadoAccion? EjecutarRegla1_AbrirSeccionador()
        {
            if (_simulador == null)
            {
                return null;
            }

            ResultadoAccion resultado = _simulador.AbrirSeccionadorPrincipal();
            RegistrarResultadoAccionBloqueada(resultado);
            return resultado;
        }

        /// <summary>Regla 2: Coloca el candado y la tarjeta de bloqueo y señalización.</summary>
        public ResultadoAccion? EjecutarRegla2_BloquearYSeñalizar()
        {
            if (_simulador == null)
            {
                return null;
            }

            ResultadoAccion resultado = _simulador.ColocarBloqueoYSeñalizacion();
            RegistrarResultadoAccionBloqueada(resultado);
            return resultado;
        }

        /// <summary>Regla 3: Verifica ausencia de tensión en la fase indicada (L1, L2 o L3).</summary>
        public ResultadoVerificacionFase? EjecutarRegla3_VerificarFase(FaseElectrica fase)
        {
            if (_simulador == null)
            {
                return null;
            }

            ResultadoVerificacionFase resultado = _simulador.VerificarAusenciaTensionEnFase(fase);

            if (resultado.AccionBloqueada)
            {
                RegistrarAdvertencia("[Simulador] " + resultado.Mensaje);
            }
            else if (resultado.HayTension)
            {
                RegistrarAdvertencia("[Detector de Tensión] ¡PRESENCIA DE TENSIÓN en " + resultado.Fase + "! " + resultado.Mensaje);
                Action<ResultadoVerificacionFase>? handlerTension = OnTensionDetectadaEnFase;
                if (handlerTension != null)
                {
                    handlerTension(resultado);
                }
            }

            return resultado;
        }

        /// <summary>Regla 4: Coloca las pinzas de puesta a tierra y en cortocircuito.</summary>
        public ResultadoAccion? EjecutarRegla4_PonerATierra()
        {
            if (_simulador == null)
            {
                return null;
            }

            ResultadoAccion resultado = _simulador.ColocarPuestaATierraYCortocircuito();
            RegistrarResultadoAccionBloqueada(resultado);
            return resultado;
        }

        /// <summary>Regla 5: Coloca el vallado y el cartel de delimitación de zona segura.</summary>
        public ResultadoAccion? EjecutarRegla5_DelimitarZona()
        {
            if (_simulador == null)
            {
                return null;
            }

            ResultadoAccion resultado = _simulador.DelimitarYSeñalizarZonaTrabajo();
            RegistrarResultadoAccionBloqueada(resultado);
            return resultado;
        }

        /// <summary>Simula el contacto directo con las barras colectoras del tablero.</summary>
        public ResultadoAccion? TocarBarrasColectoras()
        {
            if (_simulador == null)
            {
                return null;
            }

            ResultadoAccion resultado = _simulador.InteractuarConBarras();
            if (resultado.AccionBloqueada)
            {
                RegistrarAdvertencia("[Simulador] " + resultado.Mensaje);
            }
            else if (resultado.Exito)
            {
                RegistrarLog("[Simulador] " + resultado.Mensaje);
            }

            return resultado;
        }

        /// <summary>Reinicia por completo la máquina de estados, inicia una nueva sesión y restablece lo visual.</summary>
        public void ReiniciarSimulacion()
        {
            if (_simulador == null)
            {
                return;
            }

            _simulador.Reiniciar();
            _simulador.IniciarSimulacion();

            RegistrarLog("[Simulador] Simulación reiniciada. Puntaje restablecido a " + _simulador.PuntajeActual + " puntos.");

            Action? handlerReinicio = OnSimulacionReiniciada;
            if (handlerReinicio != null)
            {
                handlerReinicio();
            }
        }

        /// <summary>Devuelve la evaluación actual o final generada por el dominio.</summary>
        public ResultadoEvaluacion? ObtenerEvaluacionActual()
        {
            return _simulador != null ? _simulador.ObtenerEvaluacion() : null;
        }

        private void SuscribirEventosDominio()
        {
            if (_simulador == null)
            {
                return;
            }

            _simulador.OnPasoCompletado += ManejarPasoCompletado;
            _simulador.OnErrorSecuencia += ManejarErrorSecuencia;
            _simulador.OnAccidenteOcurrido += ManejarAccidenteOcurrido;
            _simulador.OnFaseVerificada += ManejarFaseVerificada;
            _simulador.OnSimulacionFinalizada += ManejarSimulacionFinalizada;
        }

        private void DesuscribirEventosDominio()
        {
            if (_simulador == null)
            {
                return;
            }

            _simulador.OnPasoCompletado -= ManejarPasoCompletado;
            _simulador.OnErrorSecuencia -= ManejarErrorSecuencia;
            _simulador.OnAccidenteOcurrido -= ManejarAccidenteOcurrido;
            _simulador.OnFaseVerificada -= ManejarFaseVerificada;
            _simulador.OnSimulacionFinalizada -= ManejarSimulacionFinalizada;
        }

        private void ManejarPasoCompletado(ReglaDeOro regla)
        {
            RegistrarLog(string.Format(
                "[Paso Completado] {0} | Puntaje actual: {1}",
                regla,
                PuntajeActual));

            Action<ReglaDeOro>? handler = OnPasoCompletado;
            if (handler != null)
            {
                handler(regla);
            }
        }

        private void ManejarErrorSecuencia(RegistroInfraccion infraccion)
        {
            RegistrarAdvertencia(string.Format(
                "[Infracción -{0} pts] ({1} - {2}): {3} | Puntaje restante: {4}",
                infraccion.PenalizacionPuntos,
                infraccion.Tipo,
                infraccion.PasoRelacionado,
                infraccion.Descripcion,
                PuntajeActual));

            Action<RegistroInfraccion>? handler = OnErrorSecuencia;
            if (handler != null)
            {
                handler(infraccion);
            }
        }

        private void ManejarAccidenteOcurrido(RegistroAccidente accidente)
        {
            RegistrarError(string.Format(
                "[ACCIDENTE FATAL] ({0}) {1} | Presione 'R' en escritorio para reiniciar.",
                accidente.Tipo,
                accidente.Descripcion));

            Action<RegistroAccidente>? handler = OnAccidenteOcurrido;
            if (handler != null)
            {
                handler(accidente);
            }
        }

        private void ManejarFaseVerificada(ResultadoVerificacionFase resultado)
        {
            RegistrarLog(string.Format(
                "[Fase Verificada] {0} sin tensión ({1}/3).",
                resultado.Fase,
                resultado.FasesVerificadasTotales));

            Action<ResultadoVerificacionFase>? handler = OnFaseVerificada;
            if (handler != null)
            {
                handler(resultado);
            }
        }

        private void ManejarSimulacionFinalizada(ResultadoEvaluacion evaluacion)
        {
            string resumen = string.Format(
                "[Simulación Finalizada] Estado: {0} | Puntaje: {1}/{2} | Infracciones: {3} | Veredicto: {4}",
                evaluacion.EstadoFinal,
                evaluacion.PuntajeFinal,
                evaluacion.PuntajeInicial,
                evaluacion.Infracciones.Count,
                evaluacion.VeredictoFinal);

            if (evaluacion.EstadoFinal == EstadoSimulacion.FallidaPorAccidente)
            {
                RegistrarError(resumen);
            }
            else if (evaluacion.EsAprobado)
            {
                RegistrarLog(resumen);
            }
            else
            {
                RegistrarAdvertencia(resumen);
            }

            Action<ResultadoEvaluacion>? handler = OnSimulacionFinalizada;
            if (handler != null)
            {
                handler(evaluacion);
            }
        }

        private void RegistrarResultadoAccionBloqueada(ResultadoAccion resultado)
        {
            if (resultado.AccionBloqueada)
            {
                RegistrarAdvertencia("[Simulador] " + resultado.Mensaje);
            }
        }

        private void RegistrarLog(string mensaje)
        {
            if (_registrarLogsEnConsola)
            {
                Debug.Log(mensaje, this);
            }
        }

        private void RegistrarAdvertencia(string mensaje)
        {
            if (_registrarLogsEnConsola)
            {
                Debug.LogWarning(mensaje, this);
            }
        }

        private void RegistrarError(string mensaje)
        {
            if (_registrarLogsEnConsola)
            {
                Debug.LogError(mensaje, this);
            }
        }
    }
}
