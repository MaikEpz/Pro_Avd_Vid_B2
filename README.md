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

```mermaid
flowchart LR
    classDef model fill:#dbeafe,stroke:#2563eb,stroke-width:2px,color:#0f172a
    classDef mvp fill:#dcfce7,stroke:#16a34a,stroke-width:2px,color:#0f172a
    classDef audio fill:#f3e8ff,stroke:#9333ea,stroke-width:2px,color:#0f172a
    classDef cam fill:#fef3c7,stroke:#d97706,stroke-width:2px,color:#0f172a

    PH["PlayerHealth (Model / Publisher)"]:::model
    MVP_BOX["HealthPresenter + HealthView (UI MVP)"]:::mvp
    AUD["AudioFeedbackObserver (SFX)"]:::audio
    CAM["CameraAndLogObserver (Camara y Logros)"]:::cam

    PH -. "OnHealthChanged / OnPlayerDied" .-> MVP_BOX
    MVP_BOX -- "TakeDamage(20) / Heal(15)" --> PH
    PH -. "OnDamaged / OnHealed / OnPlayerDied" .-> AUD
    PH -. "OnDamaged / OnPlayerDied" .-> CAM
```

---

## ¿Qué vamos a aprender con este ejercicio?

- **Desacoplar la lógica del juego (`System.Action`):** El modelo (`PlayerHealth`) publica eventos con `?.Invoke(...)` sin guardar referencias a la UI, al audio ni a la cámara.
- **Evitar fugas de memoria (`OnEnable` / `OnDisable`):** Cada observador se suscribe con `+=` en `OnEnable()` y se desuscribe con `-=` en `OnDisable()`, evitando referencias colgantes (*memory leaks*) al desactivar o destruir objetos.
- **Aplicar Model-View-Presenter (MVP):**
  - **Model (`PlayerHealth`):** Estado y reglas puras de salud (`0` a `100`).
  - **View Pasiva (`HealthView`):** Solo dibuja el `Slider`, el texto `TMP` y el panel `Game Over`, y emite clics de botones sin lógica de negocio.
  - **Presenter (`HealthPresenter`):** Mediador que sincroniza `Model` y `View` en ambos sentidos para lograr un sistema reactivo, escalable y fácil de probar.

---

## Arquitectura del Sistema

| Script | Rol Arquitectónico | Responsabilidad Principal | Dependencias |
| :--- | :--- | :--- | :--- |
| `PlayerHealth.cs` | **Model / Publisher** | Mantiene `maxHealth` (`100`) y `currentHealth`, ejecuta `TakeDamage` y `Heal`, lee teclas `D`/`H` y emite 4 eventos `Action`. | **Ninguna** (no conoce a ningún suscriptor). |
| `HealthView.cs` | **View Pasiva (MVP)** | Actualiza `healthSlider`, `healthText` y `gameOverPanel`; expone `OnDamageButtonClicked` y `OnHealButtonClicked`. | Solo sus controles UI (`Slider`, `TMP`, `Button`). |
| `HealthPresenter.cs` | **Presenter (MVP)** | Escucha al `Model` para actualizar la `View`, y escucha los botones de la `View` para invocar métodos del `Model`. | `PlayerHealth` y `HealthView`. |
| `AudioFeedbackObserver.cs` | **Observer Independiente** | Escucha daño, curación y muerte para reproducir `Damage.mp3`, `Heal.mp3` y `Dead.mp3` con `PlayOneShot`. | `PlayerHealth` y `AudioSource`. |
| `CameraAndLogObserver.cs` | **Observer Independiente** | Ejecuta la corrutina `ShakeCamera()`, registra impactos en consola y desbloquea un logro al 3.er golpe. | `PlayerHealth` y `Main Camera`. |

### Diagrama Detallado de Notificaciones y Dependencias

- **Línea continua (`-->`):** Llamada o referencia directa.
- **Línea punteada (`-.->`):** Notificación desacoplada por evento `System.Action` (`+= OnEnable` / `-= OnDisable`).

```mermaid
flowchart TD
    classDef input fill:#f1f5f9,stroke:#64748b,stroke-width:1.5px,color:#0f172a
    classDef model fill:#dbeafe,stroke:#2563eb,stroke-width:2.5px,color:#0f172a
    classDef eventNode fill:#ffedd5,stroke:#ea580c,stroke-width:1.5px,color:#9a3412
    classDef presenter fill:#dcfce7,stroke:#16a34a,stroke-width:2px,color:#0f172a
    classDef view fill:#ccfbf1,stroke:#0d9488,stroke-width:2px,color:#0f172a
    classDef audio fill:#f3e8ff,stroke:#9333ea,stroke-width:2px,color:#0f172a
    classDef cam fill:#fef3c7,stroke:#d97706,stroke-width:2px,color:#0f172a

    subgraph Entradas["Entradas del Jugador"]
        Keys["Teclado Input System: D (-20) / H (+15)"]:::input
        Btns["Botones UI: BtnTakeDamage / BtnHeal"]:::input
    end

    subgraph Core["Model / Publisher (Obj: Player — 0 referencias a suscriptores)"]
        Model["PlayerHealth.cs (maxHealth = 100, currentHealth)"]:::model
        E1["event Action: OnHealthChanged(current, max)"]:::eventNode
        E2["event Action: OnDamaged(amount)"]:::eventNode
        E3["event Action: OnHealed(amount)"]:::eventNode
        E4["event Action: OnPlayerDied()"]:::eventNode
        Model --- E1
        Model --- E2
        Model --- E3
        Model --- E4
    end

    subgraph MVP["Capa Model-View-Presenter"]
        Presenter["HealthPresenter.cs (Mediador — Obj: UIPresenter)"]:::presenter
        View["HealthView.cs (Vista Pasiva — Obj: UI Canvas)"]:::view
    end

    subgraph Observers["Observers Independientes"]
        Audio["AudioFeedbackObserver.cs (Damage / Heal / Dead SFX)"]:::audio
        Cam["CameraAndLogObserver.cs (ShakeCamera + Console + Logro x3)"]:::cam
    end

    Keys -->|"Keyboard.current"| Model
    Btns -->|"onClick"| View
    View -.->|"OnDamageButtonClicked / OnHealButtonClicked"| Presenter
    Presenter -->|"TakeDamage(20) / Heal(15)"| Model

    E1 -.-> Presenter
    E4 -.-> Presenter
    Presenter -->|"RenderHealth(cur, max) / ShowGameOver(true)"| View

    E2 -.-> Audio
    E3 -.-> Audio
    E4 -.-> Audio

    E2 -.-> Cam
    E4 -.-> Cam
```

