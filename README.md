<p align="center">
  <img src="assets/app-icon.png" alt="Logo de Unique Dualsense 9irdev" width="112" />
</p>

# Unique Dualsense 9irdev (Windows) · v1.6.0

Aplicación nativa, ligera y sin dependencias externas para Windows (compilada sobre .NET Framework 4.8) pensada para gestionar mandos **Sony DualSense / DualSense Edge** por **Bluetooth** y **USB**.

## Novedades en v1.6.0

- **Perfil binario cifrado (`.ds9profile`) e inmutable automáticamente**:
  - Los perfiles ya no se guardan en JSON plano ni se sobrescriben al abrir la app, seleccionar un mando o conectar por HID/Bluetooth: se almacenan en **`profiles.ds9profile`** dentro de un contenedor binario **DPAPI (`CurrentUser`) + HMAC-SHA256** (`DS9P`) con atributo de solo lectura (`ReadOnly`).
  - Migración automática y segura desde `config.json` previo (creando copia en `backups\` y eliminando el JSON plano heredado).
  - La selección del último mando activo (`LastSelectedMac`) se guarda aparte en el Registro de Windows (`HKCU\Software\DualSenseHub`) para no tocar jamás tu archivo de perfil.
- **Blindaje del color del touchpad al cambiar entre PS4 y PS5**:
  - `ApplyEmulationMode` reimpone inmediatamente el color elegido (y refuerza a `350 ms`, `900 ms` y `1800 ms`) tras cambiar entre **Nativo PS5**, **PlayStation (DS4)** y **Xbox 360** o liberar HidHide.
  - Keep-alive automático no bloqueante para color fijo (`Solid`) cada `1.5 s` y corrección en `SetRumble` para jamás revertir al azul predeterminado.
- **Incluye todas las mejoras previas (`v1.5.x`)**:
  - Botón global permanente para deshabilitar la vibración en juegos, corrección `valid_flag2` + máscara de LEDs de jugador, arquitectura asíncrona sin bloqueos (`0–7 ms` UI) y arcoíris sincronizado con LEDs de las patas.

## Características principales

- **Sección global `Buscar mandos`** en el panel lateral izquierdo (fuera de los mandos): escaneo Bluetooth Classic, reconexión de mandos desemparejados guardados y escucha automática de emparejamiento entrante.
- **Modo de juego con ViGEmBus + HidHide automático** (`Jugar`): **Nativo PS5**, **PlayStation (DS4)** y **Xbox 360** con HidHide automático (cero doble mando) y reenvío de vibración.
- **Identificación única por MAC de fábrica (`BD_ADDR`)**: distingue cada mando incluso alternando Bluetooth y USB, aplicando automáticamente nombre, luces y gatillos al conectar.
- **Control total de luces y calibración perceptual** (`Luces`): vista previa vectorial en directo, barra de tono continua, ajuste fino RGB colapsable con calibración perceptual (evita el tinte azulado en morados/magentas), 5 LEDs inferiores y LED Mute.
- **Gatillos adaptativos L2 / R2 y vibración** (`Gatillos`): modos Apagado, Continuo, Disparo y Vibración (sincronizados o independientes) + prueba de motores.
- **Monitor en vivo** (`Monitor`): batería en tiempo real, firmware, audio jack 3.5 mm / mic, sticks, gatillos, touchpad multitáctil e IMU.
- **Seguridad y permisos**: manifiesto `requireAdministrator` desde el inicio (`C:\Program Files\DualSenseHub`), Anti-DLL Hijacking (`System32`), verificación Authenticode antes de lanzar `HidHideCLI.exe`, perfil binario cifrado DPAPI + HMAC-SHA256 (`profiles.ds9profile`, solo lectura entre guardados explícitos), bloqueo de enlaces simbólicos (`ReparsePoint`) y tarea programada `/RL HIGHEST`.

## Instalación y descarga

Descarga **`UniqueDualsense9irdev-Setup-v1.6.0.exe`** desde la sección **Releases** del repositorio y ejecútalo en Windows.

- **Carpeta de perfiles configurable**: por defecto en `%APPDATA%\DualSenseHub` (editable en **Ajustes y carpeta de perfiles**).
- **Actualizaciones seguras**: migra y conserva intactos tus perfiles previos, reemplaza automáticamente el binario previo y genera respaldo en `backups\` antes de migrar versiones.

## Compilación local

```powershell
.\build.ps1
```

Genera en `dist\`:
- `dist\UniqueDualsense9irdev.exe`
- `dist\UniqueDualsense9irdev-Setup-v1.6.0.exe`

## Notas Bluetooth vs USB

- Por **Bluetooth** funcionan todas las luces (Lightbar RGB, Player LEDs, Mute LED), vibración clásica L/R, gatillos adaptativos, telemetría completa y apagado remoto desde la app.
- El altavoz integrado del mando, el jack de auriculares 3.5 mm, el micrófono y la háptica HD PCM requieren conexión por **cable USB**.
