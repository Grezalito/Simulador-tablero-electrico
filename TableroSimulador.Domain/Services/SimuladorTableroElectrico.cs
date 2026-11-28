using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using TableroSimulador.Domain.Config;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Interfaces;
using TableroSimulador.Domain.Models;

namespace TableroSimulador.Domain.Services
{
    /// <summary>
    /// Máquina de estados y motor de reglas de negocio para el simulador de las 5 Reglas de Oro
    /// en un tablero eléctrico trifásico. 100% desacoplado de UnityEngine.
    /// </summary>
    public sealed class SimuladorTableroElectrico : ISimuladorCincoReglas
    {
        private const int TotalFasesTrifasicas = 3;

        private readonly ConfiguracionEvaluacion _configuracion;
        private readonly IProveedorTiempo _proveedorTiempo;
        private readonly ConfiguracionEscenario _escenario;
        private readonly ModoSimulacion _modo;
        private readonly List<ReglaDeOro> _pasosCompletados;
        private readonly HashSet<ReglaDeOro> _pasosCompletadosSet;
        private readonly List<FaseElectrica> _fasesVerificadas;
        private readonly HashSet<FaseElectrica> _fasesVerificadasSet;
        private readonly List<RegistroInfraccion> _infracciones;

        private EstadoSimulacion _estadoActual;
        private int _puntajeActual;
        private RegistroAccidente? _accidenteOcurrido;
        private bool _condicionInseguraDetectada;

        /// <inheritdoc />
        public EstadoSimulacion EstadoActual
        {
            get { return _estadoActual; }
        }

        /// <inheritdoc />
        public int PuntajeActual
        {
            get { return _puntajeActual; }
        }

        /// <inheritdoc />
        public bool SeccionadorAbierto
        {
            get { return _pasosCompletadosSet.Contains(ReglaDeOro.CortarFuentesTension); }
        }

        /// <inheritdoc />
        public bool BloqueoColocado
        {
            get { return _pasosCompletadosSet.Contains(ReglaDeOro.BloquearYSeñalizar); }
        }

        /// <inheritdoc />
        public bool AusenciaTensionVerificada
        {
            get { return _pasosCompletadosSet.Contains(ReglaDeOro.VerificarAusenciaTension); }
        }

        /// <inheritdoc />
        public bool PuestaATierraColocada
        {
            get { return _pasosCompletadosSet.Contains(ReglaDeOro.PonerATierraYEnCortocircuito); }
        }

        /// <inheritdoc />
        public bool ZonaDelimitada
        {
            get { return _pasosCompletadosSet.Contains(ReglaDeOro.DelimitarYSeñalizarZona); }
        }

        /// <inheritdoc />
        public bool HayTensionEnBarras
        {
            get
            {
                return !SeccionadorAbierto
                    || (_escenario.Tipo == TipoEscenario.FallaRetornoTension && _escenario.FaseConRetorno.HasValue);
            }
        }

        /// <inheritdoc />
        public ReglaDeOro? ProximaReglaEsperada
        {
            get
            {
                if (_estadoActual != EstadoSimulacion.EnProgreso)
                {
                    return null;
                }

                if (!SeccionadorAbierto)
                {
                    return ReglaDeOro.CortarFuentesTension;
                }

                if (!BloqueoColocado)
                {
                    return ReglaDeOro.BloquearYSeñalizar;
                }

                if (!AusenciaTensionVerificada)
                {
                    return ReglaDeOro.VerificarAusenciaTension;
                }

                if (!PuestaATierraColocada)
                {
                    return ReglaDeOro.PonerATierraYEnCortocircuito;
                }

                if (!ZonaDelimitada)
                {
                    return ReglaDeOro.DelimitarYSeñalizarZona;
                }

                return null;
            }
        }

        /// <inheritdoc />
        public IReadOnlyList<ReglaDeOro> PasosCompletados
        {
            get { return new ReadOnlyCollection<ReglaDeOro>(new List<ReglaDeOro>(_pasosCompletados)); }
        }

        /// <inheritdoc />
        public IReadOnlyList<FaseElectrica> FasesVerificadas
        {
            get { return new ReadOnlyCollection<FaseElectrica>(new List<FaseElectrica>(_fasesVerificadas)); }
        }

