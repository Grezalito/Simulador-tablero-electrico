using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;

namespace TableroSimulador.Domain.Services
{
    /// <summary>
    /// Catálogo estático de guías operativas y fundamentos normativos para las 5 Reglas de Oro.
    /// </summary>
    public static class ProveedorGuiaCincoReglas
    {
        private static readonly GuiaPaso GuiaRegla1 = new GuiaPaso(
            ReglaDeOro.CortarFuentesTension,
            "Regla 1: Corte efectivo de todas las fuentes de tensión",
            "Abra completamente el seccionador principal del tablero eléctrico para interrumpir la alimentación de energía.",
            "Toda intervención sin tensión exige apertura visible o corte efectivo de todas las fuentes que puedan energizar la instalación.",
            "Seccionador Principal");

        private static readonly GuiaPaso GuiaRegla2 = new GuiaPaso(
            ReglaDeOro.BloquearYSeñalizar,
            "Regla 2: Enclavamiento, bloqueo y señalización",
            "Coloque el candado personal y la tarjeta de advertencia sobre el accionamiento del seccionador abierto.",
            "Impide el cierre intempestivo o accidental del aparato de corte por terceros mientras dure el trabajo eléctrico.",
            "Candado y Tarjeta de Bloqueo");

        private static readonly GuiaPaso GuiaRegla3 = new GuiaPaso(
            ReglaDeOro.VerificarAusenciaTension,
            "Regla 3: Verificar ausencia de tensión",
            "Mida con el detector de tensión en las tres fases (L1, L2 y L3). Si detecta tensión inesperada, detenga la maniobra y repórtela.",
            "Confirma que el circuito está efectivamente desenergizado antes de colocar tierra, descartando fallas de corte o retornos.",
            "Puntos de Medición L1, L2 y L3");

        private static readonly GuiaPaso GuiaRegla4 = new GuiaPaso(
            ReglaDeOro.PonerATierraYEnCortocircuito,
            "Regla 4: Puesta a tierra y en cortocircuito",
            "Instale las pinzas de puesta a tierra y en cortocircuito sobre las barras una vez comprobada la ausencia de tensión en las tres fases.",
            "Protege al operario frente a energizaciones accidentales, tensiones inducidas o descargas atmosféricas derivando la corriente a tierra.",
            "Pinzas de Puesta a Tierra y en Cortocircuito");

        private static readonly GuiaPaso GuiaRegla5 = new GuiaPaso(
            ReglaDeOro.DelimitarYSeñalizarZona,
            "Regla 5: Delimitar y señalizar la zona de trabajo",
            "Despliegue el vallado perimetral y el cartel de zona segura antes de iniciar tareas sobre las barras colectoras.",
            "Previene el ingreso de personal no autorizado y establece límites físicos claros entre la zona segura y partes energizadas adyacentes.",
            "Vallado y Cartel de Zona Segura");

        private static readonly IReadOnlyList<GuiaPaso> TodasLasGuias =
            new ReadOnlyCollection<GuiaPaso>(
                new List<GuiaPaso>
                {
                    GuiaRegla1,
                    GuiaRegla2,
                    GuiaRegla3,
                    GuiaRegla4,
                    GuiaRegla5
                });

        /// <summary>
        /// Obtiene la guía pedagógica correspondiente a la Regla de Oro indicada.
        /// </summary>
        public static GuiaPaso ObtenerGuia(ReglaDeOro regla)
        {
            switch (regla)
            {
                case ReglaDeOro.CortarFuentesTension:
                    return GuiaRegla1;
                case ReglaDeOro.BloquearYSeñalizar:
                    return GuiaRegla2;
                case ReglaDeOro.VerificarAusenciaTension:
                    return GuiaRegla3;
                case ReglaDeOro.PonerATierraYEnCortocircuito:
                    return GuiaRegla4;
                case ReglaDeOro.DelimitarYSeñalizarZona:
                    return GuiaRegla5;
                default:
                    throw new ArgumentOutOfRangeException(nameof(regla), "La regla especificada no es válida.");
            }
        }

        /// <summary>
        /// Devuelve todas las guías ordenadas desde la Regla 1 hasta la Regla 5.
        /// </summary>
        public static IReadOnlyList<GuiaPaso> ObtenerTodasLasGuias()
        {
            return TodasLasGuias;
        }
    }
}
