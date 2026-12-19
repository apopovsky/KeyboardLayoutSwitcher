# AGENTS.md — Keyboard Layout Switcher

Referencia rápida del proyecto para desarrollo y mantenimiento.

## Resumen

**Keyboard Layout Switcher** (`v0.2.0`) es una utilidad liviana de bandeja del sistema (Windows Forms, `.NET 11`) que asigna un layout de teclado de Windows (KLID) a cada teclado físico conectado. Detecta pulsaciones en segundo plano mediante **Raw Input** y solicita el cambio de layout al control con foco de la ventana activa cuando cambia el teclado físico usado. No requiere drivers ni permisos de administrador (`asInvoker`).

## Stack y configuración

- **Framework**: `net11.0-windows` (`UseWindowsForms = true`, `Nullable = enable`, `ImplicitUsings = enable`)
- **Proyecto**: `KeyboardLayoutSwitcher.csproj` (sin solución `.sln` ni suite de tests actualmente)
- **Manifiesto**: `app.manifest` (`level="asInvoker"`, `uiAccess="false"`)
- **Ícono**: `resources/KeyboardLayoutSwitcher.ico` (embebido en el ejecutable y extraído en runtime con `Icon.ExtractAssociatedIcon`)

## Estructura de archivos

| Archivo | Responsabilidad |
| --- | --- |
| `Program.cs` | Punto de entrada (`[STAThread]`), control de instancia única (`Mutex` + `WM_SHOWME`) y manejo global de excepciones no controladas con log en `%LOCALAPPDATA%\KeyboardLayoutSwitcher\startup-errors.log`. |
| `MainForm.cs` | UI WinForms mínima construida por código (sin `.Designer.cs`): estado global Activo/Pausado, tarjeta de detección por pulsación, lista de teclados configurados con desplegable auto-guardado y alias editable, `NotifyIcon` y manejo de `WndProc` (`WM_INPUT` / `WM_INPUT_DEVICE_CHANGE` / `WM_SHOWME`). |
| `NativeMethods.cs` | P/Invoke (`user32.dll`, `cfgmgr32.dll`, `hid.dll`, `kernel32.dll`) y registro de Windows: Raw Input, nombres HID (`HidD_GetProductString`) y PnP, detección Bluetooth LE + VID/PID, enumeración de layouts y cambio de layout usando `GetGUIThreadInfo`. |
| `Models.cs` | Modelos (`AppConfig`, `DeviceMapping` con `LayoutId`, `CustomName` y `LastKnownName`, `KeyboardDevice`, `KeyboardLayoutInfo`) y `ConfigStore` (lectura case-insensitive y escritura atómica de JSON). |
| `StartupManager.cs` | Gestión de inicio automático en `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (`KeyboardLayoutSwitcher`). |
| `Localization.cs` | Diccionarios de localización basados en `CultureInfo.InstalledUICulture.Name`. |
| `.github/workflows/dotnet-desktop.yml` | CI/CD (.NET 11): compila y publica `win-x64` self-contained single-file; en tags `v*` crea/actualiza la GitHub Release y adjunta `KeyboardLayoutSwitcher.exe`. |

## Arquitectura y flujos clave

### 1. Monitoreo de entrada (Raw Input) y rendimiento
- `MainForm.SetVisibleCore` fuerza `CreateHandle()` antes de aplicar `StartMinimized` para que `RegisterRawInputDevices` reciba mensajes aunque la ventana inicie oculta en la bandeja.
- `NativeMethods.RegisterKeyboardInput` registra `HID_USAGE_PAGE_GENERIC (0x01)` / `HID_USAGE_GENERIC_KEYBOARD (0x06)` con `RIDEV_INPUTSINK | RIDEV_DEVNOTIFY`.
- `MainForm.HandleKeyDown` usa diccionarios O(1) por `Handle` y `DevicePath`, y **no toca ningún control de UI cuando la ventana está oculta/minimizada** (`Visible && WindowState != FormWindowState.Minimized`).

### 2. Identificación de teclados físicos
- `NativeMethods.EnumerateKeyboards()` usa `GetRawInputDeviceList` (`RIM_TYPEKEYBOARD`) + `RIDI_DEVICENAME`.
- Resuelve el nombre amigable priorizando `HidD_GetProductString` (acceso de solo metadatos sin elevación) y luego el árbol PnP (`CM_Locate_DevNodeW`, hasta 5 padres) evitando nombres genéricos.
- Detecta teclados internos (`ACPI` / `PNP030`) y Bluetooth LE (`00001812` / `BTHENUM` / `BTHLE`), y extrae `VID`/`PID` con regex flexible (con o sin guion bajo).
- La clave persistida en `AppConfig.Mappings` es el `DevicePath` completo (comparación `OrdinalIgnoreCase`).

### 3. Enumeración y cambio de layouts
- `NativeMethods.EnumerateInstalledLayouts()` lee `HKCU\Keyboard Layout\Preload` + `Substitutes`, resuelve `Layout Text` desde `HKLM\SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{id}` y el idioma con `CultureInfo`.
- `NativeMethods.SwitchForegroundKeyboardLayoutIfNeeded` compara contra el `HKL` ya cacheado en `KeyboardLayoutInfo.Handle` para evitar `LoadKeyboardLayout` en cada tecla, y apunta a `hwndFocus` vía `GetGUIThreadInfo` (con fallback a `hwndActive` / `GetForegroundWindow`) antes de enviar `PostMessage(WM_INPUTLANGCHANGEREQUEST)`.

### 4. Persistencia y ciclo de vida
- **Configuración**: `%LOCALAPPDATA%\KeyboardLayoutSwitcher\config.json` (escritura atómica `.tmp` + `File.Move(..., overwrite: true)`).
- **Errores fatales**: `%LOCALAPPDATA%\KeyboardLayoutSwitcher\startup-errors.log`.
- **Instancia única**: `Mutex` local `Local\KeyboardLayoutSwitcher_SingleInstance`; una segunda ejecución envía `WM_SHOWME` y sale.
- **Cierre de ventana**: cerrar el formulario lo oculta en la bandeja; solo sale desde el menú del tray (`Salir` / `_exitRequested = true`).

## Comandos frecuentes

```powershell
# Compilar en Release
dotnet build KeyboardLayoutSwitcher.csproj --configuration Release

