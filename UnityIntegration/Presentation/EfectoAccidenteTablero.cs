#nullable enable
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Ejecuta efectos visuales reales de arco eléctrico al ocurrir un accidente fatal:
    /// partículas de chispas URP, humo ascendente, luz puntual parpadeante, flash HUD y sacudida VR-safe.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class EfectoAccidenteTablero : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private SimuladorTableroController? _controlador;
        [SerializeField] private ParticleSystem? _particulasChispas;
        [SerializeField] private ParticleSystem? _particulasHumo;
        [SerializeField] private Light? _luzArco;
        [SerializeField] private Transform? _camaraTransform;
        [SerializeField] private Image? _flashHud;

        [Header("Parámetros de Arco Eléctrico")]
        [SerializeField] private float _duracionLuzArco = 0.9f;
        [SerializeField] private float _intensidadMaxLuz = 18f;
        [SerializeField] private float _duracionFlashHud = 0.45f;
        [SerializeField] private float _amplitudSacudida = 0.045f;
        [SerializeField] private float _duracionSacudida = 0.55f;

        private bool _luzActiva;
        private float _tiempoLuz;
        private bool _flashActivo;
        private float _tiempoFlash;
        private bool _sacudidaActiva;
        private float _tiempoSacudida;
        private Vector3 _posicionPreSacudida;
        private bool _posicionGuardada;

        private void Awake()
        {
            DetenerEfectos(true);
        }

        private void OnEnable()
        {
            if (_controlador != null)
            {
                _controlador.OnAccidenteOcurrido += ManejarAccidenteOcurrido;
                _controlador.OnSimulacionReiniciada += ManejarReinicio;
                _controlador.OnEstadoActualizado += ManejarEstadoActualizado;
            }
            DetenerEfectos(true);
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnAccidenteOcurrido -= ManejarAccidenteOcurrido;
                _controlador.OnSimulacionReiniciada -= ManejarReinicio;
                _controlador.OnEstadoActualizado -= ManejarEstadoActualizado;
            }
            DetenerEfectos(true);
        }

        private void LateUpdate()
        {
            ActualizarLuzArco();
            ActualizarFlashHud();
            ActualizarSacudidaCamara();
        }

        private void ManejarAccidenteOcurrido(RegistroAccidente accidente)
        {
            if (_particulasChispas != null)
            {
                _particulasChispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _particulasChispas.Play(true);
            }

            if (_particulasHumo != null)
            {
                _particulasHumo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _particulasHumo.Play(true);
            }

            if (_luzArco != null)
            {
                _luzArco.enabled = true;
                _luzArco.intensity = _intensidadMaxLuz;
                _luzActiva = true;
                _tiempoLuz = 0f;
            }

            if (_flashHud != null)
            {
                _flashHud.gameObject.SetActive(true);
                _flashHud.color = new Color(0.85f, 0.94f, 1f, 0.52f);
                _flashActivo = true;
                _tiempoFlash = 0f;
            }

            if (PuedeSacudirCamaraDesktop() && _camaraTransform != null)
            {
                _posicionPreSacudida = _camaraTransform.localPosition;
                _posicionGuardada = true;
                _sacudidaActiva = true;
                _tiempoSacudida = 0f;
            }
        }

        private void ManejarReinicio()
        {
            DetenerEfectos(true);
        }

        private void ManejarEstadoActualizado()
        {
            if (_controlador != null && _controlador.EstadoActual == EstadoSimulacion.NoIniciada)
            {
                DetenerEfectos(true);
            }
        }

        private void ActualizarLuzArco()
        {
            if (!_luzActiva || _luzArco == null)
            {
                return;
            }

            _tiempoLuz += Time.deltaTime;
            float duracion = Mathf.Max(0.1f, _duracionLuzArco);
            if (_tiempoLuz >= duracion)
            {
                _luzArco.intensity = 0f;
                _luzArco.enabled = false;
                _luzActiva = false;
                return;
            }

            float progreso = _tiempoLuz / duracion;
            float decaimiento = Mathf.Pow(1f - progreso, 1.45f);
            float parpadeo = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(_tiempoLuz * 79f) * Mathf.Cos(_tiempoLuz * 127f));
            _luzArco.intensity = _intensidadMaxLuz * decaimiento * parpadeo;
            _luzArco.color = Color.Lerp(
                new Color(0.55f, 0.82f, 1f, 1f),
                new Color(1f, 0.92f, 0.68f, 1f),
                parpadeo);
        }

        private void ActualizarFlashHud()
        {
            if (!_flashActivo || _flashHud == null)
            {
                return;
            }

            _tiempoFlash += Time.unscaledDeltaTime;
            float duracion = Mathf.Max(0.08f, _duracionFlashHud);
            if (_tiempoFlash >= duracion)
            {
                _flashHud.color = new Color(0.85f, 0.94f, 1f, 0f);
                _flashHud.gameObject.SetActive(false);
                _flashActivo = false;
                return;
            }

            float alfa = 0.52f * (1f - (_tiempoFlash / duracion));
            _flashHud.color = new Color(0.85f, 0.94f, 1f, alfa);
        }

        private void ActualizarSacudidaCamara()
        {
            if (!_sacudidaActiva || _camaraTransform == null)
            {
                return;
            }

            _tiempoSacudida += Time.unscaledDeltaTime;
            float duracion = Mathf.Max(0.08f, _duracionSacudida);
            if (_tiempoSacudida >= duracion)
            {
                RestaurarPosicionCamara();
                return;
            }

            float amortiguacion = 1f - (_tiempoSacudida / duracion);
            float amplitud = _amplitudSacudida * amortiguacion * amortiguacion;
            float dx = Mathf.Sin(_tiempoSacudida * 97f) * amplitud;
            float dy = Mathf.Cos(_tiempoSacudida * 113f) * amplitud * 0.85f;
            _camaraTransform.localPosition = _posicionPreSacudida + new Vector3(dx, dy, 0f);
        }

        private void DetenerEfectos(bool restaurarCamara)
        {
            if (_particulasChispas != null)
            {
                _particulasChispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (_particulasHumo != null)
            {
                _particulasHumo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (_luzArco != null)
            {
                _luzArco.intensity = 0f;
                _luzArco.enabled = false;
            }
            _luzActiva = false;

            if (_flashHud != null)
            {
                _flashHud.color = new Color(0.85f, 0.94f, 1f, 0f);
                _flashHud.gameObject.SetActive(false);
            }
            _flashActivo = false;

            if (restaurarCamara)
            {
                RestaurarPosicionCamara();
            }
        }

        private void RestaurarPosicionCamara()
        {
            _sacudidaActiva = false;
            if (_posicionGuardada && _camaraTransform != null)
            {
                _camaraTransform.localPosition = _posicionPreSacudida;
            }
            _posicionGuardada = false;
        }

        private bool PuedeSacudirCamaraDesktop()
        {
            if (_camaraTransform == null || XRSettings.isDeviceActive)
            {
                return false;
            }

            return FindAnyObjectByType<XROrigin>() == null;
        }
    }
}
