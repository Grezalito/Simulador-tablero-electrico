using System;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Metadatos de identificación y contexto de una sesión de entrenamiento para auditoría y trazabilidad.
    /// </summary>
    public sealed class MetadatosSesion
    {
        /// <summary>Identificador por defecto del simulador en el ecosistema Titán.</summary>
        public const string SimuladorIdPorDefecto = "tablero-electrico-5-reglas";

        /// <summary>Versión por defecto del esquema JSON de telemetría.</summary>
        public const string SchemaVersionPorDefecto = "1.0";

        /// <summary>Identificador único de la sesión.</summary>
        public string SesionId { get; }

        /// <summary>Identificador del simulador emisor.</summary>
        public string SimuladorId { get; }

        /// <summary>Versión del esquema de telemetría.</summary>
        public string SchemaVersion { get; }

        /// <summary>Nombre completo del operario o estudiante.</summary>
        public string NombreOperario { get; }

        /// <summary>Legajo, DNI o identificador institucional del operario.</summary>
        public string IdentificadorOperario { get; }

        /// <summary>Institución educativa o empresa donde se realiza la capacitación.</summary>
        public string InstitucionOEmpresa { get; }

        /// <summary>Cohorte, comisión o curso al que pertenece la sesión.</summary>
        public string CohorteOCurso { get; }

        /// <summary>Modo operativo de la sesión (Guiado o Evaluación).</summary>
        public ModoSimulacion Modo { get; }

        /// <summary>Nombre descriptivo del escenario ejecutado.</summary>
        public string Escenario { get; }

        /// <summary>Plataforma de ejecución (Desktop, Quest/OpenXR, etc.).</summary>
        public string Plataforma { get; }

        /// <summary>Versión del binario/dominio del simulador.</summary>
        public string VersionSimulador { get; }

        /// <summary>
        /// Inicializa una instancia inmutable de <see cref="MetadatosSesion"/>.
        /// </summary>
        public MetadatosSesion(
            string? sesionId = null,
            string? simuladorId = null,
            string? schemaVersion = null,
            string nombreOperario = "Operario Anónimo",
            string identificadorOperario = "SIN-ID",
            string institucionOEmpresa = "Sin especificar",
            string cohorteOCurso = "General",
            ModoSimulacion modo = ModoSimulacion.Evaluacion,
            string escenario = "Maniobra Estándar",
            string plataforma = "Desktop",
            string versionSimulador = "2.0.0")
        {
            if (!Enum.IsDefined(typeof(ModoSimulacion), modo))
            {
                throw new ArgumentOutOfRangeException(nameof(modo), "El modo de simulación especificado no es válido.");
            }

            if (string.IsNullOrWhiteSpace(nombreOperario))
            {
                throw new ArgumentException("El nombre del operario es obligatorio.", nameof(nombreOperario));
            }

            if (string.IsNullOrWhiteSpace(identificadorOperario))
            {
                throw new ArgumentException("El identificador del operario es obligatorio.", nameof(identificadorOperario));
            }

            if (string.IsNullOrWhiteSpace(institucionOEmpresa))
            {
                throw new ArgumentException("La institución o empresa es obligatoria.", nameof(institucionOEmpresa));
            }

            if (string.IsNullOrWhiteSpace(cohorteOCurso))
            {
                throw new ArgumentException("La cohorte o curso es obligatoria.", nameof(cohorteOCurso));
            }

            if (string.IsNullOrWhiteSpace(escenario))
            {
                throw new ArgumentException("El nombre del escenario es obligatorio.", nameof(escenario));
            }

            if (string.IsNullOrWhiteSpace(plataforma))
            {
                throw new ArgumentException("La plataforma es obligatoria.", nameof(plataforma));
            }

            if (string.IsNullOrWhiteSpace(versionSimulador))
            {
                throw new ArgumentException("La versión del simulador es obligatoria.", nameof(versionSimulador));
            }

            SesionId = sesionId != null && !string.IsNullOrWhiteSpace(sesionId)
                ? sesionId.Trim()
                : Guid.NewGuid().ToString("D");

            SimuladorId = simuladorId != null && !string.IsNullOrWhiteSpace(simuladorId)
                ? simuladorId.Trim()
                : SimuladorIdPorDefecto;

            SchemaVersion = schemaVersion != null && !string.IsNullOrWhiteSpace(schemaVersion)
                ? schemaVersion.Trim()
                : SchemaVersionPorDefecto;

            NombreOperario = nombreOperario.Trim();
            IdentificadorOperario = identificadorOperario.Trim();
            InstitucionOEmpresa = institucionOEmpresa.Trim();
            CohorteOCurso = cohorteOCurso.Trim();
            Modo = modo;
            Escenario = escenario.Trim();
            Plataforma = plataforma.Trim();
            VersionSimulador = versionSimulador.Trim();
        }
    }
}
