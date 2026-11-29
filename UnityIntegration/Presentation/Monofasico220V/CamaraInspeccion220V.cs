#nullable enable
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Cámara de inspección suave "Solo el Tablero" MR-Ready (New Input System):
    /// Alt + arrastrar o clic medio para orbitar, rueda para zoom a bornes y tecla V para encuadre frontal limpio.
    /// Incluye flag serializado <see cref="modoPassthroughMR"/> para fondo transparente en Meta Quest Passthrough.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class CamaraInspeccion220V : MonoBehaviour
    {
        private static readonly Color ColorFondoNeutro = new Color(0.071f, 0.086f, 0.118f, 1f); // #12161E

        [Header("Modo Realidad Mixta (MR / Passthrough)")]
        [SerializeField] private bool modoPassthroughMR = false;

        [Header("Referencias")]
        [SerializeField] private TableroMonofasicoController? _controlador;
        [SerializeField] private Vector3 _pivoteObjetivo = new Vector3(0f, 1.26f, -0.01f);

        [Header("Encuadre Frontal Ideal")]
        [SerializeField] private float _yawInicial = 0f;
        [SerializeField] private float _pitchInicial = 2f;
        [SerializeField] private float _distanciaInicial = 0.94f;

        [Header("Límites de Inspección")]
        [SerializeField] private float _yawMin = -42f;
        [SerializeField] private float _yawMax = 42f;
        [SerializeField] private float _pitchMin = -22f;
        [SerializeField] private float _pitchMax = 26f;
        [SerializeField] private float _distanciaMin = 0.42f;
        [SerializeField] private float _distanciaMax = 1.75f;

        [Header("Suavizado")]
        [SerializeField] private float _sensibilidadOrbita = 0.22f;
        [SerializeField] private float _sensibilidadZoom = 0.10f;
        [SerializeField] private float _suavizado = 12f;

        private Camera? _camara;
        private float _yawObjetivo;
        private float _pitchObjetivo;
        private float _distanciaObjetivo;
        private float _yawActual;
        private float _pitchActual;
        private float _distanciaActual;
        private bool _orbitando;
        private bool _desactivadoPorXR;

        public bool ModoPassthroughMR
        {
            get { return modoPassthroughMR; }
            set
            {
                modoPassthroughMR = value;
                AplicarConfiguracionFondoMR();
            }
        }

        private void Awake()
        {
            _camara = GetComponent<Camera>();
            AplicarConfiguracionFondoMR();
            VerificarEntornoXR();
            RestablecerObjetivoInmediato();
        }

        private void OnEnable()
        {
            AplicarConfiguracionFondoMR();
            VerificarEntornoXR();
            if (_controlador != null)
            {
                _controlador.OnSesionIniciada += RestablecerEncuadreSuave;
            }
        }

        private void OnDisable()
        {
            _orbitando = false;
            if (_controlador != null)
            {
                _controlador.OnSesionIniciada -= RestablecerEncuadreSuave;
            }
        }

        private void LateUpdate()
        {
            if (_desactivadoPorXR) return;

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

        private void AplicarConfiguracionFondoMR()
        {
            if (_camara == null) _camara = GetComponent<Camera>();
            if (_camara == null) return;

            _camara.clearFlags = CameraClearFlags.SolidColor;
            _camara.backgroundColor = modoPassthroughMR
                ? new Color(0f, 0f, 0f, 0f)
                : ColorFondoNeutro;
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
            bool altPresionado = teclado != null && (teclado.leftAltKey.isPressed || teclado.rightAltKey.isPressed);

            bool inicioOrbita = !sobreUi && (mouse.middleButton.wasPressedThisFrame || (altPresionado && mouse.leftButton.wasPressedThisFrame));
            bool mantieneOrbita = mouse.middleButton.isPressed || (altPresionado && mouse.leftButton.isPressed);

            if (inicioOrbita)
            {
                _orbitando = true;
            }
            else if (!mantieneOrbita)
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
