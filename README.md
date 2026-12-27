<p align="center"><img src="docs/icono.png" width="96" alt=""></p>
<h1 align="center">PastelDesk</h1>
<p align="center">Widgets, barra y fondos para el escritorio de Windows.</p>
<p align="center"><a href="../../releases/latest"><img src="docs/descargar.svg" alt="Descargar para Windows"></a></p>
<p align="center">
  <a href="../../releases/latest"><img src="docs/version.svg" alt="Versión 1.3.0"></a>&nbsp;
  <a href="LICENSE"><img src="docs/licencia.svg" alt="Licencia GPL-3.0"></a>
</p>
<p align="center"><a href="#funciones">Funciones</a> · <a href="#instalar">Instalar</a> · <a href="#compilar">Compilar</a> · <a href="#privacidad">Privacidad</a></p>

![Escritorio con PastelDesk](docs/capturas/escritorio.jpg)

| Modo oscuro | Otro color y fondo |
| --- | --- |
| ![Modo oscuro](docs/capturas/oscuro.jpg) | ![Tema verde](docs/capturas/lago.jpg) |

## Funciones

- **Widgets:** reloj, clima por horas y de la semana, estado de la PC, calendario, notas con recordatorio y música.
- **Barra flotante:** apps abiertas, apps en segundo plano, volumen, batería y notificaciones. Las apps se ordenan arrastrándolas y muestran sus ventanas en miniatura. Se esconde en juegos y pantalla completa.
- **Panel rápido:** redes Wi-Fi, aparatos Bluetooth, salida de sonido, volumen de cada app y ahorro de energía.
- **Menú Inicio:** busca apps y ajustes de Windows. Con clic derecho fijas una app en la barra. Se puede abrir con la tecla Windows.
- **Fondos:** 9 diseños en cualquier color, para modo claro y oscuro, fijos o animados, hasta 4K.
- **Carpetas:** 6 diseños de icono que combinan con tu tema.
- **Personalizar:** colores, tamaños y el lugar de cada widget. Los ajustes se guardan en un archivo para usarlos en otra PC.

### Acomoda los widgets

Clic derecho en un widget o en la barra → **Acomodar widgets...** Al soltarlos quedan alineados. Con **Fijar widgets** no se mueven por accidente.

![Acomodar widgets](docs/capturas/acomodar.jpg)

### Fondos

![Los 9 fondos](docs/capturas/fondos.jpg)

### Paneles y personalización

![Notas, panel rápido y redes Wi-Fi](docs/capturas/paneles.jpg)

| Colores | Carpetas |
| --- | --- |
| ![Colores](docs/capturas/colores.jpg) | ![Carpetas](docs/capturas/carpetas.jpg) |

## Instalar

1. Descarga `PastelDesk-Instalador.exe` desde [Releases](../../releases/latest).
2. Ábrelo y presiona **Instalar**. No pide permisos de administrador.

<img src="docs/capturas/instalador.png" width="620" alt="Instalador en claro y oscuro">

El instalador no tiene firma digital, así que Windows puede mostrar el aviso "Windows protegió su PC".

**Requisitos:** Windows de 64 bits, versión 10 (1809) o posterior, y 300 MB libres. Solo se ha probado en Windows 11.

Cuando sale una versión nueva, PastelDesk avisa y se actualiza con un botón. Antes de instalarla comprueba que la descarga sea la publicada.

Para quitarlo: Configuración → Aplicaciones → PastelDesk → Desinstalar.

## Compilar

No hay que instalar nada: usa el compilador de C# que ya trae Windows.

```bat
compilar.bat
instalador\instalador.bat
```

El primero crea `PastelDesk.exe`; el segundo, `instalador\PastelDesk-Instalador.exe`.

| Carpeta | Contenido |
| --- | --- |
| `src` | Código del programa |
| `instalador` | Instalador y desinstalador |
| `docs` | Capturas e icono |

## Privacidad

PastelDesk no tiene cuentas, anuncios ni estadísticas de uso. Tus notas y ajustes se guardan en tu PC. Las contraseñas de Wi-Fi las guarda Windows.

Solo se conecta a internet para dos cosas:

- **Clima:** si eliges una ciudad, envía a [Open-Meteo](https://open-meteo.com/) la búsqueda y las coordenadas.
- **Versión nueva:** pregunta a GitHub una vez al día cuál es la última. Se apaga en Personalizar → Ajustes.

## Limitaciones

- Si usas solo la barra de PastelDesk, la de Windows se oculta y regresa al cerrarlo. Windows no ofrece una forma oficial de hacerlo, así que una actualización podría afectarlo.
- Las apps abiertas como administrador no se pueden controlar desde el panel de segundo plano.
- Los recordatorios avisan solo con la PC encendida y PastelDesk abierto.

## Licencia y créditos

Copyright © 2026 [Lez267](https://github.com/Lez267). PastelDesk es software libre con licencia [GPL-3.0](LICENSE). Los servicios y marcas de otros están en [CREDITOS.md](CREDITOS.md).
