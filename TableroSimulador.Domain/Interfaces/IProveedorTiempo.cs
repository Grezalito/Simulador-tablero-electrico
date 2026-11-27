using System;

namespace TableroSimulador.Domain.Interfaces
{
    /// <summary>
    /// Abstracción del reloj del sistema para desacoplar las marcas temporales y facilitar pruebas deterministas.
    /// </summary>
    public interface IProveedorTiempo
    {
        /// <summary>Obtiene la fecha y hora actual en UTC.</summary>
        DateTime UtcNow { get; }
    }
}
