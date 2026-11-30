#nullable enable
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Configurador de Realidad Mixta (MR / Passthrough) y escala métrica real (1 u = 1 m) para el Módulo 1.
    /// En Desktop conserva el fondo de estudio #11151D y la cámara de inspección; cuando se activa
    /// <see cref="modoPassthroughMR"/> o se detecta un <see cref="XROrigin"/> / visor OpenXR, vuelve transparente
    /// el fondo de la cámara (RGBA 0,0,0,0) y cede el control espacial al rig XR.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class ConfiguradorRealidadMixta220V : MonoBehaviour
    {
        private static readonly Color ColorFondoEstudioDesktop = new Color(0.067f, 0.082f, 0.114f, 1f); // #11151D
        private static readonly Color ColorFondoPassthroughMR = new Color(0f, 0f, 0f, 0f);

        [Header("Realidad Mixta (Meta Quest / OpenXR)")]
        [SerializeField] private bool modoPassthroughMR = false;
        [SerializeField] private bool autoDetectarVisorXR = true;
        [SerializeField] private float escalaMetricaUnidadPorMetro = 1.0f;

        [Header("Referencias de Escena")]
        [SerializeField] private Camera? _camaraPrincipal;
        [SerializeField] private CamaraInspeccion220V? _camaraInspeccion;
        [SerializeField] private Transform? _raizTablero;

        public bool ModoPassthroughMR
        {
            get { return modoPassthroughMR; }
            set
            {
                modoPassthroughMR = value;
                AplicarConfiguracionMR();
            }
        }

        public bool EntornoXRActivo { get; private set; }

        private void Awake()
        {
            ResolverReferencias();
            AsegurarEscalaMetrica();
            AplicarConfiguracionMR();
        }

        private void OnEnable()
        {
            ResolverReferencias();
            AplicarConfiguracionMR();
        }

        public void AlternarModoPassthroughMR()
        {
            ModoPassthroughMR = !modoPassthroughMR;
        }

        public void AplicarConfiguracionMR()
        {
            ResolverReferencias();

            bool hayXr = XRSettings.isDeviceActive || FindAnyObjectByType<XROrigin>() != null;
            EntornoXRActivo = hayXr;

            bool usarTransparente = modoPassthroughMR || (autoDetectarVisorXR && hayXr);

            if (_camaraPrincipal != null)
            {
                _camaraPrincipal.clearFlags = CameraClearFlags.SolidColor;
                _camaraPrincipal.backgroundColor = usarTransparente
                    ? ColorFondoPassthroughMR
                    : ColorFondoEstudioDesktop;
            }

            if (_camaraInspeccion != null)
            {
                _camaraInspeccion.ModoPassthroughMR = usarTransparente;
                if (hayXr)
                {
                    _camaraInspeccion.enabled = false;
                }
            }
        }

        private void ResolverReferencias()
        {
            if (_camaraPrincipal == null)
            {
                _camaraPrincipal = Camera.main;
            }
            if (_camaraInspeccion == null && _camaraPrincipal != null)
            {
                _camaraInspeccion = _camaraPrincipal.GetComponent<CamaraInspeccion220V>();
            }
        }

        private void AsegurarEscalaMetrica()
        {
            float escala = Mathf.Clamp(escalaMetricaUnidadPorMetro, 0.5f, 2.0f);
            if (_raizTablero != null)
            {
                _raizTablero.localScale = new Vector3(escala, escala, escala);
            }
        }
    }
}
