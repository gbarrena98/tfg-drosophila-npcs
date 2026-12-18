# Ejecutar las pruebas de la PEC4

El [protocolo](PEC4_PROTOCOLO.md) fija el diseño y el criterio de viabilidad. La [matriz](../Validation/PEC4/cases.csv) se comprueba antes de simular. Se conserva el piloto original. La ejecución de la PEC4 utiliza una carpeta independiente y rechaza una carpeta de resultados preexistente.

## Ejecución en Windows

Se necesitan .NET SDK 10.0.403, Python 3.11 o posterior y el Player publicado de la PEC2. El generador comprueba la huella del Player antes de compilar los ensamblados Mono. Se puede usar una copia previamente descargada con la opción `--base-zip` de build_guided_preview.py. La compilación incremental mantiene la escena original y la versión de Unity. Tomar como referencia el [flujo de evaluación](../.github/workflows/pec4-study.yml).

Ejecutar desde la raíz del repositorio en una carpeta de salida nueva.

```powershell
python Tools/validate_repository.py
python Tools/PEC4/design.py
dotnet run --project Tools/CoreHarness -c Release -- check --root .
dotnet run --project Tools/PEC4 -c Release -- Validation/PEC4/cases.csv Results/Repetition/Dotnet
python Tools/build_guided_preview.py --output Builds/StudyPlayer.zip
python Tools/PEC4/launch.py Builds/StudyPlayer.zip Results/Repetition/Unity
python Tools/PEC4/analyze.py Results/Repetition
python Tools/review_pec4.py Results/Repetition Results/Review
```

El modo de estudio se activa solo con los argumentos de inicio que prepara launch.py. La interfaz normal es independiente de ese modo. Este flujo no publica una versión del juego.

## Auditoría de una ejecución ya guardada

Con el paquete de evidencias descomprimido, se pueden recalcular las tablas sin iniciar el ejecutable. Sustituir la ruta de ejemplo por la carpeta que contiene Builds. Usar una copia para conservar el informe de origen.

```powershell
python Tools/PEC4/analyze.py "C:\Evidencias\Builds\Study"
python Tools/review_pec4.py "C:\Evidencias\Builds\Study" Results/Review
```

Ambos análisis usan Python 3.10 o posterior. La opción `--figures` de review_pec4.py requiere Matplotlib. El primer programa recorre las configuraciones, los eventos y las trazas de Unity. Recalcula las ventanas de giro y el error medio y contrasta las métricas con .NET. El segundo comprueba los reflejos, reconstruye las longitudes desde las posiciones y calcula los diagnósticos de los casos ilustrativos. Las métricas de tiempo real variarán entre máquinas.

Los datos primarios y los controles del filtro se guardan por separado. El tiempo de las ejecuciones de navegación es simulado. El coste del giro se obtiene de batches.csv y calls.csv en la carpeta Unity, junto con la frecuencia del reloj guardada en environment.json. La documentación metodológica está en [METRICAS.md](METRICAS.md).
