#nullable enable
using System;
using System.Collections.Generic;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Hito verificable en vivo para el sistema de micro-validación positiva (✓) en Modo Práctica.
    /// </summary>
    public sealed class ObjetivoPractica220V
    {
        public string Id { get; }
        public string TituloCorto { get; }
        public string DetalleTecnico { get; }
        public bool Completado { get; internal set; }
        public string MensajeConfirmacion { get; }
        public bool EsCriticoSeguridad { get; }

        public ObjetivoPractica220V(
            string id,
            string tituloCorto,
            string detalleTecnico,
            string mensajeConfirmacion,
            bool esCriticoSeguridad = false)
        {
            Id = id ?? string.Empty;
            TituloCorto = tituloCorto ?? string.Empty;
            DetalleTecnico = detalleTecnico ?? string.Empty;
            MensajeConfirmacion = mensajeConfirmacion ?? string.Empty;
            EsCriticoSeguridad = esCriticoSeguridad;
        }
    }

    /// <summary>
    /// Evalúa y actualiza los hitos ordenados de cada uno de los 7 niveles del Módulo 1,
    /// emitiendo los objetivos recién completados tras cada maniobra, medición o reemplazo.
    /// </summary>
    public static class EvaluadorObjetivos220V
    {
        public static void InicializarObjetivos(
            EscenarioMonofasico220V escenario,
            List<ObjetivoPractica220V> destino,
            bool modoObraCompleta1B = false)
        {
            if (destino == null) throw new ArgumentNullException(nameof(destino));
            destino.Clear();

            switch (escenario)
            {
                case EscenarioMonofasico220V.Nivel0_ExploracionYFlujo:
                    destino.Add(new ObjetivoPractica220V(
                        "N0_CorteGeneral",
                        "Bajar ITM General C25 (corte 0 V)",
                        "Bajá la llave ITM General C25 para cortar Fase y Neutro de todo el lado carga.",
                        "✓ Corte general comprobado: la ITM General C25 dejó en 0 V el Disyuntor y los 3 circuitos terminales.",
                        true));
                    destino.Add(new ObjetivoPractica220V(
                        "N0_RetornoGeneral",
                        "Subir ITM General C25 (retorno 220 V)",
                        "Volvé a subir ITM General C25 y comprobá que los 3 testigos regresan a 220 V · OK.",
                        "✓ Retorno de 220 V confirmado: todo el tablero volvió a quedar energizado desde entrada a salida."));
                    destino.Add(new ObjetivoPractica220V(
                        "N0_SelectividadC1",
                        "Bajar solo Térmica C1 (selectividad)",
                        "Bajá únicamente Térmica C1 Iluminación (IUG C10) manteniendo C2 y C3 con 220 V.",
                        "✓ Selectividad verificada: cortar C1 apaga solo iluminación mientras C2 Tomas y C3 Taller siguen con 220 V."));
                    destino.Add(new ObjetivoPractica220V(
                        "N0_BotonTestYRestablecer",
                        "Probar Test (T) y restablecer 3 circuitos",
                        "Presioná el botón azul Test (T) del Disyuntor y restablecé las llaves dejando C1, C2 y C3 en 220 V.",
                        "✓ Prueba de Disyuntor exitosa: el botón Test (T) disparó con tensión y restableciste los 3 circuitos terminales."));
                    break;

                case EscenarioMonofasico220V.Nivel1_EscuelaMultimetro:
                    destino.Add(new ObjetivoPractica220V(
                        "N1_EscalaVAC",
                        "Seleccionar escala V~ 600V en tester",
                        "Abrí [2] Tester y seleccioná V~ 600V para medir tensión alterna con seguridad.",
                        "✓ Escala V~ 600V activa: siempre se comienza midiendo tensión alterna en tableros energizados."));
                    destino.Add(new ObjetivoPractica220V(
                        "N1_MedirLN",
                        "Medir Fase–Neutro (L–N = 220 V~)",
                        "Apoyá puntas entre Fase L (Marrón) y Neutro N (Celeste) leyendo 220 V~.",
                        "✓ Lectura L–N correcta (220 V~): confirmaste tensión nominal monofásica entre Fase y Neutro."));
                    destino.Add(new ObjetivoPractica220V(
                        "N1_MedirLPATyNPAT",
                        "Medir L–PAT (220 V~) y N–PAT (0 V~)",
                        "Comprobá Fase contra Bornera PAT / PE (220 V~) y Neutro contra PAT (0 V~).",
                        "✓ Referencia a tierra verificada: 220 V~ en L–PAT y 0 V~ en N–PAT confirman puesta a tierra sana."));
                    destino.Add(new ObjetivoPractica220V(
                        "N1_CorteY0V",
                        "Bajar ITM General y medir 0 V~ en carga",
                        "Bajá ITM General C25 y medí 0 V~ en un borne del lado carga antes de usar Ω.",
                        "✓ Ausencia de tensión comprobada (0 V~): el lado carga está desenergizado y seguro para medir continuidad.",
                        true));
                    destino.Add(new ObjetivoPractica220V(
                        "N1_ContinuidadSegura",
                        "Medir Ω Continuidad en 0 V sin quemar fusible",
                        "Pasá el tester a Ω CONT. con tablero en 0 V y medí entrada vs. salida de una llave.",
                        "✓ Continuidad (Ω) medida sin dañar el fusible: excelente dominio instrumental sobre circuito desenergizado.",
                        true));
                    break;

                case EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN:
                    if (modoObraCompleta1B)
                    {
                        destino.Add(new ObjetivoPractica220V(
                            "N1B_Obra_Etapa1Din",
                            "Etapa 1: Elegir calibres y armar riel DIN",
                            "Seleccioná calibres (C25, C10, C16, C20), montá POS 1..POS 5 según AEA 90364 y confirmá montaje.",
                            "✓ Etapa 1 completada: calibres y disposición en riel DIN aprobados. Pasás a Etapa 2 (Cableado).",
                            true));
                        destino.Add(new ObjetivoPractica220V(
                            "N1B_Obra_Etapa2Cableado",
                            "Etapa 2: Cablear color IRAM y sección AEA",
                            "Cableá cabecera 4,0 mm², distribución C1/C2/C3 desde el Disyuntor y bajadas PAT Verde-Amarillo (>= 2,5 mm²).",
                            "✓ Etapa 2 completada: cableado normativo AEA 90364 / IRAM 2183 aprobado sin cortocircuitos ni bypass.",
                            true));
                        destino.Add(new ObjetivoPractica220V(
                            "N1B_Obra_Energizar",
                            "Etapa 3: Energizar llaves sin cortocircuitos",
                            "Subí ITM General C25, Disyuntor Diferencial y térmicas C1, C2 y C3 comprobando 220 V estables.",
                            "✓ Tablero de obra energizado: los 3 circuitos terminales (IUG, TUG y TUE) operan con 220 V."));
                        destino.Add(new ObjetivoPractica220V(
                            "N1B_Obra_BotonTest",
                            "Probar botón azul Test (T) del Disyuntor",
                            "Con 220 V en entrada del Disyuntor, presioná Test (T) para validar el disparo diferencial.",
                            "✓ Botón Test (T) verificado: el Disyuntor Diferencial disparó correctamente con 220 V."));
                        destino.Add(new ObjetivoPractica220V(
                            "N1B_Obra_RestablecerYDictamen",
                            "Restablecer servicio y exportar Radiografía",
                            "Restablecé el Disyuntor dejando los 3 circuitos en servicio y emití tu dictamen técnico.",
                            "✓ Obra completa 1B certificada con Radiografía JSON AI-Ready exportada."));
                    }
                    else
                    {
                        destino.Add(new ObjetivoPractica220V(
                            "N1B_ArmadoAEA",
                            "Armar riel DIN según norma AEA 90364",
                            "Colocá ITM General C25 en POS 1, Disyuntor en POS 2 y C1/C2/C3 en POS 3 a 5; luego presioná Verificar Armado.",
                            "✓ Armado normativo AEA 90364 aprobado: el tablero quedó cableado y habilitado para energizar.",
                            true));
                        destino.Add(new ObjetivoPractica220V(
                            "N1B_EnergizarTablero",
                            "Energizar ITM General, Disyuntor y C1/C2/C3",
                            "Subí ITM General C25, Disyuntor Diferencial y las 3 térmicas terminales dejando 220 V en las cargas.",
                            "✓ Tablero energizado: los 3 circuitos terminales (IUG, TUG y TUE) reciben 220 V estables."));
                        destino.Add(new ObjetivoPractica220V(
                            "N1B_ProbarBotonTest",
                            "Probar botón azul Test (T) del Disyuntor",
                            "Con 220 V en entrada del Disyuntor, presioná el botón Test (T) para verificar el disparo diferencial.",
                            "✓ Botón Test (T) verificado: el Disyuntor Diferencial disparó correctamente con 220 V."));
                        destino.Add(new ObjetivoPractica220V(
                            "N1B_RestablecerYDictamen",
                            "Restablecer servicio y emitir dictamen",
                            "Restablecé el Disyuntor dejando los 3 circuitos con 220 V y emití tu dictamen técnico.",
                            "✓ Armado normativo y puesta en servicio certificados con éxito."));
                    }
                    break;

                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    destino.Add(new ObjetivoPractica220V(
                        "N2_MedirLN",
                        "Medir Fase–Neutro (L–N = 220 V~)",
                        "En V~ 600V medí entre Fase L (Marrón) y Neutro N (Celeste).",
                        "✓ Tensión L–N verificada en 220 V~ nominales."));
                    destino.Add(new ObjetivoPractica220V(
                        "N2_MedirLPAT",
                        "Medir Fase–PAT (L–PAT = 220 V~)",
                        "En V~ 600V medí entre Fase L (Marrón) y Bornera PAT / PE.",
                        "✓ Tensión L–PAT verificada en 220 V~ contra Puesta a Tierra."));
                    destino.Add(new ObjetivoPractica220V(
                        "N2_MedirNPAT",
                        "Medir Neutro–PAT (N–PAT = 0 V~)",
                        "En V~ 600V medí entre Neutro N (Celeste) y Bornera PAT / PE.",
                        "✓ Tensión N–PAT verificada en 0 V~ sin potencial residual en neutro."));
                    destino.Add(new ObjetivoPractica220V(
                        "N2_BotonTest",
                        "Probar botón azul Test (T) del Disyuntor",
                        "Con 220 V en entrada, presioná el botón Test (T) y comprobá el disparo.",
                        "✓ Disyuntor Diferencial respondió correctamente al disparo de prueba Test (T)."));
                    destino.Add(new ObjetivoPractica220V(
                        "N2_Restablecer3Circuitos",
                        "Restablecer servicio en C1, C2 y C3",
                        "Subí el Disyuntor dejando los 3 testigos de carga en 220 V · OK.",
                        "✓ Los 3 circuitos terminales (IUG, TUG y TUE) quedaron restablecidos con 220 V."));
                    destino.Add(new ObjetivoPractica220V(
                        "N2_EmitirDictamen",
                        "Emitir dictamen técnico de cierre",
                        "Abrí 'Emitir Dictamen' y seleccioná el diagnóstico correspondiente.",
                        "✓ Dictamen emitido correctamente cerrando la orden de trabajo."));
                    break;

                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    destino.Add(new ObjetivoPractica220V(
                        "N3_BajarTermicas",
                        "Bajar las 3 térmicas terminales (C1, C2, C3)",
                        "Aplicá método de descarte bajando C1, C2 y C3 antes de subir el Disyuntor.",
                        "✓ Método de descarte iniciado: las 3 térmicas terminales están abajo para probar de a una."));
                    destino.Add(new ObjetivoPractica220V(
                        "N3_RestablecerDisyuntor",
                        "Restablecer Disyuntor Diferencial estable",
                        "Subí el Disyuntor comprobando que sostiene arriba sin saltar.",
                        "✓ Disyuntor Diferencial estable en ON: confirma que la fuga está en un circuito terminal y no en el Disyuntor."));
                    destino.Add(new ObjetivoPractica220V(
                        "N3_AislarC2ServicioC1C3",
                        "Aislar C2 baja y dejar C1 + C3 con 220 V",
                        "Dejá Térmica C2 Tomas (TUG C16) abajo y energizá los circuitos sanos C1 y C3.",
                        "✓ Fuga a tierra aislada en C2 Tomas: C1 Luces y C3 Taller quedaron con servicio estable de 220 V."));
                    destino.Add(new ObjetivoPractica220V(
                        "N3_EmitirDictamen",
                        "Emitir dictamen: Fuga a tierra en C2",
                        "Abrí 'Emitir Dictamen' y seleccioná 'Fuga a tierra aislada en C2 (Tomas)'.",
                        "✓ Dictamen de fuga a tierra en C2 emitido correctamente."));
                    break;

                case EscenarioMonofasico220V.Practica4_CortocircuitoC3:
                    destino.Add(new ObjetivoPractica220V(
                        "N4_ComprobarC1C2",
                        "Comprobar 220 V normales en C1 y C2",
                        "Verificá con el tester 220 V~ en C1/C2 o en entrada de C3 (el Disyuntor sigue arriba).",
                        "✓ Alimentación sana confirmada: llegan 220 V~ al peine de distribución y el Disyuntor no disparó."));
                    destino.Add(new ObjetivoPractica220V(
                        "N4_VerificarCortoC3",
                        "Verificar falla de cortocircuito en C3",
                        "Observá el disparo magnético selectivo de Térmica C3 (sin caer el Disyuntor) o medí C3.",
                        "✓ Cortocircuito confirmado en C3 Taller: dispara solo la Térmica C3 por sobrecorriente magnética, no el Disyuntor."));
                    destino.Add(new ObjetivoPractica220V(
                        "N4_AislarC3",
                        "Dejar Térmica C3 aislada con C1 + C2 en 220 V",
                        "Dejá Térmica C3 cortada/aislada manteniendo C1 Luces y C2 Tomas energizados.",
                        "✓ Circuito C3 Taller aislado de forma segura mientras C1 y C2 mantienen servicio de 220 V."));
                    destino.Add(new ObjetivoPractica220V(
                        "N4_EmitirDictamen",
                        "Emitir dictamen: Cortocircuito en C3 Taller",
                        "Seleccioná 'Cortocircuito aislado en C3 (Taller)' en Emitir Dictamen.",
                        "✓ Dictamen de cortocircuito en C3 Taller emitido correctamente."));
                    break;

                case EscenarioMonofasico220V.Practica5_NeutroCortadoC2:
                    destino.Add(new ObjetivoPractica220V(
                        "N5_MedirC2SalidaLPAT",
                        "Medir C2.SalidaL – PAT (220 V~ vivos)",
                        "Con V~ 600V medí entre Salida L de C2 y Bornera PAT / PE: hay 220 V~ peligrosos.",
                        "✓ Fase viva detectada (220 V~ en C2.SalidaL – PAT): aunque la carga C2 está apagada, la fase tiene tensión real.",
                        true));
                    destino.Add(new ObjetivoPractica220V(
                        "N5_MedirC2SalidaLSalidaN",
                        "Medir C2.SalidaL – C2.SalidaN (0 V~)",
                        "Medí entre Salida L y Salida N de Térmica C2 detectando 0 V~ por neutro abierto.",
                        "✓ Confirmaste 0 V~ entre Salida L y Salida N de C2: el borne de neutro de salida está flotante/abierto."));
                    destino.Add(new ObjetivoPractica220V(
                        "N5_ConfirmarNeutroEntrada",
                        "Confirmar 220 V~ con C2.EntradaN",
                        "Medí 220 V~ entre Entrada L (o Salida L) y Entrada N de C2 probando neutro sano en entrada.",
                        "✓ Neutro sano en entrada de C2 (220 V~): falla acotada con certeza a neutro cortado en salida de C2."));
                    destino.Add(new ObjetivoPractica220V(
                        "N5_EmitirDictamen",
                        "Emitir dictamen: Neutro cortado en C2",
                        "Seleccioná 'Neutro cortado/abierto en salida de C2 (Tomas)' en Emitir Dictamen.",
                        "✓ Dictamen de neutro cortado en C2 Tomas emitido correctamente."));
                    break;

                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    destino.Add(new ObjetivoPractica220V(
                        "N6_DiagnosticarC1",
                        "Medir C1 Entrada (220 V~) y Salida (0 V~)",
                        "Compará con el tester la Entrada L (220 V~) contra la Salida L (0 V~) de Térmica C1.",
                        "✓ Falla oculta diagnosticada: entran 220 V~ a Térmica C1 pero salen 0 V~ con la palanca arriba."));
                    destino.Add(new ObjetivoPractica220V(
                        "N6_BajarGeneral",
                        "Bajar ITM General C25 antes de intervenir",
                        "Cortá la alimentación bajando ITM General C25 (corte efectivo).",
                        "✓ Alimentación general cortada: ITM General C25 abajo desenergizando el lado carga.",
                        true));
                    destino.Add(new ObjetivoPractica220V(
                        "N6_Verificar0V",
                        "Verificar 0 V~ en entrada de Térmica C1",
                        "Medí con el tester 0 V~ en Entrada L de C1 contra Neutro o PAT (regla de oro).",
                        "✓ Ausencia de tensión (0 V~) verificada en Térmica C1: intervención segura habilitada.",
                        true));
                    destino.Add(new ObjetivoPractica220V(
                        "N6_ReemplazarC1",
                        "Reemplazar Térmica C1 dañada ([3])",
                        "Usá [3] Reemplazar Módulo sobre Térmica C1 Iluminación.",
                        "✓ Térmica C1 dañada reemplazada sin riesgo eléctrico."));
                    destino.Add(new ObjetivoPractica220V(
                        "N6_Restablecer3Circuitos",
                        "Restablecer tablero (C1, C2 y C3 en 220 V)",
                        "Subí ITM General C25 y comprobá los 3 testigos en 220 V · OK.",
                        "✓ Servicio completo restablecido: Luces C1, Tomas C2 y Taller C3 operativos a 220 V."));
                    destino.Add(new ObjetivoPractica220V(
                        "N6_EmitirDictamen",
                        "Emitir dictamen técnico de cierre",
                        "Emití el dictamen 'Térmica C1 dañada reemplazada con corte y verificación segura'.",
                        "✓ Orden de trabajo cerrada con intervención segura certificada."));
                    break;

                case EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica:
                    destino.Add(new ObjetivoPractica220V(
                        "N7_MedirSobrecargaC2",
                        "Medir sobrecarga > 16 A en C2 con Pinza A~",
                        "Activá [4] Pinza (A~) y abrazá la salida de Fase de C2 Tomas detectando corriente > 16 A.",
                        "✓ Sobrecarga medida con Pinza Amperométrica: C2 Tomas supera su calibre nominal C16 (16 A)."));
                    destino.Add(new ObjetivoPractica220V(
                        "N7_ComprobarDisparoTermicoC2",
                        "Comprobar disparo térmico de Térmica C2",
                        "Observá cómo dispara únicamente Térmica C2 por calentamiento progresivo manteniendo el Disyuntor arriba.",
                        "✓ Disparo térmico comprobado: saltó solo Térmica C2 tras el tiempo térmico mientras el Disyuntor sigue ON."));
                    destino.Add(new ObjetivoPractica220V(
                        "N7_ReducirCargaC2",
                        "Reducir consumo en C2 a <= 16 A ([C])",
                        "Abrí Panel de Cargas [C] y apagá Caloventor u Horno Eléctrico para bajar la demanda de C2 por debajo de 16 A.",
                        "✓ Demanda controlada en C2 Tomas: el consumo conectado quedó dentro de la zona segura (<= 16 A)."));
                    destino.Add(new ObjetivoPractica220V(
                        "N7_RestablecerYConfirmarPinza",
                        "Restablecer C2 y confirmar <= 16 A con Pinza",
                        "Subí Térmica C2 dejando los 3 circuitos con 220 V y medí C2 con [4] Pinza (A~) en zona segura.",
                        "✓ Servicio estable confirmado con Pinza Amperométrica: C2 opera <= 16 A con los 3 circuitos energizados."));
                    destino.Add(new ObjetivoPractica220V(
                        "N7_EmitirDictamen",
                        "Emitir dictamen: Sobrecarga térmica en C2",
                        "Seleccioná 'Sobrecarga térmica en C2 por exceso de consumo (> 16 A)' en Emitir Dictamen.",
                        "✓ Dictamen de sobrecarga térmica en C2 emitido correctamente."));
                    break;
            }
        }

        public static void EvaluarYActualizar(
            MotorTableroMonofasico motor,
            List<ObjetivoPractica220V> objetivos,
            List<ObjetivoPractica220V> recienCompletados)
        {
            if (motor == null) throw new ArgumentNullException(nameof(motor));
            if (objetivos == null) throw new ArgumentNullException(nameof(objetivos));
            if (recienCompletados == null) throw new ArgumentNullException(nameof(recienCompletados));

            recienCompletados.Clear();

            for (int i = 0; i < objetivos.Count; i++)
            {
                ObjetivoPractica220V obj = objetivos[i];
                if (obj.Completado)
                {
                    continue;
                }

                if (CumpleObjetivo(motor, obj.Id))
                {
                    obj.Completado = true;
                    recienCompletados.Add(obj);
                }
            }
        }

        private static bool CumpleObjetivo(MotorTableroMonofasico motor, string id)
        {
            switch (id)
            {
                // Nivel 0
                case "N0_CorteGeneral":
                    return motor.BajoGeneralEnNivel0;
                case "N0_RetornoGeneral":
                    return motor.SubioGeneralTrasCorteEnNivel0;
                case "N0_SelectividadC1":
                    return motor.ProboSelectividadC1EnNivel0;
                case "N0_BotonTestYRestablecer":
                    return motor.ProboBotonTestDiferencial
                        && motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa;

                // Nivel 1
                case "N1_EscalaVAC":
                    return motor.SeleccionoModoVoltajeAC;
                case "N1_MedirLN":
                    return motor.MidioFaseNeutro220V;
                case "N1_MedirLPATyNPAT":
                    return motor.MidioFaseTierra220V && motor.MidioNeutroTierra0V;
                case "N1_CorteY0V":
                    return motor.VerificoCeroVoltsLadoCargaConGeneralBaja;
                case "N1_ContinuidadSegura":
                    return motor.MidioContinuidadConTableroEnCeroVolts;

                // Nivel 1B (Armado Normativo DIN + Obra Completa 3 Etapas)
                case "N1B_ArmadoAEA":
                case "N1B_Obra_Etapa1Din":
                    return motor.ArmadoDinValidado;
                case "N1B_Obra_Etapa2Cableado":
                    return motor.ArmadoDinValidado && motor.CableadoObraValidado;
                case "N1B_EnergizarTablero":
                    return motor.ArmadoDinValidado
                        && motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa;
                case "N1B_Obra_Energizar":
                    return motor.ArmadoDinValidado && motor.CableadoObraValidado
                        && motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa;
                case "N1B_ProbarBotonTest":
                    return motor.ArmadoDinValidado && motor.ProboBotonTestDiferencial;
                case "N1B_Obra_BotonTest":
                    return motor.ArmadoDinValidado && motor.CableadoObraValidado && motor.ProboBotonTestDiferencial;
                case "N1B_RestablecerYDictamen":
                    return motor.ArmadoDinValidado
                        && motor.ProboBotonTestDiferencial
                        && motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa
                        && motor.EmitioDictamenCorrecto;
                case "N1B_Obra_RestablecerYDictamen":
                    return motor.ArmadoDinValidado && motor.CableadoObraValidado
                        && motor.ProboBotonTestDiferencial
                        && motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa
                        && motor.EmitioDictamenCorrecto;

                // Nivel 2
                case "N2_MedirLN":
                    return motor.MidioFaseNeutro220V;
                case "N2_MedirLPAT":
                    return motor.MidioFaseTierra220V;
                case "N2_MedirNPAT":
                    return motor.MidioNeutroTierra0V;
                case "N2_BotonTest":
                    return motor.ProboBotonTestDiferencial;
                case "N2_Restablecer3Circuitos":
                    return motor.ProboBotonTestDiferencial
                        && motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa;
                case "N2_EmitirDictamen":
                    return motor.EmitioDictamenCorrecto;

                // Nivel 3
                case "N3_BajarTermicas":
                    return motor.BajoLasTresTermicasTerminales;
                case "N3_RestablecerDisyuntor":
                    return motor.RestablecioDisyuntorEstableEnFugaC2;
                case "N3_AislarC2ServicioC1C3":
                    return motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC2Tomas) == EstadoLlave220V.Abajo
                        && motor.CargaC1Activa && !motor.CargaC2Activa && motor.CargaC3Activa;
                case "N3_EmitirDictamen":
                    return motor.EmitioDictamenCorrecto;

                // Nivel 4
                case "N4_ComprobarC1C2":
                    return motor.ComproboTensionNormalEnC1C2OC3Entrada;
                case "N4_VerificarCortoC3":
                    return motor.VerificoComportamientoCortocircuitoC3;
                case "N4_AislarC3":
                    return motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC3Taller) != EstadoLlave220V.Arriba
                        && motor.CargaC1Activa && motor.CargaC2Activa && !motor.CargaC3Activa
                        && (motor.VerificoComportamientoCortocircuitoC3 || motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC3Taller) == EstadoLlave220V.Abajo);
                case "N4_EmitirDictamen":
                    return motor.EmitioDictamenCorrecto;

                // Nivel 5
                case "N5_MedirC2SalidaLPAT":
                    return motor.MidioC2SalidaLContraPAT220V;
                case "N5_MedirC2SalidaLSalidaN":
                    return motor.MidioC2SalidaLContraSalidaN0V;
                case "N5_ConfirmarNeutroEntrada":
                    return motor.MidioC2ConNeutroEntrada220V;
                case "N5_EmitirDictamen":
                    return motor.EmitioDictamenCorrecto;

                // Nivel 6
                case "N6_DiagnosticarC1":
                    return motor.DiagnosticoC1ConTester;
                case "N6_BajarGeneral":
                    return motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral) == EstadoLlave220V.Abajo || motor.FallaReparada;
                case "N6_Verificar0V":
                    return motor.EstaModuloVerificadoCeroVolts(ModuloTablero220V.PiaC1Iluminacion) || motor.VerificoCeroVoltsAntesDeReemplazar;
                case "N6_ReemplazarC1":
                    return motor.FallaReparada;
                case "N6_Restablecer3Circuitos":
                    return motor.FallaReparada && motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa;
                case "N6_EmitirDictamen":
                    return motor.EmitioDictamenCorrecto;

                // Nivel 7 (Sobrecarga Térmica y Pinza Amperométrica)
                case "N7_MedirSobrecargaC2":
                    return motor.MidioSobrecargaC2ConPinza;
                case "N7_ComprobarDisparoTermicoC2":
                    return motor.ObservoDisparoTermicoC2;
                case "N7_ReducirCargaC2":
                    return motor.RedujoCargaC2ZonaSegura;
                case "N7_RestablecerYConfirmarPinza":
                    return motor.VerificoC2EstableConPinza
                        && motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa;
                case "N7_EmitirDictamen":
                    return motor.EmitioDictamenCorrecto;

                default:
                    return false;
            }
        }
    }
}
