using TMPro;
using UnityEngine;

/// <summary>
/// ARGameManagerT es el controlador principal del juego en realidad aumentada (AR).
/// Se encarga de gestionar la lógica de disparo de proyectiles, el conteo de impactos
/// sobre los objetivos (zombies), y la actualización de la interfaz de usuario (UI)
/// que muestra el daño acumulado. También coordina la cámara principal de AR para
/// calcular trayectorias de disparo basadas en la dirección de visión del usuario.
/// Esta clase actúa como un "puente" entre la detección de colisiones y la UI.
/// </summary>
public class ARGameManagerT : MonoBehaviour
{
    /// <summary>
    /// Prefab (plantilla) del objeto que será lanzado como proyectil.
    /// Este GameObject debe contener un componente Rigidbody para que pueda recibir
    /// fuerzas físicas y moverse por el espacio 3D de Unity.
    /// Se asigna desde el Inspector de Unity.
    /// </summary>
    public GameObject throwablePrefab;

    /// <summary>
    /// Referencia al componente TextMeshProUGUI que muestra el contador de daño en pantalla.
    /// TextMeshPro es una herramienta avanzada de Unity para renderizar texto con mayor
    /// calidad y control que el texto estándar de Unity UI.
    /// </summary>
    public TextMeshProUGUI counterText;

    /// <summary>
    /// Fuerza de impulsión inicial aplicada al proyectil cuando es lanzado.
    /// Se mide en unidades de velocidad (metros por segundo en la física de Unity).
    /// Un valor más alto hará que el proyectil viaje más rápido y lejos.
    /// </summary>
    public float bulletForce = 10f;

    /// <summary>
    /// Referencia privada a la cámara principal de la escena (la cámara del dispositivo AR).
    /// Se obtiene automáticamente en el método Start() usando Camera.main.
    /// Esta cámara define desde dónde y hacia dónde se lanzan los proyectiles.
    /// </summary>
    private Camera arCamera;

    /// <summary>
    /// Contador acumulativo de daño infligido a los objetivos.
    /// Es un entero que se incrementa cada vez que un proyectil impacta un zombie.
    /// Se mantiene privado para encapsular la lógica de daño dentro de esta clase.
    /// </summary>
    private int counter = 0;

    /// <summary>
    /// Referencia al objeto proyectil que fue instanciado más recientemente.
    /// Permite rastrear el proyectil activo para poder destruirlo antes de crear uno nuevo,
    /// evitando que múltiples proyectiles se acumulen en la escena y consuman memoria innecesaria.
    /// </summary>
    private GameObject currentThrowable;

    /// <summary>
    /// Método Start se ejecuta automáticamente una sola vez cuando el MonoBehaviour
    /// se habilita por primera vez, antes de cualquier método Update.
    /// Se utiliza para inicializar referencias y configurar el estado inicial del juego.
    /// </summary>
    private void Start()
    {
        // Obtiene la cámara principal de la escena (etiquetada como "MainCamera").
        // Camera.main utiliza FindGameObjectWithTag internamente, por lo que es mejor
        // cachear el resultado en una variable para evitar búsquedas repetitivas.
        arCamera = Camera.main;

        // Verifica si la referencia de la UI (counterText) ha sido asignada desde el Inspector.
        // Esta comprobación previene errores de referencia nula (NullReferenceException)
        // en caso de que el diseñador de niveles olvide asignar el elemento de texto.
        if(counterText != null)
            // Inicializa el texto del contador con un valor de 0 formateado para el usuario.
            // La interpolación de strings ($"") permite insertar variables directamente en el texto.
            counterText.text = "Daño al zombie: 0";
    }

    /// <summary>
    /// Incrementa el contador de daño sumando un valor específico cuando ocurre un impacto.
    /// Este método es llamado típicamente desde la clase Target cuando detecta una colisión
    /// con un proyectil. El valor del daño puede variar según el tipo de objetivo.
    /// </summary>
    /// <param name="hitValue">Cantidad de daño a sumar al contador total. Típicamente 10.</param>
    public void CountColissions(int hitValue)
    {
        // Suma el valor del impacto recibido al contador acumulativo.
        // El operador '+=' es una forma abreviada de escribir: counter = counter + hitValue;
        counter = counter + hitValue;

        // Llama al método que actualiza visualmente el texto en la interfaz de usuario.
        // Es importante hacer esto después de actualizar el contador para mostrar el valor correcto.
        UpdateCounterText();
    }

