# Sistema de Salud Desacoplado en Unity — Observer Pattern y MVP

| Campo | Detalle |
| :--- | :--- |
| **Proyecto** | `Pro_Avd_Vid-2026-10-18_20-28-33` — Práctica de Patrón Observer y MVP |
| **Asignatura** | Programación Avanzada de Videojuegos (**RVV505**) |
| **Bloque Temático** | Bloque 1 — Patrones de Diseño III: **1.4.1 Observer Pattern** y **1.4.2 Model-View-Presenter (MVP)** |
| **Motor / Entorno** | Unity 6 (`6000.6.6f1`), URP, Unity Input System (`1.20.0`), TextMeshPro |
| **Escena Principal** | `Assets/Scenes/Patron Observer/PatronObserver.unity` |
| **Scripts** | `Assets/Scripts/PatronObserver/` |

### Descripción de la Escena

La escena **`PatronObserver.unity`** implementa un sistema interactivo de salud de jugador en 3D con retroalimentación audiovisual y de interfaz gráfica completamente desacoplada. El jugador (`Player`) inicia con **100 puntos de vida** y puede recibir daño (`-20 HP`) o curarse (`+15 HP`) tanto mediante teclado como mediante botones en pantalla. Cada cambio de estado notifica de manera reactiva a la barra de vida (`Slider` + `TextMeshPro`), al panel de `Game Over`, a los efectos de sonido (`Damage.mp3`, `Heal.mp3`, `Dead.mp3`), a una sacudida de cámara (*camera shake*) y a un registro en consola con detección de logro al resistir 3 impactos — todo ello sin que la clase de lógica del jugador conozca la existencia de ninguno de estos sistemas.

---

## ¿Qué vamos a aprender con este ejercicio?

En muchos proyectos iniciales de videojuegos es común concentrar toda la lógica en un solo script (por ejemplo, que `PlayerHealth` modifique directamente un `Slider`, reproduzca un `AudioSource`, sacuda la `Camera` y active un `GameOverPanel`). Ese enfoque genera **alto acoplamiento**: si mañana eliminas la UI, cambias el sistema de audio o reutilizas la lógica en otro contexto, el código se rompe.

Con esta práctica aprenderemos a resolver ese problema aplicando dos pilares de la arquitectura de software en Unity:

1. **Desacoplamiento mediante eventos en C# (`System.Action`):**
   El emisor de datos (**Publisher**) expone eventos públicos (`OnHealthChanged`, `OnDamaged`, `OnHealed`, `OnPlayerDied`) e invoca notificaciones con el operador condicional nulo (`?.Invoke(...)`). Los sistemas de UI, audio, cámara y logros actúan como **Observers** que reaccionan a dichos eventos sin que el modelo tenga referencias directas hacia ellos.
2. **Prevención de fugas de memoria con el ciclo de vida (`OnEnable` / `OnDisable`):**
   Cada suscriptor se conecta a los eventos en `OnEnable()` usando `+=` y se desconecta obligatoriamente en `OnDisable()` usando `-=`. Esta disciplina garantiza que, si un objeto se desactiva o se destruye al cambiar de escena, no queden delegados apuntando a instancias inválidas ni se acumulen referencias en memoria (*memory leaks*).
3. **Arquitectura Model-View-Presenter (MVP) con Vista Pasiva:**
   Separamos responsabilidades en tres capas claras:
   - El **Model** (`PlayerHealth`) gestiona exclusivamente las reglas y el estado de la salud.
   - La **View** (`HealthView`) es *pasiva*: solo sabe pintar datos en los controles de UI y emitir eventos cuando el usuario hace clic en un botón, sin contener reglas de negocio.
   - El **Presenter** (`HealthPresenter`) actúa como mediador entre ambos: traduce eventos del `Model` en llamadas de renderizado hacia la `View`, y traduce clics de la `View` en comandos hacia el `Model`.
4. **Escalabilidad y facilidad de prueba:**
   Gracias a esta separación, es posible activar, desactivar, reemplazar o añadir nuevos observadores (como partículas, analíticas o sincronización en red) sin modificar una sola línea del código de `PlayerHealth`.