### Secuencia Reactiva al Recibir Daño (`-20 HP`)

```mermaid
sequenceDiagram
    actor User as Jugador
    participant View as HealthView (UI)
    participant Pres as HealthPresenter
    participant Model as PlayerHealth (Model)
    participant Audio as AudioFeedbackObserver
    participant Cam as CameraAndLogObserver

    User->>View: Clic en BtnTakeDamage (o tecla D directo al Model)
    View-->>Pres: OnDamageButtonClicked()
    Pres->>Model: TakeDamage(20)
    Note over Model: currentHealth = Max(0, currentHealth - 20)
    Model-->>Audio: OnDamaged(20) -> PlayOneShot(Damage.mp3)
    Model-->>Cam: OnDamaged(20) -> ShakeCamera() + Log (+ Logro en golpe #3)
    Model-->>Pres: OnHealthChanged(current, 100)
    Pres->>View: RenderHealth(current, 100)
    opt Si currentHealth == 0
        Model-->>Pres: OnPlayerDied() -> ShowGameOver(true)
        Model-->>Audio: OnPlayerDied() -> PlayOneShot(Dead.mp3)
        Model-->>Cam: OnPlayerDied() -> LogWarning(Muerte)
    end
```

---

## Guía Paso a Paso de Implementación

### Paso 1: Configuración de la escena, `Canvas`, `Slider`, `TextMeshPro` y botones

1. Crea la escena `Assets/Scenes/Patron Observer/PatronObserver.unity` con `Main Camera`, `Directional Light`, un `Plane` de referencia visual y un objeto **`Player`** con un **`AudioSource`** (*Play On Awake* desactivado).
2. Crea un `Canvas` llamado **`UI`** (verificando que exista **`EventSystem`**) y agrega dentro:
   - **`HealthBar` (`Slider`):** Desmarca `Interactable` y elimina `Handle Slide Area`.
     - En **`Fill Area`**: configura `Left = 0`, `Right = 0`, `Top = 0`, `Bottom = 0`.
     - En **`Fill`**: configura `Width = 0` para que el relleno cubra exactamente de `0%` a `100%` sin bordes sobrantes.
   - **`HealthText` (`TextMeshProUGUI`):** Texto inicial `100 / 100`.
   - **`BtnTakeDamage` y `BtnHeal` (`Button - TMP`):** Botones en pantalla para dañar (`-20`) y curar (`+15`).
   - **`GameOverPanel` (`Panel` + `GameOverText` TMP):** Con texto `GAME OVER`, **desactivado al inicio**.
3. Crea tres objetos vacíos en la raíz de la jerarquía: **`UIPresenter`**, **`AudioObserver`** y **`FeedbackObserver`**.

---

### Paso 2: Creación del `Model / Publisher` (`PlayerHealth.cs`)

Gestiona el estado de salud, lee el teclado mediante el nuevo `Input System` (`Keyboard.current`) y emite los 4 eventos `System.Action`.

<details>
<summary><b>Ver código de <code>PlayerHealth.cs</code></b></summary>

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
</details>

---

### Paso 3: Implementación de la `View` pasiva (`HealthView.cs`) y el `Presenter` (`HealthPresenter.cs`)

- **`HealthView.cs`:** Actualiza `Slider`, `TMP` y `GameOverPanel`, y convierte `onClick` de los botones en eventos `Action`.
- **`HealthPresenter.cs`:** Conecta `PlayerHealth` con `HealthView` gestionando suscripciones en `OnEnable` y `OnDisable`.

<details>
<summary><b>Ver código de <code>HealthView.cs</code> y <code>HealthPresenter.cs</code></b></summary>

```csharp
// HealthView.cs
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

```csharp
// HealthPresenter.cs
using UnityEngine;

public class HealthPresenter : MonoBehaviour
{
    [Header("Referencias MVP")]
    [SerializeField] private PlayerHealth model;
    [SerializeField] private HealthView view;

    private void OnEnable()
    {
        if (model == null || view == null) return;

        model.OnHealthChanged += HandleModelHealthChanged;
        model.OnPlayerDied += HandleModelPlayerDied;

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
</details>

---

### Paso 4: Implementación de los `Observers` independientes (`AudioFeedbackObserver.cs` y `CameraAndLogObserver.cs`)

- **`AudioFeedbackObserver.cs`:** Reproduce los clips de `Assets/Audio/PatronObserver/` (`Damage.mp3`, `Heal.mp3`, `Dead.mp3`).
- **`CameraAndLogObserver.cs`:** Ejecuta el *camera shake*, imprime logs por impacto/muerte y notifica el logro al resistir 3 golpes.

<details>
<summary><b>Ver código de <code>AudioFeedbackObserver.cs</code> y <code>CameraAndLogObserver.cs</code></b></summary>

```csharp
// AudioFeedbackObserver.cs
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

```csharp
// CameraAndLogObserver.cs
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
</details>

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
