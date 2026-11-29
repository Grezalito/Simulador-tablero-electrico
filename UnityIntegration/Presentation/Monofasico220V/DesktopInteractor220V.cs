#nullable enable
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Interactor Desktop para el Módulo 1 (Tablero Monofásico 220 V) usando exclusivamente New Input System.
    /// Soporta clic izquierdo (operar / Punta Roja / reemplazar), clic derecho (fijar Punta Negra en bornes o Escape en fondo vacío)
    /// y atajos rápidos [1] Mano, [2] Tester, [3] Reemplazar, [X] Soltar Puntas, [Esc] Escape universal, [H] Ayuda, [M] Audio, [R] Reiniciar.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class DesktopInteractor220V : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Camera? _camara;
        [SerializeField] private TableroMonofasicoController? _controlador;
        [SerializeField] private AudioFeedback220V? _audioFeedback;
        [SerializeField] private Tablero220VHudController? _hud;

        [Header("Raycast")]
        [SerializeField] private float _distanciaMaximaRaycast = 8f;
        [SerializeField] private LayerMask _capasInteractuables = ~0;

        private ElementoInteractuable220V? _hoverActual;

        public event Action<ElementoInteractuable220V?, Vector2>? OnElementoHoverCambiado;
        public ElementoInteractuable220V? HoverActual => _hoverActual;

        private void Awake()
        {
            if (_camara == null) _camara = GetComponent<Camera>();
            if (_audioFeedback == null) _audioFeedback = FindAnyObjectByType<AudioFeedback220V>();
            if (_hud == null) _hud = FindAnyObjectByType<Tablero220VHudController>();
        }

        private void OnDisable()
        {
            LimpiarHover();
        }

        private void Update()
        {
            ProcesarAtajosTeclado();
            ProcesarMouseYRaycast();
        }

        private void ProcesarAtajosTeclado()
        {
            Keyboard? teclado = Keyboard.current;
            if (teclado == null || _controlador == null || !_controlador.SesionActiva) return;

            GameObject? seleccionado = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (seleccionado != null && seleccionado.GetComponentInParent<InputField>() != null) return;

            if (teclado.escapeKey.wasPressedThisFrame)
            {
                if (_hud != null)
                {
                    _hud.ProcesarEscapeUniversal();
                }
                else
                {
                    _controlador.EstablecerHerramienta(ModoHerramienta220V.ManoOperar);
                }
                return;
            }

            if (teclado.hKey.wasPressedThisFrame)
            {
                if (_hud != null)
                {
                    _hud.AlternarPanelAyuda();
                }
                return;
            }

            if (_hud != null && _hud.TieneModalBloqueanteAbierto)
            {
                return;
            }

            if (teclado.digit1Key.wasPressedThisFrame || teclado.numpad1Key.wasPressedThisFrame)
            {
                _controlador.EstablecerHerramienta(ModoHerramienta220V.ManoOperar);
            }
            else if (teclado.digit2Key.wasPressedThisFrame || teclado.numpad2Key.wasPressedThisFrame)
            {
                _controlador.EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro);
            }
            else if (teclado.digit3Key.wasPressedThisFrame || teclado.numpad3Key.wasPressedThisFrame)
            {
                _controlador.EstablecerHerramienta(ModoHerramienta220V.ReemplazarModulo);
            }
            else if (teclado.xKey.wasPressedThisFrame)
            {
                _controlador.SoltarPuntasTester();
            }
            else if (teclado.mKey.wasPressedThisFrame && _audioFeedback != null)
            {
                _audioFeedback.AlternarAudio();
            }
            else if (teclado.rKey.wasPressedThisFrame)
            {
                LimpiarHover();
                _controlador.ReiniciarSesionActual();
            }
        }

        private void ProcesarMouseYRaycast()
        {
            Mouse? mouse = Mouse.current;
            if (mouse == null || _camara == null || _controlador == null || !_controlador.SesionActiva
                || (_hud != null && _hud.TieneModalBloqueanteAbierto)
                || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                LimpiarHover();
                return;
            }

            Keyboard? teclado = Keyboard.current;
            bool altPresionado = teclado != null && (teclado.leftAltKey.isPressed || teclado.rightAltKey.isPressed);
            if (altPresionado || mouse.middleButton.isPressed)
            {
                LimpiarHover();
                return;
            }

            Vector2 posCursor = mouse.position.ReadValue();
            Ray rayo = _camara.ScreenPointToRay(posCursor);

            // Priorizar bornes si el rayo atraviesa tanto un borne como el cuerpo del módulo en modo Tester
            ElementoInteractuable220V? detectado = ResolverImpactoPrioritario(rayo);
            ActualizarHover(detectado, posCursor);

            if (_hoverActual != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _hoverActual.InteractuarClicIzquierdo();
                }
                else if (mouse.rightButton.wasPressedThisFrame)
                {
                    _hoverActual.InteractuarClicDerecho();
                }
            }
            else if (mouse.rightButton.wasPressedThisFrame && _hud != null)
            {
                // Clic derecho sobre el fondo vacío ejecuta el Escape Universal sin trabar al usuario
                _hud.ProcesarEscapeUniversal();
            }
        }

        private ElementoInteractuable220V? ResolverImpactoPrioritario(Ray rayo)
        {
            RaycastHit[] impactos = Physics.RaycastAll(rayo, _distanciaMaximaRaycast, _capasInteractuables);
            if (impactos.Length == 0) return null;

            Array.Sort(impactos, CompararDistancia);

            bool modoTester = _controlador != null && _controlador.HerramientaActual == ModoHerramienta220V.TesterMultimetro;
            ElementoInteractuable220V? primeroValido = null;

            for (int i = 0; i < impactos.Length; i++)
            {
                ElementoInteractuable220V? elem = impactos[i].collider.GetComponentInParent<ElementoInteractuable220V>();
                if (elem == null || !elem.isActiveAndEnabled) continue;

                if (primeroValido == null) primeroValido = elem;

                if (modoTester && elem.TipoElemento == TipoElemento220V.BorneMedicion)
                {
                    return elem;
                }
                if (!modoTester && (elem.TipoElemento == TipoElemento220V.PalancaModulo || elem.TipoElemento == TipoElemento220V.BotonTestDiferencial))
                {
                    return elem;
                }
            }

            return primeroValido;
        }

        private static int CompararDistancia(RaycastHit a, RaycastHit b)
        {
            return a.distance.CompareTo(b.distance);
        }

        private void ActualizarHover(ElementoInteractuable220V? nuevo, Vector2 posCursor)
        {
            if (_hoverActual == nuevo) return;

            if (_hoverActual != null) _hoverActual.SetHoverDesktop(false);
            _hoverActual = nuevo;
            if (_hoverActual != null) _hoverActual.SetHoverDesktop(true);

            OnElementoHoverCambiado?.Invoke(_hoverActual, posCursor);
        }

        private void LimpiarHover()
        {
            if (_hoverActual != null)
            {
                _hoverActual.SetHoverDesktop(false);
                _hoverActual = null;
                OnElementoHoverCambiado?.Invoke(null, Vector2.zero);
            }
        }
    }
}