---

## Arquitectura del Sistema

Los scripts ubicados en `Assets/Scripts/PatronObserver/` se organizan en cuatro roles bien definidos:

| Script | Rol Arquitectónico | Responsabilidad Principal | Dependencias |
| :--- | :--- | :--- | :--- |
| `PlayerHealth.cs` | **Model / Publisher** | Mantiene `maxHealth` (`100`) y `currentHealth`. Aplica reglas de negocio en `TakeDamage(int)` y `Heal(int)`, lee entradas de prueba (`D` y `H`) con el nuevo `Input System` y dispara los eventos `OnHealthChanged`, `OnDamaged`, `OnHealed` y `OnPlayerDied`. | **Ninguna** sobre UI, Presenter ni Observers. |
| `HealthView.cs` | **View Pasiva (MVP)** | Controla los componentes visuales (`healthSlider`, `healthText`, `gameOverPanel`, `damageButton`, `healButton`). Expone `OnDamageButtonClicked` y `OnHealButtonClicked`, y ofrece los métodos `RenderHealth(int, int)` y `ShowGameOver(bool)`. | Solo conoce sus componentes de UI (`UnityEngine.UI`, `TMPro`). No conoce ni al `Model` ni al `Presenter`. |
| `HealthPresenter.cs` | **Presenter (MVP)** | Conecta `PlayerHealth` con `HealthView`. Escucha `OnHealthChanged` y `OnPlayerDied` para actualizar la vista, y escucha `OnDamageButtonClicked` / `OnHealButtonClicked` para ejecutar `TakeDamage(20)` y `Heal(15)` en el modelo. | Conoce a `PlayerHealth` (`model`) y `HealthView` (`view`). |
| `AudioFeedbackObserver.cs` | **Observer Independiente** | Se suscribe a `OnDamaged`, `OnHealed` y `OnPlayerDied` para reproducir `damageClip`, `healClip` y `deathClip` mediante `AudioSource.PlayOneShot`. | Conoce a `PlayerHealth` y a un `AudioSource`. |
| `CameraAndLogObserver.cs` | **Observer Independiente** | Se suscribe a `OnDamaged` y `OnPlayerDied` para registrar logs en consola, llevar conteo de golpes (`hitsTaken`), desbloquear un logro al tercer impacto y ejecutar una corrutina de *camera shake* sobre `cameraTransform`. | Conoce a `PlayerHealth` y al `Transform` de la cámara. |

### Diagrama de Flujo de Notificaciones y Dependencias

Las **líneas continuas (`-->`)** representan referencias directas en código/Inspector; las **líneas punteadas (`-.->`)** representan notificaciones emitidas mediante eventos (`System.Action`). Observa que **`PlayerHealth` no tiene ninguna referencia saliente hacia ningún suscriptor**:

```mermaid
flowchart LR
    subgraph Input["Entrada de Usuario"]
        Keys["Teclado: D / H"]
        Buttons["Botones UI: BtnTakeDamage / BtnHeal"]
    end

    subgraph Core["Model / Publisher"]
        Model["PlayerHealth.cs\n(Estado y Reglas de Salud)"]
    end

    subgraph MVP["Capa de Presentacion (MVP)"]
        Presenter["HealthPresenter.cs\n(Mediador)"]
        View["HealthView.cs\n(Vista Pasiva: Slider, TMP, GameOver)"]
    end

    subgraph Observers["Observers Independientes"]
        Audio["AudioFeedbackObserver.cs\n(Damage / Heal / Dead SFX)"]
        CamLog["CameraAndLogObserver.cs\n(Camera Shake, Logs y Logro)"]
    end

    Keys -->|"Keyboard.current"| Model
    Buttons -->|"onClick"| View

    View -.->|"OnDamageButtonClicked / OnHealButtonClicked"| Presenter
    Presenter -->|"TakeDamage(20) / Heal(15)"| Model

    Model -.->|"OnHealthChanged / OnPlayerDied"| Presenter
    Presenter -->|"RenderHealth() / ShowGameOver()"| View

    Model -.->|"OnDamaged / OnHealed / OnPlayerDied"| Audio
    Model -.->|"OnDamaged / OnPlayerDied"| CamLog
```

