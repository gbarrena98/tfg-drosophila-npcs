# Reproducir la evaluación en Windows 1.1.1

La [compilación comprobada](https://github.com/gbarrena98/tfg-drosophila-npcs/tree/884651bbc80f45dda7ecbab348fcb78cf859df90) conserva las trayectorias de la evaluación y añade una opción de recuperación limitada al taller de obstáculos. La matriz se verifica al empaquetar y al entrar en el modo de reproducción. El ZIP del juego contiene las condiciones de partida. El motor vuelve a simular los dos agentes cada vez que se inicia una carrera.

## Ejecutar y contrastar el resultado

1. En **Casos del estudio** elige A, B o C. Los botones − y + recorren los 30 casos del grupo. El número del identificador empieza en 00.
2. En **FA-27** observa a qué hora logra cada agente bajar de 90° de error. En **FB-27** compara la velocidad solicitada y la efectiva cuando las posiciones dejan de cambiar. Se puede acelerar a 4×.
3. En **FC-13** termina la carrera. Cambia la precisión del panel derecho. El margen es estricto. Se deben completar 25 pasos seguidos de 0,02 segundos después del cambio de baliza. La confirmación es el final del paso 25, expresado en el reloj de la carrera. La latencia de la tabla inferior va del cambio de meta al inicio del primer tramo válido para el ángulo seleccionado. La referencia inicial son 15°. Al cambiar de ángulo se actualizan el encabezado y los dos valores sin repetir la carrera. En FC-13, PFL3 tarda 1,62 s a 5°, 1,12 s a 15° y 0,82 s a 30°. A 5°, el proporcional muestra «No cumple». El resumen del estudio sigue usando 15°.
4. Prueba **FC-25** con 5°. Pulsa **Hasta la 1.ª llegada** y **Hasta su llegada**. Una confirmación posterior al final elegido se indica como tardía. El panel relee las muestras sin mover de nuevo a los NPC. No hay disparos ni acciones simuladas por esa regla.
5. Al terminar, **Abrir carpeta CSV** permite examinar los datos de esa sesión. El archivo adicional `alignment.csv` presenta los tres márgenes para los dos NPC de C. Los tiempos vacíos indican que faltó una confirmación o una llegada. Las sesiones escritas por el jugador llevan el rol `pec4-replay` y `finalResearchEvaluation` es falso.

## Repetir el callejón

1. Abre **Taller de obstáculos** y pulsa **Local**. Con una pieza seleccionada, pulsa **Mover pieza** y después un espacio libre. En el inspector, selecciona **Probar callejón**. La pista de trece piezas B-TALLER-AF546EDD21 tiene rumbo inicial de 0°. Se prueba por separado sin modificar el diseño abierto.
2. Deja terminar los 60 segundos simulados. La pieza 13 queda a 5 cm de la pared y el cuerpo tiene 50 cm de diámetro. Desde los resultados pulsa **Repetir con rescate**. Para cambiar el modo sobre tu propio diseño, usa también **Local** o **Con rescate** en el editor y pulsa **Probar con ambos**.
3. Compara los resultados. El tiempo de llegada incluye la detección de la falta de avance. La cruz señala dónde se inició la primera búsqueda y el punto de paso indica la referencia que sigue el personaje. Los archivos `navigation.csv`, `events_*.csv` y `session.json` distinguen los intentos. El identificador del diseño se conserva al cambiar de modo.

Cada NPC usa su propio detector. Si permanece a menos de 10 cm de una referencia durante 1,5 s, se activa una búsqueda A* de ocho direcciones sobre una cuadrícula de 25 cm en la arena de 20 m. La referencia del detector se reinicia al desplazarse 10 cm. El buscador comprueba los bordes y la trayectoria del disco a lo largo de cada conexión. Prueba una holgura de 15 cm y después otra de 1,5 cm si es necesario. El primer tramo permite salir de una posición en contacto.

El giro se calcula con el controlador elegido. Tras la búsqueda se limita la referencia a 120° por lado y se puede frenar en el sitio si el error supera 10°. Si el NPC no puede salir tras tres planificaciones o si el buscador no encuentra un camino, el panel indica «Sin ruta». La discretización puede perder pasos estrechos. El aviso describe el resultado de la búsqueda y no demuestra que la meta sea inaccesible por cualquier método.

Las comprobaciones sobre copias de B se ejecutan aparte. Para repetirlas desde el repositorio con .NET 10, usa

```powershell
dotnet run --project Tools/ReplayChecks -c Release -- Validation/PEC4/cases.csv
```

El programa contrasta las dos modalidades del callejón, una barrera de pared a pared, una pista libre y 30 pares de copias del estudio. Comprueba que no se atraviesan piezas ni paredes y que se mantienen las llegadas de partida. El control de costes de la memoria mide el giro aislado. No incluye la búsqueda.

Para consultar el momento de cada intervención, ejecuta también

```powershell
dotnet run --project Tools/CoreHarness -- workshop --root .
```

La tabla `Validation/Executed/Workshop/workshop.csv` mantiene separados el caso del taller y las copias de las treinta configuraciones. Registra las dos modalidades por controlador y pista, las búsquedas, la posición del primer bloqueo y la distancia anterior y posterior a la primera búsqueda. En un intento agotado, `elapsed_s` es el tiempo simulado hasta el límite. Solo se considera llegada el estado `Success`.

## Control de la compilación

[Pruebas y artefactos temporales de Windows](https://github.com/gbarrena98/tfg-drosophila-npcs/actions/runs/50698427632). La huella SHA-256 del ZIP interior del juego es `bf5c47521dcd95210fb0ce9af64a78cc6bccbf1ed46dda2c0efdf1a1fb48e006`. El ejecutable se construye con el Player de Unity 6000.3.0f1 de 64 bits y los ensamblados recompilados para Mono. La versión de la aplicación es 1.1.1 y la del núcleo es 0.4.1-workshop. El estudio original empleó 0.4.0-study.

El [flujo de Windows](../.github/workflows/pec4-gold.yml) compila, extrae el archivo en una carpeta temporal y compara la huella de las 180 trazas de la evaluación y las 30 del control del filtro con la ejecución original. Se concatenan los nombres relativos en orden lexicográfico con salto LF y las trazas CSV normalizadas a LF. El reloj del microensayo se excluye. En FC-13 se comprueba también que el encabezado y las dos celdas de latencia cambien al seleccionar 5° y 30° y recuperen sus valores al volver a 15°. Las pruebas de la interfaz contrastan configuración, estado y trazas de FA-27, FB-27, FC-13, FC-25 y FC-14. El conjunto de comprobaciones anterior cubre los circuitos, el piloto y la persistencia de ambos editores. Las pruebas con ratón se ejecutan en un escritorio de prueba aislado.

Las pruebas del núcleo incluyen 26 comprobaciones. Se contrastaron también los relojes de las 90 parejas, las 180 lecturas de precisión de C y las 24 interrupciones tras la primera llegada en las parejas de C que terminan en instantes distintos. Las pruebas de interacción son automáticas. Queda fuera de su alcance valorar si una persona interpreta la interfaz sin ayuda.

Para volver a empaquetar el juego, usa un equipo Windows de 64 bits con Python 3 y el SDK de .NET 10.0.403 desde la raíz de la revisión enlazada. El programa reutiliza el Player de Unity de la PEC2 y recompila las bibliotecas del proyecto. Requiere conexión para obtener el Player. El flujo de Windows incluye el detalle de los pasos de validación.

```powershell
python Tools/build_guided_preview.py --output Builds/Windows.zip
```

## Análisis complementario

Con una copia de la carpeta de resultados del [estudio de Windows](PEC4_EJECUCION.md), usa Python 3.10 o posterior desde la raíz del repositorio. Para las figuras hace falta Matplotlib.

```powershell
python Tools/PEC4/interpret.py Builds/Study Results/Interpretacion --figures
```

El programa comprueba las trayectorias antes de generar cinco tablas. Las diferencias son PFL3 menos proporcional. Las letras P, F e I indican proporcional, PFL3 y la variante de PFL3 sin filtro desde el cambio. Las pruebas de sensibilidad a 4° y 6°, el final común y la ponderación por desplazamiento son exploraciones posteriores. El umbral principal sigue siendo el del protocolo. La variante sin filtro solo existe en la batería de control.
