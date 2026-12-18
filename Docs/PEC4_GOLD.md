# Reproducir la evaluación en Windows 1.0.0

La [compilación comprobada](https://github.com/gbarrena98/tfg-drosophila-npcs/tree/42a0aa153b50fdb75f75d4f44707169e38412973) mantiene el núcleo de la evaluación y añade una vista para comparar las trayectorias. La matriz se verifica al empaquetar y al entrar en el modo de reproducción. El ZIP del juego contiene las condiciones de partida. El motor vuelve a simular los dos agentes cada vez que se inicia una carrera.

## Ejecutar y contrastar el resultado

1. En **Casos del estudio** elige A, B o C. Los botones − y + recorren los 30 casos del grupo. El número del identificador empieza en 00.
2. En **FA-27** observa a qué hora logra cada agente bajar de 90° de error. En **FB-27** compara la velocidad solicitada y la efectiva cuando las posiciones dejan de cambiar. Se puede acelerar a 4×.
3. En **FC-13** termina la carrera. Cambia la precisión del panel derecho. El margen es estricto. Se deben completar 25 pasos seguidos de 0,02 segundos después del cambio de baliza. La confirmación es el final del paso 25, expresado en el reloj de la carrera. La latencia del cuadro inferior se conserva siempre a 15° y va del cambio al inicio de la primera ventana válida.
4. Prueba **FC-25** con 5°. Pulsa **Hasta la 1.ª llegada** y **Hasta su llegada**. Una confirmación posterior al final elegido se indica como tardía. El panel relee las muestras sin mover de nuevo a los NPC. No hay disparos ni acciones simuladas por esa regla.
5. Al terminar, **Abrir carpeta CSV** permite examinar los datos de esa sesión. El archivo adicional `alignment.csv` presenta los tres márgenes para los dos NPC de C. Los tiempos vacíos indican que faltó una confirmación o una llegada. Las sesiones escritas por el jugador llevan el rol `pec4-replay` y `finalResearchEvaluation` es falso.

## Control de la compilación

[Pruebas y artefactos temporales de Windows](https://github.com/gbarrena98/tfg-drosophila-npcs/actions/runs/50210992460). La huella SHA-256 del ZIP interior del juego es `d47316e041be4c77968546195b55df17cf93c24a7d784617803a7143023f575d`. El ejecutable se construye con el Player de Unity 6000.3.0f1 de 64 bits y los ensamblados recompilados para Mono. La versión de la aplicación es 1.0.0 y la del núcleo permanece en 0.4.0-study.

El [flujo de Windows](../.github/workflows/pec4-gold.yml) compila, extrae el archivo en una carpeta temporal y compara la huella de las 180 trazas de la evaluación y las 30 del control del filtro con la ejecución original. Se concatenan los nombres relativos en orden lexicográfico con salto LF y las trazas CSV normalizadas a LF. El reloj del microensayo se excluye. Las pruebas de la interfaz contrastan configuración, estado y trazas de FA-27, FB-27, FC-13, FC-25 y FC-14. El conjunto de comprobaciones anterior cubre los circuitos, el piloto y la persistencia de ambos editores. Las pruebas con ratón se ejecutan en un escritorio de prueba aislado.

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
