#nullable enable
using System;
using System.Collections.Generic;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using UnityEngine;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Sintetizador de audio industrial procedural (44100 Hz, mono, sin archivos .wav externos)
    /// para zumbido eléctrico de red (50/60 Hz), maniobras, alarmas del detector, infracciones y arco eléctrico.
    /// </summary>
    public sealed class AudioFeedbackTablero : MonoBehaviour
    {
        private const int FrecuenciaMuestreo = 44100;

        [Header("Referencias")]
        [SerializeField] private SimuladorTableroController? _controlador;
        [SerializeField] private AudioSource? _fuenteZumbido;
        [SerializeField] private AudioSource? _fuenteEfectos;

        [Header("Configuración Eléctrica y Mezcla")]
        [SerializeField] private float frecuenciaRedHz = 50f;
        [SerializeField] private bool _audioActivo = true;
        [SerializeField] private float _volumenMaestro = 0.72f;
        [SerializeField] private float _volumenZumbidoNominal = 0.14f;
        [SerializeField] private float _volumenZumbidoRetorno = 0.09f;

        private readonly List<AudioClip> _clipsGenerados = new List<AudioClip>();
        private AudioClip? _clipZumbidoRed;
        private AudioClip? _clipSeccionador;
        private AudioClip? _clipCandado;
        private AudioClip? _clipDetectorSeguro;
        private AudioClip? _clipDetectorPeligro;
        private AudioClip? _clipPinzasTierra;
        private AudioClip? _clipVallado;
        private AudioClip? _clipInfraccion;
        private AudioClip? _clipArcoElectrico;
        private AudioClip? _clipAprobacion;

        public bool AudioActivo => _audioActivo;

        public event Action<bool>? OnAudioEstadoCambiado;

        private void Awake()
        {
            AsegurarFuentesAudio();
            GenerarClipsProcedurales();
        }

        private void OnEnable()
        {
            if (_controlador != null)
            {
                _controlador.OnPasoCompletado += ManejarPasoCompletado;
                _controlador.OnFaseVerificada += ManejarFaseVerificada;
                _controlador.OnTensionDetectadaEnFase += ManejarTensionDetectada;
                _controlador.OnErrorSecuencia += ManejarErrorSecuencia;
                _controlador.OnAccidenteOcurrido += ManejarAccidenteOcurrido;
                _controlador.OnSimulacionFinalizada += ManejarSimulacionFinalizada;
                _controlador.OnSimulacionReiniciada += ManejarReinicio;
            }
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnPasoCompletado -= ManejarPasoCompletado;
                _controlador.OnFaseVerificada -= ManejarFaseVerificada;
                _controlador.OnTensionDetectadaEnFase -= ManejarTensionDetectada;
                _controlador.OnErrorSecuencia -= ManejarErrorSecuencia;
                _controlador.OnAccidenteOcurrido -= ManejarAccidenteOcurrido;
                _controlador.OnSimulacionFinalizada -= ManejarSimulacionFinalizada;
                _controlador.OnSimulacionReiniciada -= ManejarReinicio;
            }

            if (_fuenteZumbido != null && _fuenteZumbido.isPlaying)
            {
                _fuenteZumbido.Stop();
            }
        }

        private void Update()
        {
            ActualizarZumbidoRed();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _clipsGenerados.Count; i++)
            {
                if (_clipsGenerados[i] != null)
                {
                    Destroy(_clipsGenerados[i]);
                }
            }
            _clipsGenerados.Clear();
        }

        public bool AlternarAudio()
        {
            SetAudioActivo(!_audioActivo);
            return _audioActivo;
        }

        public void SetAudioActivo(bool activo)
        {
            if (_audioActivo == activo)
            {
                return;
            }

            _audioActivo = activo;
            if (!_audioActivo)
            {
                if (_fuenteZumbido != null) _fuenteZumbido.volume = 0f;
                if (_fuenteEfectos != null) _fuenteEfectos.Stop();
            }

            OnAudioEstadoCambiado?.Invoke(_audioActivo);
        }

        private void AsegurarFuentesAudio()
        {
            AudioSource[] existentes = GetComponents<AudioSource>();
            if (_fuenteZumbido == null && existentes.Length > 0) _fuenteZumbido = existentes[0];
            if (_fuenteEfectos == null && existentes.Length > 1) _fuenteEfectos = existentes[1];

            if (_fuenteZumbido == null) _fuenteZumbido = gameObject.AddComponent<AudioSource>();
            if (_fuenteEfectos == null) _fuenteEfectos = gameObject.AddComponent<AudioSource>();

            _fuenteZumbido.loop = true;
            _fuenteZumbido.playOnAwake = false;
            _fuenteZumbido.spatialBlend = 0f;
            _fuenteZumbido.volume = 0f;

            _fuenteEfectos.loop = false;
            _fuenteEfectos.playOnAwake = false;
            _fuenteEfectos.spatialBlend = 0f;
            _fuenteEfectos.volume = _volumenMaestro;
        }

        private void GenerarClipsProcedurales()
        {
            float hzBase = Mathf.Clamp(frecuenciaRedHz, 40f, 70f);
            _clipZumbidoRed = CrearZumbidoRed(hzBase);
            _clipSeccionador = CrearGolpeSeccionador();
            _clipCandado = CrearClicCandado();
            _clipDetectorSeguro = CrearDetectorSeguro();
            _clipDetectorPeligro = CrearDetectorPeligro();
            _clipPinzasTierra = CrearAcoplePinzas();
            _clipVallado = CrearColocacionVallado();
            _clipInfraccion = CrearTonoInfraccion();
            _clipArcoElectrico = CrearArcoElectrico(hzBase);
            _clipAprobacion = CrearAcordeAprobacion();

            if (_fuenteZumbido != null)
            {
                _fuenteZumbido.clip = _clipZumbidoRed;
            }
        }

        private void ActualizarZumbidoRed()
        {
            if (_fuenteZumbido == null || _clipZumbidoRed == null)
            {
                return;
            }

            float objetivo = 0f;
            if (_audioActivo && _controlador != null && _controlador.SesionActiva)
            {
                if (!_controlador.SeccionadorAbierto)
                {
                    objetivo = _volumenZumbidoNominal * _volumenMaestro;
                }
                else if (_controlador.EscenarioActual.Tipo == TipoEscenario.FallaRetornoTension
                    && _controlador.EscenarioActual.FaseConRetorno.HasValue)
                {
                    objetivo = _volumenZumbidoRetorno * _volumenMaestro;
                }
            }

            if (objetivo > 0.001f && !_fuenteZumbido.isPlaying)
            {
                _fuenteZumbido.clip = _clipZumbidoRed;
                _fuenteZumbido.Play();
            }

            _fuenteZumbido.volume = Mathf.MoveTowards(_fuenteZumbido.volume, objetivo, Time.unscaledDeltaTime * 0.65f);
            if (_fuenteZumbido.volume <= 0.0005f && objetivo <= 0.0005f && _fuenteZumbido.isPlaying)
            {
                _fuenteZumbido.Stop();
            }
        }

        private void ManejarPasoCompletado(ReglaDeOro regla)
        {
            switch (regla)
            {
                case ReglaDeOro.CortarFuentesTension:
                    ReproducirEfecto(_clipSeccionador, 0.9f);
                    break;
                case ReglaDeOro.BloquearYSeñalizar:
                    ReproducirEfecto(_clipCandado, 0.85f);
                    break;
                case ReglaDeOro.PonerATierraYEnCortocircuito:
                    ReproducirEfecto(_clipPinzasTierra, 0.85f);
                    break;
                case ReglaDeOro.DelimitarYSeñalizarZona:
                    ReproducirEfecto(_clipVallado, 0.8f);
                    break;
            }
        }

        private void ManejarFaseVerificada(ResultadoVerificacionFase resultado)
        {
            if (resultado.VerificacionValida)
            {
                ReproducirEfecto(_clipDetectorSeguro, 0.78f);
            }
        }

        private void ManejarTensionDetectada(ResultadoVerificacionFase resultado)
        {
            ReproducirEfecto(_clipDetectorPeligro, 0.92f);
        }

        private void ManejarErrorSecuencia(RegistroInfraccion infraccion)
        {
            ReproducirEfecto(_clipInfraccion, 0.78f);
        }

        private void ManejarAccidenteOcurrido(RegistroAccidente accidente)
        {
            if (_fuenteZumbido != null && _fuenteZumbido.isPlaying)
            {
                _fuenteZumbido.Stop();
            }
            ReproducirEfecto(_clipArcoElectrico, 1.0f);
        }

        private void ManejarSimulacionFinalizada(ResultadoEvaluacion evaluacion)
        {
            if (evaluacion.EsAprobado)
            {
                ReproducirEfecto(_clipAprobacion, 0.75f);
            }
        }

        private void ManejarReinicio()
        {
            if (_fuenteEfectos != null && _fuenteEfectos.isPlaying)
            {
                _fuenteEfectos.Stop();
            }
        }

        private void ReproducirEfecto(AudioClip? clip, float escala)
        {
            if (!_audioActivo || clip == null || _fuenteEfectos == null)
            {
                return;
            }

            _fuenteEfectos.PlayOneShot(clip, Mathf.Clamp01(_volumenMaestro * escala));
        }

        private AudioClip CrearZumbidoRed(float hzBase)
        {
            int muestras = FrecuenciaMuestreo; // 1.0 s exacto para loop sin cortes
            float[] datos = new float[muestras];
            float f1 = Mathf.Round(hzBase);
            float f2 = f1 * 2f;
            float f3 = f1 * 3f;

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float muestra =
                    0.56f * Mathf.Sin(2f * Mathf.PI * f1 * t)
                    + 0.28f * Mathf.Sin(2f * Mathf.PI * f2 * t)
                    + 0.16f * Mathf.Sin(2f * Mathf.PI * f3 * t);
                datos[i] = muestra;
            }

            return ConstruirClip("Proc_ZumbidoRed", datos);
        }

        private AudioClip CrearGolpeSeccionador()
        {
            float duracion = 0.24f;
            int muestras = (int)(FrecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];
            System.Random rng = new System.Random(101);

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float envGolpe = Mathf.Exp(-t * 28f);
                float envChasquido = Mathf.Exp(-t * 85f);
                float grave = Mathf.Sin(2f * Mathf.PI * (95f - 40f * (t / duracion)) * t) * envGolpe;
                float metal = Mathf.Sin(2f * Mathf.PI * 1380f * t) * envChasquido * 0.45f;
                float ruido = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 55f) * 0.35f;
                datos[i] = grave + metal + ruido;
            }

            return ConstruirClip("Proc_Seccionador", datos);
        }

        private AudioClip CrearClicCandado()
        {
            float duracion = 0.15f;
            int muestras = (int)(FrecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];
            System.Random rng = new System.Random(202);

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float env1 = Mathf.Exp(-t * 95f);
                float env2 = t > 0.045f ? Mathf.Exp(-(t - 0.045f) * 110f) : 0f;
                float tono1 = (Mathf.Sin(2f * Mathf.PI * 1850f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 2900f * t)) * env1;
                float tono2 = (Mathf.Sin(2f * Mathf.PI * 2400f * t) + ((float)rng.NextDouble() * 2f - 1f) * 0.25f) * env2;
                datos[i] = tono1 + 0.85f * tono2;
            }

            return ConstruirClip("Proc_CandadoLOTO", datos);
        }

        private AudioClip CrearDetectorSeguro()
        {
            float duracion = 0.32f;
            int muestras = (int)(FrecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float env = 0f;
                if (t < 0.085f) env = EnvolventeSuave(t, 0.085f, 0.008f);
                else if (t >= 0.14f && t < 0.23f) env = EnvolventeSuave(t - 0.14f, 0.09f, 0.008f);

                datos[i] = Mathf.Sin(2f * Mathf.PI * 2240f * t) * env;
            }

            return ConstruirClip("Proc_DetectorSeguro", datos);
        }

        private AudioClip CrearDetectorPeligro()
        {
            float duracion = 0.60f;
            int muestras = (int)(FrecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                int pulso = (int)(t / 0.15f);
                float tLocal = t - pulso * 0.15f;
                float env = tLocal < 0.10f ? EnvolventeSuave(tLocal, 0.10f, 0.006f) : 0f;
                float freq = (pulso % 2 == 0) ? 1380f : 960f;
                float onda = 0.72f * Mathf.Sin(2f * Mathf.PI * freq * t) + 0.28f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                datos[i] = onda * env;
            }

            return ConstruirClip("Proc_DetectorPeligro", datos);
        }

        private AudioClip CrearAcoplePinzas()
        {
            float duracion = 0.24f;
            int muestras = (int)(FrecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];
            System.Random rng = new System.Random(404);

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float env = Mathf.Exp(-t * 32f);
                float cuerpo = Mathf.Sin(2f * Mathf.PI * 240f * t) * Mathf.Exp(-t * 36f);
                float mordaza = (Mathf.Sin(2f * Mathf.PI * 1620f * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * 2550f * t)) * env;
                float chispa = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 95f) * 0.4f;
                datos[i] = 0.55f * cuerpo + 0.65f * mordaza + chispa;
            }

            return ConstruirClip("Proc_PinzasTierra", datos);
        }

        private AudioClip CrearColocacionVallado()
        {
            float duracion = 0.28f;
            int muestras = (int)(FrecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float env1 = Mathf.Exp(-t * 40f);
                float env2 = t > 0.11f ? Mathf.Exp(-(t - 0.11f) * 44f) : 0f;
                datos[i] = Mathf.Sin(2f * Mathf.PI * 310f * t) * env1 + 0.75f * Mathf.Sin(2f * Mathf.PI * 465f * t) * env2;
            }

            return ConstruirClip("Proc_Vallado", datos);
        }

        private AudioClip CrearTonoInfraccion()
        {
            float duracion = 0.30f;
            int muestras = (int)(FrecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float env = 0f;
                float freq = 240f;
                if (t < 0.12f)
                {
                    env = EnvolventeSuave(t, 0.12f, 0.01f);
                }
                else if (t >= 0.15f && t < 0.29f)
                {
                    env = EnvolventeSuave(t - 0.15f, 0.14f, 0.01f);
                    freq = 175f;
                }

                float onda = 0.7f * Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                datos[i] = onda * env;
            }

            return ConstruirClip("Proc_Infraccion", datos);
        }

        private AudioClip CrearArcoElectrico(float hzBase)
        {
            float duracion = 1.30f;
            int muestras = (int)(FrecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];
            System.Random rng = new System.Random(999);
            float anterior = 0f;

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float envImpacto = Mathf.Exp(-t * 11f);
                float envArco = Mathf.Exp(-t * 2.8f);
                float blanco = (float)rng.NextDouble() * 2f - 1f;
                anterior = anterior * 0.65f + blanco * 0.35f;

                float chisporroteo = (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * hzBase * 2f * t)) * blanco;
                float estallido = (Mathf.Sin(2f * Mathf.PI * 62f * t) + 0.7f * anterior) * envImpacto;
                float descarga = (0.65f * chisporroteo + 0.35f * Mathf.Sin(2f * Mathf.PI * (hzBase * 3f) * t)) * envArco;
                datos[i] = estallido + descarga;
            }

            return ConstruirClip("Proc_ArcoElectrico", datos);
        }

        private AudioClip CrearAcordeAprobacion()
        {
            float duracion = 0.65f;
            int muestras = (int)(FrecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float envC = EnvolventeSuave(t, duracion, 0.012f) * Mathf.Exp(-t * 3.2f);
                float envE = t >= 0.08f ? EnvolventeSuave(t - 0.08f, duracion - 0.08f, 0.012f) * Mathf.Exp(-(t - 0.08f) * 3.2f) : 0f;
                float envG = t >= 0.16f ? EnvolventeSuave(t - 0.16f, duracion - 0.16f, 0.012f) * Mathf.Exp(-(t - 0.16f) * 3.0f) : 0f;

                float muestra =
                    0.45f * Mathf.Sin(2f * Mathf.PI * 523.25f * t) * envC
                    + 0.40f * Mathf.Sin(2f * Mathf.PI * 659.25f * t) * envE
                    + 0.40f * Mathf.Sin(2f * Mathf.PI * 783.99f * t) * envG;
                datos[i] = muestra;
            }

            return ConstruirClip("Proc_Aprobacion", datos);
        }

        private static float EnvolventeSuave(float tLocal, float duracion, float ataque)
        {
            if (tLocal < 0f || tLocal > duracion) return 0f;
            if (tLocal < ataque) return tLocal / ataque;
            float salida = Mathf.Min(ataque, duracion * 0.3f);
            if (tLocal > duracion - salida) return (duracion - tLocal) / salida;
            return 1f;
        }

        private AudioClip ConstruirClip(string nombre, float[] datos)
        {
            float maximo = 0.0001f;
            for (int i = 0; i < datos.Length; i++)
            {
                float abs = Mathf.Abs(datos[i]);
                if (abs > maximo) maximo = abs;
            }

            float factor = 0.92f / maximo;
            for (int i = 0; i < datos.Length; i++)
            {
                datos[i] = Mathf.Clamp(datos[i] * factor, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(nombre, datos.Length, 1, FrecuenciaMuestreo, false);
            clip.SetData(datos, 0);
            _clipsGenerados.Add(clip);
            return clip;
        }
    }
}
