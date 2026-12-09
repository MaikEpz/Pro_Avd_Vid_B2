# Arquitectura Base del Juego — Bloque 2 (Tema 2.1)

Guía técnica paso a paso para aplicar el **Tema 2.1: Arquitectura Base del Juego (Scriptable Objects, Patrones de Diseño y Gestión de Objetos)** sobre este proyecto de Unity (`Unity 6` / `6000.6.6f1`, URP), sentando las bases estructurales y de datos antes de pasar a la lógica multijugador.

---

## 1. Diagnóstico del Estado Actual

El proyecto cuenta actualmente con dos módulos desarrollados en el Bloque 1:

- **Tarea 3 (`Assets/Scripts/Tarea 3/`) — Combate con arco y VFX:**
  - `Bow.cs`, `Projectile.cs`
  - `ProjectilePool.cs`, `ImpactEffectPool.cs`, `BleedingEffectPool.cs`
  - `ImpactEffect.cs`, `BleedingEffect.cs`
- **Tarea 4 (`Assets/Scripts/Tarea 4/`) — Salas, Enemigos, Recogibles y GameManager:**
  - `GameManager.cs`
  - `Enemy.cs`, `EnemyType.cs`, `EnemyFactory.cs`, `EnemyFactoryEntry.cs`, `EnemyPool.cs`, `EnemySpawner.cs`, `ActiveSpawnRoom.cs`
  - `Collectible.cs`, `CollectibleType.cs`, `CollectibleFactory.cs`, `CollectibleFactoryEntry.cs`, `CollectiblePool.cs`, `CollectibleSpawner.cs`, `ActiveCollectibleRoom.cs`
  - Scripts heredados sin pool: `Coin.cs`, `SilverCoin.cs`, `Trophy.cs`

### Problemas arquitectónicos que vamos a resolver

| Área | Situación actual | Problema al escalar / pasar a multijugador |
| :--- | :--- | :--- |
| **Datos** | `speed`, `lifeTime`, `shootInterval`, `seconds` y offsets (`0.03f`, `0.15f`) viven en cada `MonoBehaviour` o hardcodeados. `Enemy` no tiene estadísticas (vida, daño, velocidad). | Cada instancia duplica datos en memoria; balancear valores obliga a editar prefabs o código. |
| **Pools** | 3 pools en Tarea 3 (`ObjectPool<T>` + Singleton) y 2 pools en Tarea 4 (`Queue<T>` manual sin prewarm ni `maxSize`, con `queue.Contains()` en $O(n)$). | Código repetido en 5 clases y comportamiento inconsistente entre pools. |
| **Factories** | `EnemyFactory` y `CollectibleFactory` usan clases auxiliares `EnemyFactoryEntry` y `CollectibleFactoryEntry` casi idénticas. | Duplicación de código y falta de inyección de estadísticas al instanciar. |
| **VFX** | `ImpactEffect` y `BleedingEffect` son copias casi exactas que dependen de singletons separados. | Agregar un nuevo efecto requiere duplicar 2 scripts cada vez. |
| **Acoplamiento** | `Collectible` tiene un `switch` que llama directo a `GameManager.Instance`. `Projectile` llama directo a 3 singletons y no daña a `Enemy`. | Difícil conectar UI, audio, nuevos tipos de ítems o autoridad de servidor. |
| **Ciclo de vida** | `Coin`, `SilverCoin` y `Trophy` siguen usando `Destroy(gameObject)`. Las salas no se pueden reiniciar ni limpiar. | Generación de basura en memoria (GC spikes) y estado inconsistente al reiniciar partidas. |
| **Estados** | `GameManager` solo guarda 3 contadores; `Enemy` solo desaparece al tocar `"Player"`. | No hay flujo de partida (`Menu`/`Lobby`/`Playing`/`GameOver`) ni comportamiento de enemigos. |

---

## 2. Arquitectura Objetivo y Estructura de Carpetas

Para no romper las escenas existentes (`Tarea3.unity` y `Tarea4.unity`) si se conservan como referencia del Bloque 1, se recomienda organizar la nueva arquitectura en carpetas modulares y una escena principal nueva (por ejemplo `Assets/Scenes/Bloque 2/MainGame.unity`):

