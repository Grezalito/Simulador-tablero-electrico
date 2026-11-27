using System;
using TableroSimulador.Domain.Interfaces;

namespace TableroSimulador.Tests.Fakes
{
    internal sealed class ProveedorTiempoFalso : IProveedorTiempo
    {
        public DateTime UtcNow { get; private set; }

        public ProveedorTiempoFalso(DateTime fechaInicialUtc)
        {
            UtcNow = fechaInicialUtc;
        }

        public void Avanzar(TimeSpan intervalo)
        {
            UtcNow = UtcNow.Add(intervalo);
        }
    }
}
