# Sistema de Salud Desacoplado en Unity — Observer Pattern y MVP

| Campo | Detalle |
| :--- | :--- |
| **Proyecto** | `Pro_Avd_Vid_B2` — Práctica de Patrón Observer y MVP |
| **Asignatura** | Programación Avanzada de Videojuegos (**RVV505**) |
| **Bloque Temático** | Bloque 1 — Patrones de Diseño III: **1.4.1 Observer Pattern** y **1.4.2 Model-View-Presenter (MVP)** |
| **Motor / Entorno** | Unity 6 (`6000.6.6f1`), URP, Unity Input System (`1.20.0`), TextMeshPro |
| **Escena Principal** | `Assets/Scenes/Patron Observer/PatronObserver.unity` |
| **Scripts** | `Assets/Scripts/PatronObserver/` |

### Descripción de la Escena

En esta práctica construiremos desde cero una escena interactiva de salud (`100 HP`) donde el jugador recibe daño (`-20 HP`) o se cura (`+15 HP`) mediante teclado o botones en pantalla. Cada cambio notificará de forma reactiva a la barra de vida, al panel de *Game Over*, a los efectos de sonido, a una sacudida de cámara (*camera shake*) y a un sistema de logros en consola, **sin que la lógica central del jugador tenga referencias a ninguno de estos sistemas**.

---

## ¿Qué vamos a aprender con este ejercicio?

Un problema frecuente al programar videojuegos en Unity es concentrar reglas de juego, interfaz gráfica (`Canvas`), sonidos y efectos de cámara dentro de un solo script. Cuando todo depende de todo, cualquier cambio rompe el proyecto. Para evitarlo, aprenderemos dos conceptos fundamentales y veremos cómo trabajan juntos:

### 1. El Patrón Observer

Imagina una **estación de radio**: la emisora transmite una señal al aire sin saber quién ni cuántos receptores la están escuchando.

- **¿En qué consiste?** Un objeto emisor (**Publisher**) anuncia que ocurrió un suceso sin conocer ni guardar referencias hacia los sistemas que reaccionan (**Observers**).
- **¿Para qué sirve `System.Action`?** Es un delegado predefinido de C# que funciona como una **lista de funciones (`void`) suscritas a un aviso**, evitando tener que declarar delegados manuales:
  - `event Action` notifica un suceso simple sin enviar parámetros.
  - `event Action<T>` (por ejemplo `Action<int>` o `Action<int, int>`) notifica el suceso y **envía datos** junto con el aviso.
  - Al llamarlo con `?.Invoke(...)`, ejecuta en cadena todos los métodos suscritos en ese instante; si no hay ningún suscriptor (`null`), no hace nada y evita errores.
- **Gestión del ciclo de vida (`OnEnable` / `OnDisable`):** En Unity, cada observador se suscribe al evento al activarse (`+=` en `OnEnable`) y se desuscribe al desactivarse (`-=` en `OnDisable`). Esto evita fugas de memoria (*memory leaks*) y errores cuando un objeto se apaga o se destruye.

```mermaid
flowchart LR
    classDef pub fill:#dbeafe,stroke:#2563eb,stroke-width:2px,color:#0f172a
    classDef sub fill:#fef3c7,stroke:#d97706,stroke-width:2px,color:#0f172a

    P["Publisher (Emite eventos)"]:::pub
    O1["Observer A (Ej. Sonido)"]:::sub
    O2["Observer B (Ej. Camara)"]:::sub

    P -. "Notifica sin conocerlos" .-> O1
    P -. "Notifica sin conocerlos" .-> O2
```

### 2. La Arquitectura MVP (Model-View-Presenter)

Mientras Observer define *cómo notificar sucesos*, **MVP** define **cómo organizar una interfaz gráfica (UI)** separándola en tres capas para que los controles visuales nunca contengan reglas del juego:

- **Model (Datos y reglas):** Almacena el estado real y valida las reglas de negocio. No sabe que existe una pantalla ni botones.
- **View Pasiva (Interfaz visual):** Solo muestra en pantalla lo que le indican (barras, textos, paneles) y avisa cuando el usuario interactúa con un botón. No calcula ni toma decisiones.
- **Presenter (Mediador):** Conecta a ambos. Recibe las acciones del usuario desde la `View` para solicitar cambios al `Model`, y recibe los nuevos datos del `Model` para ordenarle a la `View` qué dibujar.

