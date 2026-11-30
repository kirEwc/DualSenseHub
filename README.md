<p align="center">
  <img src="assets/app-icon.png" alt="Logo de Unique Dualsense 9irdev" width="112" />
</p>

# Unique Dualsense 9irdev (Windows) · v1.5.0

Aplicación nativa, ligera y sin dependencias externas para Windows (compilada sobre .NET Framework 4.8) pensada para gestionar mandos **Sony DualSense / DualSense Edge** por **Bluetooth** y **USB**.

## Novedades en v1.5.0

- **Arquitectura asíncrona sin bloqueos ni congelamientos**:
  - Descubrimiento HID optimizado (`EnumerateDualSensePaths` + `ProbeDualSenseDevice`) sin consultar Feature Reports bloqueantes (`0x09` / `0x20`) en el hilo principal ni reabrir dispositivos ya conectados o con timeout (cooldown de 30 s).
  - Escaneo periódico, aplicación de perfiles con coalescencia, cambios de modo HidHide/ViGEmBus y motor de efectos dinámicos (`25 FPS` en hilo dedicado) ejecutados completamente fuera del hilo de interfaz gráfica.
  - Optimización de repintado en telemetría y fuentes cacheadas en el listado lateral (`0–7 ms` máximos de frame UI frente a congelamientos de `5–10 s` previos).
- **Arcoíris sincronizado con LEDs de las patas (para mandos compatibles)**:
  - Opción activable por perfil dentro de **Luces → Arcoíris**: *Sincronizar arcoíris con LEDs de las patas (mandos compatibles)*.
  - Calibración rápida en **2 clics** (`1. Marcar inicio` → `2. Pulsa al volver al color inicial`) que mide automáticamente la duración exacta de una vuelta completa y alinea la fase en directo.
  - Botón **Sincronizar ahora**, duración de vuelta (`1.0 s – 30.0 s`), ajuste fino de fase (`0° – 359°`), invertir dirección, modo de transición (`Continuo`, `Fundido colores`, `Por pasos`) y selector individual de los **8 colores permitidos** (`Rojo`, `Naranja`, `Amarillo`, `Verde`, `Cian`, `Azul`, `Morado`, `Blanco`).

## Características principales

- **Sección global `Buscar mandos`** en el panel lateral izquierdo (fuera de los mandos): escaneo Bluetooth Classic, reconexión de mandos desemparejados guardados y escucha automática de emparejamiento entrante.
- **Modo de juego con ViGEmBus + HidHide automático** (`Jugar`): **Nativo PS5**, **PlayStation (DS4)** y **Xbox 360** con HidHide automático (cero doble mando) y reenvío de vibración.
- **Identificación única por MAC de fábrica (`BD_ADDR`)**: distingue cada mando incluso alternando Bluetooth y USB, aplicando automáticamente nombre, luces y gatillos al conectar.
- **Control total de luces y calibración perceptual** (`Luces`): vista previa vectorial en directo, barra de tono continua, ajuste fino RGB colapsable con calibración perceptual (evita el tinte azulado en morados/magentas), 5 LEDs inferiores y LED Mute.
- **Gatillos adaptativos L2 / R2 y vibración** (`Gatillos`): modos Apagado, Continuo, Disparo y Vibración (sincronizados o independientes) + prueba de motores.
- **Monitor en vivo** (`Monitor`): batería en tiempo real, firmware, audio jack 3.5 mm / mic, sticks, gatillos, touchpad multitáctil e IMU.
- **Seguridad y permisos**: manifiesto `requireAdministrator` desde el inicio (`C:\Program Files\DualSenseHub`), Anti-DLL Hijacking (`System32`), verificación Authenticode antes de lanzar `HidHideCLI.exe`, integridad `HMAC-SHA256 + DPAPI` en `config.json.hmac`, bloqueo de enlaces simbólicos (`ReparsePoint`) y tarea programada `/RL HIGHEST`.

## Instalación y descarga

Descarga **`UniqueDualsense9irdev-Setup-v1.5.0.exe`** desde la sección **Releases** del repositorio y ejecútalo en Windows.

- **Carpeta de perfiles configurable**: por defecto en `%APPDATA%\DualSenseHub` (editable en **Ajustes y carpeta de perfiles**).
- **Actualizaciones seguras**: conserva intacto tu `config.json`, reemplaza automáticamente el binario previo y genera respaldo en `backups\` antes de migrar versiones.

## Compilación local

```powershell
.\build.ps1
```

Genera en `dist\`:
- `dist\UniqueDualsense9irdev.exe`
- `dist\UniqueDualsense9irdev-Setup-v1.5.0.exe`

## Notas Bluetooth vs USB

- Por **Bluetooth** funcionan todas las luces (Lightbar RGB, Player LEDs, Mute LED), vibración clásica L/R, gatillos adaptativos, telemetría completa y apagado remoto desde la app.
- El altavoz integrado del mando, el jack de auriculares 3.5 mm, el micrófono y la háptica HD PCM requieren conexión por **cable USB**.
