# Sistema de Salud Desacoplado en Unity — Observer Pattern y MVP

| Campo | Detalle |
| :--- | :--- |
| **Proyecto** | `Pro_Avd_Vid_B2` — Práctica de Patrón Observer y MVP |
| **Asignatura** | Programación Avanzada de Videojuegos (**RVV505**) |
| **Bloque Temático** | Bloque 1 — Patrones de Diseño III: **1.4.1 Observer Pattern** y **1.4.2 Model-View-Presenter (MVP)** |
| **Entorno** | Unity 6 (`6000.6.6f1`), URP, Input System (`1.20.0`), TextMeshPro |
| **Escena y Scripts** | `Assets/Scenes/Patron Observer/PatronObserver.unity` · `Assets/Scripts/PatronObserver/` |

![Arquitectura Observer + MVP en Unity](docs/images/arquitectura_observer_mvp.png)

**Descripción breve:** Escena interactiva donde el jugador (`100 HP`) recibe daño (`-20`) o se cura (`+15`) por teclado o botones UI. Cada cambio actualiza la barra de salud, el panel de *Game Over*, los sonidos, el *camera shake* y un sistema de logros en consola, **sin que `PlayerHealth` tenga referencias a ninguno de ellos**.

---

## ¿Qué vamos a aprender con este ejercicio?

- **Desacoplar la lógica del juego (`System.Action`):** Emitir eventos desde el modelo (`PlayerHealth`) para que la UI, el audio, la cámara y los logros reaccionen sin depender unos de otros.
- **Evitar fugas de memoria (`OnEnable` / `OnDisable`):** Suscribirse con `+=` al activarse y desuscribirse con `-=` al desactivarse, evitando referencias colgantes (*memory leaks*).
- **Aplicar Model-View-Presenter (MVP):** Separar los datos (**Model**), los controles visuales pasivos (**View**) y el mediador (**Presenter**) para lograr una interfaz reactiva, escalable y fácil de probar.

---

## Arquitectura del Sistema

| Script | Rol | Qué hace | ¿A quién conoce? |
| :--- | :--- | :--- | :--- |
| `PlayerHealth.cs` | **Model / Publisher** | Guarda la vida (`0..100`), procesa `TakeDamage` / `Heal`, lee teclas `D`/`H` y emite eventos. | **A nadie** (0 suscriptores). |
| `HealthView.cs` | **View Pasiva (MVP)** | Actualiza `Slider`, `TextMeshPro` y `GameOverPanel`; emite clics de botones. | Solo a sus componentes UI. |
| `HealthPresenter.cs` | **Presenter (MVP)** | Escucha al `Model` para pintar la `View`, y escucha a la `View` para modificar el `Model`. | A `PlayerHealth` y `HealthView`. |
| `AudioFeedbackObserver.cs` | **Observer** | Reproduce `Damage.mp3`, `Heal.mp3` y `Dead.mp3` al escuchar eventos de salud. | A `PlayerHealth` y `AudioSource`. |
| `CameraAndLogObserver.cs` | **Observer** | Ejecuta *camera shake*, imprime golpes en consola y desbloquea un logro al 3.er impacto. | A `PlayerHealth` y `Main Camera`. |

### Flujo de Eventos y Dependencias

*(Línea continua `-->` = referencia directa · Línea punteada `-.->` = notificación por evento `Action`)*

```mermaid
flowchart LR
    Keys["Teclado (D / H)"] --> Model["PlayerHealth\n(Model / Publisher)"]
    Btns["Botones UI"] --> View["HealthView\n(View Pasiva)"]

    View -.->|"OnDamage / OnHealClicked"| Presenter["HealthPresenter\n(Mediador)"]
    Presenter -->|"TakeDamage / Heal"| Model

    Model -.->|"OnHealthChanged / OnPlayerDied"| Presenter
    Presenter -->|"RenderHealth / ShowGameOver"| View

    Model -.->|"OnDamaged / OnHealed / OnPlayerDied"| Audio["AudioFeedbackObserver"]
    Model -.->|"OnDamaged / OnPlayerDied"| CamLog["CameraAndLogObserver"]
```

---

## Guía Paso a Paso de Implementación

### Paso 1: Configurar escena y UI (`Canvas`, `Slider`, `TMP` y botones)

