# DeliveryRoutes

Aplicación de consola en C# que calcula una ruta de recogida y entrega para un domiciliario. Lee el mapa de calles y las tareas desde archivos planos, parte de la ubicación indicada y termina en la última entrega.

El PDF de referencia incluye el enunciado, el ejemplo pequeño y los criterios de evaluación. [Enunciado del taller](Taller%20%236%20-%20Archivos%20Planos%20y%20Grafos.pdf)

## Requisitos

- SDK de .NET 10. Comprueba la instalación con `dotnet --version`.
- Git para clonar el repositorio.

La aplicación y las pruebas usan la biblioteca estándar de .NET.

## Estructura

```text
DeliveryRoutes/
├── DeliveryRoutes.sln
├── Backend/           Grafo, lectores, Dijkstra y planificación
├── Frontend.Console/  Argumentos, entrada interactiva e impresión
├── Data/
│   ├── city.txt
│   ├── packages.txt
│   ├── city_mini.txt
│   └── packages_mini.txt
└── Tests/             Pruebas del backend y del ejecutable
```

`Backend` es una biblioteca de clases. `Frontend.Console` la usa mediante una referencia de proyecto (`ProjectReference`). `Program.cs` recoge la entrada, llama al backend y delega la salida en `RoutePrinter`.

## Ejecución

Abre la carpeta que contiene `DeliveryRoutes.sln` en Visual Studio Code y ejecuta los comandos desde su terminal.

```bash
dotnet build
dotnet run --no-build --project Frontend.Console -- Data/city.txt Data/packages.txt D
dotnet run --no-build --project Frontend.Console -- Data/city_mini.txt Data/packages_mini.txt A
```

El primer comando de ejecución equivale a `dotnet run -- city.txt packages.txt D` del taller, con el proyecto de consola y las rutas de `Data` indicados desde la raíz.

Para que el programa solicite las dos rutas y la posición inicial, ejecútalo sin argumentos.

```bash
dotnet run --no-build --project Frontend.Console
```

Las ubicaciones distinguen mayúsculas y minúsculas. Los lectores aceptan espacios alrededor de los campos, líneas en blanco y comentarios que empiezan con `#`. Los errores de registros indican el archivo y la línea. Los errores de alcanzabilidad indican desde qué ubicación falta un camino permitido y hacia dónde.

## Algoritmos

1. **Construcción del grafo.** Cada ubicación tiene una lista de aristas salientes. Una calle `OneWay` aporta una arista y una calle `TwoWay` aporta dos. Los pesos se guardan en metros.
2. **Dijkstra.** Una `PriorityQueue` extrae primero las ubicaciones con menor distancia acumulada. Se ejecuta desde el origen y desde cada ubicación con tareas. Las distancias se consultan al ordenar las paradas y los predecesores permiten reconstruir el camino de cada tramo en su sentido real.
3. **Vecino más cercano.** Desde la ubicación actual se elige la tarea habilitada de menor distancia. Cada entrega queda habilitada después de la recogida de su paquete.
4. **Inserción.** Se arma otra ruta agregando los paquetes uno a uno. Se prueban todos los pares de huecos que conservan la recogida antes de la entrega. El costo adicional se calcula con los tramos nuevos y los sustituidos. Al insertar al final se calcula únicamente el desplazamiento adicional.
5. **Reubicación.** Se retiran las dos tareas de un paquete y se vuelven a insertar. Se conserva una reubicación si la ruta es válida y su distancia baja. Las pasadas terminan cuando dejan de producir mejoras.
6. **Reinicios.** Se prueba el orden ascendente de los identificadores y se ensayan 256 ordenamientos aleatorios con la semilla 42. Se aplica reubicación a cada candidato y se conserva el recorrido más corto, incluida la alternativa que parte del vecino más cercano.

Al visitar una ubicación se realizan las entregas disponibles y luego las recogidas. Si un paquete se recoge y se entrega allí mismo, se muestra su entrega después de su recogida. Las ubicaciones de paso aparecen en `Camino` y los kilómetros se calculan sumando los metros de los tramos.