```text
Assets/
├── ScriptableObjects/
│   ├── Enemies/           # GoblinData.asset, OrcData.asset, SkeletonData.asset, GolemData.asset
│   ├── Collectibles/      # GoldCoinData.asset, SilverCoinData.asset, TrophyData.asset
│   ├── Combat/            # StandardBowData.asset, ArrowData.asset
│   ├── VFX/               # ImpactSurfaceVfxData.asset, BleedingVfxData.asset
│   ├── Rooms/             # Room1WaveData.asset, Room2WaveData.asset
│   └── Events/            # OnCollectiblePicked.asset, OnEnemyDied.asset, OnGameStateChanged.asset, OnVfxRequested.asset
└── Scripts/
    ├── Core/
    │   ├── GameManager.cs
    │   ├── GameState.cs
    │   ├── IPoolable.cs
    │   ├── IDamageable.cs
    │   └── KeyedObjectPool.cs
    ├── Data/
    │   ├── EnemyDataSO.cs
    │   ├── CollectibleDataSO.cs
    │   ├── WeaponDataSO.cs
    │   ├── ProjectileDataSO.cs
    │   ├── VfxDataSO.cs
    │   └── RoomWaveDataSO.cs
    ├── Events/
    │   ├── GameEventChannelSO.cs
    │   ├── CollectibleEventChannelSO.cs
    │   ├── EnemyEventChannelSO.cs
    │   ├── GameStateEventChannelSO.cs
    │   └── VfxRequestEventChannelSO.cs
    ├── Combat/
    │   ├── Bow.cs
    │   ├── Projectile.cs
    │   ├── ProjectilePool.cs
    │   ├── PooledVfx.cs
    │   └── VfxPool.cs
    ├── Enemies/
    │   ├── Enemy.cs
    │   ├── EnemyType.cs
    │   ├── EnemyFactory.cs
    │   ├── EnemyPool.cs
    │   ├── EnemySpawner.cs
    │   └── EnemyStateMachine.cs
    ├── Collectibles/
    │   ├── Collectible.cs
    │   ├── CollectibleType.cs
    │   ├── CollectibleFactory.cs
    │   ├── CollectiblePool.cs
    │   └── CollectibleSpawner.cs
    └── Rooms/
        └── RoomController.cs
```

### Flujo general entre componentes

```mermaid
flowchart LR
    SO["ScriptableObjects<br/>(EnemyData, CollectibleData,<br/>WeaponData, ProjectileData, VfxData)"]
    Factory["Factories<br/>(EnemyFactory, CollectibleFactory)"]
    Pool["Pools Genéricos<br/>(KeyedObjectPool / ObjectPool)"]
    Entity["Entidades en Escena<br/>(Enemy, Collectible, Projectile, PooledVfx)"]
    Events["Event Channels SO<br/>(Observer)"]
    GM["GameManager<br/>(Singleton + State)"]
    UI["HUD / Audio / Red (Futuro)"]

    SO --> Factory
    SO --> Entity
    Factory --> Pool
    Pool --> Entity
    Entity --> Events
    Events --> GM
    Events --> UI
    Events --> Pool
```

---

## 3. Pilar 1: Scriptable Objects (Desacoplar Datos de la Lógica)

Los **Scriptable Objects** almacenan configuraciones inmutables compartidas por todas las instancias de un mismo tipo. Ningún objeto de escena modifica los valores del `ScriptableObject` en tiempo de ejecución; las instancias solo guardan su **estado mutable** (ej. `currentHealth`, `remainingTime`, `owner`).

### 3.1. `EnemyDataSO`
Reemplaza a `EnemyFactoryEntry.cs` y provee estadísticas reales a `Enemy.cs`.

- **Campos:**
  - `EnemyType type`
  - `string displayName`
  - `Enemy prefab`
  - `int maxHealth`
  - `float moveSpeed`
  - `float detectionRange`
  - `float attackRange`
  - `int damage`
  - `int scoreReward`
  - `int initialPoolSize`, `int maxPoolSize`
