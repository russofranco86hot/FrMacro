# ⚡ FrMacro

**FrMacro** es una aplicación para Windows de automatización, grabación y reproducción de macros de teclado y ratón. Ha sido diseñada desde cero para ser **ultra liviana (~35 KB)**, **100% portable** (un solo archivo ejecutable sin instalador) y con una **interfaz gráfica moderna en modo oscuro**, intuitiva y con atajos de teclado globales.

---

## ✨ Características

- 🎯 **Captura Completa de Entrada**:
  - Movimiento del cursor con alta fluidez y optimización de tasa de muestreo.
  - Clics de ratón: Izquierdo, Derecho, Central y rueda de desplazamiento (Scroll).
  - Teclas del teclado: pulsación (`KeyDown`) y liberación (`KeyUp`), atajos de sistema y modificadores.
- ⚡ **Ultra Liviano y Portable**:
  - Un único archivo ejecutable autónomo (`FrMacro.exe`) de tan solo **~35 KB**.
  - No requiere Python, Node.js ni runtimes externos. Funciona de inmediato en Windows 10 y Windows 11 sobre .NET Framework 4.8 preinstalado en el sistema.
- 🔁 **Modo Bucle (Loop)**:
  - Casilla de verificación para repetir la macro indefinidamente hasta que el usuario decida detenerla.
- ⏩ **Velocidades de Reproducción**:
  - Selecciona entre **1x** (Normal), **1.5x** (Rápido), **2x** (Muy Rápido) o **4x** (Ultra Rápido).
- ⌨️ **Atajos Rápidos Globales** (visibles siempre en la interfaz y funcionales en segundo plano):
  - **`CTRL + F10`**: Iniciar grabación / Detener grabación (o Detener todo).
  - **`CTRL + F11`**: Reproducir / Pausar / Reanudar macro.
  - **`CTRL + F12`**: Alternar velocidad de reproducción (1x ➔ 1.5x ➔ 2x ➔ 4x ➔ 1x).
- 💾 **Persistencia**:
  - Guarda tus macros en archivos `.frmacro` (o `.json`) para compartirlas o reutilizarlas.
  - Carga macros existentes con un solo clic o atajo.
- 🪟 **Opciones del Sistema**:
  - **Minimizar al grabar/reproducir**: Oculta automáticamente la ventana para que no interfiera en la pantalla mientras se ejecuta o graba la macro, y se restaura al terminar.
  - **Iniciar con Windows**: Opción integrada para auto-iniciar con el sistema en el arranque.
  - **Bandeja del Sistema (System Tray)**: Icono dedicado en la barra de tareas de Windows.

---

## 🚀 Uso Rápido

1. Ejecuta **`FrMacro.exe`**.
2. **Para grabar**:
   - Pulsa **`CTRL + F10`** o haz clic en el botón `⏺ Grabar`.
   - Realiza los movimientos, clics y escritura deseados.
   - Pulsa nuevamente **`CTRL + F10`** o el botón `⏹ Detener`.
3. **Para reproducir**:
   - Pulsa **`CTRL + F11`** o haz clic en `▶ Reproducir`.
   - Si deseas pausar, pulsa **`CTRL + F11`** o `⏸ Pausar`.
   - Para detener en cualquier momento, pulsa **`CTRL + F10`** o `⏹ Detener`.
4. **Para cambiar la velocidad**:
   - Pulsa **`CTRL + F12`** en cualquier momento para rotar entre 1x, 1.5x, 2x y 4x.
5. **Guardar y Cargar**:
   - Utiliza `💾 Guardar Macro` para exportar a un archivo `.frmacro`.
   - Utiliza `📂 Abrir Macro` para importar cualquier archivo previamente guardado.

---

## 🛠 Compilación desde el Código Fuente

Si deseas volver a compilar `FrMacro.exe` a partir de los archivos fuente:

```powershell
.\build.ps1
```

El script utiliza el compilador nativo de C# incluido en Windows (`csc.exe`) e incrusta el icono de la aplicación automáticamente.
