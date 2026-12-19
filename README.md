# Keyboard Layout Switcher

Pequeña utilidad para Windows que asigna un layout de teclado a cada teclado físico.

Detecta en segundo plano desde qué teclado físico proviene cada pulsación y solicita el cambio de layout de la ventana activa cuando cambiás de teclado.

## Uso

1. Ejecutar `KeyboardLayoutSwitcher.exe`.
2. Con la ventana abierta, presionar cualquier tecla en uno de tus teclados físicos.
3. Si es un teclado nuevo, aparece un desplegable en la tarjeta **Detectar teclado**: elegí el layout de Windows y se guarda automáticamente.
4. Repetí con el resto de tus teclados.
5. En **Teclados configurados** podés:
   - Cambiar el layout en cualquier momento desde el desplegable (se guarda automáticamente).
   - Renombrar cada teclado (`✎`) con un alias cómodo (por ejemplo, *"Logitech blanco"* o *"Zenbook"*).
   - Quitar una asignación (`✕`), incluso si el teclado está desconectado.
6. Activar **Iniciar con Windows** e **Iniciar minimizado** para que arranque automáticamente en la bandeja del sistema.

El botón **Pausar / Activar** (también disponible en el menú del tray) controla globalmente si se aplica el cambio automático y se conserva al reiniciar. Al cerrar la ventana, la aplicación queda en segundo plano en el tray; usar **Salir** desde el menú del ícono para cerrarla por completo.

La configuración se guarda en:

`%LOCALAPPDATA%\KeyboardLayoutSwitcher\config.json`

Si la aplicación no llega a abrir, el detalle de arranque se guarda en:

`%LOCALAPPDATA%\KeyboardLayoutSwitcher\startup-errors.log`

La aplicación no instala ningún driver y solo permite una instancia en ejecución (si se abre de nuevo, trae al frente la ventana existente). El inicio automático se registra únicamente para el usuario actual en `HKCU`, por lo que no requiere permisos de administrador.

## Limitación conocida

El cambio se solicita al detectar la primera tecla del teclado seleccionado. Si Windows procesa esa primera tecla antes de que la aplicación activa aplique el cambio de layout, podría aparecer un carácter con el layout anterior.

## Idiomas

La interfaz usa el idioma instalado del sistema operativo. Incluye inglés, español, francés, alemán, italiano, portugués, japonés, coreano, chino simplificado/tradicional y ruso; si el idioma no está disponible, usa inglés.

## Compilar

Requiere Windows y .NET 11 SDK.

    dotnet build KeyboardLayoutSwitcher.csproj --configuration Release

Para generar un ejecutable autónomo de 64 bits:

    dotnet publish KeyboardLayoutSwitcher.csproj --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true --output publish

El ejecutable publicado queda en `publish/KeyboardLayoutSwitcher.exe`.

## Licencia

MIT. Ver LICENSE.
