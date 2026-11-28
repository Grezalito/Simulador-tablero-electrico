#nullable enable
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Cámara de inspección suave para escritorio usando exclusivamente el New Input System:
    /// botón derecho sostenido para orbitar, rueda para zoom y tecla V para volver al encuadre frontal.
    /// Se desactiva automáticamente cuando hay un XR Origin o visor VR activo.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class CamaraInspeccionTablero : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private SimuladorTableroController? _controlador;
        [SerializeField] private Vector3 _pivoteObjetivo = new Vector3(0f, 1.38f, 0.14f);

        [Header("Encuadre Frontal Ideal")]
        [SerializeField] private float _yawInicial = 0f;
        [SerializeField] private float _pitchInicial = 5f;
        [SerializeField] private float _distanciaInicial = 2.38f;

        [Header("Límites de Inspección")]
        [SerializeField] private float _yawMin = -46f;
        [SerializeField] private float _yawMax = 46f;
        [SerializeField] private float _pitchMin = -10f;
        [SerializeField] private float _pitchMax = 30f;
        [SerializeField] private float _distanciaMin = 1.05f;
        [SerializeField] private float _distanciaMax = 3.05f;

        [Header("Suavizado")]
        [SerializeField] private float _sensibilidadOrbita = 0.22f;
        [SerializeField] private float _sensibilidadZoom = 0.18f;
        [SerializeField] private float _suavizado = 12f;

        private float _yawObjetivo;
        private float _pitchObjetivo;
        private float _distanciaObjetivo;
        private float _yawActual;
        private float _pitchActual;
        private float _distanciaActual;
        private bool _orbitando;
        private bool _desactivadoPorXR;

        private void Awake()
        {
            VerificarEntornoXR();
            RestablecerObjetivoInmediato();
        }

        private void OnEnable()
        {
            VerificarEntornoXR();
            if (_controlador != null)
            {
                _controlador.OnSimulacionReiniciada += RestablecerEncuadreSuave;
            }
        }

        private void OnDisable()
        {
            _orbitando = false;
            if (_controlador != null)
            {
                _controlador.OnSimulacionReiniciada -= RestablecerEncuadreSuave;
            }
        }

        private void LateUpdate()
        {
            if (_desactivadoPorXR)
            {
                return;
            }

            ProcesarEntrada();

            float factor = 1f - Mathf.Exp(-Mathf.Max(1f, _suavizado) * Time.unscaledDeltaTime);
            _yawActual = Mathf.Lerp(_yawActual, _yawObjetivo, factor);
            _pitchActual = Mathf.Lerp(_pitchActual, _pitchObjetivo, factor);
            _distanciaActual = Mathf.Lerp(_distanciaActual, _distanciaObjetivo, factor);

            AplicarTransform(_yawActual, _pitchActual, _distanciaActual);
        }

        public void RestablecerEncuadreSuave()
        {
            _orbitando = false;
            _yawObjetivo = _yawInicial;
            _pitchObjetivo = _pitchInicial;
            _distanciaObjetivo = _distanciaInicial;
        }

        private void RestablecerObjetivoInmediato()
        {
            _yawObjetivo = _yawInicial;
            _pitchObjetivo = _pitchInicial;
            _distanciaObjetivo = _distanciaInicial;
            _yawActual = _yawInicial;
            _pitchActual = _pitchInicial;
            _distanciaActual = _distanciaInicial;
            if (!_desactivadoPorXR)
            {
                AplicarTransform(_yawActual, _pitchActual, _distanciaActual);
            }
        }

        private void ProcesarEntrada()
        {
            if (_controlador == null || !_controlador.SesionActiva)
            {
                _orbitando = false;
                return;
            }

            GameObject? seleccionado = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (seleccionado != null && seleccionado.GetComponentInParent<InputField>() != null)
            {
                _orbitando = false;
                return;
            }

            Keyboard? teclado = Keyboard.current;
            if (teclado != null && teclado.vKey.wasPressedThisFrame)
            {
                RestablecerEncuadreSuave();
            }

            Mouse? mouse = Mouse.current;
            if (mouse == null)
            {
                _orbitando = false;
                return;
            }

            bool sobreUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (mouse.rightButton.wasPressedThisFrame && !sobreUi)
            {
                _orbitando = true;
            }
            else if (!mouse.rightButton.isPressed)
            {
                _orbitando = false;
            }

            if (_orbitando)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yawObjetivo = Mathf.Clamp(_yawObjetivo + delta.x * _sensibilidadOrbita, _yawMin, _yawMax);
                _pitchObjetivo = Mathf.Clamp(_pitchObjetivo - delta.y * _sensibilidadOrbita, _pitchMin, _pitchMax);
            }

            if (!sobreUi)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    float pasos = scrollY / 120f;
                    _distanciaObjetivo = Mathf.Clamp(_distanciaObjetivo - pasos * _sensibilidadZoom, _distanciaMin, _distanciaMax);
                }
            }
        }

        private void AplicarTransform(float yaw, float pitch, float distancia)
        {
            Quaternion rotacion = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 posicion = _pivoteObjetivo + rotacion * new Vector3(0f, 0f, -distancia);
            // Evitar atravesar el piso o la pared trasera de la sala eléctrica.
            posicion.y = Mathf.Max(0.35f, posicion.y);
            posicion.z = Mathf.Min(-0.18f, posicion.z);
            transform.position = posicion;
            transform.LookAt(_pivoteObjetivo);
        }

        private void VerificarEntornoXR()
        {
            if (XRSettings.isDeviceActive || FindAnyObjectByType<XROrigin>() != null)
            {
                _desactivadoPorXR = true;
                enabled = false;
            }
        }
    }
}
