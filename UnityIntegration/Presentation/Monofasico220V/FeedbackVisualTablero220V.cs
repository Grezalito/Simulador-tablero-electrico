#nullable enable
using TableroSimulador.Domain.Monofasico220V;
using UnityEngine;
using UnityEngine.UI;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Retroalimentación visual 3D en tiempo real para el Módulo 1 (Tablero Monofásico 220 V):
    /// palancas animadas con Quaternion.Slerp, ventanas mecánicas rojo/verde/ámbar, insignia DISPARADO del diferencial,
    /// 3 testigos de carga C1/C2/C3 con subtexto dinámico (220 V · OK / 0 V · APAGADO) y puntas 3D + cables LineRenderer.
    /// Usa exclusivamente <see cref="MaterialPropertyBlock"/>.
    /// </summary>
    public sealed class FeedbackVisualTablero220V : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly Color ColorVentanaOn = new Color(0.84f, 0.14f, 0.12f, 1f);
        private static readonly Color ColorVentanaOff = new Color(0.14f, 0.72f, 0.30f, 1f);
        private static readonly Color ColorVentanaTrip = new Color(1.0f, 0.56f, 0.08f, 1f);

        private static readonly Color ColorTestigoEncendido = new Color(1.0f, 0.86f, 0.45f, 1f);
        private static readonly Color EmisionTestigoEncendido = new Color(2.4f, 1.85f, 0.65f, 1f);
        private static readonly Color ColorTestigoApagado = new Color(0.18f, 0.17f, 0.16f, 1f);

        private static readonly Color ColorSubtextoOk = new Color(0.42f, 0.96f, 0.58f, 1f);
        private static readonly Color ColorSubtextoOff = new Color(0.54f, 0.58f, 0.64f, 1f);
        private static readonly Color ColorBadgeDisparado = new Color(0.86f, 0.16f, 0.06f, 1f);
        private static readonly Color ColorBadgeOn = new Color(0.08f, 0.24f, 0.48f, 1f);
        private static readonly Color ColorBadgeOff = new Color(0.08f, 0.44f, 0.22f, 1f);

        [Header("Controlador")]
        [SerializeField] private TableroMonofasicoController? _controlador;

        [Header("5 Módulos DIN (Orden: PiaGeneral, Diferencial, C1, C2, C3)")]
        [SerializeField] private Transform[] _pivotesPalancas = new Transform[5];
        [SerializeField] private Renderer[] _ventanasEstado = new Renderer[5];
        [SerializeField] private Transform? _botonTestVisual;
        [SerializeField] private Text? _textoEstadoDiferencial;
        [SerializeField] private float _anguloArribaX = -32f;
        [SerializeField] private float _anguloAbajoX = 32f;
        [SerializeField] private float _anguloDisparadaX = 12f;
        [SerializeField] private float _velocidadPalanca = 15f;

        [Header("3 Testigos de Carga (C1 Luces, C2 Tomas, C3 Taller)")]
        [SerializeField] private Renderer? _testigoCargaC1;
        [SerializeField] private Renderer? _testigoCargaC2;
        [SerializeField] private Renderer? _testigoCargaC3;
        [SerializeField] private Text? _textoEstadoTestigoC1;
        [SerializeField] private Text? _textoEstadoTestigoC2;
        [SerializeField] private Text? _textoEstadoTestigoC3;

        [Header("21 Puntos de Contacto de Bornes (Orden enum BorneMonofasicoId)")]
        [SerializeField] private Transform[] _puntosBornes = new Transform[21];

        [Header("Puntas 3D y Cables del Multímetro")]
        [SerializeField] private Transform? _puntaNegra3D;
        [SerializeField] private Transform? _puntaRoja3D;
        [SerializeField] private LineRenderer? _cablePuntaNegra;
        [SerializeField] private LineRenderer? _cablePuntaRoja;
        [SerializeField] private Vector3 _anclajeCableNegra = new Vector3(0.35f, 1.04f, -0.14f);
        [SerializeField] private Vector3 _anclajeCableRoja = new Vector3(0.37f, 0.99f, -0.14f);

        private readonly Quaternion[] _rotacionesObjetivo = new Quaternion[5];
        private MaterialPropertyBlock? _mpb;
        private Vector3 _posBaseBotonTest;
        private bool _posBaseBotonGuardada;
        private float _tiempoPulsoBotonTest;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (_botonTestVisual != null)
            {
                _posBaseBotonTest = _botonTestVisual.localPosition;
                _posBaseBotonGuardada = true;
            }
            SincronizarVisualesInmediato();
        }

        private void OnEnable()
        {
            if (_controlador != null)
            {
                _controlador.OnEstadoTableroActualizado += SincronizarVisuales;
                _controlador.OnSesionIniciada += SincronizarVisualesInmediato;
                _controlador.OnBotonTestPresionado += ManejarBotonTest;
            }
            SincronizarVisuales();
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnEstadoTableroActualizado -= SincronizarVisuales;
                _controlador.OnSesionIniciada -= SincronizarVisualesInmediato;
                _controlador.OnBotonTestPresionado -= ManejarBotonTest;
            }
        }

        private void Update()
        {
            float factor = 1f - Mathf.Exp(-_velocidadPalanca * Time.deltaTime);
            for (int i = 0; i < 5 && i < _pivotesPalancas.Length; i++)
            {
                if (_pivotesPalancas[i] != null)
                {
                    _pivotesPalancas[i].localRotation = Quaternion.Slerp(
                        _pivotesPalancas[i].localRotation,
                        _rotacionesObjetivo[i],
                        factor);
                }
            }

            if (_tiempoPulsoBotonTest > 0f && _botonTestVisual != null && _posBaseBotonGuardada)
            {
                _tiempoPulsoBotonTest = Mathf.Max(0f, _tiempoPulsoBotonTest - Time.deltaTime);
                float hunde = Mathf.Sin((_tiempoPulsoBotonTest / 0.16f) * Mathf.PI) * 0.0045f;
                _botonTestVisual.localPosition = _posBaseBotonTest + new Vector3(0f, 0f, hunde);
            }
        }

        private void ManejarBotonTest(bool _)
        {
            _tiempoPulsoBotonTest = 0.16f;
        }

        private void SincronizarVisualesInmediato()
        {
            SincronizarVisuales();
            for (int i = 0; i < 5 && i < _pivotesPalancas.Length; i++)
            {
                if (_pivotesPalancas[i] != null)
                {
                    _pivotesPalancas[i].localRotation = _rotacionesObjetivo[i];
                }
            }
        }

        private void SincronizarVisuales()
        {
            if (_controlador == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            for (int i = 0; i < 5; i++)
            {
                ModuloTablero220V modulo = (ModuloTablero220V)i;
                EstadoLlave220V estado = _controlador.ObtenerEstadoLlave(modulo);

                float anguloX = estado == EstadoLlave220V.Arriba
                    ? _anguloArribaX
                    : (estado == EstadoLlave220V.Disparada ? _anguloDisparadaX : _anguloAbajoX);

                _rotacionesObjetivo[i] = Quaternion.Euler(anguloX, 0f, 0f);

                if (i < _ventanasEstado.Length && _ventanasEstado[i] != null)
                {
                    Color colorVentana = estado == EstadoLlave220V.Arriba
                        ? ColorVentanaOn
                        : (estado == EstadoLlave220V.Disparada ? ColorVentanaTrip : ColorVentanaOff);
                    float multEmision = estado == EstadoLlave220V.Disparada ? 0.95f : 0.30f;

                    AplicarColorMpb(_ventanasEstado[i], colorVentana, colorVentana * multEmision);
                }
            }

            ActualizarEtiquetaDiferencial(_controlador.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));

            ActualizarTestigo(_testigoCargaC1, _textoEstadoTestigoC1, _controlador.CargaC1Activa);
            ActualizarTestigo(_testigoCargaC2, _textoEstadoTestigoC2, _controlador.CargaC2Activa);
            ActualizarTestigo(_testigoCargaC3, _textoEstadoTestigoC3, _controlador.CargaC3Activa);

            ActualizarPunta3D(_puntaNegra3D, _cablePuntaNegra, _controlador.Multimetro.PuntaNegraFijada, _anclajeCableNegra, -14f, -18f);
            ActualizarPunta3D(_puntaRoja3D, _cablePuntaRoja, _controlador.Multimetro.PuntaRojaActual, _anclajeCableRoja, -10f, 18f);
        }

        private void ActualizarEtiquetaDiferencial(EstadoLlave220V estado)
        {
            if (_textoEstadoDiferencial == null) return;

            if (estado == EstadoLlave220V.Disparada)
            {
                _textoEstadoDiferencial.text = "DISPARADO";
                _textoEstadoDiferencial.color = ColorBadgeDisparado;
            }
            else if (estado == EstadoLlave220V.Arriba)
            {
                _textoEstadoDiferencial.text = "ON · 30mA";
                _textoEstadoDiferencial.color = ColorBadgeOn;
            }
            else
            {
                _textoEstadoDiferencial.text = "OFF MANUAL";
                _textoEstadoDiferencial.color = ColorBadgeOff;
            }
        }

        private void ActualizarTestigo(Renderer? renderer, Text? textoEstado, bool encendido)
        {
            if (renderer != null)
            {
                AplicarColorMpb(
                    renderer,
                    encendido ? ColorTestigoEncendido : ColorTestigoApagado,
                    encendido ? EmisionTestigoEncendido : Color.black);
            }

            if (textoEstado != null)
            {
                textoEstado.text = encendido ? "220 V · OK" : "0 V · APAGADO";
                textoEstado.color = encendido ? ColorSubtextoOk : ColorSubtextoOff;
            }
        }

        private void ActualizarPunta3D(
            Transform? punta,
            LineRenderer? cable,
            BorneMonofasicoId? borne,
            Vector3 anclajeSalida,
            float anguloX,
            float anguloY)
        {
            if (punta == null) return;

            if (!borne.HasValue)
            {
                if (punta.gameObject.activeSelf) punta.gameObject.SetActive(false);
                if (cable != null && cable.gameObject.activeSelf) cable.gameObject.SetActive(false);
                return;
            }

            int idx = (int)borne.Value;
            if (idx < 0 || idx >= _puntosBornes.Length || _puntosBornes[idx] == null)
            {
                if (punta.gameObject.activeSelf) punta.gameObject.SetActive(false);
                if (cable != null && cable.gameObject.activeSelf) cable.gameObject.SetActive(false);
                return;
            }

            if (!punta.gameObject.activeSelf) punta.gameObject.SetActive(true);
            punta.position = _puntosBornes[idx].position;
            punta.rotation = _puntosBornes[idx].rotation * Quaternion.Euler(anguloX, anguloY, 0f);

            if (cable != null)
            {
                if (!cable.gameObject.activeSelf) cable.gameObject.SetActive(true);
                Vector3 inicio = punta.TransformPoint(new Vector3(0f, 0f, -0.072f));
                Vector3 p1 = inicio + new Vector3(0.03f, -0.03f, -0.045f);
                Vector3 p2 = Vector3.Lerp(p1, anclajeSalida, 0.55f) + new Vector3(0.02f, -0.05f, -0.025f);
                cable.positionCount = 4;
                cable.SetPosition(0, inicio);
                cable.SetPosition(1, p1);
                cable.SetPosition(2, p2);
                cable.SetPosition(3, anclajeSalida);
            }
        }

        private void AplicarColorMpb(Renderer renderer, Color colorBase, Color emision)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, colorBase);
            _mpb.SetColor(EmissionColorId, emision);
            renderer.SetPropertyBlock(_mpb);
        }
    }
}
