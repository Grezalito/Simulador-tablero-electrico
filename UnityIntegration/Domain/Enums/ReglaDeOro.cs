namespace TableroSimulador.Domain.Enums
{
    /// <summary>
    /// Las 5 Reglas de Oro para trabajos sin tensión en instalaciones eléctricas, en orden estricto.
    /// </summary>
    public enum ReglaDeOro
    {
        /// <summary>Regla 1: Abrir el seccionador principal para cortar las fuentes de tensión.</summary>
        CortarFuentesTension = 1,

        /// <summary>Regla 2: Colocar candado y tarjeta de bloqueo para prevenir realimentación.</summary>
        BloquearYSeñalizar = 2,

        /// <summary>Regla 3: Verificar ausencia de tensión en las tres fases (L1, L2, L3).</summary>
        VerificarAusenciaTension = 3,

        /// <summary>Regla 4: Colocar pinzas de puesta a tierra y en cortocircuito.</summary>
        PonerATierraYEnCortocircuito = 4,

        /// <summary>Regla 5: Colocar vallado y cartel de delimitación de zona segura de trabajo.</summary>
        DelimitarYSeñalizarZona = 5
    }
}
