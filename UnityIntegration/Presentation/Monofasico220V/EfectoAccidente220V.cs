#nullable enable
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Monofasico220V;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Efectos VFX de arco eléctrico (chispas URP, humo, luz puntual parpadeante, flash HUD y sacudida VR-safe)
    /// para electrocución por intervención con tensión y chispazo breve al quemar el fusible del multímetro.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class EfectoAccidente220V : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private TableroMonofasicoController? _controlador;
        [SerializeField] private ParticleSystem? _particulasChispas;
        [SerializeField] private ParticleSystem? _particulasHumo;
        [SerializeField] private Light? _luzArco;
        [SerializeField] private Transform? _camaraTransform;
        [SerializeField] private Image? _flashHud;

        private bool _luzActiva;
        private float _tiempoLuz;
        private float _duracionLuzActual = 0.85f;
        private float _intensidadLuzActual = 14f;
        private bool _flashActivo;
        private float _tiempoFlash;
        private bool _sacudidaActiva;
        private float _tiempoSacudida;
        private Vector3 _posPreSacudida;
        private bool _posGuardada;

        private void Awake()
        {
            DetenerTodo(true);
        }

        private void OnEnable()
        {
            if (_controlador != null)
            {
                _controlador.OnAccidenteElectrico += ManejarAccidente;
                _controlador.OnFusibleQuemado += ManejarFusibleQuemado;
                _controlador.OnCortocircuitoPorCableado += ManejarCortoCableado;
                _controlador.OnSesionIniciada += ManejarInicioSesion;
            }
            DetenerTodo(true);
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnAccidenteElectrico -= ManejarAccidente;
                _controlador.OnFusibleQuemado -= ManejarFusibleQuemado;
                _controlador.OnCortocircuitoPorCableado -= ManejarCortoCableado;
                _controlador.OnSesionIniciada -= ManejarInicioSesion;
            }
            DetenerTodo(true);
        }

        private void LateUpdate()
        {
            if (_luzActiva && _luzArco != null)
            {
                _tiempoLuz += Time.deltaTime;
                if (_tiempoLuz >= _duracionLuzActual)
                {
                    _luzArco.intensity = 0f;
                    _luzArco.enabled = false;
                    _luzActiva = false;
                }
                else
                {
                    float p = _tiempoLuz / _duracionLuzActual;
                    float parpadeo = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(_tiempoLuz * 82f));
                    _luzArco.intensity = _intensidadLuzActual * Mathf.Pow(1f - p, 1.4f) * parpadeo;
                }
            }

            if (_flashActivo && _flashHud != null)
            {
                _tiempoFlash += Time.unscaledDeltaTime;
                const float durFlash = 0.42f;
                if (_tiempoFlash >= durFlash)
                {
                    _flashHud.color = new Color(0.85f, 0.94f, 1f, 0f);
                    _flashHud.gameObject.SetActive(false);
                    _flashActivo = false;
                }
                else
                {
                    _flashHud.color = new Color(0.85f, 0.94f, 1f, 0.48f * (1f - _tiempoFlash / durFlash));
                }
            }

            if (_sacudidaActiva && _camaraTransform != null)
            {
                _tiempoSacudida += Time.unscaledDeltaTime;
                const float durSac = 0.48f;
                if (_tiempoSacudida >= durSac)
                {
                    RestaurarCamara();
                }
                else
                {
                    float a = 0.028f * (1f - _tiempoSacudida / durSac);
                    _camaraTransform.localPosition = _posPreSacudida + new Vector3(
                        Mathf.Sin(_tiempoSacudida * 95f) * a,
                        Mathf.Cos(_tiempoSacudida * 112f) * a * 0.8f,
                        0f);
                }
            }
        }

        private void ManejarAccidente(RegistroAccidente _)
        {
            DispararVfx(true);
        }

        private void ManejarFusibleQuemado(ResultadoMedicion _)
        {
            DispararVfx(false);
        }

        private void ManejarCortoCableado(ResultadoValidacionCableado220V _)
        {
            DispararVfx(false);
        }

        private void ManejarInicioSesion()
        {
            DetenerTodo(true);
        }

        private void DispararVfx(bool esAccidenteFatal)
        {
            if (_particulasChispas != null)
            {
                _particulasChispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _particulasChispas.Play(true);
            }

            if (esAccidenteFatal && _particulasHumo != null)
            {
                _particulasHumo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _particulasHumo.Play(true);
            }

            if (_luzArco != null)
            {
                _luzArco.enabled = true;
                _duracionLuzActual = esAccidenteFatal ? 0.85f : 0.30f;
                _intensidadLuzActual = esAccidenteFatal ? 14f : 7f;
                _luzArco.intensity = _intensidadLuzActual;
                _luzActiva = true;
                _tiempoLuz = 0f;
            }

            if (_flashHud != null)
            {
                _flashHud.gameObject.SetActive(true);
                _flashHud.color = esAccidenteFatal
                    ? new Color(0.85f, 0.94f, 1f, 0.50f)
                    : new Color(1f, 0.78f, 0.35f, 0.32f);
                _flashActivo = true;
                _tiempoFlash = 0f;
            }

            if (esAccidenteFatal && _camaraTransform != null && !XRSettings.isDeviceActive && FindAnyObjectByType<XROrigin>() == null)
            {
                _posPreSacudida = _camaraTransform.localPosition;
                _posGuardada = true;
                _sacudidaActiva = true;
                _tiempoSacudida = 0f;
            }
        }

        private void DetenerTodo(bool restaurarCamara)
        {
            if (_particulasChispas != null) _particulasChispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_particulasHumo != null) _particulasHumo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
            if (restaurarCamara) RestaurarCamara();
        }

        private void RestaurarCamara()
        {
            _sacudidaActiva = false;
            if (_posGuardada && _camaraTransform != null)
            {
                _camaraTransform.localPosition = _posPreSacudida;
            }
            _posGuardada = false;
        }
    }
}
