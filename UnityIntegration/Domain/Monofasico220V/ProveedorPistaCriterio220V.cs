#nullable enable
using System;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Proveedor dinámico de pistas de razonamiento de taller para el Módulo 1 (Tablero Monofásico 220 V).
    /// Evalúa el estado eléctrico real del motor y el escenario activo para guiar el criterio técnico sin instrucciones robóticas.
    /// </summary>
    public static class ProveedorPistaCriterio220V
    {
        public static string ObtenerPista(MotorTableroMonofasico motor)
        {
            if (motor == null)
            {
                throw new ArgumentNullException(nameof(motor));
            }

            if (motor.Multimetro.FusibleQuemado)
            {
                return "Se quemó el fusible del tester por medir Continuidad (Ω) con 220 V vivos. Usá 'Reemplazar Fusible' en el panel derecho y pasá a escala V~ 600V cuando haya tensión.";
            }

            switch (motor.EscenarioActual)
            {
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return ObtenerPistaEscenario1(motor);

                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return ObtenerPistaEscenario2(motor);

                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return ObtenerPistaEscenario3(motor);

                default:
                    return "Inspeccioná tensiones y protecciones del tablero 220 V antes de emitir dictamen.";
            }
        }

        private static string ObtenerPistaEscenario1(MotorTableroMonofasico motor)
        {
            if (motor.UltimoIntentoBotonTestSinTension
                && motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) != EstadoLlave220V.Arriba)
            {
                return "El botón azul T simula una fuga interna usando la propia tensión de red: necesitás que la PIA General esté arriba (220 V en la entrada del diferencial) para que dispare.";
            }

            if (!motor.MidioFaseNeutro220V)
            {
                return "Empezá comprobando tensión de red en escala V~ 600V entre un borne de Fase L (Marrón) y su Neutro N (Celeste) para confirmar que llegan 220 V~.";
            }

            if (!motor.MidioFaseTierra220V)
            {
                return "Verificá ahora en V~ 600V que la Barra PE de tierra esté bien referenciada: entre Fase L (Marrón) y Barra PE deberías leer 220 V~.";
            }

            if (!motor.MidioNeutroTierra0V)
            {
                return "Completá la tríada normativa midiendo en V~ 600V entre Neutro N (Celeste) y la Barra PE: en una instalación sana debe dar 0 V~.";
            }

            if (!motor.ProboBotonTestDiferencial)
            {
                if (motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) != EstadoLlave220V.Arriba
                    || motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial) != EstadoLlave220V.Arriba)
                {
                    return "Para probar el botón azul T del diferencial necesitás que tanto la PIA General como el Diferencial estén arriba con 220 V en su entrada.";
                }

                return "Con las tensiones L-N, L-PE y N-PE verificadas y el diferencial alimentado con 220 V, probá el botón azul T del diferencial para comprobar su disparo real.";
            }

            if (!motor.CargaC1Activa || !motor.CargaC2Activa || !motor.CargaC3Activa)
            {
                return "La protección diferencial disparó bien. Rearmá el diferencial y asegurate de que los 3 testigos (C1, C2 y C3) queden encendidos con 220 V antes de cerrar.";
            }

            return "Tensiones normativas y disparo del diferencial comprobados con los 3 circuitos en servicio. Ya podés presionar 'Emitir Dictamen'.";
        }

        private static string ObtenerPistaEscenario2(MotorTableroMonofasico motor)
        {
            EstadoLlave220V estadoDiff = motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial);
            EstadoLlave220V estadoC1 = motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC1Iluminacion);
            EstadoLlave220V estadoC2 = motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC2Tomas);
            EstadoLlave220V estadoC3 = motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC3Taller);

            if (motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) != EstadoLlave220V.Arriba)
            {
                return "La PIA General está cortada: subila después de bajar las seccionales para poder rearmar el diferencial y probar cada circuito de a uno.";
            }

            if (estadoDiff != EstadoLlave220V.Arriba)
            {
                bool todasArriba = estadoC1 == EstadoLlave220V.Arriba
                    && estadoC2 == EstadoLlave220V.Arriba
                    && estadoC3 == EstadoLlave220V.Arriba;

                if (todasArriba || estadoC2 == EstadoLlave220V.Arriba)
                {
                    return "Si subís el diferencial con la rama en fuga conectada, vuelve a saltar al instante. Aplicá método de descarte: bajá C1, C2 y C3, rearmá el diferencial y subilas de a una.";
                }

                return "Con las térmicas seccionales abajo, rearmá el diferencial y luego subí C1, C2 y C3 de a una para descubrir cuál hace saltar la protección.";
            }

            if (estadoC2 == EstadoLlave220V.Abajo && motor.CargaC1Activa && motor.CargaC3Activa)
            {
                return "La fuga a tierra quedó aislada en C2 (abajo) y los circuitos sanos C1 + C3 tienen servicio de 220 V. Ya podés emitir tu dictamen técnico.";
            }

            return "El diferencial ya sostiene sin saltar. Dejá C2 (Tomas) abajo aislada y subí los circuitos sanos (C1 Luces y C3 Taller) para restituirles servicio.";
        }

        private static string ObtenerPistaEscenario3(MotorTableroMonofasico motor)
        {
            if (!motor.DiagnosticoC1ConTester)
            {
                return "El testigo de Luces C1 está apagado aunque su palanca está arriba. Seguí la tensión en C1 comparando su borne superior (Entrada L) contra el inferior (Salida L).";
            }

            if (!motor.FallaReparada)
            {
                if (motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) == EstadoLlave220V.Arriba)
                {
                    return "Confirmaste 220 V arriba y 0 V abajo en C1 (contacto interno abierto). Antes de usar [3] Reemplazar, cortá la PIA General y verificá 0 V con el tester.";
                }

                if (!motor.EstaModuloVerificadoCeroVolts(ModuloTablero220V.PiaC1Iluminacion))
                {
                    return "La PIA General ya está cortada, pero por regla de oro debés comprobar 0 V con el tester en la entrada de C1 respecto a Neutro o Tierra antes de reemplazarla.";
                }

                return "Corte y ausencia de tensión (0 V) verificados en C1. Pasá a [3] Reemplazar para cambiar la térmica C1 dañada con total seguridad.";
            }

            if (!motor.CargaC1Activa || !motor.CargaC2Activa || !motor.CargaC3Activa)
            {
                return "Térmica C1 nueva instalada. Rearmá la PIA General y verificá que prendan los 3 testigos de carga (C1, C2 y C3) a 220 V antes de cerrar la orden.";
            }

            return "Térmica C1 reemplazada con corte seguro y los 3 circuitos funcionando a 220 V. Ya podés presionar 'Emitir Dictamen'.";
        }
    }
}
