# Versión anterior 1.0.0-rc.1

La [guía de la versión 1.1.0](PEC4_GOLD.md) recoge las instrucciones y comprobaciones más recientes.

La [compilación comprobada](https://github.com/gbarrena98/tfg-drosophila-npcs/tree/4f6a8f01042ae2c6d88f4db52d8df0e57d8d5497) mantiene el núcleo de la evaluación y añade una vista para comparar las trayectorias. La matriz se verifica al empaquetar y al entrar en el modo de reproducción. El ZIP del juego contiene las condiciones de partida. El motor vuelve a simular los dos agentes cada vez que se inicia una carrera.

## Ejecutar y contrastar el resultado

1. En **Casos del estudio** elige A, B o C. Los botones − y + recorren los 30 casos del grupo. El número del identificador empieza en 00.
2. En **FA-27** observa a qué hora logra cada agente bajar de 90° de error. En **FB-27** compara la velocidad solicitada y la efectiva cuando las posiciones dejan de cambiar. Se puede acelerar a 4×.
3. En **FC-13** termina la carrera. Cambia la precisión del panel derecho. El margen es estricto. Se deben completar 25 pasos seguidos de 0,02 segundos después del cambio de baliza. La confirmación es el final del paso 25, expresado en el reloj de la carrera. La latencia del cuadro inferior se conserva siempre a 15° y va del cambio al inicio de la primera ventana válida.
4. Prueba **FC-25** con 5°. Pulsa **Hasta la 1.ª llegada** y **Hasta su llegada**. Una confirmación posterior al final elegido se indica como tardía. El panel relee las muestras sin mover de nuevo a los NPC. No hay disparos ni acciones simuladas por esa regla.
5. Al terminar, **Abrir carpeta CSV** permite examinar los datos de esa sesión. El archivo adicional `alignment.csv` presenta los tres márgenes para los dos NPC de C. Los tiempos vacíos indican que faltó una confirmación o una llegada. Las sesiones escritas por el jugador llevan el rol `pec4-replay` y `finalResearchEvaluation` es falso.

## Control de la compilación

[Pruebas y artefactos temporales de Windows](https://github.com/gbarrena98/tfg-drosophila-npcs/actions/runs/50206155317). La huella SHA-256 del ZIP interior del juego es `534992cc99ceea8cb2022311ff04d09fcc6d820670bdf8fd59bae586e8e9be68`. El ejecutable se construye con el Player de Unity 6000.3.0f1 de 64 bits y los ensamblados recompilados para Mono. La versión de la aplicación es 1.0.0-rc.1 y la del núcleo permanece en 0.4.0-study.

El [flujo de Windows](../.github/workflows/pec4-candidate.yml) compila, extrae el archivo en una carpeta temporal y compara la huella de las 180 trazas de la evaluación y las 30 del control del filtro con la ejecución original. Se concatenan los nombres relativos en orden lexicográfico con salto LF y las trazas CSV normalizadas a LF. El reloj del microensayo se excluye. Las pruebas de la interfaz contrastan configuración, estado y trazas de FA-27, FB-27, FC-13, FC-25 y FC-14. El conjunto de comprobaciones anterior cubre los circuitos, el piloto y la persistencia de ambos editores. Las pruebas con ratón se ejecutan en un escritorio de prueba aislado.

## Análisis complementario

Con una copia de la carpeta de resultados del [estudio de Windows](PEC4_EJECUCION.md), usa Python 3.10 o posterior desde la raíz del repositorio. Para las figuras hace falta Matplotlib.

```powershell
python Tools/PEC4/interpret.py Builds/Study Results/Interpretacion --figures
```

El programa comprueba las trayectorias antes de generar cinco tablas. Las diferencias son PFL3 menos proporcional. Las letras P, F e I indican proporcional, PFL3 y la variante de PFL3 sin filtro desde el cambio. Las pruebas de sensibilidad a 4° y 6°, el final común y la ponderación por desplazamiento son exploraciones posteriores. El umbral principal sigue siendo el del protocolo. La variante sin filtro solo existe en la batería de control.

## Observación con participantes

La [ficha local](PEC4_Prueba_de_usuarios.html) es una plantilla vacía para abrir en el navegador. El observador lee las consignas y registra la ayuda. Los participantes solo necesitan el ZIP del juego. Las respuestas se guardan en el navegador del observador o en una copia que se puede exportar. Mantener las fichas cumplimentadas fuera del repositorio. Las comprobaciones automáticas de la plantilla usan entradas ficticias.
