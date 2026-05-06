// Importa el espacio de nombres principal de Unity, que contiene clases base como MonoBehaviour, GameObject, Vector3, etc.
using UnityEngine;
// Importa AR Foundation, el framework de Unity para realidad aumentada que permite detectar planos, raycasting AR, etc.
using UnityEngine.XR.ARFoundation;
// Importa el espacio de nombres de colecciones genéricas, necesario para usar List<T> (listas dinámicas).
using System.Collections.Generic;
// Importa el espacio de nombres de Unity Editor, utilizado para herramientas de edición (solo disponible en el editor, no en builds finales).
using UnityEditor;
// Importa subsistemas de AR, que definen tipos de elementos detectables como planos (TrackableType).
using UnityEngine.XR.ARSubsystems;
// Importa TextMeshPro, la herramienta avanzada de Unity para renderizar texto de alta calidad en la UI.
using TMPro;

/// <summary>
/// ARPlacementObjectT gestiona la colocación de objetos 3D (como zombies) en superficies planas detectadas por AR.
/// Utiliza ARRaycastManager para detectar planos (superficies como suelos o mesas) y muestra un indicador visual
/// que guía al usuario para colocar el modelo. También controla la interfaz de usuario (botones, textos)
/// que se activan/desactivan según el estado del juego (detección de planos, modelo colocado, reinicio).
/// Maneja eventos de cambio en los planos AR y coordina con ARGameManagerT para la lógica de disparo y daño.
/// </summary>
public class ARPlacementObjectT : MonoBehaviour
{

    [Header("AR Components")]
    /// <summary>
    /// Atributo de Unity que agrupa los siguientes campos en el Inspector bajo el título "AR Components" para organización.
    /// </summary>
    /// <summary>
    /// Componente de AR Foundation que permite lanzar rayos (raycasts) para detectar superficies planas (planos) en el mundo real.
    /// Se asigna desde el Inspector arrastrando el GameObject que contiene el ARRaycastManager de la escena.
    /// </summary>
    public ARRaycastManager raycastManager;
    /// <summary>
    /// Componente de AR Foundation que gestiona la detección y seguimiento de planos (superficies planas como suelos o mesas) en AR.
    /// Se asigna desde el Inspector arrastrando el GameObject con el componente ARPlaneManager.
    /// </summary>
    public ARPlaneManager planeManager;

    [Header("Indicator")]
    /// <summary>
    /// Prefab (plantilla) del indicador visual que se muestra sobre los planos detectados para guiar la colocación del modelo.
    /// Debe ser un GameObject con un renderizador visual (como un sprite o mesh) para que el usuario vea dónde se colocará el modelo.
    /// </summary>
    public GameObject indicatorPrefab;

    [Header("Prefab para colocar")]
    /// <summary>
    /// Prefab del modelo 3D que se colocará en el plano detectado (por ejemplo, un zombie).
    /// Este es el objeto principal que el usuario interactuará con para recibir daño de proyectiles.
    /// </summary>
    public GameObject prefab;

    [Header("GameManager")]
    /// <summary>
    /// Referencia al controlador ARGameManagerT que gestiona la lógica de disparo, daño y UI de contador.
    /// Se asigna desde el Inspector arrastrando el GameObject que contiene el componente ARGameManagerT.
    /// </summary>
    public ARGameManagerT gameManagerT;

    [Header("UI")]
    /// <summary>
    /// Botón de la UI que permite al usuario confirmar la colocación del modelo en la posición del indicador.
    /// Se activa solo cuando se detecta un plano válido en el centro de la pantalla.
    /// </summary>
    public GameObject btnPlaceObject;
    /// <summary>
    /// Botón de la UI para reiniciar la escena y volver a colocar el modelo. Se activa después de colocar el modelo.
    /// </summary>
    public GameObject btnRefresh;
    /// <summary>
    /// Botón de la UI para disparar proyectiles hacia el modelo colocado. Se activa después de colocar el modelo.
    /// </summary>
    public GameObject btnShot;
    /// <summary>
    /// Imagen de la UI que representa el objetivo (zombie) colocado. Se activa después de colocar el modelo.
    /// </summary>
    public GameObject targetImage;
    /// <summary>
    /// Texto de la UI que muestra el contador de daño. Se activa después de colocar el modelo.
    /// </summary>
    public GameObject textCounter;
    /// <summary>
    /// Texto de la UI que indica al usuario que mueva el dispositivo para detectar planos. Se activa durante la detección inicial.
    /// </summary>
    public GameObject detectionPlanesText;

