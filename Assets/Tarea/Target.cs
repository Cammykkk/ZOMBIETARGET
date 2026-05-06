// Importa el espacio de nombres principal de Unity, que contiene las clases fundamentales
// para crear comportamientos de juego, manejar componentes y objetos en la escena.
using UnityEngine;

/// <summary>
/// La clase Target representa al objetivo principal en la escena de realidad aumentada (el zombie).
/// Su función es detectar cuando un proyectil (bala) impacta contra él utilizando el sistema
/// de física y colisiones de Unity (Colliders y Triggers). Al recibir un impacto, notifica
/// al ARGameManagerT para que incremente el contador de daño y destruye la bala para
/// evitar que permanezca en la escena consumiendo recursos. También gestiona su propia
/// inicialización buscando automáticamente el GameManager en la escena para mantener
/// la conexión entre el objetivo y la lógica de puntuación.
/// </summary>
public class Target : MonoBehaviour
{
    /// <summary>
    /// Referencia pública al componente ARGameManagerT que gestiona la lógica de daño y UI.
    /// Aunque se busca automáticamente en Start(), exponerlo como público permite
    /// asignarlo manualmente desde el Inspector de Unity si se desea mayor control.
    /// Esta referencia es esencial para comunicar el impacto al sistema de puntuación.
    /// </summary>
    public ARGameManagerT gameManagerT;

    /// <summary>
    /// Valor de daño que este objetivo causa al ser impactado por una bala.
    /// Por defecto es 10, pero puede modificarse desde el Inspector de Unity para
    /// crear objetivos con diferentes niveles de daño (por ejemplo, 5 para objetivos fáciles,
    /// 20 para objetivos difíciles). Este valor se envía al GameManager al recibir un impacto.
    /// </summary>
    public int hitValue = 10;

    /// <summary>
    /// Variable booleana privada que actúa como un "interruptor" para evitar que el objetivo
    /// registre múltiples impactos por la misma bala. Cuando una bala impacta, esta variable
    /// se establece en true y evita que el código se ejecute nuevamente hasta que se reinicie.
    /// Esto previene errores de conteo doble o triple en una sola colisión.
    /// </summary>
    private bool yaRecibioGolpe = false;

    /// <summary>
    /// Método Start se ejecuta automáticamente una sola vez cuando el componente se habilita,
    /// antes del primer frame de ejecución. Se utiliza para inicializar referencias y configuración
    /// básica del objetivo. Aquí se busca automáticamente el ARGameManagerT en la escena
    /// para establecer la comunicación entre el objetivo y el sistema de puntuación.
    /// </summary>
    void Start()
    {
        // Busca en toda la escena el primer objeto activo que contenga el componente ARGameManagerT.
        // Object.FindFirstObjectByType<T>() es un método de Unity que busca en la jerarquía
        // y devuelve la primera instancia del tipo especificado. Es útil para conectar
        // componentes sin asignarlos manualmente, aunque puede ser costoso en rendimiento
        // si se usa frecuentemente (por eso se hace solo una vez en Start).
        gameManagerT = Object.FindFirstObjectByType<ARGameManagerT>();
    }

    /// <summary>
    /// Método llamado automáticamente por el motor de física de Unity cuando otro Collider
    /// entra en el área de un Trigger Collider adjunto a este GameObject. Un Trigger es un
    /// tipo especial de Collider que no genera colisiones físicas (no empuja objetos),
    /// sino que simplemente detecta cuando otros objetos entran, salen o permanecen en su área.
    /// Este método es ideal para detectar impactos de proyectiles sin que estos reboten
    /// o alteren la física del objetivo.
    /// </summary>
    /// <param name="other">El componente Collider del objeto que ha entrado en el trigger.
    /// Contiene información sobre el objeto que colisionó, como su tag, nombre y transform.</param>
    private void OnTriggerEnter(Collider other)
    {
        // Comprueba si el objeto que colisionó tiene el tag "Bullet" asignado.
        // CompareTag es más eficiente que usar other.gameObject.tag == "Bullet" porque
        // evita asignaciones de memoria innecesarias y es menos propenso a errores de escritura.
        // El tag "Bullet" debe estar configurado previamente en el prefab del proyectil en el Inspector.
        if (other.CompareTag("Bullet"))
        {
            // Verifica que la referencia al GameManager no sea nula antes de usarla.
            // Esto previene errores de tipo NullReferenceException si por alguna razón
            // el GameManager no se encontró o fue destruido antes de la colisión.
            if (gameManagerT != null)
            {
                // Llama al método CountColissions del GameManager, pasando el valor de daño (hitValue).
                // Esto incrementa el contador global de daño y actualiza la UI automáticamente
                // dentro del método CountColissions del GameManager.
                gameManagerT.CountColissions(hitValue);

                // Muestra un mensaje en la consola de Unity para propósitos de depuración.
                // Debug.Log es útil para verificar que los impactos se están registrando correctamente
                // durante el desarrollo y las pruebas del juego.
                Debug.Log("Impacto detectado");
            }

            // Destruye el GameObject de la bala que impactó contra el objetivo.
            // Destroy() elimina el objeto de la escena y libera sus recursos.
            // Es importante destruir la bala inmediatamente después del impacto para evitar:
            // 1. Que la bala permanezca en la escena y consuma memoria innecesaria.
            // 2. Que el trigger detecte múltiples colisiones de la misma bala si esta atraviesa el objeto.
            // other.gameObject obtiene la referencia al GameObject completo que posee el Collider.
            Destroy(other.gameObject);
        }
    }
}
