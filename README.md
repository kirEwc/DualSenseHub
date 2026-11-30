<p align="center">
  <img src="assets/app-icon.png" alt="Logo de Unique Dualsense 9irdev" width="112" />
</p>

# Unique Dualsense 9irdev (Windows) · v1.5.2

Aplicación nativa, ligera y sin dependencias externas para Windows (compilada sobre .NET Framework 4.8) pensada para gestionar mandos **Sony DualSense / DualSense Edge** por **Bluetooth** y **USB**.

## Novedades en v1.5.2

- **Botón global para deshabilitar la vibración en juegos**:
  - Nuevo botón permanente en el panel lateral izquierdo (**`Vibración juegos: Activa` / `Vibración juegos: DESACTIVADA`**) y acceso rápido desde el menú de la bandeja del sistema (`Desactivar vibración en juegos`), con persistencia cifrada/firmada en `config.json` (`GlobalDisableGameRumble`).
  - Detiene de inmediato los motores al activarse y bloquea la vibración entrante de los juegos para todos los mandos conectados (además del interruptor por perfil en **Jugar**, que ahora también aplica al instante).
- **Incluye todas las mejoras de v1.5.0 y v1.5.1**:
  - **Corrección de protocolo para LEDs de jugador y `lightbar_setup`** (`valid_flag2` y máscara `PlayerLedsMask & 0x1F`).
  - **Arquitectura asíncrona sin bloqueos ni congelamientos** (descubrimiento HID optimizado, hilo dedicado para efectos dinámicos, envíos HidHide/HID asíncronos y caché/cooldown de rutas).
  - **Arcoíris sincronizado con LEDs de las patas (para mandos compatibles)**: calibración rápida en 2 clics, botón **Sincronizar ahora**, duración `1.0 s – 30.0 s`, desfase `0° – 359°`, invertir orden, modo de transición (`Continuo`, `Fundido colores`, `Por pasos`) y máscara de los 8 colores permitidos.

## Características principales

- **Sección global `Buscar mandos`** en el panel lateral izquierdo (fuera de los mandos): escaneo Bluetooth Classic, reconexión de mandos desemparejados guardados y escucha automática de emparejamiento entrante.
- **Modo de juego con ViGEmBus + HidHide automático** (`Jugar`): **Nativo PS5**, **PlayStation (DS4)** y **Xbox 360** con HidHide automático (cero doble mando) y reenvío de vibración.
- **Identificación única por MAC de fábrica (`BD_ADDR`)**: distingue cada mando incluso alternando Bluetooth y USB, aplicando automáticamente nombre, luces y gatillos al conectar.
- **Control total de luces y calibración perceptual** (`Luces`): vista previa vectorial en directo, barra de tono continua, ajuste fino RGB colapsable con calibración perceptual (evita el tinte azulado en morados/magentas), 5 LEDs inferiores y LED Mute.
- **Gatillos adaptativos L2 / R2 y vibración** (`Gatillos`): modos Apagado, Continuo, Disparo y Vibración (sincronizados o independientes) + prueba de motores.
- **Monitor en vivo** (`Monitor`): batería en tiempo real, firmware, audio jack 3.5 mm / mic, sticks, gatillos, touchpad multitáctil e IMU.
- **Seguridad y permisos**: manifiesto `requireAdministrator` desde el inicio (`C:\Program Files\DualSenseHub`), Anti-DLL Hijacking (`System32`), verificación Authenticode antes de lanzar `HidHideCLI.exe`, integridad `HMAC-SHA256 + DPAPI` en `config.json.hmac`, bloqueo de enlaces simbólicos (`ReparsePoint`) y tarea programada `/RL HIGHEST`.

## Instalación y descarga

Descarga **`UniqueDualsense9irdev-Setup-v1.5.2.exe`** desde la sección **Releases** del repositorio y ejecútalo en Windows.

- **Carpeta de perfiles configurable**: por defecto en `%APPDATA%\DualSenseHub` (editable en **Ajustes y carpeta de perfiles**).
- **Actualizaciones seguras**: conserva intacto tu `config.json`, reemplaza automáticamente el binario previo y genera respaldo en `backups\` antes de migrar versiones.

## Compilación local

```powershell
.\build.ps1
```

Genera en `dist\`:
- `dist\UniqueDualsense9irdev.exe`
- `dist\UniqueDualsense9irdev-Setup-v1.5.2.exe`

## Notas Bluetooth vs USB

- Por **Bluetooth** funcionan todas las luces (Lightbar RGB, Player LEDs, Mute LED), vibración clásica L/R, gatillos adaptativos, telemetría completa y apagado remoto desde la app.
- El altavoz integrado del mando, el jack de auriculares 3.5 mm, el micrófono y la háptica HD PCM requieren conexión por **cable USB**.
