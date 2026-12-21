# Drosophila Navigation Lab

Juego de navegación de NPCs desarrollado para el TFG de Germán Barrena Alonso, del Grado de Ingeniería Informática de la UOC.

El proyecto compara dos formas de orientar un agente hacia una meta: un controlador proporcional y una adaptación de un modelo de 24 unidades PFL3 de *Drosophila melanogaster*. La aplicación permite observar sus recorridos y exportar los resultados de cada ensayo.

## PEC4 · Gold Master 1.1.1 para Windows

**[Descargar el juego para Windows de 64 bits (ZIP, 31 MB)](https://github.com/gbarrena98/tfg-drosophila-npcs/releases/download/v1.1.1/Drosophila_Navigation_Lab_1.1.1_Windows.zip)**

Extrae el ZIP completo y abre `DrosophilaNavigationLab/DrosophilaNavigationLab.exe`. Conserva todas las carpetas y bibliotecas junto al ejecutable. No hace falta instalar Unity.

[Versión 1.1.1 en GitHub Releases](https://github.com/gbarrena98/tfg-drosophila-npcs/releases/tag/v1.1.1) · [Repetir el estudio y el callejón](Docs/PEC4_GOLD.md) · [Pruebas en Windows](https://github.com/gbarrena98/tfg-drosophila-npcs/actions/runs/50698427632)

**Prueba del callejón.** Abre **Taller de obstáculos**, selecciona **Local** y pulsa **Probar callejón** en el inspector derecho. Puedes acelerar a 4×. En resultados pulsa **Repetir con rescate**. La salida, el rumbo y las trece piezas se mantienen. Al volver al editor recuperas tu propio diseño. En cualquier pista del taller B puedes cambiar el modo antes de pulsar **Probar con ambos**.

**Primera partida.** Entra en **A · Espacio abierto**, elige el rumbo y pulsa Intro. Puedes pronosticar el resultado antes de salir, pausar con la barra espaciadora y repetir con R desde los resultados. Prueba a cambiar un solo grado entre −135° y −134°.

**Reproduce el estudio.** Abre **Casos del estudio** y selecciona **FC-13**. Cambia entre **5°, 15° y 30°**. La latencia inferior indica cuánto tarda cada NPC en iniciar su primer tramo válido. A la derecha verás en qué instante del reloj se confirman los 0,50 s de precisión. En **FC-25**, cambia entre **Hasta la 1.ª llegada** y **Hasta su llegada**. El límite de tiempo cambia la lectura de la partida aunque las trayectorias sean las mismas.

El rescate está limitado al taller B. La compilación conserva las 210 trayectorias de referencia en la prueba automática de Windows. Las nuevas partidas del modo de estudio se guardan en el equipo con la etiqueta `pec4-replay`. La verificación del programa se realizó sin participantes externos.

## PEC4 · Evaluación experimental

[Cómo ejecutar las pruebas](Docs/PEC4_EJECUCION.md) · [Protocolo previo](Docs/PEC4_PROTOCOLO.md) · [Matriz de pruebas](Validation/PEC4/cases.csv)

El núcleo experimental `0.4.0-study` incluye una ejecución por lotes en Windows, una comparación con el núcleo fuera de Unity y medidas de tiempo del giro. Se conservan los modos jugables de la PEC3 y se separan los registros del piloto de los de la evaluación.

## Alfa jugable de la PEC3

[Descargar el juego para Windows](https://github.com/gbarrena98/tfg-drosophila-npcs/releases/download/v0.3.1-pec3/Windows.zip) · [Demostración en vídeo](https://github.com/gbarrena98/tfg-drosophila-npcs/releases/download/v0.3.1-pec3/Demostracion_PEC3.mp4) · [Versión v0.3.1-pec3](https://github.com/gbarrena98/tfg-drosophila-npcs/releases/tag/v0.3.1-pec3)

Las tres tarjetas del menú abren los circuitos A, B y C. También se pueden abrir con las teclas A, B y C. En **A · Espacio abierto**, elige el rumbo, lanza la comparación y repite para ver el tiempo de cada NPC junto al de su intento anterior. A −135° la meta queda exactamente detrás del agente. Ambos controladores reciben su dirección. En este caso las señales laterales del modelo PFL3 se equilibran y el giro es prácticamente nulo. **Casi de espaldas** reduce a 179° la diferencia inicial para explorar esa simetría.

**B · Zigzag de obstáculos** abre B-SLALOM, un circuito fijo con cuatro discos y dos barreras rectangulares. La pista muestra los dos recorridos y la distancia máxima que ha separado a los NPC en el mismo instante. **C · Relevo de balizas** abre C-RELEVO. Los dos NPC deben entrar en el círculo de M1 y después en el de M2, de 0,5 m de radio. El primero espera dentro del círculo. M2 puede abrirse desde los 10 s y M3 desde los 16 s, una vez que ambos han llegado a la baliza anterior. La comparación de llegada se realiza en M3. Si falta un participante al agotarse los 60 s, el relevo se queda en la baliza pendiente. La tabla de llegada y el archivo `goal_responses.csv` distinguen el tiempo de reorientación tras cada cambio. Los botones **Reto** y **Piloto** permiten alternar estos circuitos con B-00 y C-00. En la preparación puedes pronosticar una victoria o un empate técnico (hasta 0,10 s). El pronóstico es opcional. En los tres circuitos y en ambos editores puedes introducir el mismo ángulo inicial para los dos NPC, entre −180° y 180°, con coma o punto decimal. La flecha muestra el rumbo elegido.

En **Taller de obstáculos** se construye una arena B con hasta 32 piezas. Se pueden colocar discos, cambiar las dimensiones y el giro de bloques o dibujar polígonos simples, incluso cóncavos, de 3 a 16 vértices. Los contornos visibles se utilizan para la colisión y para la evitación. Una vez colocada, se puede seleccionar, arrastrar, redimensionar o eliminar cada pieza. **Guardar diseño** guarda la arena en el equipo y **Probar con ambos** ejecuta la misma copia para los dos NPC. En resultados, **Volver al editor** recupera el diseño para seguir editándolo.

En **C · Relevo de balizas**, el relevo se abre al cumplirse el mínimo y llegar ambos NPC. **Editar metas** abre un diseño propio. Selecciona M1, M2 o M3 y pulsa en la pista, o arrastra una baliza. M1 está activa desde la salida. Para M2 y M3 puedes elegir el segundo más temprano de activación con los botones − y +. **Guardar diseño** conserva este relevo tras cerrar el juego. El diseño de B se guarda en otro archivo.

**Ensayos del piloto** conserva las 90 configuraciones del piloto. Las carreras B-SLALOM y C-RELEVO llevan la etiqueta `showcase-challenge` con su rumbo nominal y `showcase-custom` si se cambia. Los circuitos de ambos editores se identifican por el contenido del diseño y llevan `free-workshop`. El apartado 3.8 de la memoria corresponde al piloto de desarrollo. **Mostrar en la arena** permite aislar un recorrido mientras ambos agentes continúan. La ilustración del NPC es original y la portada muestra una carrera del propio motor.

## Versión publicada de la PEC2

La [release v0.2.0-pec2](https://github.com/gbarrena98/tfg-drosophila-npcs/releases/tag/v0.2.0-pec2) incluye [Windows.zip](https://github.com/gbarrena98/tfg-drosophila-npcs/releases/download/v0.2.0-pec2/Windows.zip).

Para ejecutar la aplicación, extraer todos los archivos del ZIP y abrir `DrosophilaNavigationLab.exe`. El ejecutable necesita las carpetas y DLL que lo acompañan. Unity solo es necesario para abrir o modificar el proyecto fuente.

## Abrir el proyecto

La versión de referencia es **Unity 6000.3.0f1**, con el renderizador integrado (Built-in).

1. Clonar el repositorio o descomprimir el proyecto.
2. En Unity Hub, seleccionar **Add → Add project from disk** y añadir la carpeta que contiene `Assets`, `Packages` y `ProjectSettings`.
3. Esperar a que termine la importación y abrir **TFG → Abrir laboratorio**. La escena también está en `Assets/Scenes/NavigationLab.unity`.
4. Abrir la pestaña **Game**, pulsar **Play** y elegir una tarjeta A, B o C, un editor o **Ensayos del piloto**.

Se recomienda una ventana de 1440 × 900 o mayor. Si se usa otra versión de Unity, registrar el cambio y repetir las comprobaciones.

## Escenarios del piloto y controles

| Escenario | Descripción |
| --- | --- |
| A — Espacio abierto | El agente debe alcanzar una meta fija. |
| B — Obstáculos | La misma tarea con tres obstáculos circulares y evitación local. |
| C — Cambio de meta | La meta cambia a los 10 segundos de simulación. Si el agente llega antes a la primera, espera hasta el cambio. |

Cada escenario incluye 30 configuraciones. Se puede ejecutar un controlador por separado o comparar ambos. En la comparación, los agentes parten de las mismas condiciones y se simulan de forma independiente, sin colisionar entre sí.

- **Enter:** iniciar desde la configuración.
- **Espacio / Esc:** pausar o continuar.
- **R:** repetir desde los resultados.
- **Detener y guardar:** interrumpir el ensayo conservando sus datos.
- **1× / 4×:** cambiar la velocidad de presentación. El paso de simulación se mantiene en 0,02 s.

El botón **Caso 180°** permite observar el bloqueo del modelo PFL3 cuando la referencia está exactamente opuesta al rumbo.

## Resultados

Al terminar un ensayo se guardan estos archivos:

- `configuration.json`: escenario y parámetros utilizados.
- `session.json`: información de la sesión.
- `summary.csv`: métricas de cada controlador.
- `trace_*.csv`: muestras de la trayectoria y del estado del agente.
- `events_*.csv`: eventos del ensayo.

El botón **Abrir carpeta CSV** muestra la carpeta de la sesión. Los archivos se guardan en `Application.persistentDataPath/Trials`, fuera de la instalación. En Windows, la ruta habitual es:

```text
%USERPROFILE%\AppData\LocalLow\German Barrena Alonso\Drosophila Navigation Lab\Trials
```

Los CSV usan coma como separador y punto decimal. Para abrirlos en Excel con configuración española, utilizar **Datos → Desde texto/CSV**. La definición de cada métrica está en [Docs/METRICAS.md](Docs/METRICAS.md).

## Comprobaciones

El menú **TFG → Ejecutar comprobaciones del nucleo** ejecuta las pruebas del núcleo C# y guarda el informe en `Validation/Executed/unity_editor_core_checks.json`.

También se pueden ejecutar sin Unity, con **.NET SDK 10**, desde la raíz del proyecto:

```powershell
dotnet run --project Tools/CoreHarness -- check --root .
```

Los informes de la PEC2 recogen 20 comprobaciones del núcleo, un piloto de 180 ejecuciones y la compilación de los scripts contra la API de Unity. Las comprobaciones locales en el editor y el Player se registran en [Docs/ACEPTACION_UNITY.csv](Docs/ACEPTACION_UNITY.csv), junto con el informe del núcleo ejecutado desde Unity. La versión para Windows está publicada y se ha comprobado la integridad del ZIP distribuido. El piloto utiliza configuraciones de desarrollo. La evaluación del TFG utilizó otras 90 configuraciones, definidas en el protocolo de la PEC4.

La PEC3 amplía el conjunto a 25 comprobaciones del núcleo y prueba la navegación por menús, los rumbos manuales, el guardado de ambos editores y los CSV desde el ejecutable distribuido.

El detalle de las pruebas y sus límites está en [Docs/VALIDACION.md](Docs/VALIDACION.md).

## Compilar para Windows

1. Salir del modo Play y seleccionar **TFG → Compilar Windows 64 bits**. La instalación de Unity debe disponer del soporte de compilación para Windows.
2. Abrir `Builds/Windows/DrosophilaNavigationLab.exe` y comprobar su funcionamiento fuera del editor.
3. Tras completar las pruebas del ejecutable, empaquetarlo con Python 3:

```powershell
python Tools/package_release.py --player-verified
```

El comando genera en `Release` un ZIP y su archivo SHA256. El ZIP incluye toda la carpeta del ejecutable: son necesarios el `.exe`, `UnityPlayer.dll`, la carpeta `_Data` y los demás archivos generados.

La versión publicada y la organización de las fuentes se describen en [Docs/GITHUB.md](Docs/GITHUB.md). La release contiene el Player completo y el repositorio conserva el proyecto editable.

## Organización

| Carpeta | Contenido |
| --- | --- |
| `Assets/Scripts/Core` | Controladores, simulación y exportación, sin dependencias de Unity. |
| `Assets/Scripts/Runtime` | Interfaz y representación del escenario. |
| `Assets/Editor` | Menús de apertura, comprobación y compilación. |
| `Assets/Scenes` y `Assets/Resources` | Escena, shader y configuraciones. |
| `Tools` | Herramientas de comprobación y empaquetado. |
| `Validation` | Referencias numéricas e informes de pruebas. |
| `Research/Bloque1` | Modelo Python, extracción de conectividad y documentación científica. |
| `Docs` | Diseño, métricas y guías de ejecución. |

## Modelo y fuentes

El controlador PFL3 adapta el modelo publicado en [Converting an allocentric goal into an egocentric steering signal](https://doi.org/10.1038/s41586-023-07006-3), *Nature* 626, 808–818 (2024), y el [código de MaimonLab](https://github.com/MaimonLab/Converting_allo_goal_to_ego_steering). El filtrado temporal, la conversión a giro y la evitación de obstáculos forman parte de la adaptación del prototipo.

La extracción de FlyWire se conserva en `Research/Bloque1` para documentar el circuito estudiado. Sus recuentos de sinapsis no se utilizan como pesos del controlador. El movimiento se calcula sobre un plano, con colisiones geométricas 2D y una representación visual 3D. La evitación es local y el modelo conserva la limitación del caso de 180°.

Las atribuciones y condiciones de los componentes externos están en [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). La licencia de la aportación original se recoge en [LICENCIA.md](LICENCIA.md).
