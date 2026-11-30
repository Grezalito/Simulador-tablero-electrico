#nullable enable
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using UnityEngine;

namespace TableroSimulador.Presentation
{
    public sealed class ResaltadorAyudaTablero : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private SimuladorTableroController? _controlador;
        [SerializeField] private ElementoTableroInteractuable[] _elementos = new ElementoTableroInteractuable[0];

        [Header("Indicador 3D Flotante (Modo Guiado)")]
        [SerializeField] private Transform? _marcadorGuia3D;
        [SerializeField] private Renderer[] _renderersMarcadorGuia = new Renderer[0];
        [SerializeField] private float _alturaSobreObjetivo = 0.14f;
        [SerializeField] private float _amplitudFlotacion = 0.035f;

        private bool[] _objetivos = new bool[0];
        private MaterialPropertyBlock? _propertyBlockGuia;
        private float _inicioPulso;

        private void Awake()
        {
            _objetivos = new bool[_elementos.Length];
            _propertyBlockGuia = new MaterialPropertyBlock();
            OcultarMarcadorGuia();
        }

        private void OnEnable()
        {
            if (_controlador == null) return;
            _controlador.OnEstadoActualizado += ActualizarObjetivos;
            _controlador.OnSimulacionReiniciada += Reiniciar;
            _controlador.OnAyudaMostrada += MostrarAyuda;
            ActualizarObjetivos();
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnEstadoActualizado -= ActualizarObjetivos;
                _controlador.OnSimulacionReiniciada -= Reiniciar;
                _controlador.OnAyudaMostrada -= MostrarAyuda;
            }
            AsegurarArregloObjetivos();
            for (int i = 0; i < _elementos.Length; i++)
            {
                _objetivos[i] = false;
                if (_elementos[i] != null) _elementos[i].SetIntensidadAyuda(0);
            }
            OcultarMarcadorGuia();
        }

        private void Update()
        {
            AsegurarArregloObjetivos();
            float transcurrido = Time.unscaledTime - _inicioPulso;
            float intensidad = 0.35f + 0.35f * (0.5f + 0.5f * Mathf.Sin(transcurrido * 3f));
            ElementoTableroInteractuable? primerObjetivo = null;

            for (int i = 0; i < _elementos.Length; i++)
            {
                if (_elementos[i] != null && _objetivos[i])
                {
                    _elementos[i].SetIntensidadAyuda(intensidad);
                    if (primerObjetivo == null) primerObjetivo = _elementos[i];
                }
            }

            ActualizarMarcadorGuia3D(primerObjetivo, transcurrido, intensidad);
        }

        private void Reiniciar()
        {
            Limpiar();
            _inicioPulso = Time.unscaledTime;
            ActualizarObjetivos();
        }

        private void MostrarAyuda(GuiaPaso guia)
        {
            _inicioPulso = Time.unscaledTime;
            ActualizarObjetivos();
        }

        private void ActualizarObjetivos()
        {
            AsegurarArregloObjetivos();
            bool guiado = EstaEnModoGuiadoActivo();
            ElementoTableroInteractuable? primerObjetivo = null;

            for (int i = 0; i < _elementos.Length; i++)
            {
                if (_elementos[i] == null) continue;
                _objetivos[i] = guiado && EsObjetivo(_elementos[i].TipoElemento);
                if (_objetivos[i] && primerObjetivo == null) primerObjetivo = _elementos[i];
                if (!guiado && (_controlador == null || !_controlador.SesionActiva)) _elementos[i].LimpiarResaltados();
                else if (!_objetivos[i]) _elementos[i].SetIntensidadAyuda(0);
            }

            if (primerObjetivo == null || !guiado)
            {
                OcultarMarcadorGuia();
            }
        }

        private bool EstaEnModoGuiadoActivo()
        {
            return _controlador != null
                && _controlador.SesionActiva
                && _controlador.ModoActual == ModoSimulacion.Guiado
                && !_controlador.CondicionInseguraDetectada;
        }

        private void ActualizarMarcadorGuia3D(
            ElementoTableroInteractuable? primerObjetivo,
            float transcurrido,
            float intensidad)
        {
            if (_marcadorGuia3D == null) return;

            if (primerObjetivo == null || !EstaEnModoGuiadoActivo())
            {
                OcultarMarcadorGuia();
                return;
            }

            if (!_marcadorGuia3D.gameObject.activeSelf)
            {
                _marcadorGuia3D.gameObject.SetActive(true);
            }

            Vector3 ancla = ObtenerAnclaSobreObjetivo(primerObjetivo);
            float flotacion = Mathf.Sin(transcurrido * 3.8f) * _amplitudFlotacion;
            _marcadorGuia3D.position = ancla + new Vector3(0f, _alturaSobreObjetivo + flotacion, -0.05f);
            _marcadorGuia3D.localEulerAngles = new Vector3(0f, transcurrido * 95f, 0f);
            AplicarBrilloMarcador(intensidad);
        }

        private Vector3 ObtenerAnclaSobreObjetivo(ElementoTableroInteractuable objetivo)
        {
            Collider? col = objetivo.GetComponent<Collider>();
            if (col != null && col.enabled)
            {
                Bounds bounds = col.bounds;
                return new Vector3(bounds.center.x, bounds.max.y, bounds.min.z);
            }

            Transform origen = objetivo.VisualRoot != null ? objetivo.VisualRoot : objetivo.transform;
            return origen.position + new Vector3(0f, 0.14f, -0.05f);
        }

        private void AplicarBrilloMarcador(float intensidad)
        {
            if (_renderersMarcadorGuia == null || _renderersMarcadorGuia.Length == 0) return;
            if (_propertyBlockGuia == null) _propertyBlockGuia = new MaterialPropertyBlock();

            float pulso = 0.7f + 0.9f * intensidad;
            Color baseColor = new Color(0.20f, 0.88f, 1f, 1f);
            Color emision = new Color(0.28f, 1.35f, 1.95f, 1f) * pulso;

            for (int i = 0; i < _renderersMarcadorGuia.Length; i++)
            {
                Renderer? r = _renderersMarcadorGuia[i];
                if (r == null) continue;
                r.GetPropertyBlock(_propertyBlockGuia);
                _propertyBlockGuia.SetColor(BaseColorId, baseColor);
                _propertyBlockGuia.SetColor(EmissionColorId, emision);
                r.SetPropertyBlock(_propertyBlockGuia);
            }
        }

        private void OcultarMarcadorGuia()
        {
            if (_marcadorGuia3D != null && _marcadorGuia3D.gameObject.activeSelf)
            {
                _marcadorGuia3D.gameObject.SetActive(false);
            }
        }

        private void AsegurarArregloObjetivos()
        {
            if (_objetivos.Length != _elementos.Length)
            {
                _objetivos = new bool[_elementos.Length];
            }
        }

        private bool EsObjetivo(TipoElementoTablero tipo)
        {
            if (_controlador == null) return false;
            switch (_controlador.ProximaReglaEsperada)
            {
                case ReglaDeOro.CortarFuentesTension: return tipo == TipoElementoTablero.SeccionadorPrincipal;
                case ReglaDeOro.BloquearYSeñalizar: return tipo == TipoElementoTablero.BloqueoCandado;
                case ReglaDeOro.VerificarAusenciaTension:
                    return (tipo == TipoElementoTablero.PuntoMedicionL1 && !_controlador.EstaFaseVerificada(FaseElectrica.L1))
                        || (tipo == TipoElementoTablero.PuntoMedicionL2 && !_controlador.EstaFaseVerificada(FaseElectrica.L2))
                        || (tipo == TipoElementoTablero.PuntoMedicionL3 && !_controlador.EstaFaseVerificada(FaseElectrica.L3));
                case ReglaDeOro.PonerATierraYEnCortocircuito: return tipo == TipoElementoTablero.PinzasPuestaATierra;
                case ReglaDeOro.DelimitarYSeñalizarZona: return tipo == TipoElementoTablero.ValladoSeguridad;
                default: return false;
            }
        }

        private void Limpiar()
        {
            for (int i = 0; i < _elementos.Length; i++)
            {
                _objetivos[i] = false;
                if (_elementos[i] != null) _elementos[i].LimpiarResaltados();
            }
            OcultarMarcadorGuia();
        }
    }
}
