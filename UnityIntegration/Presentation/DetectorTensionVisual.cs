#nullable enable
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using UnityEngine;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Anima la sonda 3D del detector de tensión desde su soporte lateral hasta el borne medido (L1, L2 o L3),
    /// enciende su aro LED con MaterialPropertyBlock y retorna suavemente al soporte.
    /// </summary>
    public sealed class DetectorTensionVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private enum EstadoSonda
        {
            Reposo = 0,
            Acercando = 1,
            Midiendo = 2,
            Regresando = 3
        }

        [Header("Referencias")]
        [SerializeField] private SimuladorTableroController? _controlador;
        [SerializeField] private Transform? _sondaTransform;
        [SerializeField] private Transform? _soporteReposo;
        [SerializeField] private Transform? _contactoL1;
        [SerializeField] private Transform? _contactoL2;
        [SerializeField] private Transform? _contactoL3;
        [SerializeField] private Renderer? _rendererAroLed;

        [Header("Tiempos de Animación")]
        [SerializeField] private float _duracionDesplazamiento = 0.35f;
        [SerializeField] private float _duracionLectura = 0.55f;

        [Header("Colores LED Detector")]
        [SerializeField] private Color _colorLedReposo = new Color(0.18f, 0.20f, 0.22f, 1f);
        [SerializeField] private Color _colorLedSeguro = new Color(0.15f, 0.92f, 0.32f, 1f);
        [SerializeField] private Color _emisionLedSeguro = new Color(0.35f, 1.8f, 0.55f, 1f);
        [SerializeField] private Color _colorLedPeligro = new Color(1.0f, 0.16f, 0.08f, 1f);
        [SerializeField] private Color _emisionLedPeligro = new Color(2.8f, 0.25f, 0.10f, 1f);

        private MaterialPropertyBlock? _propertyBlock;
        private EstadoSonda _estado = EstadoSonda.Reposo;
        private float _tiempoEstado;
        private bool _hayTensionMedida;
        private Vector3 _posInicio;
        private Quaternion _rotInicio;
        private Transform? _objetivoActual;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            RestablecerInmediato();
        }

        private void OnEnable()
        {
            if (_controlador != null)
            {
                _controlador.OnFaseVerificada += ManejarFaseVerificada;
                _controlador.OnTensionDetectadaEnFase += ManejarTensionDetectada;
                _controlador.OnSimulacionReiniciada += RestablecerInmediato;
                _controlador.OnEstadoActualizado += ManejarEstadoActualizado;
            }
            RestablecerInmediato();
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnFaseVerificada -= ManejarFaseVerificada;
                _controlador.OnTensionDetectadaEnFase -= ManejarTensionDetectada;
                _controlador.OnSimulacionReiniciada -= RestablecerInmediato;
                _controlador.OnEstadoActualizado -= ManejarEstadoActualizado;
            }
            RestablecerInmediato();
        }

        private void Update()
        {
            if (_sondaTransform == null || _soporteReposo == null || _estado == EstadoSonda.Reposo)
            {
                return;
            }

            _tiempoEstado += Time.deltaTime;
            float duracionIda = Mathf.Max(0.05f, _duracionDesplazamiento);
            float duracionLectura = Mathf.Max(0.10f, _duracionLectura);

            switch (_estado)
            {
                case EstadoSonda.Acercando:
                    if (_objetivoActual == null)
                    {
                        RestablecerInmediato();
                        return;
                    }

                    float tIda = Mathf.Clamp01(_tiempoEstado / duracionIda);
                    float suavizadoIda = Mathf.SmoothStep(0f, 1f, tIda);
                    _sondaTransform.position = Vector3.Lerp(_posInicio, _objetivoActual.position, suavizadoIda);
                    _sondaTransform.rotation = Quaternion.Slerp(_rotInicio, _objetivoActual.rotation, suavizadoIda);

                    if (tIda >= 1f)
                    {
                        _estado = EstadoSonda.Midiendo;
                        _tiempoEstado = 0f;
                        AplicarLedLectura(true);
                    }
                    break;

                case EstadoSonda.Midiendo:
                    if (_hayTensionMedida)
                    {
                        bool pulsoEncendido = Mathf.Sin(_tiempoEstado * Mathf.PI * 2f * 14f) >= 0f;
                        AplicarLedLectura(pulsoEncendido);
                    }

                    if (_tiempoEstado >= duracionLectura)
                    {
                        _posInicio = _sondaTransform.position;
                        _rotInicio = _sondaTransform.rotation;
                        _estado = EstadoSonda.Regresando;
                        _tiempoEstado = 0f;
                        AplicarColorLed(_colorLedReposo, Color.black);
                    }
                    break;

                case EstadoSonda.Regresando:
                    float tVuelta = Mathf.Clamp01(_tiempoEstado / duracionIda);
                    float suavizadoVuelta = Mathf.SmoothStep(0f, 1f, tVuelta);
                    _sondaTransform.position = Vector3.Lerp(_posInicio, _soporteReposo.position, suavizadoVuelta);
                    _sondaTransform.rotation = Quaternion.Slerp(_rotInicio, _soporteReposo.rotation, suavizadoVuelta);

                    if (tVuelta >= 1f)
                    {
                        RestablecerInmediato();
                    }
                    break;
            }
        }

        private void ManejarFaseVerificada(ResultadoVerificacionFase resultado)
        {
            if (resultado.VerificacionValida)
            {
                IniciarMedicion(resultado.Fase, false);
            }
        }

        private void ManejarTensionDetectada(ResultadoVerificacionFase resultado)
        {
            IniciarMedicion(resultado.Fase, true);
        }

        private void ManejarEstadoActualizado()
        {
            if (_controlador != null && _controlador.EstadoActual == EstadoSimulacion.NoIniciada)
            {
                RestablecerInmediato();
            }
        }

        private void IniciarMedicion(FaseElectrica fase, bool hayTension)
        {
            if (_sondaTransform == null || _soporteReposo == null)
            {
                return;
            }

            Transform? objetivo = ObtenerContactoFase(fase);
            if (objetivo == null)
            {
                return;
            }

            _objetivoActual = objetivo;
            _hayTensionMedida = hayTension;
            _posInicio = _sondaTransform.position;
            _rotInicio = _sondaTransform.rotation;
            _tiempoEstado = 0f;
            _estado = EstadoSonda.Acercando;
            AplicarColorLed(_colorLedReposo, Color.black);
        }

        private Transform? ObtenerContactoFase(FaseElectrica fase)
        {
            switch (fase)
            {
                case FaseElectrica.L1: return _contactoL1;
                case FaseElectrica.L2: return _contactoL2;
                case FaseElectrica.L3: return _contactoL3;
                default: return null;
            }
        }

        private void RestablecerInmediato()
        {
            _estado = EstadoSonda.Reposo;
            _tiempoEstado = 0f;
            _objetivoActual = null;
            _hayTensionMedida = false;

            if (_sondaTransform != null && _soporteReposo != null)
            {
                _sondaTransform.position = _soporteReposo.position;
                _sondaTransform.rotation = _soporteReposo.rotation;
            }

            AplicarColorLed(_colorLedReposo, Color.black);
        }

        private void AplicarLedLectura(bool encendido)
        {
            if (!encendido)
            {
                AplicarColorLed(_colorLedReposo, Color.black);
                return;
            }

            if (_hayTensionMedida)
            {
                AplicarColorLed(_colorLedPeligro, _emisionLedPeligro);
            }
            else
            {
                AplicarColorLed(_colorLedSeguro, _emisionLedSeguro);
            }
        }

        private void AplicarColorLed(Color baseColor, Color emissionColor)
        {
            if (_rendererAroLed == null)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            _rendererAroLed.GetPropertyBlock(_propertyBlock);
            Material? material = _rendererAroLed.sharedMaterial;
            int colorId = material != null && material.HasProperty(BaseColorId) ? BaseColorId : LegacyColorId;
            _propertyBlock.SetColor(colorId, baseColor);
            _propertyBlock.SetColor(EmissionColorId, emissionColor);
            _rendererAroLed.SetPropertyBlock(_propertyBlock);
        }
    }
}