    // Variables privadas (no visibles en el Inspector, encapsuladas para uso interno)
    /// <summary>
    /// Instancia del indicador visual creada dinámicamente desde indicatorPrefab. Se usa para mostrar la posición de colocación.
    /// </summary>
    private GameObject indicator;
    /// <summary>
    /// Instancia del modelo 3D colocado (zombie) creada dinámicamente desde prefab. Se rastrea para destruirlo al reiniciar.
    /// </summary>
    private GameObject model;
    /// <summary>
    /// Lista dinámica que almacena los resultados de raycasts AR (ARRaycastHit). Cada elemento contiene información sobre el plano detectado.
    /// List<ARRaycastHit> permite almacenar múltiples impactos, aunque normalmente se usa el primero (índice 0).
    /// </summary>
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();
    /// <summary>
    /// Bandera booleana que indica si se han detectado planos en la escena. Se establece a true cuando el evento planesChanged detecta planos nuevos.
    /// </summary>
    private bool detectedPlanes = false;
    /// <summary>
    /// Bandera booleana que indica si el modelo ya ha sido colocado. Se establece a true después de llamar a PlaceModel().
    /// Evita que se siga actualizando el indicador una vez colocado el modelo.
    /// </summary>
    private bool setedModel = false;

    /// <summary>
    /// Método Start se ejecuta una sola vez al habilitar el componente, antes de cualquier Update.
    /// Inicializa la UI, crea el indicador y se suscribe a eventos de cambio de planos AR.
    /// </summary>
    void Start()
    {
        // Desactiva el botón de reiniciar (btnRefresh) al iniciar, ya que primero se deben detectar planos y colocar el modelo.
        btnRefresh.SetActive(false);
        // Desactiva el botón de disparar (btnShot) al iniciar, se activará después de colocar el modelo.
        btnShot.SetActive(false);
        // Desactiva la imagen del objetivo (targetImage) al iniciar, se activará después de colocar el modelo.
        targetImage.SetActive(false);
        // Desactiva el texto del contador de daño (textCounter) al iniciar, se activará después de colocar el modelo.
        textCounter.SetActive(false);
        // Desactiva el botón de colocar objeto (btnPlaceObject) al iniciar, se activará cuando se detecte un plano válido.
        btnPlaceObject.SetActive(false);
        // Desactiva el texto de detección de planos (detectionPlanesText) al iniciar, se activará durante la búsqueda de planos.
        detectionPlanesText.SetActive(false);

        // Crea una instancia del indicador visual desde el prefab indicatorPrefab.
        // Instantiate clona el prefab y lo añade a la jerarquía de la escena como un nuevo GameObject.
        indicator = Instantiate(indicatorPrefab);
        // Desactiva el indicador inicialmente, se activará cuando el raycast detecte un plano válido.
        indicator.SetActive(false);

        // Se suscribe al evento planesChanged del ARPlaneManager. Este evento se dispara cada vez que se añaden, actualizan o eliminan planos AR.
        // La suscripción significa que el método OnPlanesChanged se ejecutará automáticamente cuando ocurra el evento.
        planeManager.planesChanged += OnPlanesChanged;
    }

    /// <summary>
    /// Método que se ejecuta automáticamente cuando el ARPlaneManager detecta cambios en los planos (añadidos, actualizados o eliminados).
    /// Recibe un objeto ARPlanesChangedEventArgs que contiene listas de planos añadidos, actualizados y eliminados.
    /// </summary>
    /// <param name="eventArgs">Argumentos del evento que contienen información sobre los cambios en los planos.</param>
    void OnPlanesChanged(ARPlanesChangedEventArgs eventArgs)
    {
        // Comprueba si se han añadido nuevos planos (eventArgs.added es una lista de planos nuevos detectados).
        // Count > 0 significa que hay al menos un plano nuevo en la lista.
        if(eventArgs.added.Count > 0)
            // Establece la bandera detectedPlanes a true, indicando que ya hay superficies planas disponibles para colocar el modelo.
            detectedPlanes = true;
    }

