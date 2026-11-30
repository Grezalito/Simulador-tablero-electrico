#nullable enable
using System;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Proveedor dinámico de pistas de razonamiento de taller (AEA 90364 / IRAM 2183) para los 7 niveles del Módulo 1.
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
                case EscenarioMonofasico220V.Nivel0_ExploracionYFlujo:
                    return ObtenerPistaNivel0(motor);

                case EscenarioMonofasico220V.Nivel1_EscuelaMultimetro:
                    return ObtenerPistaNivel1(motor);

                case EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN:
                    return ObtenerPistaNivel1BArmadoDin(motor);

                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    return ObtenerPistaEscenario1(motor);

                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    return ObtenerPistaEscenario2(motor);

                case EscenarioMonofasico220V.Practica4_CortocircuitoC3:
                    return ObtenerPistaNivel4CortoC3(motor);

                case EscenarioMonofasico220V.Practica5_NeutroCortadoC2:
                    return ObtenerPistaNivel5NeutroC2(motor);

                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    return ObtenerPistaEscenario3(motor);

                case EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica:
                    return ObtenerPistaNivel7Sobrecarga(motor);

                default:
                    return "Inspeccioná tensiones y protecciones del tablero seccional 220 V antes de emitir dictamen.";
            }
        }

        private static string ObtenerPistaNivel0(MotorTableroMonofasico motor)
        {
            if (!motor.BajoGeneralEnNivel0)
            {
                return "Activá Flujo 220V [F] si querés ver el recorrido de la fase y bajá la ITM General C25 para comprobar que todo el lado carga pasa a 0 V.";
            }

            if (!motor.SubioGeneralTrasCorteEnNivel0)
            {
                return "Ahora volvé a subir la ITM General C25 para confirmar el retorno de 220 V en los 3 testigos de circuitos terminales.";
            }

            if (!motor.ProboSelectividadC1EnNivel0)
            {
                return "Bajá únicamente la Térmica C1 Iluminación (IUG C10) y observá cómo C2 Tomas y C3 Taller siguen funcionando con 220 V.";
            }

            if (!motor.ProboBotonTestDiferencial)
            {
                return "Presioná el botón azul Test (T) del Disyuntor Diferencial (con 220 V en entrada) para comprobar su disparo protector.";
            }

            if (!motor.CargaC1Activa || !motor.CargaC2Activa || !motor.CargaC3Activa)
            {
                return "Restablecé el Disyuntor Diferencial y subí Térmica C1 para dejar los 3 testigos en 220 V · OK.";
            }

            return "¡Excelente! Completaste los 4 hitos de Nivel 0. Presioná 'Emitir Dictamen' y elegí tablero sano para pasar al Nivel 1.";
        }

        private static string ObtenerPistaNivel1(MotorTableroMonofasico motor)
        {
            if (!motor.SeleccionoModoVoltajeAC)
            {
                return "Activá [2] Tester y seleccioná la escala V~ 600V antes de apoyar las puntas en un tablero con tensión.";
            }

            if (!motor.MidioFaseNeutro220V)
            {
                return "Fijá la Punta Negra (clic derecho) en un borne Neutro N (Celeste) y tocá con Punta Roja (clic izquierdo) su Fase L (Marrón) para leer 220 V~.";
            }

            if (!motor.MidioFaseTierra220V || !motor.MidioNeutroTierra0V)
            {
                return "Fijá la Punta Negra en la Bornera PAT / PE (Verde-Amarillo) y medí primero contra Fase L (220 V~) y luego contra Neutro N (0 V~).";
            }

            if (!motor.VerificoCeroVoltsLadoCargaConGeneralBaja)
            {
                return "Pasá a [1] Mano, bajá la ITM General C25 y luego medí en V~ 600V sobre un borne del lado carga para comprobar 0 V~.";
            }

            if (!motor.MidioContinuidadConTableroEnCeroVolts)
            {
                return "Con la ITM General C25 baja (0 V~ en lado carga), pasá el tester a Ω CONT. y medí entre Entrada L y Salida L de una térmica (por ejemplo C1).";
            }

            return "Dominaste V~ 600V y Ω Continuidad segura sin quemar el fusible. Ya podés presionar 'Emitir Dictamen' para cerrar el Nivel 1.";
        }

        private static string ObtenerPistaNivel1BArmadoDin(MotorTableroMonofasico motor)
        {
            if (!motor.ArmadoDinValidado)
            {
                if (motor.UltimaValidacionArmadoDin != null && !motor.UltimaValidacionArmadoDin.EsValido)
                {
                    return "Corregí el armado según AEA 90364: " + motor.UltimaValidacionArmadoDin.ResumenTecnico;
                }

                return "Según AEA 90364, ubicá la ITM General C25 en POS 1 (entrada lado línea), el Disyuntor Diferencial (ID 40A / 30mA) en POS 2 y las térmicas C1, C2 y C3 en POS 3 a 5; luego presioná 'Verificar Armado (AEA 90364)'.";
            }

            if (motor.ModoObraCompleta1BActivo && !motor.CableadoObraValidado)
            {
                if (motor.UltimaValidacionCableado != null && !motor.UltimaValidacionCableado.EsNormativamenteAprobado)
                {
                    return "Corregí el cableado según AEA 90364 / IRAM 2183: " + motor.UltimaValidacionCableado.ResumenTecnico;
                }

                return "Etapa 2 (Cableado): conectá Salida ITM General -> Entrada Disyuntor en 4,0 mm² (Marrón L / Celeste N), Salida Disyuntor -> Entradas C1 (1,5 mm²), C2 (2,5 mm²) y C3 (4,0 mm²), y Bornera PAT -> bajadas PAT C1/C2/C3 en Verde-Amarillo (>= 2,5 mm²).";
            }

            if (!motor.ProboBotonTestDiferencial)
            {
                if (motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) != EstadoLlave220V.Arriba
                    || motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial) != EstadoLlave220V.Arriba)
                {
                    return "¡Armado aprobado! Ahora subí la ITM General C25, el Disyuntor Diferencial y las 3 térmicas terminales para energizar con 220 V.";
                }

                if (!motor.CargaC1Activa || !motor.CargaC2Activa || !motor.CargaC3Activa)
                {
                    return "Subí las 3 térmicas terminales (C1, C2 y C3) para energizar las cargas y luego presioná el botón azul Test (T) del Disyuntor.";
                }

                return "Con 220 V presentes en el tablero, presioná el botón azul Test (T) del Disyuntor Diferencial para comprobar su disparo protector.";
            }

            if (!motor.CargaC1Activa || !motor.CargaC2Activa || !motor.CargaC3Activa)
            {
                return "El botón Test (T) disparó correctamente. Restablecé el Disyuntor Diferencial dejando los 3 circuitos con 220 V antes de emitir dictamen.";
            }

            return "¡Armado normativo AEA 90364 y pruebas de energización completos! Presioná 'Emitir Dictamen' para pasar al Nivel 2.";
        }

        private static string ObtenerPistaEscenario1(MotorTableroMonofasico motor)
        {
            if (motor.UltimoIntentoBotonTestSinTension
                && motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) != EstadoLlave220V.Arriba)
            {
                return "El botón azul Test (T) simula una fuga interna usando la tensión de red: necesitás que la ITM General C25 esté arriba (220 V en entrada del Disyuntor) para que dispare.";
            }

            if (!motor.MidioFaseNeutro220V)
            {
                return "Empezá comprobando tensión de red en escala V~ 600V entre un borne de Fase L (Marrón) y su Neutro N (Celeste) para confirmar que llegan 220 V~.";
            }

            if (!motor.MidioFaseTierra220V)
            {
                return "Verificá ahora en V~ 600V que la Bornera PAT / PE esté bien referenciada: entre Fase L (Marrón) y PAT deberías leer 220 V~.";
            }

            if (!motor.MidioNeutroTierra0V)
            {
                return "Completá la tríada normativa midiendo en V~ 600V entre Neutro N (Celeste) y la Bornera PAT / PE: en una instalación sana debe dar 0 V~.";
            }

            if (!motor.ProboBotonTestDiferencial)
            {
                if (motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) != EstadoLlave220V.Arriba
                    || motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial) != EstadoLlave220V.Arriba)
                {
                    return "Para probar el botón azul Test (T) del Disyuntor necesitás que tanto la ITM General C25 como el Disyuntor Diferencial estén arriba con 220 V en entrada.";
                }

                return "Con las tensiones L–N, L–PAT y N–PAT verificadas y el Disyuntor alimentado con 220 V, probá el botón azul Test (T) para comprobar su disparo real.";
            }

            if (!motor.CargaC1Activa || !motor.CargaC2Activa || !motor.CargaC3Activa)
            {
                return "El Disyuntor Diferencial disparó bien. Restablecé el Disyuntor y asegurate de que los 3 testigos (C1, C2 y C3) queden encendidos con 220 V antes de cerrar.";
            }

            return "Tensiones normativas y disparo del Disyuntor comprobados con los 3 circuitos en servicio. Ya podés presionar 'Emitir Dictamen'.";
        }

        private static string ObtenerPistaEscenario2(MotorTableroMonofasico motor)
        {
            EstadoLlave220V estadoDiff = motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial);
            EstadoLlave220V estadoC1 = motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC1Iluminacion);
            EstadoLlave220V estadoC2 = motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC2Tomas);
            EstadoLlave220V estadoC3 = motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC3Taller);

            if (motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) != EstadoLlave220V.Arriba)
            {
                return "La ITM General C25 está baja: subila después de bajar las térmicas terminales para poder restablecer el Disyuntor y probar cada circuito de a uno.";
            }

            if (estadoDiff != EstadoLlave220V.Arriba)
            {
                bool todasArriba = estadoC1 == EstadoLlave220V.Arriba
                    && estadoC2 == EstadoLlave220V.Arriba
                    && estadoC3 == EstadoLlave220V.Arriba;

                if (todasArriba || estadoC2 == EstadoLlave220V.Arriba)
                {
                    return "Si subís el Disyuntor con el circuito en fuga conectado, vuelve a saltar al instante. Aplicá método de descarte: bajá C1, C2 y C3, restablecé el disyuntor y subilas de a una.";
                }

                return "Con las térmicas terminales abajo, restablecé el disyuntor y luego subí C1, C2 y C3 de a una para descubrir cuál hace saltar la protección.";
            }

            if (estadoC2 == EstadoLlave220V.Abajo && motor.CargaC1Activa && motor.CargaC3Activa)
            {
                return "La fuga a tierra quedó aislada en Térmica C2 (abajo) y los circuitos sanos C1 + C3 tienen servicio de 220 V. Ya podés emitir tu dictamen técnico.";
            }

            return "El Disyuntor ya sostiene sin saltar. Dejá Térmica C2 (Tomas) abajo aislada y subí los circuitos sanos (C1 Luces y C3 Taller) para restituirles servicio.";
        }

        private static string ObtenerPistaNivel4CortoC3(MotorTableroMonofasico motor)
        {
            if (!motor.ComproboTensionNormalEnC1C2OC3Entrada)
            {
                return "Observá que el Disyuntor Diferencial NO cayó y C1 + C2 siguen con servicio. Medí en V~ 600V en la entrada de Térmica C3 o en C1/C2 para confirmar 220 V~ normales.";
            }

            if (!motor.VerificoComportamientoCortocircuitoC3)
            {
                return "Comprobá el comportamiento de Térmica C3 Taller: si la subís con tensión, disparará de inmediato por cortocircuito magnético mientras el Disyuntor sigue arriba.";
            }

            if (!motor.CargaC1Activa || !motor.CargaC2Activa || motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC3Taller) == EstadoLlave220V.Arriba)
            {
                return "Dejá Térmica C3 Taller aislada (baja) y asegurate de que C1 Luces y C2 Tomas queden encendidos con 220 V.";
            }

            return "Diferenciaste un cortocircuito (disparo magnético de Térmica C3) de una fuga a tierra. Ya podés emitir el dictamen 'Cortocircuito aislado en C3 (Taller)'.";
        }

        private static string ObtenerPistaNivel5NeutroC2(MotorTableroMonofasico motor)
        {
            if (!motor.MidioC2SalidaLContraPAT220V)
            {
                return "Tomas C2 está apagado pero ninguna llave saltó. Medí en V~ 600V entre Salida L de Térmica C2 y la Bornera PAT / PE: te vas a sorprender al ver 220 V~ vivos.";
            }

            if (!motor.MidioC2SalidaLContraSalidaN0V)
            {
                return "Ya sabés que hay 220 V~ en Salida L respecto a PAT. Ahora medí entre Salida L y Salida N de Térmica C2 para comprobar si el neutro de salida está abierto (0 V~).";
            }

            if (!motor.MidioC2ConNeutroEntrada220V)
            {
                return "Para confirmar que el neutro llega bien hasta el módulo, medí en V~ 600V entre Entrada L (o Salida L) de C2 y Entrada N de C2: deberías leer 220 V~.";
            }

            return "Falla acotada con certeza: hay fase viva en C2 pero el neutro está cortado/abierto en salida de C2. Ya podés emitir tu dictamen técnico.";
        }

        private static string ObtenerPistaEscenario3(MotorTableroMonofasico motor)
        {
            if (!motor.DiagnosticoC1ConTester)
            {
                return "El testigo de Luces C1 está apagado aunque su palanca está arriba. Seguí la tensión en Térmica C1 comparando su Entrada L (lado línea) contra su Salida L (lado carga).";
            }

            if (!motor.FallaReparada)
            {
                if (motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) == EstadoLlave220V.Arriba)
                {
                    return "Confirmaste 220 V en entrada y 0 V en salida de C1 (contacto interno abierto). Antes de usar [3] Reemplazar, bajá la ITM General C25 y verificá 0 V con el tester.";
                }

                if (!motor.EstaModuloVerificadoCeroVolts(ModuloTablero220V.PiaC1Iluminacion))
                {
                    return "La ITM General C25 ya está baja, pero por regla de oro debés comprobar 0 V con el tester en la entrada de Térmica C1 respecto a Neutro o PAT antes de reemplazarla.";
                }

                return "Corte y ausencia de tensión (0 V) verificados en Térmica C1. Pasá a [3] Reemplazar para cambiar el módulo dañado con total seguridad.";
            }

            if (!motor.CargaC1Activa || !motor.CargaC2Activa || !motor.CargaC3Activa)
            {
                return "Térmica C1 nueva instalada. Restablecé la ITM General C25 y verificá que prendan los 3 testigos de carga (C1, C2 y C3) a 220 V antes de cerrar la orden.";
            }

            return "Térmica C1 reemplazada con corte seguro y los 3 circuitos funcionando a 220 V. Ya podés presionar 'Emitir Dictamen'.";
        }

        private static string ObtenerPistaNivel7Sobrecarga(MotorTableroMonofasico motor)
        {
            if (!motor.MidioSobrecargaC2ConPinza)
            {
                return "Activá [4] Pinza (A~) y abrazá la salida de Fase de Térmica C2 Tomas para medir el consumo real (> 16 A) antes de que dispare el bimetal térmico.";
            }

            if (!motor.ObservoDisparoTermicoC2)
            {
                return "A diferencia de un cortocircuito instantáneo, la sobrecarga térmica calienta la Térmica C2 durante unos segundos hasta dispararla (sin hacer caer el Disyuntor). Aguardá el disparo térmico observando la barra térmica en la Pinza.";
            }

            if (!motor.RedujoCargaC2ZonaSegura)
            {
                return "Abrí el Panel de Cargas [C] y apagá el Caloventor (9,0 A) o el Horno Eléctrico (10,5 A) para bajar la corriente total de C2 Tomas a <= 16 A.";
            }

            if (!motor.CargaC1Activa || !motor.CargaC2Activa || !motor.CargaC3Activa)
            {
                return "Con la demanda de C2 Tomas por debajo de 16 A, pasá a [1] Mano y subí Térmica C2 dejando los 3 circuitos (C1, C2 y C3) con servicio de 220 V.";
            }

            if (!motor.VerificoC2EstableConPinza)
            {
                return "Confirmá ahora con [4] Pinza (A~) sobre la salida de C2 Tomas que la corriente quedó estable en zona segura (<= 16 A).";
            }

            return "Sobrecarga térmica diagnosticada con Pinza Amperométrica y consumo estabilizado en <= 16 A. Emití el dictamen 'Sobrecarga térmica en C2 por exceso de consumo (> 16 A)'.";
        }
    }
}