    /// <summary>
    /// Actualiza el componente de texto en la interfaz de usuario para reflejar
    /// el valor actual del contador de daño. Utiliza el formato "Daño al zombie: X"
    /// donde X es el valor numérico actual del contador.
    /// </summary>
    public void UpdateCounterText()
    {
        // Verifica nuevamente que la referencia de texto no sea nula antes de modificarla.
        // Es una buena práctica validar las referencias incluso en métodos públicos.
        if (counterText != null)
            // Actualiza el texto mostrando el daño total.
            // counter.ToString() convierte el entero a string para poder concatenarlo.
            // La interpolación de strings facilita la lectura del formato del texto.
            counterText.text = $"Daño al zombie: {counter.ToString()}";
    }

    /// <summary>
    /// Reinicia el contador de daño a cero.
    /// Este método es útil cuando se reinicia la escena o se desea comenzar
    /// una nueva sesión de juego sin acumular el daño anterior.
    /// Nota: Este método no actualiza automáticamente la UI; se debe llamar
    /// a UpdateCounterText() después de usarlo si se desea reflejar el cambio visualmente.
    /// </summary>
    public void ResetCounter()
    {
        // Restablece el contador a su valor inicial (cero).
        // Esto elimina todo el daño acumulado anteriormente.
        counter = 0;
    }

    /// <summary>
    /// Genera (instancia) un nuevo proyectil en la escena y le aplica una fuerza
    /// para lanzarlo en la dirección en la que apunta la cámara AR.
    /// El proyectil se crea en el centro de la vista de la cámara y se dispara
    /// hacia adelante utilizando la física de Unity (Rigidbody).
    /// Si ya existe un proyectil activo, primero lo destruye para evitar duplicados.
    /// </summary>
    public void SpawnBullet()
    {
        // Comprueba si ya existe un proyectil activo en la escena.
        // Es importante no permitir múltiples proyectiles para evitar
        // confusiones en la detección de impactos y para mantener el rendimiento.
        if (currentThrowable != null)
        {
            // Si ya hay un proyectil, lo destruye antes de crear uno nuevo.
            // Esto asegura que solo haya un proyectil a la vez en el juego.
            DestroyBullet();
        }

        // Crea un rayo (Ray) que parte desde la cámara hacia el centro de la pantalla.
        // ViewportPointToRay convierte coordenadas de viewport (0 a 1) a un rayo del mundo 3D.
        // El punto (0.5f, 0.5f) representa el centro exacto de la pantalla.
        // El valor -0.5f en Z es inusual y podría estar ajustando la profundidad del origen del rayo.
        Ray ray = arCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, -0.5f));

        // La posición de origen del rayo será donde se instanciará el proyectil.
        // ray.origin es el punto en el mundo 3D desde donde parte el rayo (la posición de la cámara).
        Vector3 spawnPosition = ray.origin;

        // Crea una nueva instancia del prefab del proyectil en la posición calculada.
        // Quaternion.identity significa "sin rotación" (rotación neutra, mirando hacia adelante).
        // El proyectil se crea como un nuevo GameObject en la jerarquía de la escena.
        currentThrowable = Instantiate(throwablePrefab, spawnPosition, Quaternion.identity);

        // Obtiene el componente Rigidbody del proyectil recién creado.
        // El Rigidbody es el componente que permite que la física de Unity afecte al objeto
        // (gravedad, fuerzas, colisiones, etc.).
        Rigidbody rb = currentThrowable.GetComponent<Rigidbody>();

        // Aplica una velocidad lineal al proyectil en la dirección del rayo.
        // rb.linearVelocity establece la velocidad directamente en lugar de usar AddForce.
        // Esto hace que el proyectil viaje de manera consistente sin acumulación de fuerzas.
        // ray.direction es un vector unitario (magnitud 1) que apunta hacia donde mira la cámara.
        // Se multiplica por bulletForce para determinar la velocidad final del proyectil.
        rb.linearVelocity = ray.direction * bulletForce;
    }

    /// <summary>
    /// Destruye el proyectil actual (si existe) y limpia la referencia en memoria.
    /// Este método utiliza Destroy() de Unity, que elimina el GameObject de la escena
    /// y libera los recursos asociados. Después de destruirlo, establece la referencia
    /// a null para evitar intentar acceder a un objeto que ya no existe.
    /// </summary>
    public void DestroyBullet()
    {
        // Destruye el GameObject del proyectil actual de la escena.
        // Destroy() es un método estático de Unity que elimina el objeto y sus componentes.
        Destroy(currentThrowable);

        // Establece la referencia a null para indicar que ya no hay un proyectil activo.
        // Esto previene errores si se intenta acceder a currentThrowable después de destruirlo.
        currentThrowable = null;
    }
}