> **Inversión de dependencias:** Tanto `HealthPresenter` como `AudioFeedbackObserver` y `CameraAndLogObserver` dependen de `PlayerHealth`, pero `PlayerHealth` **desconoce por completo** quién lo escucha. Si no hay suscriptores activos, `?.Invoke(...)` simplemente no ejecuta nada y evita cualquier error en tiempo de ejecución.

---

## Guía Paso a Paso de Implementación (Desde cero hasta la ejecución)

### Paso 1: Configuración de la escena, `Canvas`, `Slider`, `TextMeshPro` y botones

1. Crea una nueva escena en `Assets/Scenes/Patron Observer/PatronObserver.unity` (con `Main Camera`, `Directional Light` y un `Plane` de referencia visual para apreciar el *camera shake*).
2. Crea un objeto vacío o primitivo llamado **`Player`** en la jerarquía y agrégale un componente **`AudioSource`** (desactiva *Play On Awake*).
3. Crea un **`Canvas`** (`UI -> Canvas`) y renómbralo a **`UI`**. Verifica que Unity haya creado automáticamente el objeto **`EventSystem`** (compatible con el nuevo *Input System* mediante `InputSystemUIInputModule`).
4. Dentro de `UI`, crea la barra de salud (`UI -> Slider`) y renómbrala a **`HealthBar`**:
   - Desmarca **`Interactable`** en el componente `Slider` para que el jugador no pueda arrastrar la barra manualmente.
   - Elimina el hijo **`Handle Slide Area`** (no se necesita perilla en una barra de vida).
   - **Ajuste de márgenes en `Fill Area` y `Fill`** (fundamental para que la barra llegue de forma exacta del `0%` al `100%` sin espacios sobrantes):
     - Selecciona **`Fill Area`** y en su `RectTransform` configura **`Left = 0`**, **`Right = 0`**, **`Top = 0`** y **`Bottom = 0`**.
     - Selecciona **`Fill`** (hijo de `Fill Area`), ajusta su **`Width = 0`** (con anclas estiradas `Stretch`) y asigna un color verde o rojo en su componente `Image`.
     - Opcionalmente cambia el color de **`Background`** a un gris oscuro para mejorar el contraste.
5. Crea el texto numérico (`UI -> Text - TextMeshPro`) dentro de `UI` y renómbralo a **`HealthText`** (texto inicial sugerido: `100 / 100`).
6. Crea dos botones (`UI -> Button - TextMeshPro`) dentro de `UI`:
   - **`BtnTakeDamage`** con texto hijo `Recibir Daño (-20)` (o `Damage`).
   - **`BtnHeal`** con texto hijo `Curar (+15)` (o `Heal`).
7. Crea un panel (`UI -> Panel`) dentro de `UI` llamado **`GameOverPanel`**:
   - Agrega dentro un `TextMeshProUGUI` llamado **`GameOverText`** con el texto `GAME OVER`.
   - **Desactiva `GameOverPanel`** desde el Inspector para que permanezca oculto al iniciar la escena.
8. Crea tres objetos vacíos organizadores en la raíz de la jerarquía:
   - **`UIPresenter`**
   - **`AudioObserver`**
   - **`FeedbackObserver`**

---

### Paso 2: Creación del `Model / Publisher` (`PlayerHealth.cs`)

Crea el script `Assets/Scripts/PatronObserver/PlayerHealth.cs`. Esta clase importa `UnityEngine.InputSystem` para leer `Keyboard.current` de forma nativa en Unity 6 y expone los 4 eventos públicos de salud:

