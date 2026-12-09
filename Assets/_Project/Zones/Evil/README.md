# Frutiger Evil — zona

Concepto: **"el Aero que se pudrió"**. La misma promesa de tecnologia limpia y feliz de los 2000,
con su cara oculta: virus, spam, pop-ups, vigilancia y publicidad invasiva.

## Estado
- `Scenes/Zone_Evil.unity`: escena base (portales + jugador), sin contenido propio todavia.
- `Scripts/LimpiezaSistema.cs`: contador del minijuego y valor global `_EVCorrupcion` (1 infectado -> 0 limpio).
- `Scripts/VentanaEmergente.cs`: pop-up que el jugador cierra al acercarse (con variante trampa).

## Estructura
```
Evil/
  Audio/       musica alegre distorsionada, alertas de sistema, estatica
  Materials/   vidrio agrietado, gloss rojo/magenta, pantallas de error
  Models/      campus, oficina, pantallas, camaras de vigilancia
  Prefabs/     VentanaEmergente, VentanaTrampa, mascota inquietante
  Scenes/      Zone_Evil
  Scripts/     minijuego y ambiente
  Shaders/     glitch / corrupcion (leer _EVCorrupcion)
  Textures/Pantalla/  diapositivas de la enciclopedia (01..06)
```

## Paleta
Azul/verde de Aqua virados a magenta, rojo acido y violeta. Alarma roja que baja al limpiar.

## Minijuego "Limpia el sistema"
Cerrar todas las ventanas emergentes. Algunas son trampas (generan mas). A medida que se limpia,
`_EVCorrupcion` baja: el cielo vuelve al azul limpio, el glitch desaparece y la musica se normaliza.
Final: boton de reinicio / antivirus y portal de vuelta al Lobby.

## Enciclopedia (6 diapositivas, mismo estilo limpio que Dark Aero)
1. Que es  2. Origen (ansiedad digital, spam, malware, burbuja punto-com)  3. Historia
4. Marcas y ejemplos  5. Cine y juegos  6. Como se reconoce

## Pendiente
- Montar el escenario en la escena (campus corporativo, cielo saturado, grietas).
- Prefabs de ventana (normal y trampa) y colocar ~12 por la zona.
- Shader de glitch que lea `_EVCorrupcion`.
- Pantalla de enciclopedia y audio.