- **Assets a crear en Unity (`Create -> Game -> Data -> Enemy Data`):**
  - `GoblinData.asset` (rápido, poca vida)
  - `OrcData.asset` (equilibrado)
  - `SkeletonData.asset` (vida media, rápido)
  - `GolemData.asset` (lento, mucha vida y daño)

```csharp
[CreateAssetMenu(fileName = "EnemyData", menuName = "Game/Data/Enemy Data")]
public class EnemyDataSO : ScriptableObject
{
    [Header("Identidad y Prefab")]
    public EnemyType type;
    public string displayName;
    public Enemy prefab;

    [Header("Estadísticas")]
    [Min(1)] public int maxHealth = 100;
    [Min(0f)] public float moveSpeed = 3.5f;
    [Min(0f)] public float detectionRange = 10f;
    [Min(0f)] public float attackRange = 1.8f;
    [Min(0)] public int damage = 10;
    [Min(0)] public int scoreReward = 50;

    [Header("Object Pool")]
    [Min(1)] public int initialPoolSize = 5;
    [Min(1)] public int maxPoolSize = 20;
}
```

### 3.2. `CollectibleDataSO`
Reemplaza a `CollectibleFactoryEntry.cs` y elimina el `switch (collectibleType)` de `Collectible.cs`.

- **Campos:**
  - `CollectibleType type`
  - `string displayName`
  - `Collectible prefab`
  - `int scoreValue` (ej. Plata = 10, Oro = 50, Trofeo = 200)
  - `VfxDataSO pickupVfx` *(opcional)*
  - `AudioClip pickupSfx` *(opcional)*
  - `int initialPoolSize`, `int maxPoolSize`
- **Assets a crear:** `GoldCoinData.asset`, `SilverCoinData.asset`, `TrophyData.asset`.

### 3.3. `VfxDataSO`
Unifica `ImpactEffect` y `BleedingEffect` en un solo tipo de recurso configurable por datos.

- **Campos:**
  - `VfxType type` (`ImpactSurface`, `Bleeding`, etc.)
  - `PooledVfx prefab`
  - `float minDuration` (los actuales `seconds = 0.5f`)
  - `float normalOffset` (los actuales `0.03f` para superficie y `0.15f` para sangre)
  - `int initialPoolSize`, `int maxPoolSize`
- **Assets a crear:** `ImpactSurfaceVfxData.asset`, `BleedingVfxData.asset`.

### 3.4. `ProjectileDataSO` y `WeaponDataSO`
Separan la configuración del arma y del proyectil de `Bow.cs` y `Projectile.cs`.

- **`ProjectileDataSO`:**
  - `Projectile prefab`
  - `float speed` (`15f`)
  - `float lifeTime` (`3f`)
  - `int damage` (`25`)
  - `VfxDataSO surfaceImpactVfx`
  - `VfxDataSO enemyImpactVfx`
  - `int initialPoolSize`, `int maxPoolSize`
- **`WeaponDataSO`:**
  - `string weaponName`
  - `float shootInterval` (`0.1f`)
  - `ProjectileDataSO projectileData`
  - `float damageMultiplier` (`1f`)
- **Assets a crear:** `ArrowData.asset`, `StandardBowData.asset`.

### 3.5. `RoomWaveDataSO` *(Opcional pero recomendado)*
Define qué enemigos y qué recogibles genera una sala sin tener que configurar múltiples `Spawner` independientes por tipo.

- **Campos:**
  - Lista de entradas `(EnemyDataSO enemyData, int count)`
  - Lista de entradas `(CollectibleDataSO collectibleData, int count)`

---

## 4. Pilar 2: Patrones de Diseño

### 4.1. Interfaces Base (`IPoolable` e `IDamageable`)
Antes de refactorizar los pools y el combate, define dos contratos simples:

```csharp
public interface IPoolable
{
    void OnSpawned();
    void OnDespawned();
}

public interface IDamageable
{
    bool IsAlive { get; }
    void TakeDamage(int amount, Transform attacker);
}
```