```csharp
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerHealth : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] private int maxHealth = 100;
    private int currentHealth;

    public event Action<int, int> OnHealthChanged;
    public event Action<int> OnDamaged;
    public event Action<int> OnHealed;
    public event Action OnPlayerDied;

    private void Start()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Update()
    {
        // Lectura compatible con el nuevo Input System
        if (Keyboard.current == null) return;

        if (Keyboard.current.dKey.wasPressedThisFrame) TakeDamage(20);
        if (Keyboard.current.hKey.wasPressedThisFrame) Heal(15);
    }

    public void TakeDamage(int amount)
    {
        if (currentHealth <= 0) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        OnDamaged?.Invoke(amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth == 0)
        {
            OnPlayerDied?.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (currentHealth <= 0) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealed?.Invoke(amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
}
```

**Aspectos clave del diseño:**
- En `Start()` se emite `OnHealthChanged` para sincronizar el estado inicial de la UI (`100 / 100`) una vez que todos los suscriptores ya ejecutaron su `OnEnable()`.
- `Mathf.Max(0, ...)` y `Mathf.Min(maxHealth, ...)` mantienen la salud acotada entre `0` y `maxHealth`.
- Cuando `currentHealth <= 0`, tanto `TakeDamage` como `Heal` retornan de inmediato, impidiendo curar o dañar a un jugador ya derrotado.

---

### Paso 3: Implementación de la `View` pasiva (`HealthView.cs`) y el `Presenter` (`HealthPresenter.cs`)

#### 3.1. Vista Pasiva — `Assets/Scripts/PatronObserver/HealthView.cs`

Se encarga únicamente de actualizar los elementos visuales y reenviar los clics de botones como eventos C# limpios:

```csharp
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HealthView : MonoBehaviour
{
    [Header("Elementos Visuales")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button damageButton;
    [SerializeField] private Button healButton;

    // Eventos que la View expone hacia el Presenter
    public event Action OnDamageButtonClicked;
    public event Action OnHealButtonClicked;

    private void OnEnable()
    {
        damageButton.onClick.AddListener(HandleDamageClick);
        healButton.onClick.AddListener(HandleHealClick);
    }

    private void OnDisable()
    {
        damageButton.onClick.RemoveListener(HandleDamageClick);
        healButton.onClick.RemoveListener(HandleHealClick);
    }

    private void HandleDamageClick() => OnDamageButtonClicked?.Invoke();
    private void HandleHealClick() => OnHealButtonClicked?.Invoke();

    public void RenderHealth(int current, int max)
    {
        healthSlider.maxValue = max;
        healthSlider.value = current;
        healthText.text = $"{current} / {max}";
    }

    public void ShowGameOver(bool isVisible)
    {
        gameOverPanel.SetActive(isVisible);
    }
}
```

#### 3.2. Mediador — `Assets/Scripts/PatronObserver/HealthPresenter.cs`

Enlaza `PlayerHealth` (`model`) y `HealthView` (`view`) respetando el ciclo de vida `OnEnable` / `OnDisable`:

```csharp
using UnityEngine;

public class HealthPresenter : MonoBehaviour
{
    [Header("Referencias MVP")]
    [SerializeField] private PlayerHealth model;
    [SerializeField] private HealthView view;

    private void OnEnable()
    {
        if (model == null || view == null) return;

        // Suscripción al Model (Observer)
        model.OnHealthChanged += HandleModelHealthChanged;
        model.OnPlayerDied += HandleModelPlayerDied;

        // Suscripción a las acciones del usuario en la View
        view.OnDamageButtonClicked += HandleDamageRequested;
        view.OnHealButtonClicked += HandleHealRequested;
    }

    private void OnDisable()
    {
        if (model == null || view == null) return;

        model.OnHealthChanged -= HandleModelHealthChanged;
        model.OnPlayerDied -= HandleModelPlayerDied;

        view.OnDamageButtonClicked -= HandleDamageRequested;
        view.OnHealButtonClicked -= HandleHealRequested;
    }

    private void HandleModelHealthChanged(int current, int max) => view.RenderHealth(current, max);
    private void HandleModelPlayerDied() => view.ShowGameOver(true);

    private void HandleDamageRequested() => model.TakeDamage(20);
    private void HandleHealRequested() => model.Heal(15);
}
```

---

### Paso 4: Implementación de los `Observers` independientes