# Publicar ejecutable autónomo win-x64 (salida en publish/KeyboardLayoutSwitcher.exe)
dotnet publish KeyboardLayoutSwitcher.csproj --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true --output publish
```

### Reemplazar la instalación registrada en el inicio de Windows
- Consultar la ruta real en `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (valor `KeyboardLayoutSwitcher`) en lugar de asumir una ruta fija.
- Detener cualquier proceso `KeyboardLayoutSwitcher` en ejecución antes de copiar `publish\KeyboardLayoutSwitcher.exe` (evita bloqueo de archivo).
- Volver a iniciar el ejecutable en esa ruta tras reemplazarlo.

## Convenciones y puntos de atención

- **UI mínima ("configurar una vez y olvidar")**: evitar ruido visual en la pantalla principal (sin log de actividad visible, sin botones CRUD separados de *Guardar/Actualizar* y sin listar de entrada dispositivos virtuales/no configurados).
- **Reglas WinForms para DPI alto (150%–200%)**:
  - Mantener `AutoScaleMode = AutoScaleMode.Dpi`.
  - No usar alturas fijas en píxeles (`Height = ...`) en tarjetas, etiquetas o contenedores de `ComboBox`; usar `AutoSize = true` (`GrowAndShrink`).
  - Evitar `TableLayoutPanel` anidados dentro de contenedores `AutoSize` y no competir horizontalmente entre nombres de teclado largos y `ComboBox` de layouts: usar tarjetas de **2 filas** (fila superior: nombre + estado; fila inferior: desplegable a ancho completo + botones) apiladas directamente con `DockStyle.Top`.
- **Limitación conocida**: `PostMessage(WM_INPUTLANGCHANGEREQUEST)` es asíncrono al detectar la primera tecla, por lo que la primera pulsación al cambiar de teclado podría procesarse con el layout anterior.
- **Localización**: `en` y `es` (español rioplatense: "Presioná", "Elegí", "dejalo") tienen cobertura completa en `Localization.cs`; otros 9 idiomas cubren etiquetas principales y hacen fallback a inglés.
- **Carpetas ignoradas**: `bin/`, `obj/`, `publish/` están en `.gitignore`.