Con 30 paquetes, enumerar los órdenes de las 60 tareas respetando la precedencia requeriría revisar `60! / 2^30` combinaciones. Dijkstra resuelve exactamente cada tramo y las heurísticas buscan un orden de paradas de bajo costo en unos segundos.

## Resultados de las pruebas

```bash
dotnet run --no-build --project Tests
```

`dotnet build` terminó con **0 advertencias y 0 errores**. La suite ejecutó **25 pruebas y todas pasaron**, incluidos casos de argumentos, entrada interactiva, formato de salida, calles repetidas, distancias inválidas, acciones inválidas, ubicaciones desconocidas, tareas repetidas o faltantes y puntos inalcanzables.

| Caso | Paquetes recogidos y entregados | Paradas | Tramos con desplazamiento | Total comprobado |
| --- | ---: | ---: | ---: | ---: |
| Principal desde D | 30 de 30 | 45 | 44 | 30,38 km |
| Pequeño desde A | 3 de 3 | 5 | 5 | 2,44 km |

Se cotejaron ambas salidas con los archivos originales. Las 112 aristas recorridas del caso principal y las 11 del ejemplo pequeño siguen el sentido permitido. Las tareas se realizaron una vez y en su ubicación asignada, cada entrega siguió a su recogida y el peso de las calles coincide con cada tramo impreso. Una segunda ejecución produjo la misma salida del caso principal.

El vecino más cercano recorrió **40,52 km** en su etapa inicial. La ruta final recorre **30,38 km**, cumple el nivel máximo de calidad del taller (hasta 32,00 km) e iguala la referencia del docente. La bonificación exige una distancia estrictamente menor.

## Salida completa del caso principal