        /// <inheritdoc />
        public IReadOnlyList<RegistroInfraccion> Infracciones
        {
            get { return new ReadOnlyCollection<RegistroInfraccion>(new List<RegistroInfraccion>(_infracciones)); }
        }

        /// <inheritdoc />
        public RegistroAccidente? AccidenteOcurrido
        {
            get { return _accidenteOcurrido; }
        }

        /// <inheritdoc />
        public ModoSimulacion ModoActual
        {
            get { return _modo; }
        }

        /// <inheritdoc />
        public ConfiguracionEscenario EscenarioActual
        {
            get { return _escenario; }
        }

        /// <inheritdoc />
        public bool CondicionInseguraDetectada
        {
            get { return _condicionInseguraDetectada; }
        }

        /// <inheritdoc />
        public event Action<ReglaDeOro>? OnPasoCompletado;

        /// <inheritdoc />
        public event Action<RegistroInfraccion>? OnErrorSecuencia;

        /// <inheritdoc />
        public event Action<RegistroAccidente>? OnAccidenteOcurrido;

        /// <inheritdoc />
        public event Action<ResultadoVerificacionFase>? OnFaseVerificada;

        /// <inheritdoc />
        public event Action<ResultadoEvaluacion>? OnSimulacionFinalizada;

        /// <inheritdoc />
        public event Action<ResultadoVerificacionFase>? OnTensionDetectadaEnFalla;

        /// <inheritdoc />
        public event Action<string>? OnCondicionInseguraReportada;

        /// <summary>
        /// Crea una nueva instancia del simulador con configuración, proveedor de tiempo, escenario y modo opcionales.
        /// </summary>
        public SimuladorTableroElectrico(
            ConfiguracionEvaluacion? configuracion = null,
            IProveedorTiempo? proveedorTiempo = null,
            ConfiguracionEscenario? escenario = null,
            ModoSimulacion modo = ModoSimulacion.Evaluacion)
        {
            if (!Enum.IsDefined(typeof(ModoSimulacion), modo))
            {
                throw new ArgumentOutOfRangeException(nameof(modo), "El modo de simulación especificado no es válido.");
            }

            _configuracion = configuracion ?? ConfiguracionEvaluacion.PorDefecto();
            _proveedorTiempo = proveedorTiempo ?? new ProveedorTiempoSistema();
            _escenario = escenario ?? ConfiguracionEscenario.Estandar();
            _modo = modo;

            _pasosCompletados = new List<ReglaDeOro>();
            _pasosCompletadosSet = new HashSet<ReglaDeOro>();
            _fasesVerificadas = new List<FaseElectrica>();
            _fasesVerificadasSet = new HashSet<FaseElectrica>();
            _infracciones = new List<RegistroInfraccion>();

            _estadoActual = EstadoSimulacion.NoIniciada;
            _puntajeActual = _configuracion.PuntajeInicial;
            _accidenteOcurrido = null;
            _condicionInseguraDetectada = false;
        }

        /// <inheritdoc />
        public void IniciarSimulacion()
        {
            if (_estadoActual != EstadoSimulacion.NoIniciada)
            {
                throw new InvalidOperationException(
                    "Solo se puede iniciar una simulación en estado NoIniciada. Utilice Reiniciar() para comenzar una nueva sesión.");
            }

            _estadoActual = EstadoSimulacion.EnProgreso;
        }

        /// <inheritdoc />
        public void Reiniciar()
        {
            _pasosCompletados.Clear();
            _pasosCompletadosSet.Clear();
            _fasesVerificadas.Clear();
            _fasesVerificadasSet.Clear();
            _infracciones.Clear();

            _estadoActual = EstadoSimulacion.NoIniciada;
            _puntajeActual = _configuracion.PuntajeInicial;
            _accidenteOcurrido = null;
            _condicionInseguraDetectada = false;
        }

        /// <inheritdoc />
        public ResultadoAccion AbrirSeccionadorPrincipal()
        {
            ResultadoAccion? bloqueo = VerificarEstadoEnProgresoParaAccion();
            if (bloqueo != null)
            {
                return bloqueo;
            }

            if (SeccionadorAbierto)
            {
                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.CortarFuentesTension,
                    TipoInfraccion.AccionRepetida,
                    "El seccionador principal ya se encuentra abierto (Regla 1 repetida innecesariamente).",
                    _configuracion.PenalizacionAccionRepetida);

                return ResultadoAccion.ConInfraccion(infraccion);
            }

