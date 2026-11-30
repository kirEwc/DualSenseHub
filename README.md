<p align="center">
  <img src="assets/app-icon.png" alt="Logo de Unique Dualsense 9irdev" width="112" />
</p>

# Unique Dualsense 9irdev (Windows) · v1.4.0

Aplicación nativa, ligera y sin dependencias externas para Windows (compilada sobre .NET Framework 4.8) pensada para gestionar mandos **Sony DualSense / DualSense Edge** por **Bluetooth** y **USB**.

## Novedades en v1.4.0

- **Nuevo logo e icono nativo**: emblema oficial de **Unique Dualsense 9irdev** (`assets/app-icon.ico` multi-resolución y `assets/app-icon.png`) integrado en el ejecutable, barra de tareas, bandeja del sistema, barra lateral, instalador y accesos directos.
- **Rebranding sin pérdida de datos**: mantiene intactos tus perfiles previos (`%APPDATA%\DualSenseHub\config.json`), clave HMAC-DPAPI y migración limpia de ejecutables y accesos directos al actualizar.
- **Auditoría visual completa**:
  - Scrollbars verticales GDI+ oscuros (`DarkScrollPanel`) sin barras blancas nativas ni scrollbars horizontales incluso en tamaño mínimo (`980×650`).
  - Direcciones MAC visibles completas en el panel lateral (`284 px`), contraste mejorado (`TextMuted` accesible), tarjetas y cabecera alineadas en rejilla derecha unificada.
  - Barra de batería estilo pila con indicador `"Sin señal"`, etiquetas centradas en `Monitor`, pista uniforme en sliders RGB, menús contextuales oscuros (`DarkMenuRenderer`) y vista previa DualSense refinada (`DualSenseHeroPreview`).
  - Asignación resiliente de `SerialNo` en `VirtualGamepadSession` frente a instancias previas o puertos ocupados en `ViGEmBus`.

## Características principales

- **Sección global `Buscar mandos`** en el panel lateral izquierdo (fuera de los mandos): escaneo Bluetooth Classic, reconexión de mandos desemparejados guardados y escucha automática de emparejamiento entrante.
- **Modo de juego con ViGEmBus + HidHide automático** (`Jugar`): **Nativo PS5**, **PlayStation (DS4)** y **Xbox 360** con HidHide automático (cero doble mando) y reenvío de vibración.
- **Identificación única por MAC de fábrica (`BD_ADDR`)**: distingue cada mando incluso alternando Bluetooth y USB, aplicando automáticamente nombre, luces y gatillos al conectar.
- **Control total de luces y calibración perceptual** (`Luces`): vista previa vectorial en directo, barra de tono continua, ajuste fino RGB colapsable con calibración perceptual (evita el tinte azulado en morados/magentas), 5 LEDs inferiores y LED Mute.
- **Gatillos adaptativos L2 / R2 y vibración** (`Gatillos`): modos Apagado, Continuo, Disparo y Vibración (sincronizados o independientes) + prueba de motores.
- **Monitor en vivo** (`Monitor`): batería en tiempo real, firmware, audio jack 3.5 mm / mic, sticks, gatillos, touchpad multitáctil e IMU.
- **Seguridad y permisos**: manifiesto `requireAdministrator` desde el inicio (`C:\Program Files\DualSenseHub`), Anti-DLL Hijacking (`System32`), verificación Authenticode antes de lanzar `HidHideCLI.exe`, integridad `HMAC-SHA256 + DPAPI` en `config.json.hmac`, bloqueo de enlaces simbólicos (`ReparsePoint`) y tarea programada `/RL HIGHEST`.

## Instalación y descarga

Descarga **`UniqueDualsense9irdev-Setup-v1.4.0.exe`** desde la sección **Releases** del repositorio y ejecútalo en Windows.

- **Carpeta de perfiles configurable**: por defecto en `%APPDATA%\DualSenseHub` (editable en **Ajustes y carpeta de perfiles**).
- **Actualizaciones seguras**: conserva intacto tu `config.json`, reemplaza automáticamente el binario previo y genera respaldo en `backups\` antes de migrar versiones.

## Compilación local

```powershell
.\build.ps1
```

Genera en `dist\`:
- `dist\UniqueDualsense9irdev.exe`
- `dist\UniqueDualsense9irdev-Setup-v1.4.0.exe`

## Notas Bluetooth vs USB

- Por **Bluetooth** funcionan todas las luces (Lightbar RGB, Player LEDs, Mute LED), vibración clásica L/R, gatillos adaptativos, telemetría completa y apagado remoto desde la app.
- El altavoz integrado del mando, el jack de auriculares 3.5 mm, el micrófono y la háptica HD PCM requieren conexión por **cable USB**.