- **`Enemy`** implementa `IPoolable` e `IDamageable`.
- **`Collectible`**, **`Projectile`** y **`PooledVfx`** implementan `IPoolable`.
- Así `Projectile` deja de depender de `CompareTag("Enemy")` para aplicar daño: comprueba `other.TryGetComponent<IDamageable>(out var target)` (o en el padre) y llama a `target.TakeDamage(data.damage, owner)`.

### 4.2. Object Pool Genérico + Factory (Unificando Tarea 3 y Tarea 4)
En lugar de mantener 5 implementaciones distintas de pools:

1. **Crea `KeyedObjectPool<TKey, TItem>`** (donde `TItem : Component, IPoolable`) basado en `UnityEngine.Pool.ObjectPool<TItem>`:
   - Administra un `Dictionary<TKey, ObjectPool<TItem>>`.
   - Expone `RegisterPool(TKey key, Func<TItem> createFunc, int initialSize, int maxSize)` con **prewarm automático**.
   - Expone `Get(TKey key)` (invoca `item.OnSpawned()`) y `Release(TKey key, TItem item)` (invoca `item.OnDespawned()`).
   - Incluye `ClearAll()` para liberar todo limpiamente en `OnDestroy()`.
   - Usa `collectionCheck: true` de Unity para detectar dobles devoluciones en desarrollo sin usar `queue.Contains()` ($O(n)$).
2. **Actualiza `EnemyFactory` y `CollectibleFactory`:**
   - Reciben `List<EnemyDataSO>` / `List<CollectibleDataSO>` en el Inspector.
   - Eliminan `EnemyFactoryEntry.cs` y `CollectibleFactoryEntry.cs`.
   - Validan duplicados y prefabs en `Awake()`, y exponen acceso a la metadata (`EnemyDataSO`, `CollectibleDataSO`) para que el Pool haga el prewarm con `initialPoolSize` y `maxPoolSize`.
3. **Unifica `ImpactEffectPool` y `BleedingEffectPool` en `VfxPool`:**
   - Usa `KeyedObjectPool<VfxType, PooledVfx>` alimentado con `List<VfxDataSO>`.
   - `ImpactEffect.cs` y `BleedingEffect.cs` se reemplazan por un único `PooledVfx.cs` que recibe su `VfxDataSO` y un callback `Action<PooledVfx>` (o referencia al pool) para devolverse al terminar sus partículas.

### 4.3. Observer (Canales de Eventos con Scriptable Objects)
Desacopla totalmente emisores y receptores mediante `ScriptableObject` de eventos (Event Channels):

```csharp
public abstract class GameEventChannelSO<T> : ScriptableObject
{
    public event Action<T> OnEventRaised;
    public void Raise(T value) => OnEventRaised?.Invoke(value);
}
```

Canales concretos a crear:
1. **`CollectibleEventChannelSO` (`CollectibleDataSO`):**
   - **Emite:** `Collectible` al ser recogido por el jugador.
   - **Escuchan:** `GameManager` (incrementa contador y puntaje según `data.type` y `data.scoreValue`), futuro HUD (actualiza texto en pantalla), futuro AudioManager.
2. **`EnemyEventChannelSO` (`EnemyDataSO`):**
   - **Emite:** `Enemy` al morir (`currentHealth <= 0`).
   - **Escuchan:** `GameManager` (suma `data.scoreReward` y lleva conteo de enemigos derrotados), `RoomController` (verifica si la sala fue limpiada).
3. **`VfxRequestEventChannelSO` (`VfxRequest` struct con `VfxDataSO`, `Vector3 position`, `Quaternion rotation`):**
   - **Emite:** `Projectile` al impactar superficie o enemigo (y `Collectible` al recogerse).
   - **Escucha:** `VfxPool`, que obtiene el VFX correspondiente y lo reproduce. Así `Projectile` **no necesita conocer ningún pool de efectos**.
4. **`GameStateEventChannelSO` (`GameState`):**
   - **Emite:** `GameManager` cuando cambia el estado del juego.
   - **Escuchan:** `Bow` (habilita/deshabilita disparo), `Enemy` (pausa IA), UI (muestra/oculta paneles).