1. Crea la escena `PatronObserver.unity` con `Main Camera`, `Directional Light`, un `Plane` y un objeto **`Player`** con un **`AudioSource`** (*Play On Awake* desactivado).
2. Crea un `Canvas` llamado **`UI`** (con su `EventSystem`) y añade dentro:
   - **`HealthBar` (`Slider`):** Desmarca `Interactable` y elimina `Handle Slide Area`.
     - En **`Fill Area`**: pon `Left = 0`, `Right = 0`, `Top = 0`, `Bottom = 0`.
     - En **`Fill`**: pon `Width = 0` para que la barra cubra exactamente de `0%` a `100%` sin márgenes residuales.
   - **`HealthText` (`TextMeshProUGUI`):** Texto inicial `100 / 100`.
   - **`BtnTakeDamage` y `BtnHeal` (`Button - TMP`):** Botones para dañar (`-20`) y curar (`+15`).
   - **`GameOverPanel` (`Panel` + `TMP`):** Texto `GAME OVER`, **desactivado por defecto**.
3. Crea tres objetos vacíos en la jerarquía: **`UIPresenter`**, **`AudioObserver`** y **`FeedbackObserver`**.

---

### Paso 2: Crear el `Model / Publisher` (`PlayerHealth.cs`)

Gestiona la salud, lee el teclado con el nuevo `Input System` (`Keyboard.current`) y dispara los 4 eventos `Action`.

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

### Paso 3: Implementar la `View` pasiva (`HealthView.cs`) y el `Presenter` (`HealthPresenter.cs`)

- **`HealthView.cs`:** Solo dibuja datos (`RenderHealth`, `ShowGameOver`) y reenvía clics (`OnDamageButtonClicked`, `OnHealButtonClicked`).
- **`HealthPresenter.cs`:** Une `PlayerHealth` y `HealthView` suscribiéndose en `OnEnable` y desuscribiéndose en `OnDisable`.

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

    public void ShowGameOver(bool isVisible) => gameOverPanel.SetActive(isVisible);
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

### Paso 4: Implementar los `Observers` independientes (`AudioFeedbackObserver.cs` y `CameraAndLogObserver.cs`)

- **`AudioFeedbackObserver.cs`:** Reproduce efectos de sonido con `PlayOneShot` en daño, curación y muerte.
- **`CameraAndLogObserver.cs`:** Sacude la cámara con una corrutina, registra cada golpe en consola y desbloquea el logro al 3.er impacto.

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

### Paso 5: Conectar referencias en el Inspector y ejecutar

| Objeto en Jerarquía | Script | Conexiones en el Inspector |
| :--- | :--- | :--- |
| **`Player`** | `PlayerHealth` | `Max Health = 100` (incluye componente `AudioSource`). |
| **`UI`** *(Canvas)* | `HealthView` | `HealthBar`, `HealthText`, `GameOverPanel`, `BtnTakeDamage`, `BtnHeal`. |
| **`UIPresenter`** | `HealthPresenter` | `Model = Player` · `View = UI`. |
| **`AudioObserver`** | `AudioFeedbackObserver` | `Player Health = Player` · `Audio Source = Player` · Clips: `Damage.mp3`, `Heal.mp3`, `Dead.mp3`. |
| **`FeedbackObserver`** | `CameraAndLogObserver` | `Player Health = Player` · `Camera Transform = Main Camera` (`0.15s`, `0.2`). |

Pulsa **Play** en Unity para probar la escena.

---

## Controles y Pruebas de Verificación

### Controles de Prueba

| Entrada | Acción | Resultado |
| :--- | :--- | :--- |
| Tecla **`D`** o **`BtnTakeDamage`** | `-20 HP` | Baja la barra, suena `Damage.mp3`, vibra la cámara y registra el golpe en consola. |
| Tecla **`H`** o **`BtnHeal`** | `+15 HP` | Sube la barra (hasta `100`, si sigue vivo) y suena `Heal.mp3`. |
| **3 impactos acumulados** | Logro | Consola muestra `[Logro Desbloqueado] ¡Sobreviviente! Has resistido 3 impactos.` |
| **Llegar a `0 HP`** | Muerte | Se activa `GameOverPanel`, suena `Dead.mp3` y se bloquean nuevas acciones. |

### Prueba de Desacoplamiento (En Tiempo de Ejecución)

Con el juego en modo **Play**, desactiva uno por uno los objetos suscriptores en la jerarquía y pulsa **`D`** / **`H`**:

1. **Apagar `AudioObserver`:** Se silencian los sonidos, pero UI, cámara y consola siguen funcionando.
2. **Apagar `FeedbackObserver`:** Se detienen el *camera shake* y los logs, pero la UI sigue respondiendo.
3. **Apagar `UIPresenter`:** La barra deja de actualizarse, pero `PlayerHealth` sigue procesando daño y curación **sin lanzar ningún `NullReferenceException`**.
4. **Volver a encenderlos:** `OnEnable()` los reconecta al instante y retoman su función en el siguiente evento.