#### 4.1. Retroalimentación de Audio — `Assets/Scripts/PatronObserver/AudioFeedbackObserver.cs`

Escucha daño, curación y muerte para reproducir los clips almacenados en `Assets/Audio/PatronObserver/` (`Damage.mp3`, `Heal.mp3`, `Dead.mp3`):

```csharp
using UnityEngine;

public class AudioFeedbackObserver : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private AudioSource audioSource;

    [Header("Clips de Audio")]
    [SerializeField] private AudioClip damageClip;
    [SerializeField] private AudioClip healClip;
    [SerializeField] private AudioClip deathClip;

    private void OnEnable()
    {
        if (playerHealth == null) return;
        playerHealth.OnDamaged += PlayDamageSound;
        playerHealth.OnHealed += PlayHealSound;
        playerHealth.OnPlayerDied += PlayDeathSound;
    }

    private void OnDisable()
    {
        if (playerHealth == null) return;
        playerHealth.OnDamaged -= PlayDamageSound;
        playerHealth.OnHealed -= PlayHealSound;
        playerHealth.OnPlayerDied -= PlayDeathSound;
    }

    private void PlayDamageSound(int amount) => PlayClip(damageClip);
    private void PlayHealSound(int amount) => PlayClip(healClip);
    private void PlayDeathSound() => PlayClip(deathClip);

    private void PlayClip(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip);
    }
}
```

#### 4.2. Cámara, Logs y Logros — `Assets/Scripts/PatronObserver/CameraAndLogObserver.cs`

Escucha los impactos y la muerte del jugador para agitar la cámara mediante una corrutina, imprimir eventos en la consola y disparar un logro al recibir el tercer golpe:

```csharp
using System.Collections;
using UnityEngine;

public class CameraAndLogObserver : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float shakeDuration = 0.15f;
    [SerializeField] private float shakeMagnitude = 0.2f;

    private int hitsTaken = 0;

    private void OnEnable()
    {
        if (playerHealth == null) return;
        playerHealth.OnDamaged += HandleDamage;
        playerHealth.OnPlayerDied += HandleDeath;
    }

    private void OnDisable()
    {
        if (playerHealth == null) return;
        playerHealth.OnDamaged -= HandleDamage;
        playerHealth.OnPlayerDied -= HandleDeath;
    }

    private void HandleDamage(int amount)
    {
        hitsTaken++;
        Debug.Log($"[Observer Log] Golpe #{hitsTaken} recibido (-{amount} HP).");

        if (hitsTaken == 3)
            Debug.Log("[Logro Desbloqueado] ¡Sobreviviente! Has resistido 3 impactos.");

        if (cameraTransform != null)
            StartCoroutine(ShakeCamera());
    }

    private void HandleDeath()
    {
        Debug.LogWarning("[Observer Log] El jugador ha muerto.");
    }

    private IEnumerator ShakeCamera()
    {
        Vector3 originalPos = cameraTransform.localPosition;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float x = Random.Range(-1f, 1f) * shakeMagnitude;
            float y = Random.Range(-1f, 1f) * shakeMagnitude;
            cameraTransform.localPosition = originalPos + new Vector3(x, y, 0);
            elapsed += Time.deltaTime;
            yield return null;
        }

        cameraTransform.localPosition = originalPos;
    }
}
```

---

### Paso 5: Conexión de referencias en el Inspector de Unity y ejecución

Asigna cada script a su objeto correspondiente en la escena `PatronObserver.unity` y conecta los campos serializados de la siguiente manera:

