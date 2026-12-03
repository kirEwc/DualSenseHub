<p align="center">
  <img src="assets/app-icon.png" alt="Logo de Unique Dualsense 9irdev" width="112" />
</p>

# Unique Dualsense 9irdev (Windows) · v1.6.1

Aplicación nativa, ligera y sin dependencias externas para Windows (compilada sobre .NET Framework 4.8) pensada para gestionar mandos **Sony DualSense / DualSense Edge** por **Bluetooth** y **USB**.

## Novedades en v1.6.1

- **Reconciliación completa de HidHide (cero mandos duplicados ni dispositivos residuales)**:
  - Oculta **tanto el nodo hijo (`HID\...`) como el nodo padre/contenedor (`BTHENUM\...` / `USB\...`)** de cada DualSense físico en modo **PlayStation (DS4)** o **Xbox 360** usando `CfgMgr32` + `HidHideCLI --dev-gaming` / `--dev-list`.
  - Al cambiar entre **Nativo PS5 ↔ PlayStation (DS4) ↔ Xbox 360**, cambiar entre varios mandos conectados o desconectar/cerrar la app, reconcilia automáticamente toda la lista de HidHide: desoculta los mandos físicos que pasan a Nativo PS5, limpia IDs antiguos/huérfanos y garantiza que los mandos virtuales de ViGEm (`DS4` / `Xbox 360`) permanezcan siempre visibles.
- **Incluye todas las mejoras de v1.6.0 y v1.5.x**:
  - **Perfil binario cifrado (`.ds9profile`)** con DPAPI + HMAC-SHA256 en modo solo lectura sin sobrescrituras automáticas.
  - **Blindaje del color del touchpad** al cambiar entre modos PS4/PS5, botón global para deshabilitar vibración en juegos, corrección `valid_flag2`, arquitectura asíncrona sin bloqueos y arcoíris sincronizado con LEDs de las patas.

## Características principales

- **Sección global `Buscar mandos`** en el panel lateral izquierdo (fuera de los mandos): escaneo Bluetooth Classic, reconexión de mandos desemparejados guardados y escucha automática de emparejamiento entrante.
- **Modo de juego con ViGEmBus + HidHide automático** (`Jugar`): **Nativo PS5**, **PlayStation (DS4)** y **Xbox 360** con HidHide automático (cero doble mando) y reenvío de vibración.
- **Identificación única por MAC de fábrica (`BD_ADDR`)**: distingue cada mando incluso alternando Bluetooth y USB, aplicando automáticamente nombre, luces y gatillos al conectar.
- **Control total de luces y calibración perceptual** (`Luces`): vista previa vectorial en directo, barra de tono continua, ajuste fino RGB colapsable con calibración perceptual (evita el tinte azulado en morados/magentas), 5 LEDs inferiores y LED Mute.
- **Gatillos adaptativos L2 / R2 y vibración** (`Gatillos`): modos Apagado, Continuo, Disparo y Vibración (sincronizados o independientes) + prueba de motores.
- **Monitor en vivo** (`Monitor`): batería en tiempo real, firmware, audio jack 3.5 mm / mic, sticks, gatillos, touchpad multitáctil e IMU.
- **Seguridad y permisos**: manifiesto `requireAdministrator` desde el inicio (`C:\Program Files\DualSenseHub`), Anti-DLL Hijacking (`System32`), verificación Authenticode antes de lanzar `HidHideCLI.exe`, perfil binario cifrado DPAPI + HMAC-SHA256 (`profiles.ds9profile`, solo lectura entre guardados explícitos), bloqueo de enlaces simbólicos (`ReparsePoint`) y tarea programada `/RL HIGHEST`.

## Instalación y descarga

Descarga **`UniqueDualsense9irdev-Setup-v1.6.1.exe`** desde la sección **Releases** del repositorio y ejecútalo en Windows.

- **Carpeta de perfiles configurable**: por defecto en `%APPDATA%\DualSenseHub` (editable en **Ajustes y carpeta de perfiles**).
- **Actualizaciones seguras**: migra y conserva intactos tus perfiles previos, reemplaza automáticamente el binario previo y genera respaldo en `backups\` antes de migrar versiones.

## Compilación local

```powershell
.\build.ps1
```

Genera en `dist\`:
- `dist\UniqueDualsense9irdev.exe`
- `dist\UniqueDualsense9irdev-Setup-v1.6.1.exe`

## Notas Bluetooth vs USB

- Por **Bluetooth** funcionan todas las luces (Lightbar RGB, Player LEDs, Mute LED), vibración clásica L/R, gatillos adaptativos, telemetría completa y apagado remoto desde la app.
- El altavoz integrado del mando, el jack de auriculares 3.5 mm, el micrófono y la háptica HD PCM requieren conexión por **cable USB**.
