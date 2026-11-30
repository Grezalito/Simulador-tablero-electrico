#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Resultado de la verificación normativa AEA 90364 del armado de los 5 módulos sobre el riel DIN Omega 35 mm.
    /// </summary>
    public sealed class ResultadoValidacionArmadoDin
    {
        public bool EsValido { get; }
        public IReadOnlyList<string> ErroresNormativos { get; }
        public string ResumenTecnico { get; }

        public ResultadoValidacionArmadoDin(
            bool esValido,
            IEnumerable<string> erroresNormativos,
            string resumenTecnico)
        {
            if (erroresNormativos == null)
            {
                throw new ArgumentNullException(nameof(erroresNormativos));
            }

            EsValido = esValido;
            ErroresNormativos = new ReadOnlyCollection<string>(new List<string>(erroresNormativos));
            ResumenTecnico = resumenTecnico ?? string.Empty;
        }
    }

    /// <summary>
    /// Validador de armado normativo en riel DIN según AEA 90364 para tablero seccional monofásico 220 V ~ 50 Hz.
    /// Exige los 5 módulos sin huecos ni repetidos: ITM General C25 en Posición 1 (entrada lado línea),
    /// Disyuntor Diferencial (ID 40A / 30mA) en Posición 2 y cualquier permutación válida de C1, C2 y C3 en Posiciones 3 a 5.
    /// </summary>
    public static class ValidadorArmadoDinAEA
    {
        public const int CantidadRanuras = 5;

        public static ModuloTablero220V?[] CrearArmadoCanonico()
        {
            return new ModuloTablero220V?[]
            {
                ModuloTablero220V.PiaGeneral,
                ModuloTablero220V.Diferencial,
                ModuloTablero220V.PiaC1Iluminacion,
                ModuloTablero220V.PiaC2Tomas,
                ModuloTablero220V.PiaC3Taller
            };
        }

        public static ResultadoValidacionArmadoDin Validar(ModuloTablero220V?[]? slots)
        {
            List<string> errores = new List<string>();

            if (slots == null || slots.Length != CantidadRanuras)
            {
                errores.Add("El riel DIN debe contar con exactamente 5 posiciones (POS 1 a POS 5) para el tablero seccional monofásico.");
                return new ResultadoValidacionArmadoDin(false, errores, errores[0]);
            }

            bool[] vistos = new bool[CantidadRanuras];
            int vacios = 0;
            bool hayRepetidos = false;
            bool hayDesconocidos = false;

            for (int i = 0; i < CantidadRanuras; i++)
            {
                ModuloTablero220V? mod = slots[i];
                if (!mod.HasValue)
                {
                    vacios++;
                    continue;
                }

                if (!Enum.IsDefined(typeof(ModuloTablero220V), mod.Value))
                {
                    hayDesconocidos = true;
                    continue;
                }

                int idx = (int)mod.Value;
                if (vistos[idx])
                {
                    hayRepetidos = true;
                }
                else
                {
                    vistos[idx] = true;
                }
            }

            if (hayDesconocidos)
            {
                errores.Add("Se detectó un módulo no reconocido en el riel DIN. Utilizá únicamente las 5 protecciones reglamentarias.");
            }

            if (vacios > 0)
            {
                errores.Add("Faltan ubicar " + vacios + " módulo(s) en el riel DIN. Completá las 5 posiciones (POS 1 a POS 5) sin huecos.");
            }

            if (hayRepetidos)
            {
                errores.Add("Hay módulos repetidos en el riel DIN. Cada protección (ITM General C25, Disyuntor Diferencial y Térmicas C1, C2 y C3) debe colocarse exactamente una vez.");
            }

            // Regla AEA 90364 — Slot 0 (Posición 1 · Entrada lado línea)
            if (slots[0].HasValue && slots[0]!.Value != ModuloTablero220V.PiaGeneral)
            {
                errores.Add("Incumplimiento AEA 90364: la ITM General C25 debe ir en la Posición 1 (entrada lado línea) para proteger al Disyuntor Diferencial contra cortocircuitos.");
            }

            // Regla AEA 90364 — Slot 1 (Posición 2 · Protección diferencial de cabecera)
            if (slots[1].HasValue && slots[1]!.Value != ModuloTablero220V.Diferencial)
            {
                errores.Add("Incumplimiento AEA 90364: el Disyuntor Diferencial (ID 40A / 30mA) debe ir en la Posición 2 protegiendo a todos los circuitos terminales; si queda después de una térmica terminal, ese circuito quedaría sin protección contra contactos indirectos ni fugas a tierra.");
            }

            // Validación defensiva adicional para Slots 2..4 (por si hubo huecos en 0..1 y cabecera puesta en 2..4)
            if (errores.Count == 0)
            {
                for (int i = 2; i < CantidadRanuras; i++)
                {
                    if (!slots[i].HasValue || !EsTermicaTerminal(slots[i]!.Value))
                    {
                        errores.Add("Incumplimiento AEA 90364: las Posiciones 3, 4 y 5 corresponden exclusivamente a las térmicas de circuitos terminales (C1, C2 y C3).");
                        break;
                    }
                }
            }

            if (errores.Count == 0)
            {
                return new ResultadoValidacionArmadoDin(
                    true,
                    errores,
                    "✓ Armado normativo AEA 90364 aprobado: ITM General C25 en Posición 1 (entrada lado línea), Disyuntor Diferencial (ID 40A / 30mA) en Posición 2 y circuitos terminales C1, C2 y C3 protegidos en Posiciones 3 a 5.");
            }

            return new ResultadoValidacionArmadoDin(false, errores, errores[0]);
        }

        public static bool EsTermicaTerminal(ModuloTablero220V modulo)
        {
            return modulo == ModuloTablero220V.PiaC1Iluminacion
                || modulo == ModuloTablero220V.PiaC2Tomas
                || modulo == ModuloTablero220V.PiaC3Taller;
        }
    }
}