> **Regla crítica de Observer:** Todo componente que se suscriba en `OnEnable()` **debe** desuscribirse en `OnDisable()` para evitar referencias fantasma y errores tras recargar escenas.

### 4.4. State (Máquina de Estados)

#### A. Estados globales en `GameManager`
Define el enum `GameState`:
- `MainMenu`: Juego sin iniciar.
- `Lobby`: Sala de espera (base directa para multijugador).
- `Playing`: Combate, movimiento y spawners activos.
- `Paused`: Juego pausado (`Time.timeScale = 0` en singleplayer; menú en multiplayer).
- `Victory` / `GameOver`: Fin de partida con opción de reinicio limpio.

`GameManager` centraliza la transición mediante `ChangeState(GameState newState)`, evita transiciones duplicadas y notifica vía `GameStateEventChannelSO`.

#### B. Estados locales en `Enemy`
Añade una máquina de estados sencilla (`EnemyStateMachine` o enum + lógica modular por estado):
- **`Idle`**: Espera hasta que un jugador entre en `data.detectionRange`.
- **`Chase`**: Se mueve hacia el jugador objetivo usando `data.moveSpeed`.
- **`Attack`**: Cuando está dentro de `data.attackRange`, aplica `data.damage` con cooldown.
- **`Dead`**: Desactiva collider, dispara `OnEnemyDied`, y se devuelve al `EnemyPool`.

Al reciclar el enemigo desde el pool, `OnSpawned()` siempre lo devuelve al estado `Idle` con `currentHealth = data.maxHealth`.

### 4.5. Singleton (Uso controlado)
- **Mantener Singleton solo en:** `GameManager` (coordinador global de estado y puntuación).
- **Eliminar Singleton de:** `ProjectilePool`, `ImpactEffectPool` y `BleedingEffectPool`.
- **Usar Inyección de Dependencias por Inspector** (referencias `[SerializeField]`):
  - `Bow` recibe `WeaponDataSO` y `ProjectilePool`.
  - `EnemySpawner` recibe `EnemyPool`.
  - `CollectibleSpawner` recibe `CollectiblePool`.
  - `VfxPool` se conecta por `VfxRequestEventChannelSO` (ni siquiera requiere referencia directa desde `Projectile`).

---

## 5. Pilar 3: Gestión de Objetos (Ciclo de Vida Completo)

Cada objeto reutilizable debe cumplir estrictamente las 5 fases del ciclo de vida para mantener FPS estables y cero picos de Garbage Collector durante el gameplay:

```mermaid
stateDiagram-v2
    [*] --> Prewarm: Awake() - Instantiate desactivado
    Prewarm --> EnPool: Release inicial
    EnPool --> Activo: Get() -> Initialize() + OnSpawned()
    Activo --> Limpieza: Fin de vida / Muerte / Recogida
    Limpieza --> EnPool: OnDespawned() -> Reset + SetActive(false)
    EnPool --> Destruido: OnDestroy() escena -> pool.Clear()
    Destruido --> [*]
```

### Checklist de limpieza y ciclo de vida en este proyecto

1. **Eliminar los `Destroy(gameObject)` durante la partida:**
   - Retirar `Coin.cs`, `SilverCoin.cs` y `Trophy.cs` y asegurar que todos los prefabs (`MonedaOro`, `MonedaPlata`, `Trofeo`, `Recogible*`) usen únicamente `Collectible.cs` gestionado por `CollectiblePool`.
2. **Prewarm al inicio de escena:**
   - Todos los pools (`ProjectilePool`, `VfxPool`, `EnemyPool`, `CollectiblePool`) crean sus instancias iniciales (`initialPoolSize`) en `Awake()` desactivadas y organizadas bajo contenedores hijos del pool.