```mermaid
flowchart LR
    classDef model fill:#dbeafe,stroke:#2563eb,stroke-width:2px,color:#0f172a
    classDef mvp fill:#dcfce7,stroke:#16a34a,stroke-width:2px,color:#0f172a

    M["Model (Datos y Reglas)"]:::model
    PR["Presenter (Mediador)"]:::mvp
    V["View Pasiva (Controles UI)"]:::mvp

    M <-->|"Estado / Cambios"| PR
    PR <-->|"Dibuja UI / Recibe clics"| V
```

### 3. ¿Cómo conviven el Patrón Observer y MVP?

Ambos conceptos no compiten entre sí, sino que **se complementan**:

1. **Un mismo núcleo cumple dos roles:** El componente que guarda los datos del juego actúa como **Model** para la arquitectura MVP y, al mismo tiempo, como **Publisher** para el patrón Observer.
2. **MVP usa Observer para comunicarse:** En lugar de que el `Presenter` revise los datos en cada fotograma (`Update`), se suscribe como **un Observer más** a los eventos del `Model`.
3. **¿Cuándo usar Observer puro y cuándo sumar MVP?**
   - **Comunicación de 1 vía (solo reaccionar):** Sistemas como el audio, efectos de cámara o logros solo reaccionan cuando algo ocurre, pero nunca modifican los datos. Para ellos basta un **Observer puro**.
   - **Comunicación de 2 vías (mostrar y modificar):** Una interfaz con botones muestra información *y además* envía órdenes del jugador hacia la lógica. Ahí aplicamos **MVP** apoyado en **Observer**.

---

## Arquitectura del Sistema

Siguiendo los principios anteriores, a lo largo de la guía construiremos **5 scripts** organizados de la siguiente manera:

*(Línea punteada `-.->` = evento `Action` desacoplado · Línea continua `-->` = llamada directa a método)*

```mermaid
flowchart LR
    classDef model fill:#dbeafe,stroke:#2563eb,stroke-width:2px,color:#0f172a
    classDef mvp fill:#dcfce7,stroke:#16a34a,stroke-width:2px,color:#0f172a
    classDef obs fill:#fef3c7,stroke:#d97706,stroke-width:2px,color:#0f172a

    Model["PlayerHealth (Model y Publisher)"]:::model

    subgraph GrupoMVP["2 Vias: Arquitectura MVP"]
        Presenter["HealthPresenter (Presenter y Observer)"]:::mvp
        View["HealthView (View Pasiva)"]:::mvp
    end

    subgraph GrupoObs["1 Via: Observers Puros"]
        Audio["AudioFeedbackObserver (Audio)"]:::obs
        Cam["CameraAndLogObserver (Camara y Logs)"]:::obs
    end

    Model -. "Eventos de salud" .-> Presenter
    Presenter -- "Actualiza UI" --> View
    View -. "Clics de botones" .-> Presenter
    Presenter -- "Daño / Curación" --> Model

    Model -. "Eventos de salud" .-> Audio
    Model -. "Eventos de salud" .-> Cam
```

| Script a crear | Patrón | Rol | Qué hará en la escena |
| :--- | :--- | :--- | :--- |
| `PlayerHealth.cs` | **Observer + MVP** | **Publisher / Model** | Controlará los puntos de vida (`0..100`) y emitirá eventos cuando cambien, sin conocer a ningún otro script. |
| `HealthView.cs` | **MVP** | **View Pasiva** | Actualizará la barra, el texto y el panel de *Game Over*, y avisará cuando se pulsen los botones. |
| `HealthPresenter.cs` | **MVP + Observer** | **Presenter** | Conectará `PlayerHealth` con `HealthView` en ambos sentidos. |
| `AudioFeedbackObserver.cs` | **Observer** | **Observer Puro** | Escuchará los eventos de salud para reproducir sonidos de daño, curación y muerte. |
| `CameraAndLogObserver.cs` | **Observer** | **Observer Puro** | Escuchará los impactos para agitar la cámara, escribir en consola y desbloquear un logro. |

---

## Guía Paso a Paso de Implementación (Desde cero hasta la ejecución)

### Paso 1: Configuración de la escena, `Canvas`, `Slider`, `TextMeshPro` y botones

