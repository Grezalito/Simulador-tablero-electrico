using TableroSimulador.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TableroSimulador.Editor
{
    /// <summary>
    /// Generador automático de escena Greybox 3D en Unity 6 (URP + XRI 3.x + New Input System)
    /// para probar el simulador de las 5 Reglas de Oro tanto en escritorio como en Meta Quest.
    /// </summary>
    public static class GeneradorEscenaTableroEditor
    {
        private const string NombreRaizEscena = "TableroSimulador_Escena";
        private const string CarpetaMateriales = "Assets/_Project/Materials/TableroGreybox";

        [MenuItem("Simulador/Construir Escena Tablero Greybox")]
        public static void ConstruirEscenaTableroGreybox()
        {
            // Evitar duplicados si el usuario ejecuta el generador más de una vez.
            GameObject? raizExistente = GameObject.Find(NombreRaizEscena);
            if (raizExistente != null)
            {
                Undo.DestroyObjectImmediate(raizExistente);
            }

            AsegurarCarpetaMateriales();

            // Paleta de materiales URP reutilizables (con _EMISSION habilitado para resaltado sin instanciar materiales).
            Material matPiso = ObtenerOCrearMaterialUrp("Mat_PisoTaller", new Color(0.22f, 0.23f, 0.25f, 1f), 0.1f, 0.25f);
            Material matGabinete = ObtenerOCrearMaterialUrp("Mat_GabineteAcero", new Color(0.32f, 0.36f, 0.40f, 1f), 0.45f, 0.35f);
            Material matSoporte = ObtenerOCrearMaterialUrp("Mat_SoporteMetal", new Color(0.50f, 0.53f, 0.56f, 1f), 0.6f, 0.45f);
            Material matPalanca = ObtenerOCrearMaterialUrp("Mat_SeccionadorRojo", new Color(0.80f, 0.14f, 0.14f, 1f), 0.15f, 0.5f);
            Material matCandado = ObtenerOCrearMaterialUrp("Mat_CandadoAmarillo", new Color(0.95f, 0.78f, 0.10f, 1f), 0.3f, 0.5f);
            Material matTarjeta = ObtenerOCrearMaterialUrp("Mat_TarjetaBloqueo", new Color(0.88f, 0.12f, 0.12f, 1f), 0.0f, 0.3f);
            Material matAislante = ObtenerOCrearMaterialUrp("Mat_AislanteOscuro", new Color(0.14f, 0.14f, 0.16f, 1f), 0.0f, 0.4f);
            Material matIndicadorFase = ObtenerOCrearMaterialUrp("Mat_IndicadorFase", new Color(0.92f, 0.72f, 0.12f, 1f), 0.1f, 0.6f);
            Material matBarrasCobre = ObtenerOCrearMaterialUrp("Mat_BarrasCobre", new Color(0.80f, 0.44f, 0.20f, 1f), 0.85f, 0.65f);
            Material matPuestaTierra = ObtenerOCrearMaterialUrp("Mat_PuestaATierraVerde", new Color(0.15f, 0.72f, 0.24f, 1f), 0.2f, 0.45f);
            Material matVallado = ObtenerOCrearMaterialUrp("Mat_ValladoSeguridad", new Color(0.96f, 0.76f, 0.08f, 1f), 0.1f, 0.4f);
            Material matCartelSeguro = ObtenerOCrearMaterialUrp("Mat_CartelZonaSegura", new Color(0.10f, 0.62f, 0.26f, 1f), 0.0f, 0.35f);

            GameObject raiz = new GameObject(NombreRaizEscena);
            Undo.RegisterCreatedObjectUndo(raiz, "Construir Escena Tablero Greybox");

            // 1. XRInteractionManager (requerido por XRI 3.x)
            XRInteractionManager interactionManager = AsegurarXRInteractionManager(raiz.transform);

            // 2. Iluminación direccional
            AsegurarIluminacion(raiz.transform);

            // 3. Controlador central + Feedback visual
            GameObject managerObj = new GameObject("SimuladorManager");
            managerObj.transform.SetParent(raiz.transform, false);
            SimuladorTableroController controlador = managerObj.AddComponent<SimuladorTableroController>();
            FeedbackVisualTablero feedbackVisual = managerObj.AddComponent<FeedbackVisualTablero>();

            // 4. Entorno y Gabinete Greybox
            GameObject entorno = new GameObject("Entorno_TableroGreybox");
            entorno.transform.SetParent(raiz.transform, false);

            CrearPrimitivaVisual(
                "Piso_Taller",
                PrimitiveType.Plane,
                entorno.transform,
                new Vector3(0f, 0f, -0.5f),
                new Vector3(1.2f, 1f, 1.2f),
                matPiso,
                true);

            ConstruirGabinete(entorno.transform, matGabinete);

            // 5. Regla 1 - Seccionador Principal
            Transform pivotePalanca = ConstruirSeccionadorPrincipal(
                entorno.transform,
                controlador,
                interactionManager,
                matAislante,
                matPalanca);

            // 6. Regla 2 - Bloqueo y Señalización (Candado + Tarjeta)
            GameObject visualCandado = ConstruirBloqueoCandado(
                entorno.transform,
                controlador,
                interactionManager,
                matSoporte,
                matCandado,
                matTarjeta);

            // 7. Regla 3 - Puntos de Medición Trifásicos (L1, L2, L3)
            Renderer indicadorL1 = ConstruirPuntoMedicionFase(
                "Regla3_PuntoMedicion_L1",
                TipoElementoTablero.PuntoMedicionL1,
                new Vector3(0.05f, 1.90f, 0.16f),
                entorno.transform,
                controlador,
                interactionManager,
                matAislante,
                matIndicadorFase);

            Renderer indicadorL2 = ConstruirPuntoMedicionFase(
                "Regla3_PuntoMedicion_L2",
                TipoElementoTablero.PuntoMedicionL2,
                new Vector3(0.28f, 1.90f, 0.16f),
                entorno.transform,
                controlador,
                interactionManager,
                matAislante,
                matIndicadorFase);

            Renderer indicadorL3 = ConstruirPuntoMedicionFase(
                "Regla3_PuntoMedicion_L3",
                TipoElementoTablero.PuntoMedicionL3,
                new Vector3(0.51f, 1.90f, 0.16f),
                entorno.transform,
                controlador,
                interactionManager,
                matAislante,
                matIndicadorFase);

            // 8. Barras Colectoras Trifásicas (zona peligrosa hasta Regla 4 inclusive)
            Renderer[] renderersBarras = ConstruirBarrasColectoras(
                entorno.transform,
                controlador,
                interactionManager,
                matBarrasCobre);

            // 9. Regla 4 - Pinzas de Puesta a Tierra y Cortocircuito
            GameObject visualPinzas = ConstruirPuestaATierra(
                entorno.transform,
                controlador,
                interactionManager,
                matSoporte,
                matPuestaTierra);

            // 10. Regla 5 - Vallado y Cartel de Delimitación de Zona Segura
            GameObject visualVallado = ConstruirValladoSeguridad(
                entorno.transform,
                controlador,
                interactionManager,
                matSoporte,
                matVallado,
                matCartelSeguro);

            // 11. Cámara principal posicionada frente al tablero + DesktopMouseInteractor
            Camera camaraPrincipal = AsegurarCamaraPrincipal(raiz.transform);
            DesktopMouseInteractor mouseInteractor = camaraPrincipal.GetComponent<DesktopMouseInteractor>();
            if (mouseInteractor == null)
            {
                mouseInteractor = camaraPrincipal.gameObject.AddComponent<DesktopMouseInteractor>();
            }

            // 12. Conectar todas las referencias serializadas en el Inspector mediante SerializedObject
            ConectarReferenciasControlador(controlador, feedbackVisual);
            ConectarReferenciasFeedbackVisual(
                feedbackVisual,
                controlador,
                pivotePalanca,
                visualCandado,
                visualPinzas,
                visualVallado,
                indicadorL1,
                indicadorL2,
                indicadorL3,
                renderersBarras);
            ConectarReferenciasDesktopInteractor(mouseInteractor, camaraPrincipal, controlador);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = raiz;

            Debug.Log(
                "[GeneradorEscenaTableroEditor] Escena Greybox construida con éxito. " +
                "En Play Mode (escritorio): clic izquierdo para interactuar, tecla 'R' para reiniciar. " +
                "En VR (Meta Quest): todos los elementos incluyen XRSimpleInteractable conectado a XRInteractionManager.");
        }

        private static XRInteractionManager AsegurarXRInteractionManager(Transform padre)
        {
            XRInteractionManager? existente = Object.FindFirstObjectByType<XRInteractionManager>();
            if (existente != null)
            {
                return existente;
            }

            GameObject obj = new GameObject("XR Interaction Manager");
            obj.transform.SetParent(padre, false);
            return obj.AddComponent<XRInteractionManager>();
        }

        private static void AsegurarIluminacion(Transform padre)
        {
            Light? luzExistente = Object.FindFirstObjectByType<Light>();
            if (luzExistente != null && luzExistente.type == LightType.Directional)
            {
                return;
            }

            GameObject luzObj = new GameObject("Directional Light");
            luzObj.transform.SetParent(padre, false);
            luzObj.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

            Light luz = luzObj.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1.25f;
            luz.color = new Color(1f, 0.97f, 0.92f, 1f);
            luz.shadows = LightShadows.Soft;
        }

        private static Camera AsegurarCamaraPrincipal(Transform padre)
        {
            Camera? camara = Camera.main;
            if (camara == null)
            {
                camara = Object.FindFirstObjectByType<Camera>();
            }

            if (camara == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                camObj.transform.SetParent(padre, false);
                camara = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            camara.transform.position = new Vector3(0f, 1.52f, -2.25f);
            camara.transform.LookAt(new Vector3(0f, 1.40f, 0.15f));
            camara.nearClipPlane = 0.05f;
            camara.farClipPlane = 100f;

            return camara;
        }

        private static void ConstruirGabinete(Transform padre, Material matGabinete)
        {
            GameObject gabinete = new GameObject("Gabinete_Electrico");
            gabinete.transform.SetParent(padre, false);

            // Pedestal inferior
            CrearPrimitivaVisual("Pedestal", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 0.20f, 0.08f), new Vector3(1.56f, 0.40f, 0.44f), matGabinete, true);
            // Panel trasero
            CrearPrimitivaVisual("Fondo_Gabinete", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 1.35f, 0.26f), new Vector3(1.60f, 1.90f, 0.08f), matGabinete, true);
            // Laterales
            CrearPrimitivaVisual("Lateral_Izquierdo", PrimitiveType.Cube, gabinete.transform, new Vector3(-0.78f, 1.35f, 0.06f), new Vector3(0.06f, 1.90f, 0.48f), matGabinete, true);
            CrearPrimitivaVisual("Lateral_Derecho", PrimitiveType.Cube, gabinete.transform, new Vector3(0.78f, 1.35f, 0.06f), new Vector3(0.06f, 1.90f, 0.48f), matGabinete, true);
            // Techo y base del compartimiento
            CrearPrimitivaVisual("Techo_Gabinete", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 2.28f, 0.06f), new Vector3(1.62f, 0.06f, 0.48f), matGabinete, true);
            CrearPrimitivaVisual("Base_Compartimiento", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 0.42f, 0.06f), new Vector3(1.62f, 0.06f, 0.48f), matGabinete, true);
        }

        private static Transform ConstruirSeccionadorPrincipal(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matBase,
            Material matPalanca)
        {
            GameObject seccionador = new GameObject("Regla1_SeccionadorPrincipal");
            seccionador.transform.SetParent(padre, false);
            seccionador.transform.position = new Vector3(-0.46f, 1.84f, 0.18f);

            BoxCollider collider = seccionador.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.08f);
            collider.size = new Vector3(0.26f, 0.34f, 0.24f);

            CrearPrimitivaVisual("Base_Seccionador", PrimitiveType.Cube, seccionador.transform, Vector3.zero, new Vector3(0.22f, 0.28f, 0.08f), matBase, false);

            GameObject pivote = new GameObject("Pivote_PalancaSeccionador");
            pivote.transform.SetParent(seccionador.transform, false);
            pivote.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            pivote.transform.localEulerAngles = new Vector3(-35f, 0f, 0f);

            GameObject brazo = CrearPrimitivaVisual("Brazo_Palanca", PrimitiveType.Cube, pivote.transform, new Vector3(0f, 0f, -0.08f), new Vector3(0.05f, 0.05f, 0.16f), matPalanca, false);
            CrearPrimitivaVisual("Empuñadura_Palanca", PrimitiveType.Cube, pivote.transform, new Vector3(0f, 0f, -0.16f), new Vector3(0.16f, 0.05f, 0.04f), matPalanca, false);

            ConfigurarInteractuable(
                seccionador,
                TipoElementoTablero.SeccionadorPrincipal,
                controlador,
                interactionManager,
                brazo.GetComponent<Renderer>());

            return pivote.transform;
        }

        private static GameObject ConstruirBloqueoCandado(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matSoporte,
            Material matCandado,
            Material matTarjeta)
        {
            GameObject zonaBloqueo = new GameObject("Regla2_BloqueoCandado");
            zonaBloqueo.transform.SetParent(padre, false);
            zonaBloqueo.transform.position = new Vector3(-0.46f, 1.42f, 0.18f);

            BoxCollider collider = zonaBloqueo.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.05f);
            collider.size = new Vector3(0.24f, 0.24f, 0.18f);

            // Soporte siempre visible para que el operador pueda interactuar en cualquier momento.
            GameObject soporte = CrearPrimitivaVisual("Soporte_Portacandado", PrimitiveType.Cube, zonaBloqueo.transform, Vector3.zero, new Vector3(0.18f, 0.12f, 0.06f), matSoporte, false);

            // Visual activable al completar Regla 2
            GameObject visualCandado = new GameObject("Visual_CandadoYTarjeta");
            visualCandado.transform.SetParent(zonaBloqueo.transform, false);
            visualCandado.transform.localPosition = new Vector3(0f, -0.03f, -0.06f);

            CrearPrimitivaVisual("Arco_Candado", PrimitiveType.Cylinder, visualCandado.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.05f, 0.03f, 0.02f), matSoporte, false);
            CrearPrimitivaVisual("Cuerpo_Candado", PrimitiveType.Cube, visualCandado.transform, new Vector3(0f, -0.01f, 0f), new Vector3(0.08f, 0.09f, 0.04f), matCandado, false);
            CrearPrimitivaVisual("Tarjeta_PeligroNoOperar", PrimitiveType.Cube, visualCandado.transform, new Vector3(0.09f, -0.06f, 0f), new Vector3(0.09f, 0.14f, 0.01f), matTarjeta, false);
            visualCandado.SetActive(false);

            ConfigurarInteractuable(
                zonaBloqueo,
                TipoElementoTablero.BloqueoCandado,
                controlador,
                interactionManager,
                soporte.GetComponent<Renderer>());

            return visualCandado;
        }

        private static Renderer ConstruirPuntoMedicionFase(
            string nombre,
            TipoElementoTablero tipoElemento,
            Vector3 posicion,
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matBase,
            Material matIndicador)
        {
            GameObject punto = new GameObject(nombre);
            punto.transform.SetParent(padre, false);
            punto.transform.position = posicion;

            BoxCollider collider = punto.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.04f);
            collider.size = new Vector3(0.16f, 0.20f, 0.16f);

            CrearPrimitivaVisual("Base_Borne", PrimitiveType.Cube, punto.transform, Vector3.zero, new Vector3(0.12f, 0.14f, 0.06f), matBase, false);
            GameObject indicadorObj = CrearPrimitivaVisual("Indicador_LED", PrimitiveType.Sphere, punto.transform, new Vector3(0f, 0f, -0.05f), new Vector3(0.08f, 0.08f, 0.08f), matIndicador, false);
            Renderer indicadorRenderer = indicadorObj.GetComponent<Renderer>();

            ConfigurarInteractuable(
                punto,
                tipoElemento,
                controlador,
                interactionManager,
                indicadorRenderer);

            return indicadorRenderer;
        }

        private static Renderer[] ConstruirBarrasColectoras(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matCobre)
        {
            GameObject barrasRoot = new GameObject("BarrasColectoras_Trifasicas");
            barrasRoot.transform.SetParent(padre, false);
            barrasRoot.transform.position = new Vector3(0.28f, 1.36f, 0.17f);

            BoxCollider collider = barrasRoot.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = new Vector3(0.62f, 0.66f, 0.12f);

            GameObject barraL1 = CrearPrimitivaVisual("Barra_L1", PrimitiveType.Cube, barrasRoot.transform, new Vector3(-0.23f, 0f, 0f), new Vector3(0.07f, 0.62f, 0.04f), matCobre, false);
            GameObject barraL2 = CrearPrimitivaVisual("Barra_L2", PrimitiveType.Cube, barrasRoot.transform, new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.62f, 0.04f), matCobre, false);
            GameObject barraL3 = CrearPrimitivaVisual("Barra_L3", PrimitiveType.Cube, barrasRoot.transform, new Vector3(0.23f, 0f, 0f), new Vector3(0.07f, 0.62f, 0.04f), matCobre, false);

            Renderer rL1 = barraL1.GetComponent<Renderer>();
            Renderer rL2 = barraL2.GetComponent<Renderer>();
            Renderer rL3 = barraL3.GetComponent<Renderer>();

            ConfigurarInteractuable(
                barrasRoot,
                TipoElementoTablero.BarrasColectoras,
                controlador,
                interactionManager,
                rL2);

            return new Renderer[] { rL1, rL2, rL3 };
        }

        private static GameObject ConstruirPuestaATierra(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matSoporte,
            Material matVerdeTierra)
        {
            GameObject zonaTierra = new GameObject("Regla4_PinzasPuestaATierra");
            zonaTierra.transform.SetParent(padre, false);
            zonaTierra.transform.position = new Vector3(0.28f, 0.78f, 0.16f);

            BoxCollider collider = zonaTierra.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.04f);
            collider.size = new Vector3(0.62f, 0.22f, 0.18f);

            // Bornera de tierra siempre visible para poder interactuar.
            GameObject bornera = CrearPrimitivaVisual("Bornera_PuestaATierra", PrimitiveType.Cube, zonaTierra.transform, Vector3.zero, new Vector3(0.56f, 0.08f, 0.06f), matSoporte, false);

            // Visual activable al completar Regla 4
            GameObject visualPinzas = new GameObject("Visual_PinzasPuestaATierra");
            visualPinzas.transform.SetParent(zonaTierra.transform, false);
            visualPinzas.transform.localPosition = new Vector3(0f, 0.22f, -0.05f);

            // 3 pinzas conectadas en cortocircuito sobre L1, L2 y L3 + puente horizontal y bajada a tierra
            CrearPrimitivaVisual("Pinza_L1", PrimitiveType.Cube, visualPinzas.transform, new Vector3(-0.23f, 0.12f, 0f), new Vector3(0.11f, 0.09f, 0.08f), matVerdeTierra, false);
            CrearPrimitivaVisual("Pinza_L2", PrimitiveType.Cube, visualPinzas.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.11f, 0.09f, 0.08f), matVerdeTierra, false);
            CrearPrimitivaVisual("Pinza_L3", PrimitiveType.Cube, visualPinzas.transform, new Vector3(0.23f, 0.12f, 0f), new Vector3(0.11f, 0.09f, 0.08f), matVerdeTierra, false);
            CrearPrimitivaVisual("Cable_Cortocircuito", PrimitiveType.Cube, visualPinzas.transform, new Vector3(0f, 0.04f, -0.02f), new Vector3(0.52f, 0.03f, 0.03f), matVerdeTierra, false);
            CrearPrimitivaVisual("Cable_BajadaTierra", PrimitiveType.Cylinder, visualPinzas.transform, new Vector3(0f, -0.08f, -0.02f), new Vector3(0.03f, 0.14f, 0.03f), matVerdeTierra, false);
            visualPinzas.SetActive(false);

            ConfigurarInteractuable(
                zonaTierra,
                TipoElementoTablero.PinzasPuestaATierra,
                controlador,
                interactionManager,
                bornera.GetComponent<Renderer>());

            return visualPinzas;
        }

        private static GameObject ConstruirValladoSeguridad(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matSoporte,
            Material matVallado,
            Material matCartel)
        {
            GameObject zonaVallado = new GameObject("Regla5_ValladoSeguridad");
            zonaVallado.transform.SetParent(padre, false);
            zonaVallado.transform.position = new Vector3(-0.46f, 0.78f, 0.16f);

            BoxCollider collider = zonaVallado.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.04f);
            collider.size = new Vector3(0.26f, 0.22f, 0.18f);

            // Estación de activación del vallado siempre visible en el tablero
            GameObject estacion = CrearPrimitivaVisual("Estacion_ValladoZona", PrimitiveType.Cube, zonaVallado.transform, Vector3.zero, new Vector3(0.22f, 0.14f, 0.06f), matSoporte, false);

            // Perímetro 3D activable alrededor del tablero al completar Regla 5
            GameObject visualVallado = new GameObject("Visual_ValladoSeguridad");
            visualVallado.transform.SetParent(padre, false);
            visualVallado.transform.position = Vector3.zero;

            // 4 postes perimetrales
            CrearPrimitivaVisual("Poste_Izq_Frente", PrimitiveType.Cylinder, visualVallado.transform, new Vector3(-1.15f, 0.48f, -0.90f), new Vector3(0.06f, 0.48f, 0.06f), matVallado, false);
            CrearPrimitivaVisual("Poste_Der_Frente", PrimitiveType.Cylinder, visualVallado.transform, new Vector3(1.15f, 0.48f, -0.90f), new Vector3(0.06f, 0.48f, 0.06f), matVallado, false);
            CrearPrimitivaVisual("Poste_Izq_Fondo", PrimitiveType.Cylinder, visualVallado.transform, new Vector3(-1.15f, 0.48f, 0.35f), new Vector3(0.06f, 0.48f, 0.06f), matVallado, false);
            CrearPrimitivaVisual("Poste_Der_Fondo", PrimitiveType.Cylinder, visualVallado.transform, new Vector3(1.15f, 0.48f, 0.35f), new Vector3(0.06f, 0.48f, 0.06f), matVallado, false);

            // Cintas/barandas laterales y frontales bajas (sin bloquear el raycast al tablero)
            CrearPrimitivaVisual("Baranda_Izquierda", PrimitiveType.Cube, visualVallado.transform, new Vector3(-1.15f, 0.78f, -0.275f), new Vector3(0.03f, 0.06f, 1.25f), matVallado, false);
            CrearPrimitivaVisual("Baranda_Derecha", PrimitiveType.Cube, visualVallado.transform, new Vector3(1.15f, 0.78f, -0.275f), new Vector3(0.03f, 0.06f, 1.25f), matVallado, false);
            CrearPrimitivaVisual("Baranda_Frente_Izq", PrimitiveType.Cube, visualVallado.transform, new Vector3(-0.80f, 0.78f, -0.90f), new Vector3(0.70f, 0.06f, 0.03f), matVallado, false);
            CrearPrimitivaVisual("Baranda_Frente_Der", PrimitiveType.Cube, visualVallado.transform, new Vector3(0.80f, 0.78f, -0.90f), new Vector3(0.70f, 0.06f, 0.03f), matVallado, false);

            // Cartel de "Zona Segura de Trabajo"
            CrearPrimitivaVisual("Cartel_ZonaSegura", PrimitiveType.Cube, visualVallado.transform, new Vector3(1.15f, 1.05f, -0.90f), new Vector3(0.38f, 0.24f, 0.02f), matCartel, false);

            visualVallado.SetActive(false);

            ConfigurarInteractuable(
                zonaVallado,
                TipoElementoTablero.ValladoSeguridad,
                controlador,
                interactionManager,
                estacion.GetComponent<Renderer>());

            return visualVallado;
        }

        private static void ConfigurarInteractuable(
            GameObject objeto,
            TipoElementoTablero tipoElemento,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Renderer? rendererObjetivo)
        {
            XRSimpleInteractable xrInteractable = objeto.GetComponent<XRSimpleInteractable>();
            if (xrInteractable == null)
            {
                xrInteractable = objeto.AddComponent<XRSimpleInteractable>();
            }

            xrInteractable.interactionManager = interactionManager;

            ElementoTableroInteractuable componente = objeto.GetComponent<ElementoTableroInteractuable>();
            if (componente == null)
            {
                componente = objeto.AddComponent<ElementoTableroInteractuable>();
            }

            SerializedObject serialized = new SerializedObject(componente);
            serialized.FindProperty("_tipoElemento").enumValueIndex = (int)tipoElemento;
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_rendererObjetivo").objectReferenceValue = rendererObjetivo;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConectarReferenciasControlador(
            SimuladorTableroController controlador,
            FeedbackVisualTablero feedbackVisual)
        {
            SerializedObject serialized = new SerializedObject(controlador);
            serialized.FindProperty("_feedbackVisual").objectReferenceValue = feedbackVisual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConectarReferenciasFeedbackVisual(
            FeedbackVisualTablero feedbackVisual,
            SimuladorTableroController controlador,
            Transform pivotePalanca,
            GameObject visualCandado,
            GameObject visualPinzas,
            GameObject visualVallado,
            Renderer indicadorL1,
            Renderer indicadorL2,
            Renderer indicadorL3,
            Renderer[] renderersBarras)
        {
            SerializedObject serialized = new SerializedObject(feedbackVisual);
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_pivotePalancaSeccionador").objectReferenceValue = pivotePalanca;
            serialized.FindProperty("_visualCandadoYTarjeta").objectReferenceValue = visualCandado;
            serialized.FindProperty("_visualPinzasPuestaATierra").objectReferenceValue = visualPinzas;
            serialized.FindProperty("_visualValladoSeguridad").objectReferenceValue = visualVallado;
            serialized.FindProperty("_indicadorFaseL1").objectReferenceValue = indicadorL1;
            serialized.FindProperty("_indicadorFaseL2").objectReferenceValue = indicadorL2;
            serialized.FindProperty("_indicadorFaseL3").objectReferenceValue = indicadorL3;

            SerializedProperty barrasProp = serialized.FindProperty("_renderersBarrasColectoras");
            barrasProp.arraySize = renderersBarras.Length;
            for (int i = 0; i < renderersBarras.Length; i++)
            {
                barrasProp.GetArrayElementAtIndex(i).objectReferenceValue = renderersBarras[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConectarReferenciasDesktopInteractor(
            DesktopMouseInteractor interactor,
            Camera camara,
            SimuladorTableroController controlador)
        {
            SerializedObject serialized = new SerializedObject(interactor);
            serialized.FindProperty("_camara").objectReferenceValue = camara;
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CrearPrimitivaVisual(
            string nombre,
            PrimitiveType tipo,
            Transform padre,
            Vector3 posicionLocal,
            Vector3 escalaLocal,
            Material material,
            bool conservarCollider)
        {
            GameObject obj = GameObject.CreatePrimitive(tipo);
            obj.name = nombre;
            obj.transform.SetParent(padre, false);
            obj.transform.localPosition = posicionLocal;
            obj.transform.localScale = escalaLocal;

            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            if (!conservarCollider)
            {
                Collider collider = obj.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
            }

            return obj;
        }

        private static void AsegurarCarpetaMateriales()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            {
                AssetDatabase.CreateFolder("Assets", "_Project");
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
            }

            if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Materials", "TableroGreybox");
            }
        }

        private static Material ObtenerOCrearMaterialUrp(string nombreArchivo, Color colorBase, float metallic, float smoothness)
        {
            string rutaAsset = CarpetaMateriales + "/" + nombreArchivo + ".mat";
            Material? existente = AssetDatabase.LoadAssetAtPath<Material>(rutaAsset);
            if (existente != null)
            {
                return existente;
            }

            Shader? shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                throw new global::System.InvalidOperationException(
                    "No se encontró el shader 'Universal Render Pipeline/Lit' ni el fallback 'Standard'.");
            }

            Material material = new Material(shader);
            material.name = nombreArchivo;
            material.enableInstancing = true;

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", colorBase);
            }
            else if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", colorBase);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }

            // Habilitar keyword _EMISSION para soportar resaltado por MaterialPropertyBlock en URP sin clonar materiales.
            material.EnableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", Color.black);
            }

            AssetDatabase.CreateAsset(material, rutaAsset);
            return material;
        }
    }
}