3. **Reset determinista en `OnSpawned()` y `OnDespawned()`:**
   - **`Projectile`:**
     - Resetear `remainingTime = data.lifeTime`, `flying = true`, `owner = shooter`.
     - Resetear físicas del `Rigidbody`: `body.linearVelocity = Vector3.zero` y `body.angularVelocity = Vector3.zero` (API de Unity 6).
     - En `OnDespawned()`: `flying = false`, `owner = null`.
   - **`Enemy`:**
     - En `OnSpawned()`: `currentHealth = data.maxHealth`, `isAlive = true`, habilitar `Collider`, estado inicial `Idle`, limpiar objetivo actual.
     - En `OnDespawned()`: detener corrutinas (`StopAllCoroutines()`), desactivar `Collider`, limpiar referencias de objetivo.
   - **`PooledVfx`:**
     - En `OnSpawned()`: `StopAllCoroutines()`, limpiar y reproducir todos los `ParticleSystem` con `ParticleSystemStopBehavior.StopEmittingAndClear`.
     - En `OnDespawned()`: `StopAllCoroutines()`, detener y limpiar partículas para no dejar residuos visuales al reutilizarse.
   - **`Collectible`:**
     - Usar un flag booleano `isCollected` (reset en `OnSpawned()`) para impedir doble recogida en el mismo frame antes de volver al pool.
4. **Control de devolución segura (sin doble `Release`):**
   - Cada entidad guarda un booleano `isInPool` (o usa `UnityEngine.Pool.ObjectPool<T>` con `collectionCheck: true`) para garantizar que nunca se devuelva dos veces al pool (por ejemplo, si una flecha choca con dos colliders en el mismo `FixedUpdate`).
5. **Unificar y hacer reiniciables las Salas (`RoomController`):**
   - Fusionar `ActiveSpawnRoom.cs` y `ActiveCollectibleRoom.cs` en `RoomController.cs`.
   - Guardar referencia a los enemigos y recogibles activos generados por la sala para poder llamar a `ResetRoom()` al reiniciar la partida (devolviendo todos los objetos vivos a sus pools y poniendo `active = false`).
6. **Destrucción controlada al salir de escena:**
   - En `OnDestroy()` de cada pool: llamar a `ClearAll()` para destruir las instancias retenidas.
   - En `OnDisable()` de cada listener: desuscribirse de todos los `EventChannelSO`.

---

## 6. Cómo Esto Prepara el Proyecto para Multijugador

Este bloque se construye antes de red por tres razones concretas que ya quedan resueltas con la arquitectura anterior:

1. **Separación de datos estáticos vs. estado sincronizado:**
   - Nunca se serializa ni se envía un `ScriptableObject` por la red. El servidor solo envía el identificador (`EnemyType`, `CollectibleType`, `VfxType`) y cada cliente lee su `ScriptableObject` local (vida máxima, velocidad, prefab, partículas).
2. **Spawning y pooling compatibles con red:**
   - Al centralizar toda creación en `Factory` + `Pool`, integrar después **Netcode for GameObjects** (por ejemplo mediante `INetworkPrefabInstanceHandler`) solo requiere conectar el handler de red al pool existente, sin reescribir `Bow`, `Enemy` ni `Collectible`.
3. **Soporte para múltiples jugadores:**
   - Al dejar de depender de un único `"Player"` hardcodeado y usar interfaces (`IDamageable`), eventos (`EventChannelSO`) y un identificador de atacante/dueño (`owner` / futuro `clientId`), el sistema de disparos, puntuación y salas podrá distinguir qué jugador disparó o recogió cada objeto.

---

## 7. Plan de Implementación Paso a Paso (Checklist)

Sigue este orden para migrar de forma incremental y probar cada bloque sin romper el proyecto:

- [ ] **Paso 1 — Base de interfaces y eventos:**
  - Crear `IPoolable.cs`, `IDamageable.cs`, `GameState.cs` y `GameEventChannelSO.cs` junto a los 4 canales concretos (`CollectibleEventChannelSO`, `EnemyEventChannelSO`, `VfxRequestEventChannelSO`, `GameStateEventChannelSO`).
  - Crear los `.asset` de los canales en `Assets/ScriptableObjects/Events/`.
- [ ] **Paso 2 — Scriptable Objects de datos:**
  - Crear `EnemyDataSO`, `CollectibleDataSO`, `WeaponDataSO`, `ProjectileDataSO`, `VfxDataSO` (y opcionalmente `RoomWaveDataSO`).
  - Crear los `.asset` de todos los enemigos, recogibles, arco, flecha y VFX, y asignarles sus prefabs y valores.