1. Crea una carpeta `Assets/Scenes/Patron Observer/` y guarda dentro la escena **`PatronObserver.unity`** (con `Main Camera`, `Directional Light` y un `Plane` de referencia visual para apreciar el *camera shake*).
2. Crea un objeto en la jerarquía llamado **`Player`** y agrégale un componente **`AudioSource`** (desmarca *Play On Awake*).
3. Crea un `Canvas` (`UI -> Canvas`) y renómbralo a **`UI`** (verificando que exista **`EventSystem`**). Agrega dentro los siguientes elementos:
   - **`HealthBar` (`UI -> Slider`):**
     - Desmarca **`Interactable`** y elimina el hijo **`Handle Slide Area`**.
     - En **`Fill Area`** (`RectTransform`): configura `Left = 0`, `Right = 0`, `Top = 0`, `Bottom = 0`.
     - En **`Fill`** (`RectTransform`): configura `Width = 0` para que la barra llene exactamente de `0%` a `100%` sin márgenes sobrantes.
   - **`HealthText` (`UI -> Text - TextMeshPro`):** Texto inicial `100 / 100`.
   - **`BtnTakeDamage` y `BtnHeal` (`UI -> Button - TextMeshPro`):** Botones para aplicar daño (`-20`) y curación (`+15`).
   - **`GameOverPanel` (`UI -> Panel`):** Con un hijo `GameOverText` (`GAME OVER`). **Déjalo desactivado** en el Inspector al iniciar.
4. Crea tres objetos vacíos en la raíz de la jerarquía: **`UIPresenter`**, **`AudioObserver`** y **`FeedbackObserver`**, y crea la carpeta `Assets/Scripts/PatronObserver/` donde iremos añadiendo los 5 scripts uno a uno.

---

### Paso 2: Creación del `Model / Publisher` (`PlayerHealth.cs`)

#### Script 1 — `Assets/Scripts/PatronObserver/PlayerHealth.cs`

1. Crea el script `PlayerHealth.cs` y adjúntalo al objeto **`Player`**.
2. Importa `UnityEngine.InputSystem` para leer las teclas `D` y `H` con `Keyboard.current`.
3. Declara los 4 eventos públicos con `event Action` e invócalos usando `?.Invoke(...)` para no depender de ningún suscriptor.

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

---

### Paso 3: Implementación de la `View` pasiva (`HealthView.cs`) y el `Presenter` (`HealthPresenter.cs`)

#### 3.1. Script 2 — `Assets/Scripts/PatronObserver/HealthView.cs` (Vista Pasiva)

1. Crea el script `HealthView.cs` y adjúntalo al objeto **`UI`** (`Canvas`).
2. Registra y libera los eventos `onClick` de los botones en `OnEnable` / `OnDisable`, exponiéndolos como `Action` hacia el `Presenter`.
3. Define `RenderHealth` y `ShowGameOver` únicamente para actualizar los controles visuales, sin cálculos ni reglas de juego.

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

#### 3.2. Script 3 — `Assets/Scripts/PatronObserver/HealthPresenter.cs` (Mediador MVP)

1. Crea el script `HealthPresenter.cs` y adjúntalo al objeto **`UIPresenter`**.
2. En `OnEnable()` suscríbete a los eventos del `Model` (`OnHealthChanged`, `OnPlayerDied`) y de la `View` (`OnDamageButtonClicked`, `OnHealButtonClicked`).
3. En `OnDisable()` desuscríbete con `-=` de todos ellos para evitar fugas de memoria.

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

### Paso 4: Implementación de los `Observers` independientes (`AudioFeedbackObserver.cs` y `CameraAndLogObserver.cs`)

#### 4.1. Script 4 — `Assets/Scripts/PatronObserver/AudioFeedbackObserver.cs`

1. Crea el script `AudioFeedbackObserver.cs` y adjúntalo al objeto **`AudioObserver`**.
2. Suscríbete a `OnDamaged`, `OnHealed` y `OnPlayerDied` en `OnEnable()` (y desuscríbete en `OnDisable()`) para reproducir cada clip con `AudioSource.PlayOneShot`.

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

#### 4.2. Script 5 — `Assets/Scripts/PatronObserver/CameraAndLogObserver.cs`

1. Crea el script `CameraAndLogObserver.cs` y adjúntalo al objeto **`FeedbackObserver`**.
2. Al recibir `OnDamaged`, incrementa `hitsTaken`, imprime el golpe en consola, verifica si se alcanzó el logro de 3 impactos y ejecuta la corrutina `ShakeCamera()`.
3. Al recibir `OnPlayerDied`, imprime la advertencia de muerte en consola.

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