| GameObject en Jerarquía | Script Adjunto | Referencias a Asignar en el Inspector |
| :--- | :--- | :--- |
| **`Player`** | `PlayerHealth` | `Max Health` = `100` (también tiene el `AudioSource`). |
| **`UI`** *(Canvas)* | `HealthView` | `Health Slider` = `HealthBar`<br>`Health Text` = `HealthText`<br>`Game Over Panel` = `GameOverPanel`<br>`Damage Button` = `BtnTakeDamage`<br>`Heal Button` = `BtnHeal` |
| **`UIPresenter`** | `HealthPresenter` | `Model` = `Player` (`PlayerHealth`)<br>`View` = `UI` (`HealthView`) |
| **`AudioObserver`** | `AudioFeedbackObserver` | `Player Health` = `Player`<br>`Audio Source` = `Player` (`AudioSource`)<br>`Damage Clip` = `Assets/Audio/PatronObserver/Damage.mp3`<br>`Heal Clip` = `Assets/Audio/PatronObserver/Heal.mp3`<br>`Death Clip` = `Assets/Audio/PatronObserver/Dead.mp3` |
| **`FeedbackObserver`** | `CameraAndLogObserver` | `Player Health` = `Player`<br>`Camera Transform` = `Main Camera`<br>`Shake Duration` = `0.15`<br>`Shake Magnitude` = `0.2` |

Finalmente, pulsa **Play** en Unity y verifica que:
1. La barra de salud arranca llena en `100 / 100` y `GameOverPanel` permanece oculto.
2. Cada interacción actualiza la UI, reproduce el sonido correspondiente, agita la cámara al recibir daño e imprime el log en la ventana **Console**.

---

## Controles y Pruebas de Verificación

### Controles de Prueba

| Entrada | Acción | Efecto Esperado |
| :--- | :--- | :--- |
| Tecla **`D`** o botón **`BtnTakeDamage`** | `TakeDamage(20)` | Resta `20 HP` (mínimo `0`), actualiza `HealthBar` y `HealthText`, reproduce `Damage.mp3`, ejecuta *camera shake* y registra `[Observer Log] Golpe #N recibido (-20 HP).` |
| Tecla **`H`** o botón **`BtnHeal`** | `Heal(15)` | Suma `15 HP` (máximo `100`, solo si el jugador sigue vivo), actualiza `HealthBar` y `HealthText`, y reproduce `Heal.mp3`. |
| **3 impactos recibidos** | Conteo en `CameraAndLogObserver` | Imprime en consola: `[Logro Desbloqueado] ¡Sobreviviente! Has resistido 3 impactos.` |
| **Llegar a `0 HP`** *(5 golpes sin curar)* | `OnPlayerDied` | Muestra `GameOverPanel`, reproduce `Dead.mp3`, registra `[Observer Log] El jugador ha muerto.` y bloquea futuras curaciones o daños. |

### Prueba de Desacoplamiento (Verificación de Observer y MVP)

Esta prueba demuestra en tiempo real que el `Model` (`PlayerHealth`) no depende de ninguno de sus suscriptores y que la gestión de `OnEnable` / `OnDisable` funciona correctamente:

1. **Inicia el modo Play** en `PatronObserver.unity` y presiona **`D`** una vez para comprobar que UI, audio, cámara y consola responden normalmente.
2. **Desactiva `AudioObserver`** desde su casilla en el Inspector (sin detener el juego):
   - Presiona **`D`** y **`H`**.
   - **Resultado esperado:** El juego deja de reproducir sonidos inmediatamente (porque `AudioFeedbackObserver.OnDisable()` se desuscribió), pero la barra de vida, el *camera shake* y la consola continúan funcionando sin ningún error.
3. **Desactiva `FeedbackObserver`** en la jerarquía:
   - Presiona **`D`**.
   - **Resultado esperado:** Desaparecen el *camera shake* y los logs de consola, mientras la interfaz sigue actualizando la vida con normalidad.
4. **Desactiva `UIPresenter`** en la jerarquía:
   - Presiona **`D`** y **`H`** en el teclado.
   - **Resultado esperado:** La barra de vida y los botones dejan de sincronizarse con `PlayerHealth`, pero `PlayerHealth` continúa procesando su lógica interna **sin lanzar ninguna `NullReferenceException`**.
5. **Vuelve a activar cualquiera de los objetos (`AudioObserver`, `FeedbackObserver`, `UIPresenter`)**:
   - **Resultado esperado:** Al ejecutarse nuevamente `OnEnable()`, cada componente se vuelve a suscribir limpiamente y retoma su reacción al siguiente evento sin duplicar llamadas ni requerir reiniciar la escena.