```text
Posición inicial: D
Paquetes: 30 Ubicaciones: 100 Calles: 142 (30 de un solo sentido)
1. En D: recoger paquete 18.
2. Ir de D a AR (1110 m): recoger paquete 20.
   Camino: D -> BT -> P -> CB -> AD -> AR
3. Ir de AR a BB (150 m): recoger paquete 16.
   Camino: AR -> BB
4. Ir de BB a AJ (400 m): recoger paquetes 23 y 26.
   Camino: BB -> AJ
5. Ir de AJ a BE (1660 m): recoger paquete 7.
   Camino: AJ -> BB -> AR -> AD -> CB -> P -> BT -> BE
6. Ir de BE a X (490 m): recoger paquete 12.
   Camino: BE -> E -> X
7. Ir de X a BU (560 m): recoger paquetes 8 y 28.
   Camino: X -> B -> BU
8. Ir de BU a CN (430 m): recoger paquetes 1, 2 y 3.
   Camino: BU -> CN
9. Ir de CN a AM (780 m): recoger paquete 30.
   Camino: CN -> BU -> AM
10. Ir de AM a AX (270 m): recoger paquete 17.
   Camino: AM -> AK -> AX
11. Ir de AX a AQ (170 m): recoger paquete 9.
   Camino: AX -> AQ
12. Ir de AQ a BS (250 m): recoger paquete 25.
   Camino: AQ -> BS
13. Ir de BS a CS (310 m): recoger paquete 19.
   Camino: BS -> CS
14. Ir de CS a CR (830 m): entregar paquete 20.
   Camino: CS -> BS -> CT -> CR
15. Ir de CR a CH (680 m): recoger paquete 10.
   Camino: CR -> BO -> CJ -> CH
16. Ir de CH a CV (510 m): entregar paquete 28.
   Camino: CH -> CJ -> CV
17. Ir de CV a CU (540 m): recoger paquete 15.
   Camino: CV -> BX -> CU
18. Ir de CU a M (1060 m): entregar paquete 1.
   Camino: CU -> CV -> W -> CM -> M
19. Ir de M a AE (430 m): entregar paquete 26.
   Camino: M -> CM -> AE
20. Ir de AE a AB (2130 m): recoger paquete 4.
   Camino: AE -> AP -> AM -> AK -> AX -> F -> BV -> AB
21. Ir de AB a BV (470 m): entregar paquete 19.
   Camino: AB -> BV
22. Ir de BV a BW (1890 m): entregar paquete 30.
   Camino: BV -> F -> AX -> S -> K -> N -> BW
23. Ir de BW a CL (270 m): recoger paquete 14.
   Camino: BW -> CL
24. Ir de CL a R (360 m): recoger paquetes 6 y 21.
   Camino: CL -> R
25. Ir de R a BN (810 m): entregar paquete 7.
   Camino: R -> CL -> BN
26. Ir de BN a AO (1300 m): entregar paquete 3 y recoger paquete 11.
   Camino: BN -> Y -> AV -> CG -> AI -> AO
27. Ir de AO a AI (170 m): recoger paquete 24.
   Camino: AO -> AI
28. Ir de AI a BM (550 m): entregar paquetes 2 y 10.
   Camino: AI -> AS -> BM
29. Ir de BM a BI (1750 m): recoger paquete 13.
   Camino: BM -> AS -> BH -> BL -> CO -> BI
30. Ir de BI a BY (990 m): entregar paquete 16.
   Camino: BI -> CO -> AZ -> V -> O -> BY
31. Ir de BY a Q (390 m): recoger paquetes 22 y 29.
   Camino: BY -> Q
32. Ir de Q a AA (1450 m): entregar paquete 12.
   Camino: Q -> BJ -> CI -> Z -> AA
33. Ir de AA a AC (900 m): entregar paquete 17.
   Camino: AA -> Z -> CI -> AC
34. Ir de AC a CD (130 m): entregar paquete 25.
   Camino: AC -> CD
35. Ir de CD a BF (710 m): entregar paquetes 18 y 23.
   Camino: CD -> BA -> AG -> BF
36. Ir de BF a AP (760 m): entregar paquetes 11 y 22 y recoger paquete 5.
   Camino: BF -> X -> B -> AP
37. Ir de AP a AT (350 m): entregar paquetes 14 y 15 y recoger paquete 27.
   Camino: AP -> AT
38. Ir de AT a AQ (200 m): entregar paquete 6.
   Camino: AT -> AQ
39. Ir de AQ a CT (350 m): entregar paquete 4.
   Camino: AQ -> BS -> CT
40. Ir de CT a T (1420 m): entregar paquetes 24 y 27.
   Camino: CT -> BK -> CV -> W -> CF -> T
41. Ir de T a BE (440 m): entregar paquete 21.
   Camino: T -> BE
42. Ir de BE a CP (460 m): entregar paquete 9.
   Camino: BE -> BT -> CP
43. Ir de CP a AD (670 m): entregar paquetes 5 y 13.
   Camino: CP -> BT -> P -> CB -> AD
44. Ir de AD a AR (280 m): entregar paquete 8.
   Camino: AD -> AR
45. Ir de AR a AJ (550 m): entregar paquete 29.
   Camino: AR -> BB -> AJ
Todos los paquetes fueron recogidos y entregados.
Recorrido total: 30.38 km
```

## Salida completa del ejemplo pequeño

```text
Posición inicial: A
Paquetes: 3 Ubicaciones: 7 Calles: 7 (1 de un solo sentido)
1. Ir de A a E (550 m): recoger paquete 2.
   Camino: A -> B -> E
2. Ir de E a C (350 m): recoger paquete 1.
   Camino: E -> B -> C
3. Ir de C a D (200 m): entregar paquete 2.
   Camino: C -> D
4. Ir de D a G (520 m): entregar paquete 1 y recoger paquete 3.
   Camino: D -> F -> G
5. Ir de G a A (820 m): entregar paquete 3.
   Camino: G -> F -> E -> B -> A
Todos los paquetes fueron recogidos y entregados.
Recorrido total: 2.44 km
```