| GameObject en Jerarquía | Script Adjunto | Referencias en el Inspector |
| :--- | :--- | :--- |
| **`Player`** | `PlayerHealth` | `Max Health = 100` (incluye el componente `AudioSource`). |
| **`UI`** *(Canvas)* | `HealthView` | `HealthBar`, `HealthText`, `GameOverPanel`, `BtnTakeDamage`, `BtnHeal`. |
| **`UIPresenter`** | `HealthPresenter` | `Model = Player` (`PlayerHealth`) · `View = UI` (`HealthView`). |
| **`AudioObserver`** | `AudioFeedbackObserver` | `Player Health = Player` · `Audio Source = Player` · Clips: `Damage.mp3`, `Heal.mp3`, `Dead.mp3`. |
| **`FeedbackObserver`** | `CameraAndLogObserver` | `Player Health = Player` · `Camera Transform = Main Camera` · `Shake = 0.15s / 0.2`. |

Pulsa **Play** en Unity y verifica que la barra inicia en `100 / 100` con `GameOverPanel` oculto.

---

### Análisis del Código Implementado: ¿Cómo se aplicaron Observer y MVP?

Ahora que ya escribiste y conectaste los 5 scripts, revisa cómo cada concepto teórico cobra vida exactamente en tu código:

- **Dónde está el Patrón Observer:**
  - En **`PlayerHealth.cs`**, las líneas `public event Action...` definen la "señal de radio" y `?.Invoke(...)` emite el aviso sin saber si alguien escucha (`PlayerHealth` no importa `UnityEngine.UI`, `TMPro`, `AudioSource` ni `Camera`).
  - En **`AudioFeedbackObserver.cs`**, **`CameraAndLogObserver.cs`** y **`HealthPresenter.cs`**, los métodos `OnEnable()` (`+=`) y `OnDisable()` (`-=`) conectan y desconectan esa señal de forma segura.
- **Dónde está la Arquitectura MVP:**
  - **`PlayerHealth.cs` (Model):** Decide que la vida nunca baje de `0` (`Mathf.Max`), nunca pase de `maxHealth` (`Mathf.Min`) y que un jugador muerto no pueda curarse.
  - **`HealthView.cs` (View Pasiva):** Solo cambia `healthSlider.value`, `healthText.text` y `gameOverPanel.SetActive(...)`, y convierte `onClick` de los botones en eventos `OnDamageButtonClicked` y `OnHealButtonClicked`.
  - **`HealthPresenter.cs` (Presenter):** Une ambas piezas sin que `PlayerHealth` conozca al `Canvas` ni `HealthView` conozca las reglas de daño o curación.
- **Cómo conviven ambos en ejecución:**
  - Cuando presionas **`BtnTakeDamage`**, viaja por **MVP** (`HealthView` → `HealthPresenter` → `PlayerHealth.TakeDamage(20)`), y la respuesta regresa por **Observer** disparando al mismo tiempo la actualización de la barra (`HealthPresenter`), el sonido (`AudioFeedbackObserver`) y la vibración de cámara con el conteo de logros (`CameraAndLogObserver`).

---

## Controles y Pruebas de Verificación

### Controles de Prueba

| Entrada | Acción | Efecto Esperado |
| :--- | :--- | :--- |
| Tecla **`D`** o botón **`BtnTakeDamage`** | `TakeDamage(20)` | Resta `20 HP`, actualiza barra y texto, reproduce `Damage.mp3`, agita la cámara e imprime el golpe en consola. |
| Tecla **`H`** o botón **`BtnHeal`** | `Heal(15)` | Suma `15 HP` (máximo `100`, si sigue vivo), actualiza la UI y reproduce `Heal.mp3`. |
| **3 impactos recibidos** | Conteo en `CameraAndLogObserver` | Imprime `[Logro Desbloqueado] ¡Sobreviviente! Has resistido 3 impactos.` |
| **Llegar a `0 HP`** | `OnPlayerDied` | Muestra `GameOverPanel`, reproduce `Dead.mp3`, imprime muerte en consola y bloquea nuevas curaciones o daños. |

### Prueba de Desacoplamiento (En Tiempo de Ejecución)

Con la escena en modo **Play**, desactiva en la jerarquía cualquiera de los suscriptores y presiona **`D`** o **`H`**:

1. **Desactivar `AudioObserver`:** Se silencian los sonidos (`OnDisable` ejecuta `-=`), mientras UI, cámara y consola siguen funcionando.
2. **Desactivar `FeedbackObserver`:** Cesan el *camera shake* y los logs, pero la UI y el audio continúan operando sin errores.
3. **Desactivar `UIPresenter`:** La interfaz deja de actualizarse, pero `PlayerHealth` sigue procesando daño y curación internamente **sin lanzar ninguna `NullReferenceException`**.
4. **Reactivar cualquiera de ellos:** `OnEnable()` vuelve a suscribir el componente al instante y retoma su comportamiento en el siguiente evento.
