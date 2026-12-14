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

La escena **`PatronObserver.unity`** implementa un sistema de salud (`100 HP`) donde el jugador recibe daño (`-20 HP`) o se cura (`+15 HP`) mediante teclado o botones en pantalla. Cada cambio notifica de forma reactiva a la barra de vida, al panel de *Game Over*, a los efectos de sonido, al *camera shake* y a un detector de logros en consola, **sin que `PlayerHealth` conozca a ninguno de estos sistemas**.

---

## ¿Qué vamos a aprender con este ejercicio?

El objetivo de esta práctica es evitar el error clásico de meter UI, sonidos, cámara y reglas de vida dentro de un mismo script. Para lograrlo, aplicamos dos conceptos que primero conviene entender **por separado**:

### 1. El Patrón Observer (de forma aislada)

Imagina una **estación de radio**: la emisora transmite una señal al aire sin saber quién ni cuántos aparatos la están escuchando.

- **¿Qué problema resuelve?** Permite que un objeto (**Publisher**) avise que algo ocurrió (`System.Action`) sin tener referencias directas a los sistemas que reaccionan (**Observers**).
- **Ciclo de vida seguro (`OnEnable` / `OnDisable`):** Cada observador "sintoniza" el evento con `+=` en `OnEnable()` y se desconecta con `-=` en `OnDisable()`. Así evitamos fugas de memoria (*memory leaks*) o errores cuando un objeto se apaga o se destruye.
- **¿Qué hace referencia a Observer en nuestro código?** Los eventos `event Action` declarados en `PlayerHealth` (`OnHealthChanged`, `OnDamaged`, `OnHealed`, `OnPlayerDied`) y los suscriptores que reaccionan a ellos, como `AudioFeedbackObserver` y `CameraAndLogObserver`.

```mermaid
flowchart LR
    classDef pub fill:#dbeafe,stroke:#2563eb,stroke-width:2px,color:#0f172a
    classDef sub fill:#fef3c7,stroke:#d97706,stroke-width:2px,color:#0f172a

    P["Publisher (Emite eventos Action)"]:::pub
    O1["Observer A (Audio)"]:::sub
    O2["Observer B (Camara / Logs)"]:::sub

    P -. "Notifica sin conocerlos" .-> O1
    P -. "Notifica sin conocerlos" .-> O2
```

### 2. La Arquitectura MVP — Model-View-Presenter (de forma aislada)

Mientras Observer trata sobre *notificar eventos*, **MVP** trata sobre **cómo organizar una interfaz gráfica (UI)** dividiéndola en tres responsabilidades para que el `Canvas` nunca contenga reglas del juego:

- **Model (Datos y reglas):** Guarda la información real y valida las reglas de negocio. No sabe que existe una pantalla ni botones.
- **View Pasiva (Pantalla "tonta"):** Solo dibuja lo que le ordenan (`Slider`, `TextMeshPro`, paneles) y avisa cuando el usuario pulsa un botón. No calcula ni decide nada.
- **Presenter (Mediador / Traductor):** Está en medio de los dos. Recibe los clics de la `View` para pedir cambios al `Model`, y toma los datos nuevos del `Model` para mandarlos a pintar en la `View`.
- **¿Qué hace referencia a MVP en nuestro código?** La tríada formada por `PlayerHealth` (**Model**), `HealthView` (**View pasiva** en el `Canvas`) y `HealthPresenter` (**Presenter**).

```mermaid
flowchart LR
    classDef model fill:#dbeafe,stroke:#2563eb,stroke-width:2px,color:#0f172a
    classDef mvp fill:#dcfce7,stroke:#16a34a,stroke-width:2px,color:#0f172a

    M["Model (Datos y Reglas)"]:::model
    PR["Presenter (Mediador)"]:::mvp
    V["View Pasiva (Controles UI)"]:::mvp

    M <-->|"Lee estado / Pide cambios"| PR
    PR <-->|"Actualiza UI / Recibe clics"| V
```

---

## Arquitectura del Sistema

### ¿Cómo conviven Observer y MVP juntos en este proyecto?

Una vez entendidos por separado, ver cómo encajan en la escena es muy sencillo: **no compiten entre sí, se encastran uno con otro**:

1. **`PlayerHealth` cumple los dos papeles al mismo tiempo:** Es el **Publisher** del patrón Observer y, a la vez, es el **Model** de MVP.
2. **MVP usa Observer por dentro para enterarse de los cambios:** En lugar de que `HealthPresenter` pregunte en cada `Update()` cuánta vida queda, **se suscribe como un Observer más** a los eventos de `PlayerHealth` (y también escucha los eventos de clic de `HealthView`).
3. **Regla práctica de diseño en el proyecto:**
   - **Sistemas de 1 sola vía (solo reaccionan):** El **Audio** y la **Cámara** nunca modifican la vida del jugador, solo reaccionan cuando cambia. Por eso usan **Observer puro**.
   - **Sistemas de 2 vías (muestran y modifican):** La **UI** muestra la barra de vida *y además* tiene botones que dañan o curan al jugador. Por eso usa **MVP** apoyado en **Observer**, manteniendo el `Canvas` libre de lógica de negocio.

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
    Presenter -- "Pinta UI" --> View
    View -. "Clics de botones" .-> Presenter
    Presenter -- "TakeDamage / Heal" --> Model

    Model -. "Eventos de salud" .-> Audio
    Model -. "Eventos de salud" .-> Cam
```

### Rol de cada Script del Proyecto

| Script | Patrón al que pertenece | Rol | Responsabilidad Principal | ¿A quién conoce? |
| :--- | :--- | :--- | :--- | :--- |
| `PlayerHealth.cs` | **Observer + MVP** | **Publisher / Model** | Guarda la vida (`0..100`), procesa `TakeDamage` y `Heal`, lee teclas `D`/`H` y emite 4 eventos `Action`. | **A nadie** (0 suscriptores). |
| `HealthView.cs` | **MVP** | **View Pasiva** | Actualiza `healthSlider`, `healthText` y `gameOverPanel`; avisa cuando se pulsan los botones. | Solo a sus controles UI (`Slider`, `TMP`, `Button`). |
| `HealthPresenter.cs` | **MVP + Observer** | **Presenter (y Observer)** | Se suscribe a `PlayerHealth` para pintar `HealthView`, y escucha los botones de `HealthView` para llamar a `PlayerHealth`. | A `PlayerHealth` y `HealthView`. |
| `AudioFeedbackObserver.cs` | **Observer** | **Observer Puro** | Se suscribe a daño, curación y muerte para reproducir `Damage.mp3`, `Heal.mp3` y `Dead.mp3`. | A `PlayerHealth` y `AudioSource`. |
| `CameraAndLogObserver.cs` | **Observer** | **Observer Puro** | Se suscribe a daño y muerte para ejecutar `ShakeCamera()`, registrar logs y desbloquear el logro al 3.er golpe. | A `PlayerHealth` y `Main Camera`. |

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
