using System;
using TableroSimulador.Domain.Interfaces;

namespace TableroSimulador.Domain.Services
{
    /// <summary>
    /// Implementación estándar de <see cref="IProveedorTiempo"/> basada en el reloj UTC del sistema.
    /// </summary>
    public sealed class ProveedorTiempoSistema : IProveedorTiempo
    {
        /// <inheritdoc />
        public DateTime UtcNow
        {
            get { return DateTime.UtcNow; }
        }
    }
}