- [ ] **Paso 3 — Pool genérico y unificación de VFX:**
  - Implementar `KeyedObjectPool<TKey, TItem>`.
  - Crear `PooledVfx.cs` y `VfxPool.cs` suscrito a `VfxRequestEventChannelSO`.
  - Actualizar `ImpactEffectPrefab` y `BleedingEffectPrefab` para usar `PooledVfx`.
- [ ] **Paso 4 — Refactorización de Combate (`Bow` + `Projectile`):**
  - Migrar `Projectile.cs` y `ProjectilePool.cs` para usar `ProjectileDataSO`, `IPoolable`, `IDamageable`, reset de `Rigidbody` y disparo de `VfxRequestEventChannelSO`.
  - Migrar `Bow.cs` para usar `WeaponDataSO`, referencia inyectada a `ProjectilePool` y validar que `GameManager` esté en `GameState.Playing`.
- [ ] **Paso 5 — Refactorización de Enemigos:**
  - Actualizar `EnemyFactory.cs` y `EnemyPool.cs` para consumir `List<EnemyDataSO>` y `KeyedObjectPool<EnemyType, Enemy>`.
  - Actualizar `Enemy.cs` implementando `IPoolable` e `IDamageable`, añadiendo vida (`currentHealth`), FSM básica (`Idle`/`Chase`/`Attack`/`Dead`) y emisión de `EnemyEventChannelSO`.
  - Verificar que las flechas del arco ahora dañan y derrotan a los enemigos devolviéndolos al pool.
- [ ] **Paso 6 — Refactorización de Recogibles:**
  - Actualizar `CollectibleFactory.cs` y `CollectiblePool.cs` para consumir `List<CollectibleDataSO>` y `KeyedObjectPool<CollectibleType, Collectible>`.
  - Actualizar `Collectible.cs` para eliminar el `switch` y emitir `CollectibleEventChannelSO`.
  - Reemplazar cualquier uso restante de `Coin.cs`, `SilverCoin.cs` y `Trophy.cs` por `Collectible.cs`.
- [ ] **Paso 7 — `GameManager` con State + Observer y `RoomController`:**
  - Actualizar `GameManager.cs` para escuchar `CollectibleEventChannelSO` y `EnemyEventChannelSO`, gestionar `GameState` y emitir `GameStateEventChannelSO`.
  - Unificar `ActiveSpawnRoom` y `ActiveCollectibleRoom` en `RoomController.cs` con método `ResetRoom()`.
- [ ] **Paso 8 — Escena integrada y verificación:**
  - Armar la escena integrada (`MainGame.unity`) conectando combate + salas + enemigos + recogibles + `GameManager`.

---

## 8. Criterios de Verificación (Antes de Pasar a Multijugador)

Al terminar la implementación, valida lo siguiente en el Editor de Unity:

1. **Cero `Instantiate` / `Destroy` en gameplay:** Abrir el **Unity Profiler** (CPU / Memory -> GC Alloc), disparar múltiples flechas, derrotar enemigos y recoger monedas; confirmar que todos los objetos se activan/desactivan desde sus pools sin destruirse.
2. **Desacoplamiento de datos:** Cambiar `maxHealth` en `GoblinData.asset` o `speed` en `ArrowData.asset` desde el Inspector y verificar que el comportamiento cambia sin tocar ningún script ni prefab.
3. **Combate completo integrado:** Disparar a un enemigo genera el VFX de sangre en el punto de impacto, descuenta vida según `ArrowData.damage`, y al llegar a `0` el enemigo dispara el evento de muerte, suma puntos en `GameManager` y vuelve al pool.
4. **Reutilización limpia:** Al volver a generar un enemigo o proyectil reutilizado del pool, entra con vida completa, estado `Idle`, posición/rotación correcta y sin velocidades residuales ni efectos atascados.
5. **Reinicio sin fugas:** Reiniciar la sala o recargar la escena no produce `MissingReferenceException` ni eventos duplicados (verificando correcta desuscripción en `OnDisable` y limpieza en `OnDestroy`).
