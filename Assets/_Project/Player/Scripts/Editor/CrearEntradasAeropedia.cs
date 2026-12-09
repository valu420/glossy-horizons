// Épica E12 · Aeropedia (HU-55, CA3): crea las entradas de la Aeropedia como ScriptableObject en Core/Resources/Aeropedia.
// Solo crea las que falten (nunca pisa lo que el equipo haya editado a mano). Menú: Glossy Horizons > Aeropedia > Crear entradas.
// Para agregar una entrada nueva sin programar: Create > Glossy Horizons > Entrada de Aeropedia en esa misma carpeta.
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CrearEntradasAeropedia
{
    public const string Carpeta = "Assets/_Project/Core/Resources/Aeropedia";

    struct Def
    {
        public string id, zona, tipo, titulo, descripcion, colores, dato, pista, imagen, objeto;
        public int orden, version;
        public float altura, aviso, foto;
        public bool seguir;
    }

    static Def[] Definiciones()
    {
        const string PistaKioscoA = "Una de las imágenes del kiosco de la Aeropedia, en el lobby del Glossy Hub. Acércate y presiona E.";
        const string PistaKioscoV = "Una de las imágenes del kiosco del vestidor, en el Glossy Hub. Acércate y presiona E.";
        const string PistaMariposa = "Usa la placa con E del mariposario para conocer a todas sus especies.";
        return new[]
        {
            // ---------- Hub: kioscos (HU-50)
            K(1, "Aeropedia_01_FrutigerFamily", "La familia Frutiger",
              "Este mapa reúne a la familia Frutiger: las estéticas que llenaron las pantallas más o menos entre 2004 y 2013, como Frutiger Aero, Frutiger Metro, Frutiger Eco, Cybercore y Vectorflourish. " +
              "El nombre lo propuso en 2017 Sofi Lee, del Consumer Aesthetics Research Institute, y junta dos ideas: las tipografías limpias de Adrian Frutiger y Windows Aero, el diseño de vidrio de Windows Vista y Windows 7. " +
              "Todas comparten alta definición, naturaleza, vidrio brillante, auroras, burbujas, agua y pasto. Detrás de todo había una idea muy optimista: que la tecnología podía hacer el mundo más amable.", PistaKioscoA),
            K(2, "Aeropedia_02_Frutiger1", "Ciudad y planeta verde",
              "Un globo terráqueo de vidrio verde flota sobre una ciudad junto al lago, con un camino de pasto y globos aerostáticos en el cielo. " +
              "Es la idea central del Frutiger Aero: la tecnología y la naturaleza no compiten, conviven. Las ciudades del futuro se imaginaban limpias, de vidrio y rodeadas de verde. " +
              "Hoy mucha gente recuerda estas imágenes como \"el futuro que nos prometieron\", y por eso la estética volvió con tanta fuerza.", PistaKioscoA),
            K(3, "Aeropedia_03_Frutiger2", "Burbujas sobre la colina",
              "Cielo azul, nubes esponjosas, una colina de pasto brillante y burbujas por todas partes; el avión y los rascacielos de vidrio hablan de viajar y estar conectados. " +
              "Paisajes así salían en fondos de pantalla, anuncios y cajas de programas de la época. " +
              "Todo se ve nítido, saturado y lleno de luz, como si el día siempre estuviera recién empezando.", PistaKioscoA),
            K(4, "Aeropedia_04_Frutiger3", "El brote del mundo",
              "Un planeta de cristal con un brote verde descansa sobre una piscina de baldosas. " +
              "El brote es un símbolo clásico de la rama ecológica de la estética, que a veces se llama Frutiger Eco: crecimiento, energía limpia y cuidado del planeta. " +
              "Las empresas de tecnología usaban imágenes como esta para decir que su futuro también sería verde.", PistaKioscoA),
            K(5, "Vestidor_01_Frutiger4", "Peces en el valle",
              "Peces payaso nadan dentro de burbujas sobre un valle soleado. " +
              "Mezclar el agua con el cielo y el pasto es uno de los juegos favoritos del Frutiger Aero: los elementos se cruzan como en un sueño. " +
              "Aun así, todo se ve tan limpio y real como una foto de alta definición, que en esos años era la gran novedad de las pantallas.", PistaKioscoV),
            K(6, "Vestidor_02_Frutiger5", "Tecnología acuática",
              "Monitores, ratones y reproductores de música brillantes salpicados de agua, entre delfines y mariposas. " +
              "En los 2000 los aparatos se mostraban translúcidos y frescos, casi como si fueran de hielo o de gel. " +
              "Es el skeuomorfismo de la época: lo digital imitaba materiales reales como el vidrio, el agua y el plástico pulido para sentirse cercano.", PistaKioscoV),
            K(7, "Vestidor_03_Frutiger6", "Ola de cristal",
              "Una ola cristalina atraviesa una ciudad de vidrio azul, con una gran esfera transparente y pasto fresco al frente. " +
              "Vidrio, reflejos y azul cielo son los ingredientes de Windows Aero, cuyo nombre se explicaba como Auténtico, Enérgico, Reflectivo y Abierto. " +
              "Esa misma transparencia es la que usan las ventanas de esta Aeropedia.", PistaKioscoV),
            K(8, "Vestidor_04_Frutiger9", "Mundo conectado",
              "Pasto verde, un árbol, una ciudad de vidrio y un globo terráqueo brillante, acompañados de íconos de mensajería. " +
              "Recuerda la época en que internet se pintaba como un lugar luminoso y amable. " +
              "Chatear con amigos del otro lado del mundo todavía se sentía como magia, y las imágenes lo celebraban con burbujas y luz.", PistaKioscoV),
            K(9, "Vestidor_05_Frutiger8", "La casa del árbol soleado",
              "Una casita entre árboles, globos aerostáticos, mariposas y un delfín saltando en el cielo. La naturaleza exagerada y feliz es el corazón de esta estética. " +
              "Hacia 2013 el diseño plano, como el de iOS 7, reemplazó estos mundos brillantes. " +
              "Hoy vuelven gracias a la nostalgia de quienes crecieron con ellos, y hasta el diseño Liquid Glass de 2025 se compara con el Frutiger Aero.", PistaKioscoV),

            // ---------- Hub: momento para fotografiar (HU-52)
            new Def { id = "momento_robot_recepcion", zona = "Hub", tipo = "momento", orden = 20, version = 3, titulo = "HelperBot, el anfitrión del Hub",
                      descripcion = "HelperBot es la cara amigable que te recibe en la recepción del Glossy Hub, siempre dispuesto a ayudarte " +
                                    "en todo momento. Lo sabe todo: cada zona, cada rincón y cada secreto del Hub, así que si tienes una duda, él " +
                                    "tiene la respuesta. Su cuerpo de burbuja de vidrio y su pantalla sonriente son puro Frutiger Aero: tecnología " +
                                    "amable, transparente y optimista. Es el mismo rostro que se enciende en tu Aeropedia para acompañarte. Si alguna vez te " +
                                    "pierdes, búscalo: su sonrisa en pantalla es la señal de que todo va a estar bien.",
                      pista = "Busca el ícono de la cámara en la recepción del lobby y tómale una foto a quien te da la bienvenida.",
                      objeto = "Mascota_Burbuja", altura = 0.45f, aviso = 9f, foto = 14f },

            // ---------- Hub: momentos de la piscina, los delfines y el planeta (HU-52)
            // Datos: CARI (cari.institute/aesthetics/frutiger-aero) y Wikipedia (Frutiger Aero).
            new Def { id = "momento_piscina_aqua", zona = "Hub", tipo = "momento", orden = 21, version = 2, titulo = "La piscina Aqua",
                      descripcion = "Agua turquesa, baldosas brillantes, flotadores de colores y palmeras bajo un cielo sin nubes. " +
                                    "El Consumer Aesthetics Research Institute (CARI), el grupo de investigación que le puso nombre al Frutiger Aero, " +
                                    "registra \"Aqua\" como uno de sus nombres alternativos, igual que se llamaba Aqua el diseño de interfaz de Apple " +
                                    "de esos años, con botones que parecían gotas de gel azul. " +
                                    "El agua cristalina es perfecta para esta estética porque junta dos de sus ingredientes favoritos: " +
                                    "superficies brillantes que reflejan la luz y naturaleza fresca y limpia.",
                      pista = "Busca el ícono de la cámara sobre la piscina del Hub y fotografía su agua turquesa.",
                      objeto = "Agua_Viva", altura = 2.6f, aviso = 14f, foto = 28f },

            new Def { id = "momento_delfines_seapunk", zona = "Hub", tipo = "momento", orden = 22, version = 1, titulo = "Los delfines seapunk",
                      descripcion = "Tres delfines nadan y saltan frente al mirador del Hub, entre corales, peces y agua cristalina. " +
                                    "Según Wikipedia, el Frutiger Aero absorbió imágenes del seapunk, una subcultura de internet nacida en Tumblr " +
                                    "a comienzos de los 2010, que llenaba todo de agua y peces tropicales inspirada en el videojuego Ecco the Dolphin (1992). " +
                                    "Cuando la estética volvió a hacerse popular, el diario The Guardian contó que su etiqueta en TikTok estaba llena " +
                                    "de videos de delfines nariz de botella saltando fuera del agua.",
                      pista = "Desde el mirador o la playita, fotografía a uno de los delfines cuando veas el ícono de la cámara sobre él.",
                      objeto = "Delfin_1,Delfin_2,Delfin_3", altura = 1.2f, aviso = 30f, foto = 45f, seguir = true },

            new Def { id = "momento_planeta_web20", zona = "Hub", tipo = "momento", orden = 23, version = 2, titulo = "El planeta de la Web 2.0",
                      descripcion = "Un globo terráqueo de vidrio azul, abierto en una esquina, deja caer su agua en la pileta del parque. " +
                                    "CARI también llama a esta estética \"Web 2.0\", la época en que internet se volvió social y todos empezaron a compartir. " +
                                    "En sus imágenes el planeta era un símbolo de un mundo conectado, y la naturaleza y la tecnología aparecían en armonía, " +
                                    "como una utopía donde el progreso y el cuidado del ambiente podían ir juntos. " +
                                    "El vidrio y el brillo de este globo son los mismos que CARI menciona entre sus rasgos: materiales transparentes, diseño brillante y skeuomorfismo.",
                      pista = "En el parque del Hub hay una fuente con forma de planeta: fotografíala cuando veas el ícono de la cámara.",
                      objeto = "Fuente_Planeta", altura = 0.6f, aviso = 12f, foto = 24f },

            // ---------- Dark Aero: imágenes de la pantalla Aeropedia de la zona, el koi del cielo y el logro de los orbes
            DA(1, "01_QueEs", "Dark Aero",
              "La versión oscura del Frutiger Aero: el mismo brillo y el mismo cristal, pero de noche. También se le conoce como Mata Nero, Frutiger Dark o Frutiger Ego. " +
              "Cambia los cielos azules por fondos negros o muy oscuros, y las burbujas por esferas de vidrio que brillan en verde y azul eléctrico."),
            DA(2, "02_Origen", "¿Por qué nace?",
              "Aparece a principios de los 2000 como una variante del Frutiger Aero, cuando el Y2K Futurism daba paso a un diseño más brillante. " +
              "El Frutiger Aero mostraba naturaleza y optimismo; el Dark Aero dejó lo ecológico y puso el foco en la electrónica. " +
              "Servía para anunciar tecnología de gama alta, y su look limpio siguió usándose después de la caída del Frutiger Aero."),
            DA(3, "03_Historia", "Cómo se llegó al Dark Aero",
              "Del plástico translúcido y el cromo del Y2K Futurism (1999-2002) se pasó a los cielos y burbujas del Frutiger Aero. Con Windows Vista llegó el vidrio Aero, " +
              "y hacia 2010 el cine, los juegos de velocidad y la música electrónica subieron la versión nocturna. El diseño plano de 2013 la apagó, " +
              "pero hoy vuelve por nostalgia, ya con el nombre de Dark Aero. Casi todo lo que se sabe viene de wikis de la comunidad: hay poca documentación oficial."),
            DA(4, "04_Marcas", "Marcas y productos",
              "Las wikis de la comunidad la ven en Windows Longhorn (la beta de Vista) y en el fondo por defecto de Windows 10 (2015), en los fondos de los teléfonos Sony Xperia (2011-2014), " +
              "en el Coverflow de iOS, en la Nintendo 3DS negra, en los primeros teléfonos Droid de Android y en la publicidad de los chicles 5 Gum."),
            DA(5, "05_CineJuegos", "Cine, juegos y música",
              "Fuera del trabajo se asocia con películas como Cars (2006), Cars 2 (2011) y TRON: Legacy (2010); con juegos como Need for Speed: Carbon (2006), Split/Second (2010) o Audiosurf (2008); " +
              "con la electrónica de deadmau5 y TheFatRat, y con temas de PC como \"Only Black\" de Windows 7 o SkeuoCord para Discord (2021)."),
            DA(6, "06_Ciudad", "La ciudad",
              "Esta zona es una ciudad Dark Aero de noche: torres de vidrio negro, neón verde y reflejos en el piso mojado. " +
              "Hay 10 orbes verdes por encontrar, seis a pie de calle y cuatro en las alturas: sube las torres con las plataformas de salto, cruza el puente de cristal y recórrela en moto."),
            DA(7, "07_CubosNegros", "Cubos de obsidiana",
              "Cubos negros pulidos que reflejan una luz blanca muy limpia. Renders 3D como este fueron fondos de pantalla muy descargados a finales de los 2000. " +
              "El negro brillante, que a veces se llamaba \"negro piano\", era el acabado de moda en la electrónica de la época, como la primera PlayStation 3: elegante, nocturno y lleno de reflejos, igual que el Dark Aero."),
            DA(8, "08_PlanetaVerde", "El planeta digital",
              "Un globo terráqueo de vidrio verde brilla sobre un piso de hexágonos, rodeado de cintas de luz. " +
              "Es la cara tecnológica del Dark Aero: el planeta ya no es de pasto y agua como en el Frutiger Aero, sino una red de luz. " +
              "Imágenes así abrían presentaciones, programas y videos de tecnología de la época."),
            DA(9, "09_CristalVerde", "Cristal verde líquido",
              "Formas negras y pulidas atravesadas por un vidrio verde que parece líquido. Es el Dark Aero en estado puro: fondo oscuro, brillo de alto contraste y un verde eléctrico que parece encendido desde dentro. " +
              "El verde sobre negro también se volvió el color de muchos productos de juego de esos años, como la Xbox 360."),
            new Def { id = "momento_koi_holograma", zona = "DarkAero", tipo = "momento", orden = 20, version = 1, titulo = "El koi mariposa de luz",
                      descripcion = "Un koi gigante hecho de luz nada en el cielo de la ciudad. Por sus aletas largas y ondulantes se parece al koi mariposa, " +
                                    "que en Japón llaman hirenaga, \"aleta larga\". Esta variedad salió de cruzar koi con carpas de aletas largas; la historia más repetida dice que venían de Indonesia, " +
                                    "y se hizo famosa en Estados Unidos con el nombre de butterfly koi. Los koi de colores, o nishikigoi, se criaron primero en Japón, en la región de Niigata.",
                      colores = "Naranja y blanco, con el brillo aqua de un holograma.",
                      dato = "En la leyenda china de la Puerta del Dragón, la carpa que logra subir la cascada se convierte en dragón. Por eso el koi es un símbolo de perseverancia.",
                      pista = "Mira al cielo de Dark Aero: cuando veas el ícono de la cámara sobre el koi gigante, tómale una foto.",
                      objeto = "Pez_Holograma_Gigante", altura = 6f, aviso = 260f, foto = 280f, seguir = true },
            new Def { id = "darkaero_orbes", zona = "DarkAero", tipo = "info", orden = 30, version = 1, titulo = "La ciudad encendida",
                      descripcion = "Encontraste los 10 orbes verdes de Dark Aero, en la calle y en lo alto de las torres. Ganaste la recompensa \"Luces de la ciudad\".",
                      pista = "Encuentra los 10 orbes verdes de Dark Aero.", imagen = "06_Ciudad" },

            // ---------- Frutiger Evil: páginas del terminal, tipos de ventana emergente y el logro del minijuego
            E(1, "Hist_1_Aero", "¿Qué es Frutiger Aero?",
              "Es la estética digital que dominó desde mediados de los 2000 hasta inicios de los 2010: superficies brillantes y translúcidas, burbujas, gotas de agua, cielos azules, pasto y naturaleza mezclada con tecnología. " +
              "Piensa en las interfaces de cristal de aquella época (como Windows Aero), los fondos de pantalla con peces y los botones que parecían de gel.", PistaTerminal),
            E(2, "Hist_2_Aqua", "La promesa",
              "Frutiger Aero vendía una idea simple: la tecnología es limpia, amable y transparente, y el futuro es un lugar soleado. Todo se veía fresco y húmedo, como recién lavado. " +
              "En este juego esa cara es la zona Frutiger Aqua: agua clara, luz y calma.", PistaTerminal),
            E(3, "Hist_4_Rotura", "Frutiger Evil: algo se rompe",
              "Frutiger Evil es la versión que inventamos para este juego: qué pasa cuando el optimismo caduca. Las ventanas emergentes no paran, los premios son mentira, aparecen virus y errores, " +
              "y la interfaz amable empieza a insistir demasiado. El brillo sigue ahí, pero ya no es de fiar.", PistaTerminal),
            E(4, "Hist_5_Oficinas", "Las oficinas rojas",
              "El escenario son oficinas abandonadas, de pasillos infinitos al estilo Backrooms: luz roja tenue, alfombras quemadas, humo, murciélagos y carteles de peligro. " +
              "Aun así quedan restos de Aero: burbujas rojas translúcidas con esqueletos de peces dentro y una piscina de agua roja contaminada.", PistaTerminal),
            E(5, "Hist_6_Mision", "Tu misión",
              "Cierra las 12 ventanas emergentes caminando hasta ellas. Cuidado con las ventanas trampa: en vez de cerrarse, se multiplican. " +
              "Al terminar, vuelve al Lobby por el portal.", PistaTerminal),
            V(10, "premio", "Vent_Premio", "El premio falso",
              "\"¡Felicidades! Eres el visitante 1.000.000\". Mensajes así llenaban la web de los 2000: prometían un premio para que hicieras clic, y detrás solo había publicidad o algo peor. " +
              "Aquí el brillo de la ventana es el anzuelo."),
            V(11, "error", "Vent_Error", "La ventana de error",
              "El cuadro de error con su botón de aceptar era parte del día a día con las computadoras de la época. " +
              "En Frutiger Evil los errores ya no avisan de un problema: son el paisaje."),
            V(12, "virus", "Vent_Virus", "La alerta de virus",
              "Las alertas falsas de virus imitaban a los antivirus de verdad para asustar y vender programas inútiles; por eso se les llamó scareware. " +
              "Esta ventana usa el mismo truco: miedo con acabado brillante."),
            V(13, "trampa", "Vent_Trampa", "La ventana trampa",
              "Algunas ventanas emergentes abrían otras nuevas cada vez que intentabas cerrarlas. " +
              "En el minijuego, las trampas hacen lo mismo: al tocarlas se multiplican en lugar de contar."),
            new Def { id = "evil_sistema_limpio", zona = "Evil", tipo = "info", orden = 20, version = 1, titulo = "Sistema limpio",
                      descripcion = "Cerraste todas las ventanas emergentes de las oficinas de Frutiger Evil sin dejarte engañar por los premios falsos. " +
                                    "La luz roja no cambia, pero el sistema por fin quedó en silencio. Ganaste la recompensa \"Antivirus humano\".",
                      pista = "Cierra todas las ventanas emergentes de Frutiger Evil.", imagen = "Hist_6_Mision" },

            // ---------- Mariposario: fichas de las especies (HU-51). La descripción sale de la Mariposapedia.
            M(1, "Mariposa de Cristal", "Azul, aqua, lima, rosa, ámbar y violeta: seis variantes de vidrio.",
              "Es la única especie del mariposario que vuela en seis colores; cuando pasa una bandada parece confeti de vidrio.", PistaMariposa),
            M(2, "Mariposa Cuarzo Rosa", "Rosa chicle y lila.",
              "Sus alas de gelatina tiemblan un poquito cuando se posa, como si estuvieran recién hechas.", PistaMariposa),
            M(3, "Mariposa Mensajera", "Verde cromo líquido.",
              "Su cromo refleja el cielo: de lejos parece cambiar de tono según hacia dónde vuela.", PistaMariposa),
            M(4, "Mariposa Prisma", "Azul, naranja, lima y amarillo, un color en cada ala.",
              "Cuando gira en el aire, su estela trenza los cuatro colores como un pequeño arcoíris.", PistaMariposa),
            M(5, "Mariposa Dorada", "Oro tallado con destellos blancos.",
              "En todo el mariposario vuela una sola: es la especie más difícil de encontrar.", PistaMariposa),

            // ---------- Mariposario: momento para fotografiar (HU-52)
            new Def { id = "momento_capullos", zona = "Mariposario", tipo = "momento", orden = 20, version = 3, titulo = "La vitrina de los capullos",
                      descripcion = "Un capullo representa una nueva vida: adentro, en silencio, la oruga se transforma hasta salir convertida en " +
                                    "mariposa. Es la misma promesa del Frutiger Aero: un mañana más limpio, luminoso y en armonía con la naturaleza, " +
                                    "donde la tecnología ayuda a que todo vuelva a florecer. Por eso esta vitrina de vidrio los cuida como pequeñas " +
                                    "burbujas de futuro, mientras cada capullo se mece despacio esperando su primer vuelo. Cuando una mariposa sale, necesita " +
                                    "unos minutos para inflar y secar sus alas antes de volar: un buen recordatorio de que todo lo nuevo toma su tiempo.",
                      pista = "En el mariposario hay una zona con capullos: fotografíala cuando veas el ícono de la cámara.",
                      objeto = "Zona_Capullos", altura = 0.6f, aviso = 9f, foto = 16f },

            // ---------- Mariposario: carrusel de pantallas (clic en el carrusel, CarruselAeropedia)
            new Def { id = CarruselAeropedia.IdMomento, zona = "Mariposario", tipo = "momento", orden = 21, version = 3, titulo = "El carrusel de mariposas",
                      descripcion = "Sobre el estanque gira despacio un anillo de diez pantallas curvas, como los que coronaban las plazas de las ciudades " +
                                    "en los videojuegos de los 2000. Cada pantalla muestra un fondo de mariposas al estilo Frutiger Aero: cielos limpios, " +
                                    "burbujas, rocío y luz. Al fotografiarlo, sus diez imágenes quedan guardadas en tu Aeropedia.",
                      pista = "Busca el anillo de pantallas que gira sobre el estanque del mariposario y tómale una foto.",
                      objeto = "Carrusel_Imagenes", altura = 0.8f, aviso = 16f, foto = 32f },
            C(1, "Monarca entre el pasto",
              "Vista desde el suelo: una mariposa monarca se posa entre hojas de pasto gigantes mientras pasan gaviotas, un avión y burbujas bajo un arcoíris. " +
              "Mirar el cielo desde abajo, con todo nítido y brillante, es una de las tomas favoritas del Frutiger Aero. " +
              "Dato real: las monarcas viajan miles de kilómetros cada otoño, desde Canadá y Estados Unidos hasta los bosques de México."),
            C(2, "Campo de margaritas",
              "Un prado lleno de margaritas amarillas, una casa blanca a lo lejos y mariposas que revolotean con estelas de luz. " +
              "Es la versión feliz y soleada del hogar que mostraban los fondos de pantalla de los 2000. " +
              "Las mariposas son polinizadoras: al ir de flor en flor llevan el polen que ayuda a nacer nuevas plantas."),
            C(3, "El brote y la mariposa",
              "Una mariposa cola de golondrina descansa sobre un brote con gotas de rocío, entre hojas que vuelan con el viento. " +
              "El brote recién nacido es un símbolo clásico de la estética: crecimiento, frescura y un futuro verde. " +
              "Su nombre viene de las puntas largas de sus alas traseras, que recuerdan la cola de una golondrina."),
            C(4, "Morfo azul al amanecer",
              "Una mariposa azul translúcida, parecida a la morfo, flota sobre el pasto con la luz del sol de frente. " +
              "El desenfoque suave y los destellos imitan las fotos de naturaleza en alta definición de la época. " +
              "El azul de la morfo no viene de un pigmento: lo crean diminutas escamas que reflejan la luz, igual que un vidrio tornasolado."),
            C(5, "Mariposas de cristal azul",
              "Mariposas de vidrio azul vuelan entre ondas de malla brillante y burbujas. Son primas lejanas de la Mariposa de Cristal del mariposario. " +
              "El vidrio pulido y el azul eléctrico eran el sello de las interfaces Aero. " +
              "En la vida real existe la mariposa de alas de cristal, que tiene alas casi transparentes para esconderse a plena vista."),
            C(6, "Arcoíris de alas",
              "Una mariposa con alas de arcoíris sobre un lago, con el sol radiante y burbujas en el aire. " +
              "Los colores saturados y el cielo limpio resumen el optimismo del Frutiger Aero. " +
              "Las mariposas ven más colores que nosotros, incluso la luz ultravioleta, y muchas flores tienen dibujos que solo ellas pueden ver."),
            C(7, "La burbuja gigante",
              "Dos mariposas transparentes dentro de una enorme burbuja, rodeada de burbujas pequeñas y un destello de luz. " +
              "Las burbujas son uno de los íconos más reconocibles de la estética: ligeras, limpias y llenas de reflejos. " +
              "Los colores de una pompa de jabón nacen de la luz que rebota en una capa finísima, el mismo truco que usan algunas alas brillantes."),
            C(8, "Luciérnagas de seda",
              "Mariposas doradas entre círculos de luz y una estela brillante sobre un fondo verde azulado profundo. " +
              "Este lado más oscuro y elegante recuerda a los fondos de los reproductores de música y a los protectores de pantalla de la época. " +
              "Los círculos de luz desenfocada se llaman bokeh, y eran casi obligatorios en el diseño de esos años."),
            C(9, "Remolino naranja",
              "Mariposas naranjas, flores y círculos concéntricos sobre ondas color durazno. " +
              "Es el estilo Vectorflourish, pariente del Frutiger Aero dentro de la familia Frutiger, con formas suaves, remolinos y adornos florales dibujados con vectores. " +
              "Se veía en portadas de revistas, folletos y páginas web de mediados de los 2000."),
            C(10, "Rocío y luz verde",
              "Una mariposa cola de golondrina se acerca a una ramita con gotas de agua, entre hojas, burbujas y luz verde brillante. " +
              "El agua, las plantas y la luz juntas son la fórmula perfecta del Frutiger Aero. " +
              "Muchas mariposas se posan en charcos y piedras húmedas para beber agua con minerales, algo que se conoce como \"charqueo\"."),
        };
    }

    static Def K(int orden, string imagen, string titulo, string descripcion, string pista) =>
        new Def { id = "kiosco_" + imagen, zona = "Hub", tipo = "info", orden = orden, version = 4, titulo = titulo, descripcion = descripcion, pista = pista, imagen = imagen };

    static Def DA(int orden, string imagen, string titulo, string descripcion) =>
        new Def { id = "kiosco_" + imagen, zona = "DarkAero", tipo = "info", orden = orden, version = 1, titulo = titulo, descripcion = descripcion,
                  pista = "Una de las imágenes de la pantalla Aeropedia de Dark Aero. Acércate y presiona E.", imagen = imagen };

    const string PistaTerminal = "Una de las páginas del terminal del vestíbulo de Frutiger Evil. Acércate y presiona E.";

    static Def E(int orden, string imagen, string titulo, string descripcion, string pista) =>
        new Def { id = "evil_" + imagen, zona = "Evil", tipo = "info", orden = orden, version = 1, titulo = titulo, descripcion = descripcion, pista = pista, imagen = imagen };

    static Def V(int orden, string tipo, string imagen, string titulo, string descripcion) =>
        new Def { id = "evil_ventana_" + tipo, zona = "Evil", tipo = "info", orden = orden, version = 1, titulo = titulo, descripcion = descripcion,
                  pista = "Atrapa una ventana emergente de este tipo en las oficinas de Frutiger Evil.", imagen = imagen };

    const string PistaCarrusel = "Fotografía el carrusel de pantallas que gira sobre el estanque del mariposario, o haz clic en una de sus pantallas.";

    static Def C(int n, string titulo, string descripcion) =>
        new Def { id = CarruselAeropedia.Prefijo + "Carrusel_" + n.ToString("00"), zona = "Mariposario", tipo = "info", orden = 40 + n, version = 4,
                  titulo = titulo, descripcion = descripcion, pista = PistaCarrusel, imagen = "Carrusel_" + n.ToString("00") };

    static Def M(int orden, string nombre, string colores, string dato, string pista) =>
        new Def { id = "mariposa_" + nombre, zona = "Mariposario", tipo = "mariposa", orden = orden, titulo = nombre, colores = colores, dato = dato, pista = pista };

    [MenuItem("Glossy Horizons/Aeropedia/Crear entradas")]
    public static int Crear()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Core/Resources")) AssetDatabase.CreateFolder("Assets/_Project/Core", "Resources");
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/_Project/Core/Resources", "Aeropedia");
        int creadas = 0;
        foreach (var d in Definiciones())
        {
            string ruta = Carpeta + "/Entrada_" + Archivo(d.id) + ".asset";
            int version = Mathf.Max(1, d.version);
            if (File.Exists(ruta))
            {
                // el código trae un texto más nuevo: se reescribe (solo textos y altura del ícono)
                var vieja = AssetDatabase.LoadAssetAtPath<EntradaAeropedia>(ruta);
                if (vieja == null || vieja.versionTexto >= version) continue;
                vieja.titulo = d.titulo; vieja.descripcion = d.descripcion; vieja.pista = d.pista;
                if (d.colores != null) vieja.colores = d.colores;
                if (d.dato != null) vieja.datoCurioso = d.dato;
                if (d.altura > 0f) vieja.alturaIcono = d.altura;
                vieja.versionTexto = version;
                EditorUtility.SetDirty(vieja);
                creadas++;
                continue;
            }
            var e = ScriptableObject.CreateInstance<EntradaAeropedia>();
            e.versionTexto = version;
            e.id = d.id; e.zona = d.zona; e.tipo = d.tipo; e.titulo = d.titulo; e.descripcion = d.descripcion;
            e.colores = d.colores; e.datoCurioso = d.dato; e.pista = d.pista; e.orden = d.orden;
            e.objetoEnEscena = d.objeto; e.seguirObjetivo = d.seguir;
            if (d.altura > 0f) e.alturaIcono = d.altura;
            if (d.aviso > 0f) e.distanciaAviso = d.aviso;
            if (d.foto > 0f) e.distanciaFoto = d.foto;
            if (!string.IsNullOrEmpty(d.imagen)) e.imagen = BuscarTextura(d.imagen);
            AssetDatabase.CreateAsset(e, ruta);
            creadas++;
        }
        if (creadas > 0) { AssetDatabase.SaveAssets(); Debug.Log("[Aeropedia] Entradas creadas o actualizadas: " + creadas + " (" + Carpeta + ")"); }
        return creadas;
    }

    // ------------------------------------------------------------------ pruebas: empezar de cero en cada Play
    const string MenuReiniciar = "Glossy Horizons/Aeropedia/Reiniciar registros al dar Play";

    [MenuItem(MenuReiniciar)]
    static void AlternarReiniciar() => EditorPrefs.SetBool(RegistroAeropedia.ClaveReiniciar, !EditorPrefs.GetBool(RegistroAeropedia.ClaveReiniciar, true));

    [MenuItem(MenuReiniciar, true)]
    static bool ValidarReiniciar() { Menu.SetChecked(MenuReiniciar, EditorPrefs.GetBool(RegistroAeropedia.ClaveReiniciar, true)); return true; }

    static string Archivo(string id)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_');
        return id.Replace(' ', '_');
    }

    static Texture2D BuscarTextura(string nombre)
    {
        foreach (var guid in AssetDatabase.FindAssets(nombre + " t:Texture2D"))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(ruta) == nombre) return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }
        return null;
    }
}

/// <summary>Crea las entradas que falten al abrir Unity.</summary>
[InitializeOnLoad]
static class ActualizarEntradasAeropedia
{
    static ActualizarEntradasAeropedia() { EditorApplication.update += Revisar; }

    static void Revisar()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= Revisar;
        try { CrearEntradasAeropedia.Crear(); }
        catch (System.Exception e) { Debug.LogError("[Aeropedia] No se pudieron crear las entradas: " + e); }
    }
}
