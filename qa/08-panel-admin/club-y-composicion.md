# Panel: "Club" (socios y composición)

**Objetivo:** demostrar que el panel cuenta bien a los socios activos:
- solo cuenta a los miembros activos de afiliaciones activas, no a los de las suspendidas;
- muestra las afiliaciones suspendidas y los menores sin cuenta;
- reparte a los socios por plan, por género y por franja de edad real.

**Alcance:** sección "Club" de `/admin`.
**Precondiciones:** punto de control A (ver [para revisar](para-revisar.md)). Edades calculadas para una ejecución
entre el 13/09 y el 16/11. Fuera de ese rango, recalcular con la tabla de datos de prueba.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAN-CLU-01 | P1 | Socios activos | Panel en el punto A. | "Socios activos" = **10** con el hint "En 4 afiliaciones activas". Al tocarla abre Afiliaciones en "Todas" y "Activa". | | |
| PAN-CLU-02 | P1 | Afiliaciones suspendidas | Punto A, luego suspender a Iván. | 0 en el punto A. Tras suspender: 1, y "Socios activos" baja a 9 ("En 3 afiliaciones activas"). Al tocarla abre el filtro "Suspendida". Reactivar a Iván. | | |
| PAN-CLU-03 | P1 | Menores sin cuenta | Punto A. | "Menores sin cuenta" = **4** (Sofía, Mateo, Lucía, Mía), con el hint "Socios menores de 15 del grupo familiar". | | |
| PAN-CLU-04 | P1 | Socios por plan | Punto A, panel "Socios por plan". | QA Familiar 7, QA Bonificado 2, QA Individual 1. El de más socios primero; cada barra proporcional, con la cifra. | | |
| PAN-CLU-05 | P1 | Socios por género | Panel "Socios por género". | Femenino 7 (70 %), Masculino 3 (30 %). | | |
| PAN-CLU-06 | P1 | Socios por edad | Panel "Socios por edad". | Siempre en este orden: Hasta 10 años 1 · 11 a 14 años 3 · 15 a 17 años 1 · 18 a 29 años 2 · 30 a 49 años 3 · 50 años o más 0. | | |
| PAN-CLU-07 | P2 | Los pendientes no cuentan | Con Benja Pendiente. | No suma a "Socios activos" ni a "Menores sin cuenta" hasta que se apruebe. | | |
| PAN-CLU-08 | P2 | Las bajas no cuentan | Quitar a un miembro activo (ADM-MIE-05). | "Socios activos" baja en 1. | | |
| PAN-CLU-09 | P2 | Estado vacío | Base sin afiliaciones activas (al principio de la ejecución). | Los paneles dicen "No hay afiliaciones activas." / "No hay socios activos.". | | |
| PAN-CLU-10 | P3 | Cambio de edad | Cambiar la fecha de nacimiento de Iván a hace 55 años (Mi perfil) y volver al Panel. Restaurarla al terminar. | Pasa de "30 a 49 años" a "50 años o más". | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