            CompletarPaso(ReglaDeOro.CortarFuentesTension);
            return ResultadoAccion.Satisfactorio(
                "Regla 1 completada: seccionador principal abierto y fuentes de tensión cortadas.");
        }

        /// <inheritdoc />
        public ResultadoAccion ColocarBloqueoYSeñalizacion()
        {
            ResultadoAccion? bloqueo = VerificarEstadoEnProgresoParaAccion();
            if (bloqueo != null)
            {
                return bloqueo;
            }

            if (BloqueoColocado)
            {
                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.BloquearYSeñalizar,
                    TipoInfraccion.AccionRepetida,
                    "El candado y la tarjeta de bloqueo ya fueron colocados (Regla 2 repetida innecesariamente).",
                    _configuracion.PenalizacionAccionRepetida);

                return ResultadoAccion.ConInfraccion(infraccion);
            }

            if (!SeccionadorAbierto)
            {
                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.BloquearYSeñalizar,
                    TipoInfraccion.AccionFueraDeOrden,
                    "Error de secuencia: no se puede bloquear y señalizar (Regla 2) antes de abrir el seccionador principal (Regla 1).",
                    _configuracion.PenalizacionErrorSecuencia);

                return ResultadoAccion.ConInfraccion(infraccion);
            }

            CompletarPaso(ReglaDeOro.BloquearYSeñalizar);
            return ResultadoAccion.Satisfactorio(
                "Regla 2 completada: candado y tarjeta de bloqueo colocados correctamente.");
        }

        /// <inheritdoc />
        public ResultadoVerificacionFase VerificarAusenciaTensionEnFase(FaseElectrica fase)
        {
            if (!Enum.IsDefined(typeof(FaseElectrica), fase))
            {
                throw new ArgumentOutOfRangeException(nameof(fase), "La fase eléctrica especificada no es válida.");
            }

            if (_estadoActual != EstadoSimulacion.EnProgreso)
            {
                return new ResultadoVerificacionFase(
                    fase,
                    HayTensionEnBarras,
                    false,
                    true,
                    _fasesVerificadas.Count,
                    ObtenerMensajeBloqueoPorEstado());
            }

            // Caso 1: Seccionador cerrado (Regla 1 pendiente) -> El detector informa presencia de tensión sin accidente, sin validar.
            if (!SeccionadorAbierto)
            {
                string descripcion = string.Format(
                    "Presencia de tensión detectada en fase {0}: el seccionador principal sigue cerrado (Regla 1 pendiente). Verificación no válida.",
                    fase);

                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.VerificarAusenciaTension,
                    TipoInfraccion.MedicionConTensionPresente,
                    descripcion,
                    _configuracion.PenalizacionErrorSecuencia);

                return new ResultadoVerificacionFase(
                    fase,
                    true,
                    false,
                    false,
                    _fasesVerificadas.Count,
                    descripcion,
                    infraccion);
            }

            // Caso 2: Regla 1 completada pero falta Regla 2 -> Error de secuencia, no se valida la verificación.
            if (!BloqueoColocado)
            {
                string descripcion = string.Format(
                    "Error de secuencia al medir fase {0}: debe colocar candado y tarjeta de bloqueo (Regla 2) antes de verificar ausencia de tensión (Regla 3).",
                    fase);

                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.VerificarAusenciaTension,
                    TipoInfraccion.AccionFueraDeOrden,
                    descripcion,
                    _configuracion.PenalizacionErrorSecuencia);

                return new ResultadoVerificacionFase(
                    fase,
                    false,
                    false,
                    false,
                    _fasesVerificadas.Count,
                    descripcion,
                    infraccion);
            }

            // Caso 2b: Escenario de falla con retorno de tensión inesperado en esta fase (sin infracción al detectar).
            if (_escenario.Tipo == TipoEscenario.FallaRetornoTension
                && _escenario.FaseConRetorno.HasValue
                && fase == _escenario.FaseConRetorno.Value)
            {
                _condicionInseguraDetectada = true;

                string descripcionFalla = string.Format(
                    "CONDICIÓN INSEGURA DETECTADA: presencia de tensión por retorno inesperado en fase {0} aun con seccionador abierto y bloqueado. Detenga la maniobra y reporte la condición insegura sin colocar puesta a tierra.",
                    fase);

                ResultadoVerificacionFase resultadoFalla = new ResultadoVerificacionFase(
                    fase,
                    true,
                    false,
                    false,
                    _fasesVerificadas.Count,
                    descripcionFalla,
                    null);

                Action<ResultadoVerificacionFase>? handlerFalla = OnTensionDetectadaEnFalla;
                if (handlerFalla != null)
                {
                    handlerFalla(resultadoFalla);
                }

                return resultadoFalla;
            }

            // Caso 3: Fase ya verificada anteriormente -> Infracción por acción repetida.
            if (_fasesVerificadasSet.Contains(fase))
            {
                string descripcion = string.Format(
                    "Acción repetida: la ausencia de tensión en la fase {0} ya fue verificada previamente.",
                    fase);

                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.VerificarAusenciaTension,
                    TipoInfraccion.AccionRepetida,
                    descripcion,
                    _configuracion.PenalizacionAccionRepetida);

                return new ResultadoVerificacionFase(
                    fase,
                    false,
                    false,
                    false,
                    _fasesVerificadas.Count,
                    descripcion,
                    infraccion);
            }

            // Caso 4: Verificación válida de la fase.
            _fasesVerificadasSet.Add(fase);
            _fasesVerificadas.Add(fase);

            string mensajeExito = string.Format(
                "Ausencia de tensión verificada correctamente en fase {0} ({1}/{2} fases verificadas).",
                fase,
                _fasesVerificadas.Count,
                TotalFasesTrifasicas);

            ResultadoVerificacionFase resultado = new ResultadoVerificacionFase(
                fase,
                false,
                true,
                false,
                _fasesVerificadas.Count,
                mensajeExito);

            Action<ResultadoVerificacionFase>? handlerFase = OnFaseVerificada;
            if (handlerFase != null)
            {
                handlerFase(resultado);
            }

            if (_fasesVerificadas.Count == TotalFasesTrifasicas && !AusenciaTensionVerificada)
            {
                CompletarPaso(ReglaDeOro.VerificarAusenciaTension);
            }

            return resultado;
        }

        /// <inheritdoc />
        public ResultadoAccion ColocarPuestaATierraYCortocircuito()
        {
            ResultadoAccion? bloqueo = VerificarEstadoEnProgresoParaAccion();
            if (bloqueo != null)
            {
                return bloqueo;
            }

            if (PuestaATierraColocada)
            {
                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.PonerATierraYEnCortocircuito,
                    TipoInfraccion.AccionRepetida,
                    "Las pinzas de puesta a tierra y en cortocircuito ya fueron colocadas (Regla 4 repetida innecesariamente).",
                    _configuracion.PenalizacionAccionRepetida);

                return ResultadoAccion.ConInfraccion(infraccion);
            }

            if (_escenario.Tipo == TipoEscenario.FallaRetornoTension
                && HayTensionEnBarras
                && (_condicionInseguraDetectada || (SeccionadorAbierto && BloqueoColocado)))
            {
                string descripcionArco = string.Format(
                    "ACCIDENTE FATAL (Arco eléctrico / Electrocución): intento de colocar puesta a tierra y en cortocircuito con retorno de tensión activo en la fase {0}.",
                    _escenario.FaseConRetorno);

                RegistroAccidente accidente = RegistrarAccidenteFatal(
                    ReglaDeOro.VerificarAusenciaTension,
                    descripcionArco);

                return ResultadoAccion.ConAccidente(accidente);
            }

            if (!AusenciaTensionVerificada)
            {
                string descripcion = string.Format(
                    "Error de secuencia: no se puede poner a tierra y en cortocircuito (Regla 4) sin haber verificado ausencia de tensión en las 3 fases (Regla 3). Fases verificadas: {0}/{1}.",
                    _fasesVerificadas.Count,
                    TotalFasesTrifasicas);

                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.PonerATierraYEnCortocircuito,
                    TipoInfraccion.AccionFueraDeOrden,
                    descripcion,
                    _configuracion.PenalizacionErrorSecuencia);

                return ResultadoAccion.ConInfraccion(infraccion);
            }

            CompletarPaso(ReglaDeOro.PonerATierraYEnCortocircuito);
            return ResultadoAccion.Satisfactorio(
                "Regla 4 completada: pinzas de puesta a tierra y en cortocircuito colocadas correctamente.");
        }

        /// <inheritdoc />
        public ResultadoAccion DelimitarYSeñalizarZonaTrabajo()
        {
            ResultadoAccion? bloqueo = VerificarEstadoEnProgresoParaAccion();
            if (bloqueo != null)
            {
                return bloqueo;
            }

            if (ZonaDelimitada)
            {
                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.DelimitarYSeñalizarZona,
                    TipoInfraccion.AccionRepetida,
                    "El vallado y el cartel de zona segura ya fueron colocados (Regla 5 repetida innecesariamente).",
                    _configuracion.PenalizacionAccionRepetida);

                return ResultadoAccion.ConInfraccion(infraccion);
            }

            if (!PuestaATierraColocada)
            {
                RegistroInfraccion infraccion = RegistrarInfraccion(
                    ReglaDeOro.DelimitarYSeñalizarZona,
                    TipoInfraccion.AccionFueraDeOrden,
                    "Error de secuencia: no se puede delimitar y señalizar la zona segura (Regla 5) antes de colocar la puesta a tierra y en cortocircuito (Regla 4).",
                    _configuracion.PenalizacionErrorSecuencia);

                return ResultadoAccion.ConInfraccion(infraccion);
            }

            _estadoActual = EstadoSimulacion.CompletadaConExito;
            CompletarPaso(ReglaDeOro.DelimitarYSeñalizarZona);

            ResultadoEvaluacion evaluacionFinal = ObtenerEvaluacion();
            Action<ResultadoEvaluacion>? handlerFinalizada = OnSimulacionFinalizada;
            if (handlerFinalizada != null)
            {
                handlerFinalizada(evaluacionFinal);
            }

            return ResultadoAccion.Satisfactorio(
                "Regla 5 completada: zona de trabajo delimitada y señalizada. Simulación completada con éxito.");
        }

        /// <inheritdoc />
        public ResultadoAccion InteractuarConBarras()
        {
            if (_estadoActual == EstadoSimulacion.CompletadaConExito)
            {
                return ResultadoAccion.Satisfactorio(
                    "Interacción segura con las barras colectoras: las 5 Reglas de Oro ya fueron completadas.");
            }

            ResultadoAccion? bloqueo = VerificarEstadoEnProgresoParaAccion();
            if (bloqueo != null)
            {
                return bloqueo;
            }

            if (!PuestaATierraColocada)
            {
                ReglaDeOro reglaFaltante = ObtenerPrimeraReglaPendienteHastaRegla4();
                string descripcion = string.Format(
                    "ACCIDENTE FATAL (Electrocución / Arco eléctrico): contacto con las barras colectoras sin completar hasta la Regla 4 inclusive. Regla pendiente crítica: {0}.",
                    reglaFaltante);

                RegistroAccidente accidente = RegistrarAccidenteFatal(reglaFaltante, descripcion);
                return ResultadoAccion.ConAccidente(accidente);
            }

            // Regla 4 completada pero falta Regla 5: no hay accidente eléctrico, pero sí error de procedimiento.
            RegistroInfraccion infraccion = RegistrarInfraccion(
                ReglaDeOro.DelimitarYSeñalizarZona,
                TipoInfraccion.InteraccionSinDelimitacion,
                "Error de secuencia: las barras están puestas a tierra, pero debe delimitar y señalizar la zona de trabajo (Regla 5) antes de intervenir.",
                _configuracion.PenalizacionErrorSecuencia);

            return ResultadoAccion.ConInfraccion(infraccion);
        }

        /// <inheritdoc />
        public ResultadoAccion ReportarCondicionInseguraYDetener(string? observacion = null)
        {
            ResultadoAccion? bloqueo = VerificarEstadoEnProgresoParaAccion();
            if (bloqueo != null)
            {
                return bloqueo;
            }

            if (!_condicionInseguraDetectada)
            {
                ReglaDeOro reglaRelacionada = ProximaReglaEsperada ?? ReglaDeOro.VerificarAusenciaTension;
                RegistroInfraccion infraccion = RegistrarInfraccion(
                    reglaRelacionada,
                    TipoInfraccion.AccionFueraDeOrden,
                    "Reporte improcedente: no se ha detectado ninguna condición insegura de retorno de tensión en las fases verificadas.",
                    _configuracion.PenalizacionErrorSecuencia);

                return ResultadoAccion.ConInfraccion(infraccion);
            }

            _estadoActual = EstadoSimulacion.DetenidaPorCondicionInsegura;

            string detalle = observacion != null && !string.IsNullOrWhiteSpace(observacion)
                ? observacion.Trim()
                : string.Format(
                    "Condición insegura reportada y maniobra detenida a tiempo: retorno de tensión en fase {0}.",
                    _escenario.FaseConRetorno);

            Action<string>? handlerReporte = OnCondicionInseguraReportada;
            if (handlerReporte != null)
            {
                handlerReporte(detalle);
            }

            ResultadoEvaluacion evaluacionFinal = ObtenerEvaluacion();
            Action<ResultadoEvaluacion>? handlerFinalizada = OnSimulacionFinalizada;
            if (handlerFinalizada != null)
            {
                handlerFinalizada(evaluacionFinal);
            }

            return ResultadoAccion.Satisfactorio(detalle);
        }

        /// <inheritdoc />
        public ResultadoEvaluacion ObtenerEvaluacion()
        {
            int puntajeFinal = _estadoActual == EstadoSimulacion.FallidaPorAccidente ? 0 : _puntajeActual;
            string veredicto = ConstruirVeredicto(puntajeFinal);

            return new ResultadoEvaluacion(
                _estadoActual,
                _configuracion.PuntajeInicial,
                puntajeFinal,
                _configuracion.PuntajeMinimoAprobacion,
                _pasosCompletados,
                _fasesVerificadas,
                _infracciones,
                _accidenteOcurrido,
                veredicto);
        }

        private ResultadoAccion? VerificarEstadoEnProgresoParaAccion()
        {
            if (_estadoActual == EstadoSimulacion.EnProgreso)
            {
                return null;
            }

            return ResultadoAccion.Bloqueado(ObtenerMensajeBloqueoPorEstado());
        }

        private string ObtenerMensajeBloqueoPorEstado()
        {
            switch (_estadoActual)
            {
                case EstadoSimulacion.NoIniciada:
                    return "Acción bloqueada: la simulación aún no fue iniciada.";
                case EstadoSimulacion.CompletadaConExito:
                    return "Acción bloqueada: la simulación ya fue completada con éxito.";
                case EstadoSimulacion.FallidaPorAccidente:
                    return "Acción bloqueada: la simulación finalizó por un accidente eléctrico fatal.";
                case EstadoSimulacion.DetenidaPorCondicionInsegura:
                    return "Acción bloqueada: la simulación finalizó de forma segura por reporte de condición insegura.";
                default:
                    return "Acción bloqueada por el estado actual de la simulación.";
            }
        }

        private void CompletarPaso(ReglaDeOro regla)
        {
            _pasosCompletadosSet.Add(regla);
            _pasosCompletados.Add(regla);

            Action<ReglaDeOro>? handler = OnPasoCompletado;
            if (handler != null)
            {
                handler(regla);
            }
        }

        private RegistroInfraccion RegistrarInfraccion(
            ReglaDeOro pasoRelacionado,
            TipoInfraccion tipo,
            string descripcion,
            int penalizacion)
        {
            RegistroInfraccion infraccion = new RegistroInfraccion(
                _proveedorTiempo.UtcNow,
                pasoRelacionado,
                tipo,
                descripcion,
                penalizacion);

            _infracciones.Add(infraccion);
            _puntajeActual = Math.Max(0, _puntajeActual - penalizacion);

            Action<RegistroInfraccion>? handler = OnErrorSecuencia;
            if (handler != null)
            {
                handler(infraccion);
            }

            return infraccion;
        }

        private RegistroAccidente RegistrarAccidenteFatal(ReglaDeOro reglaFaltante, string descripcion)
        {
            RegistroAccidente accidente = new RegistroAccidente(
                _proveedorTiempo.UtcNow,
                TipoAccidente.ElectrocucionOArcoElectrico,
                reglaFaltante,
                descripcion);

            _accidenteOcurrido = accidente;
            _estadoActual = EstadoSimulacion.FallidaPorAccidente;
            _puntajeActual = 0;

            Action<RegistroAccidente>? handlerAccidente = OnAccidenteOcurrido;
            if (handlerAccidente != null)
            {
                handlerAccidente(accidente);
            }

            ResultadoEvaluacion evaluacionFinal = ObtenerEvaluacion();
            Action<ResultadoEvaluacion>? handlerFinalizada = OnSimulacionFinalizada;
            if (handlerFinalizada != null)
            {
                handlerFinalizada(evaluacionFinal);
            }

            return accidente;
        }

        private ReglaDeOro ObtenerPrimeraReglaPendienteHastaRegla4()
        {
            if (!SeccionadorAbierto)
            {
                return ReglaDeOro.CortarFuentesTension;
            }

            if (!BloqueoColocado)
            {
                return ReglaDeOro.BloquearYSeñalizar;
            }

            if (!AusenciaTensionVerificada)
            {
                return ReglaDeOro.VerificarAusenciaTension;
            }

            return ReglaDeOro.PonerATierraYEnCortocircuito;
        }

        private string ConstruirVeredicto(int puntajeFinal)
        {
            switch (_estadoActual)
            {
                case EstadoSimulacion.NoIniciada:
                    return "Simulación pendiente de inicio.";
                case EstadoSimulacion.EnProgreso:
                    return string.Format(
                        "Simulación en progreso ({0}/5 reglas completadas, puntaje parcial: {1}).",
                        _pasosCompletados.Count,
                        puntajeFinal);
                case EstadoSimulacion.FallidaPorAccidente:
                    return "REPROBADO POR ACCIDENTE FATAL: se produjo contacto con barras sin completar la puesta a tierra (puntaje 0).";
                case EstadoSimulacion.CompletadaConExito:
                    if (puntajeFinal < _configuracion.PuntajeMinimoAprobacion)
                    {
                        return string.Format(
                            "NO APROBADO: completó las 5 Reglas de Oro, pero el puntaje final ({0}) es inferior al mínimo requerido ({1}) debido a {2} infracción(es).",
                            puntajeFinal,
                            _configuracion.PuntajeMinimoAprobacion,
                            _infracciones.Count);
                    }

                    if (_infracciones.Count == 0)
                    {
                        return string.Format(
                            "APROBADO CON EXCELENCIA: completó las 5 Reglas de Oro sin infracciones (puntaje: {0}/{1}).",
                            puntajeFinal,
                            _configuracion.PuntajeInicial);
                    }

                    return string.Format(
                        "APROBADO CON OBSERVACIONES: completó las 5 Reglas de Oro con {0} infracción(es) (puntaje: {1}/{2}).",
                        _infracciones.Count,
                        puntajeFinal,
                        _configuracion.PuntajeInicial);
                case EstadoSimulacion.DetenidaPorCondicionInsegura:
                    if (puntajeFinal < _configuracion.PuntajeMinimoAprobacion)
                    {
                        return string.Format(
                            "NO APROBADO: reportó la condición insegura y detuvo la maniobra, pero el puntaje final ({0}) es inferior al mínimo requerido ({1}) debido a {2} infracción(es).",
                            puntajeFinal,
                            _configuracion.PuntajeMinimoAprobacion,
                            _infracciones.Count);
                    }

                    if (_infracciones.Count == 0)
                    {
                        return string.Format(
                            "APROBADO POR DETECCIÓN DE CONDICIÓN INSEGURA: identificó el retorno de tensión y detuvo la maniobra a tiempo sin infracciones (puntaje: {0}/{1}).",
                            puntajeFinal,
                            _configuracion.PuntajeInicial);
                    }

                    return string.Format(
                        "APROBADO CON OBSERVACIONES POR DETECCIÓN DE CONDICIÓN INSEGURA: identificó la condición insegura con {0} infracción(es) previa(s) (puntaje: {1}/{2}).",
                        _infracciones.Count,
                        puntajeFinal,
                        _configuracion.PuntajeInicial);
                default:
                    return "Estado de evaluación desconocido.";
            }
        }
    }
}