    /// <summary>
    /// Método Update se ejecuta una vez por frame (cada fotograma de la aplicación).
    /// Detecta planos en el centro de la pantalla, actualiza la posición del indicador y gestiona la UI de colocación.
    /// No hace nada si el modelo ya está colocado o no se han detectado planos.
    /// </summary>
    void Update()
    {
        // Si el modelo ya fue colocado (setedModel es true), sale del método inmediatamente para ahorrar recursos.
        // No es necesario seguir detectando planos o actualizando el indicador una vez colocado el modelo.
        if (setedModel) return;
        // Si no se han detectado planos aún (detectedPlanes es false), sale del método.
        // No se puede colocar el modelo sin planos, así que no se procesa el raycast.
        if(!detectedPlanes) return;

        // Calcula el centro exacto de la pantalla del dispositivo en coordenadas de píxeles.
        // Screen.width y Screen.height devuelven el ancho y alto de la pantalla en píxeles, divididos por 2 dan el centro.
        Vector2 screenCenter = new Vector2(Screen.width/2, Screen.height/2);
        
        // Lanza un raycast AR desde el centro de la pantalla hacia el mundo real, buscando planos de tipo PlaneWithinPolygon.
        // raycastManager.Raycast devuelve true si el rayo impacta un plano válido, y llena la lista hits con los impactos.
        // TrackableType.PlaneWithinPolygon filtra solo planos que sean polígonos cerrados (superficies planas completas).
        if(raycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon ))
        {
            // Obtiene la pose (posición y rotación) del primer impacto de rayo en la lista hits.
            // hits[0] es el impacto más cercano a la cámara, y pose contiene la información de transformación del plano.
            Pose hitPose = hits[0].pose;
            // Activa el indicador visual para que sea visible sobre el plano detectado.
            indicator.SetActive(true);
            // Mueve el indicador a la posición exacta del impacto en el plano (hitPose.position es un Vector3 3D).
            indicator.transform.position = hitPose.position;
            // Rota el indicador para alinearse con la rotación del plano, pero solo en el eje Y (vertical).
            // Quaternion.Euler crea una rotación a partir de ángulos de Euler (x, y, z). Aquí se usa solo el eje Y del plano.
            indicator.transform.rotation = Quaternion.Euler(0f, hitPose.rotation.eulerAngles.y, 0f);
            // Activa el botón de colocar objeto (btnPlaceObject) ya que hay un plano válido para colocar el modelo.
            btnPlaceObject.SetActive(true);
        }
        else
        {
            // Si el raycast no detectó ningún plano, desactiva el indicador para que no sea visible.
            indicator.SetActive(false);
            // Desactiva el botón de colocar objeto ya que no hay un plano válido en el centro de la pantalla.
            btnPlaceObject.SetActive(false);
        }
    }

    /// <summary>
    /// Coloca el modelo 3D (prefab) en la posición del indicador visual cuando el usuario pulsa el botón btnPlaceObject.
    /// Solo funciona si el indicador está activo (sobre un plano válido) y el modelo no ha sido colocado aún.
    /// Desactiva el indicador, los planos AR y actualiza la UI para mostrar los controles de juego.
    /// </summary>
    public void PlaceModel()
    {
        // Verifica si el indicador está activo (es decir, sobre un plano válido). Si no, sale del método.
        // indicator.activeSelf devuelve true si el GameObject está activo en la jerarquía.
        if (indicator.activeSelf == false) return; 
        
        // Obtiene la posición del indicador (donde se colocará el modelo) desde su componente transform.
        Vector3 spawnPos = indicator.transform.position;
        // Crea una rotación neutra (sin rotación) para el modelo, usando Quaternion.identity (equivalente a 0,0,0 grados).
        Quaternion spawnRot = Quaternion.Euler(0f, 0f, 0f);

        // Crea una instancia del prefab del modelo en la posición del indicador y con rotación neutra.
        // Instantiate clona el prefab y lo añade a la escena, devolviendo la referencia al nuevo GameObject.
        model = Instantiate(prefab, spawnPos, spawnRot); 

        // Desactiva el indicador visual ya que el modelo ya está colocado y no se necesita más.
        indicator.SetActive(false);
        // Llama al método DesactivarPlanos para ocultar los planos AR y desactivar el planeManager, ahorrando recursos.
        DesactivarPlanos(); 

        // Establece la bandera setedModel a true para indicar que el modelo ya fue colocado.
        // Esto evita que Update() siga procesando raycasts y actualizando el indicador.
        setedModel = true;

        // Gestiona la UI: desactiva el botón de colocar objeto ya que el modelo ya está colocado.
        if(btnPlaceObject != null) btnPlaceObject.SetActive(false);
        // Activa el botón de disparar (btnShot) para que el usuario pueda lanzar proyectiles al modelo.
        if(btnShot != null) btnShot.SetActive(true);
        // Activa el botón de reiniciar (btnRefresh) para permitir al usuario volver a colocar el modelo.
        if(btnRefresh != null) btnRefresh.SetActive(true);
        // Activa la imagen del objetivo (targetImage) para mostrar que el modelo está presente.
        if(targetImage != null) targetImage.SetActive(true);
        // Activa el texto del contador de daño (textCounter) para mostrar el daño infligido al modelo.
        if(textCounter != null) textCounter.SetActive(true);
    }

    /// <summary>
    /// Desactiva todos los planos AR detectados y el componente ARPlaneManager para ahorrar recursos del dispositivo.
    /// Se llama después de colocar el modelo, ya que no es necesario seguir detectando o renderizando planos.
    /// </summary>
    private void DesactivarPlanos()
    {
        // Itera sobre todos los planos detectados por el ARPlaneManager (planeManager.trackables es una lista de planos activos).
        // foreach recorre cada elemento de la colección, almacenándolo en la variable plano en cada iteración.
        foreach (var plano in planeManager.trackables)
        {
            // Desactiva el GameObject de cada plano, ocultando su representación visual (como la cuadrícula de puntos).
            plano.gameObject.SetActive(false);
        }
        // Desactiva el componente ARPlaneManager, deteniendo la detección y seguimiento de nuevos planos.
        // Esto reduce el uso de CPU y memoria del dispositivo.
        planeManager.enabled = false;
    }

    /// <summary>
    /// Método que se ejecuta cuando el GameObject se destruye (por ejemplo, al cargar una nueva escena).
    /// Cancela la suscripción al evento planesChanged para evitar fugas de memoria (memory leaks).
    /// </summary>
    private void OnDestroy()
    {
        // Verifica que el planeManager no sea nulo antes de intentar cancelar la suscripción.
        // Esto previene errores de referencia nula si el componente se destruye antes de tiempo.
        if (planeManager != null)
        {
            // Cancela la suscripción al evento planesChanged, desvinculando el método OnPlanesChanged.
            // El operador -= elimina el método de la lista de suscriptores del evento.
            planeManager.planesChanged -= OnPlanesChanged;
        }
    }

    /// <summary>
    /// Reinicia la escena para permitir al usuario colocar un nuevo modelo. Destruye el modelo actual,
    /// reinicia el contador de daño, reactiva los planos AR y restaura la UI al estado inicial.
    /// Se llama cuando el usuario pulsa el botón btnRefresh.
    /// </summary>
    public void ResetScene()
    {
        // 1. Destruye el modelo (zombie) colocado si existe.
        if (model != null)
        {
            // Destruye el GameObject del modelo de la escena, eliminando todos sus componentes y referencias.
            Destroy(model);
            // Establece la referencia a null para indicar que ya no hay modelo colocado.
            model = null; 
        }

        // 2. Limpia la bala actual y reinicia el contador de daño usando el ARGameManagerT.
        if(gameManagerT != null)
        {
            // Destruye la bala activa (si existe) para evitar que queden proyectiles en la escena.
            gameManagerT.DestroyBullet(); 
            // Reinicia el contador de daño a cero en el GameManager.
            gameManagerT.ResetCounter();
            // Actualiza el texto de la UI para mostrar el contador reiniciado (0).
            gameManagerT.UpdateCounterText();
        }
        
        // 3. Reactiva el sistema de detección de planos AR.
        // Activa el componente ARPlaneManager para que vuelva a detectar y seguir planos.
        planeManager.enabled = true;
        
        // Muestra de nuevo todos los planos visuales (cuadrículas de puntos) que estaban desactivados.
        foreach(var plano in planeManager.trackables)
        {
            // Activa el GameObject de cada plano para que sea visible nuevamente.
            plano.gameObject.SetActive(true);
        }

        // 4. Restaura las variables de estado a sus valores iniciales.
        // Establece setedModel a false para permitir que Update() vuelva a procesar raycasts y el indicador.
        setedModel = false;
        // Nota: No se restablece detectedPlanes a false, ya que si ya hay planos en la escena,
        // el indicador debe aparecer inmediatamente sin esperar a que se detecten nuevos planos.

        // 5. Gestión de UI: Vuelve al estado de "Búsqueda de planos".
        // Desactiva el indicador visual; se reactivará automáticamente cuando el raycast detecte un plano.
        if(indicator != null) indicator.SetActive(false);

        // Desactiva el botón de colocar objeto; se reactivará cuando se detecte un plano en el centro de la pantalla.
        if(btnPlaceObject != null) btnPlaceObject.SetActive(false);
        // Desactiva el botón de disparar (ya no hay modelo al que disparar).
        if(btnShot != null) btnShot.SetActive(false);
        // Desactiva el botón de reiniciar (no se puede reiniciar si no hay modelo colocado).
        if(btnRefresh != null) btnRefresh.SetActive(false);
        // Desactiva la imagen del objetivo (ya no hay modelo colocado).
        if(targetImage != null) targetImage.SetActive(false);
        // Desactiva el texto del contador de daño (ya no hay daño que mostrar).
        if(textCounter != null) textCounter.SetActive(false);

        // Muestra un mensaje en la consola de Unity para depuración, confirmando que el reinicio se completó.
        Debug.Log("Escena reiniciada: Listos para colocar un nuevo target.");
    }
}
