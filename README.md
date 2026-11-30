# DualSense Hub (Windows) · v1.3.0

Aplicación nativa, ligera y sin dependencias externas para Windows (compilada sobre .NET Framework 4.8) pensada para gestionar mandos **Sony DualSense / DualSense Edge** por **Bluetooth** y **USB**.

## Novedades destacadas (v1.3.0)

- **Corrección crítica de estabilidad (Overlapped I/O)**: drenado seguro de IRPs cancelados con `CancelIoEx` + `GetOverlappedResult(..., true)`, buffers fijados (`GCHandle.Alloc`) y `NativeOverlapped` en memoria no gestionada, eliminando cierres inesperados (`AccessViolationException` / `ObjectDisposedException`) al usar ViGEmBus.
- **Navegación clara por capas**:
  - **Sección global `Buscar mandos`** en el panel lateral izquierdo (fuera de los mandos): escaneo Bluetooth Classic, reconexión de mandos desemparejados guardados y escucha automática de emparejamiento entrante.
  - **Vista de mando** con cabecera editable, batería a color en la esquina superior derecha del sidebar y sus **4 pestañas propias**: **`Jugar`**, **`Luces`**, **`Gatillos`** y **`Monitor`**.
- **Interfaz moderna GDI+**: tarjetas y botones redondeados (`RoundedCard`, `ModernButton`), switches tipo cápsula (`ModernToggle`), deslizadores suaves (`ModernSlider`), barras segmentadas (`ModernSegmented`), barra de tono continua (`ModernHueBar`) y vista previa en vivo del mando (`DualSenseHeroPreview`).

## Características principales

- **Modo de juego con ViGEmBus + HidHide automático** (`Jugar`):
  - **Nativo PS5**: deja tu DualSense real visible para juegos con soporte nativo de PS5.
  - **PlayStation (DS4)**: emula un DualShock 4 virtual con iconos PlayStation y oculta el DualSense físico automáticamente en HidHide (evita doble mando).
  - **Xbox 360**: emula un mando XInput universal compatible con todo el catálogo de PC y Game Pass, reenviando la vibración del juego al DualSense.
- **Identificación única por MAC de fábrica (`BD_ADDR`)**: distingue cada mando incluso alternando Bluetooth y USB, aplicando automáticamente nombre, luces y gatillos al conectar.
- **Control total de luces y calibración perceptual** (`Luces`):
  - Vista previa vectorial en directo del touchpad, 5 LEDs inferiores y LED Mute.
  - Barra de tono continua + ajuste fino RGB colapsable con calibración perceptual (evita el tinte azulado en morados y magentas).
  - Modos Color fijo, Respiración, Arcoíris o Según batería.
- **Gatillos adaptativos L2 / R2 y vibración** (`Gatillos`): modos Apagado, Continuo, Disparo y Vibración (sincronizados o independientes) + prueba de motores.
- **Monitor en vivo** (`Monitor`): batería en tiempo real, firmware, audio jack 3.5 mm / mic, sticks, gatillos, touchpad multitáctil e IMU.
- **Seguridad y permisos**:
  - Manifiesto `requireAdministrator` desde el inicio (`C:\Program Files\DualSenseHub`).
  - Anti-DLL Hijacking (`System32`), verificación Authenticode antes de lanzar `HidHideCLI.exe`, integridad `HMAC-SHA256 + DPAPI` en `config.json.hmac`, bloqueo de enlaces simbólicos (`ReparsePoint`) y tarea programada `/RL HIGHEST` para autoinicio.

## Instalación y descarga

Descarga **`DualSenseHub-Setup-v1.3.0.exe`** desde la sección **Releases** del repositorio y ejecútalo en Windows.

- **Carpeta de perfiles configurable**: por defecto en `%APPDATA%\DualSenseHub` (editable en **Ajustes y carpeta de perfiles**).
- **Actualizaciones seguras**: conserva intacto tu `config.json` y genera respaldo automático en `backups\` antes de migrar versiones.

## Compilación local

```powershell
.\build.ps1
```

Genera en `dist\`:
- `dist\DualSenseHub.exe`
- `dist\DualSenseHub-Setup-v1.3.0.exe`

## Notas Bluetooth vs USB

- Por **Bluetooth** funcionan todas las luces (Lightbar RGB, Player LEDs, Mute LED), vibración clásica L/R, gatillos adaptativos, telemetría completa y apagado remoto desde la app.
- El altavoz integrado del mando, el jack de auriculares 3.5 mm, el micrófono y la háptica HD PCM requieren conexión por **cable USB**.
