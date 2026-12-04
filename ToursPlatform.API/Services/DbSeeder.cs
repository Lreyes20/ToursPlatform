using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ToursPlatform.Models;

namespace ToursPlatform.Services;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp, IConfiguration config)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Crea la base de datos y todas las tablas en SQL Server si aún no existen
        await db.Database.EnsureCreatedAsync();

        foreach (var rol in RolesSistema.Lista)
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        var email = config["Seed:AdminEmail"] ?? "admin@agencia.local";
        var pass = config["Seed:AdminPassword"] ?? "AdminTours#2026!";
        if (await userManager.FindByEmailAsync(email) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                NombreCompleto = "Administrador Principal",
                Activo = true
            };
            var res = await userManager.CreateAsync(admin, pass);
            if (res.Succeeded) await userManager.AddToRoleAsync(admin, "Admin");
        }

        if (!await db.Configuraciones.AnyAsync())
        {
            db.Configuraciones.Add(new ConfiguracionAgencia());
            await db.SaveChangesAsync();
        }

        if (!await db.Tours.AnyAsync())
        {
            db.Tours.AddRange(
                new Tour
                {
                    TituloEs = "Caminata Volcán Arenal y Senderos de Lava",
                    TituloEn = "Arenal Volcano Lava Trails & Viewpoint Hike",
                    Slug = "caminata-volcan-arenal",
                    Zona = "Volcán Arenal",
                    Categoria = "Aventura",
                    Etiquetas = "volcanes, fauna, caminata, familia",
                    ResumenEs = "Recorre antiguos flujos de lava, bosque lluvioso y miradores panorámicos con guía naturalista certificado.",
                    ResumenEn = "Hike historic lava flows, lush rainforest and panoramic viewpoints with a certified naturalist guide.",
                    DescripcionEs = "Vive una expedición inolvidable por los senderos volcánicos del Arenal. Nuestro guía naturalista te llevará por antiguos campos de lava de 1968, bosque primario lleno de tucanes y monos aulladores, culminando en un mirador espectacular con frutas tropicales frescas.",
                    DescripcionEn = "Experience an unforgettable expedition along Arenal's volcanic trails. Our naturalist guide leads you across historic 1968 lava fields and primary rainforest teeming with toucans and howler monkeys, ending at a breathtaking viewpoint with fresh tropical fruit.",
                    DuracionMinutos = 240,
                    PrecioAdulto = 85m,
                    PrecioNino = 55m,
                    Capacidad = 16,
                    ItinerarioEs = "08:00 Salida desde La Fortuna\n08:45 Inicio del sendero de lava 1968\n10:30 Mirador panorámico y frutas tropicales\n12:00 Regreso al punto de encuentro",
                    QueLlevarEs = "Calzado cerrado de caminata\nCapa impermeable ligera\nRepelente biodegradable\nBotella de agua reutilizable",
                    EstadoCaminos = "Carretera asfaltada hasta la entrada; últimos 800 m en lastre compacto.",
                    MejoresHorasSalida = "08:00 AM para cielos despejados",
                    InfoPeajes = "Sin peajes desde La Fortuna.",
                    Recomienda4x4 = false,
                    Latitud = 10.462600m,
                    Longitud = -84.703200m,
                    ImagenPrincipalUrl = "https://images.unsplash.com/photo-1518182170546-07661fd94144?auto=format&fit=crop&w=1200&q=80",
                    YoutubeVideoId = "https://www.youtube.com/watch?v=LXb3EKWsInQ",
                    Destacado = true,
                    Activo = true,
                    Paradas =
                    [
                        new ParadaRuta { Nombre = "Mirador El Silencio", Tipo = "Mirador", Descripcion = "Vista directa al cono volcánico y al Lago Arenal.", Latitud = 10.468200m, Longitud = -84.682100m, Orden = 1 },
                        new ParadaRuta { Nombre = "Soda Típica La Palma", Tipo = "Restaurante", Descripcion = "Café chorreado y comida típica en ruta.", Latitud = 10.471500m, Longitud = -84.661000m, Orden = 2 }
                    ],
                    Faqs =
                    [
                        new TourFaq { Pregunta = "¿Es apto para niños y familias?", Respuesta = "Sí, es un sendero moderado recomendado desde los 6 años." },
                        new TourFaq { Pregunta = "¿Qué pasa si llueve?", Respuesta = "El tour opera con lluvia ligera; ofrecemos capas impermeables." }
                    ],
                    Fotos =
                    [
                        new TourFoto { Url = "https://images.unsplash.com/photo-1596394516093-501ba68a0ba6?auto=format&fit=crop&w=1200&q=80", TextoAlt = "Bosque lluvioso tropical en ruta al Volcán Arenal", Orden = 1 },
                        new TourFoto { Url = "https://images.unsplash.com/photo-1551632811-561732d1e306?auto=format&fit=crop&w=1200&q=80", TextoAlt = "Sendero panorámico de caminata guiada", Orden = 2 },
                        new TourFoto { Url = "https://images.unsplash.com/photo-1519681393784-d120267933ba?auto=format&fit=crop&w=1200&q=80", TextoAlt = "Mirador volcánico al atardecer", Orden = 3 }
                    ]
                },
                new Tour
                {
                    TituloEs = "Puentes Colgantes y Avistamiento de Fauna",
                    TituloEn = "Cloud Forest Hanging Bridges & Wildlife",
                    Slug = "puentes-colgantes-fauna",
                    Zona = "Monteverde",
                    Categoria = "Naturaleza",
                    Etiquetas = "fauna, bosque, aventura, familia",
                    ResumenEs = "Camina sobre el dosel del bosque nuboso observando quetzales, monos y perezosos con telescopio.",
                    ResumenEn = "Walk above the cloud forest canopy spotting quetzals, monkeys and sloths through a pro scope.",
                    DescripcionEs = "Recorrido guiado por 8 puentes colgantes suspendidos sobre la neblina del bosque nuboso de Monteverde, ideal para amantes de la fotografía y la biodiversidad.",
                    DescripcionEn = "Guided walk across 8 suspension bridges hovering over Monteverde's misty cloud forest, ideal for wildlife photography and biodiversity lovers.",
                    DuracionMinutos = 180,
                    PrecioAdulto = 72m,
                    PrecioNino = 48m,
                    Capacidad = 12,
                    ItinerarioEs = "07:30 Registro y entrega de equipo\n08:00 Caminata por 8 puentes colgantes\n10:30 Café artesanal en mirador",
                    QueLlevarEs = "Abrigo ligero\nZapatos cómodos\nCámara fotográfica",
                    EstadoCaminos = "Camino de montaña con pendientes; se recomienda vehículo alto o 4x4 en época lluviosa.",
                    MejoresHorasSalida = "07:30 AM (mayor actividad de aves)",
                    Recomienda4x4 = true,
                    Latitud = 10.300900m,
                    Longitud = -84.806500m,
                    ImagenPrincipalUrl = "https://images.unsplash.com/photo-1589394815804-964ed0be2eb5?auto=format&fit=crop&w=1200&q=80",
                    YoutubeVideoId = "https://www.youtube.com/watch?v=LXb3EKWsInQ",
                    Destacado = true,
                    Activo = true
                },
                new Tour
                {
                    TituloEs = "Catamarán al Atardecer y Snorkel en Playa",
                    TituloEn = "Sunset Catamaran & Reef Snorkeling",
                    Slug = "catamaran-atardecer-manuel-antonio",
                    Zona = "Manuel Antonio",
                    Categoria = "Playa",
                    Etiquetas = "playa, snorkel, delfines, atardecer",
                    ResumenEs = "Navega por la costa del Pacífico, observa delfines, haz snorkel en arrecife y disfruta un atardecer inolvidable.",
                    ResumenEn = "Sail along the Pacific coast, spot dolphins, snorkel pristine reefs and enjoy a golden sunset.",
                    DescripcionEs = "Embárcate en un catamarán de lujo con bebidas tropicales, almuerzo fresco a bordo, equipo de snorkel incluido y música relajante frente a los acantilados de Manuel Antonio.",
                    DescripcionEn = "Board a spacious catamaran with tropical drinks, freshly prepared lunch onboard, snorkeling gear included and stunning views of Manuel Antonio's coastline.",
                    DuracionMinutos = 270,
                    PrecioAdulto = 95m,
                    PrecioNino = 60m,
                    Capacidad = 24,
                    ItinerarioEs = "13:30 Zarpe desde Marina Pez Vela\n14:30 Avistamiento de delfines y snorkel\n16:30 Almuerzo a bordo\n17:45 Atardecer en altamar",
                    QueLlevarEs = "Traje de baño y toalla\nBloqueador solar biodegradable\nLentes de sol",
                    EstadoCaminos = "Carretera costanera completamente asfaltada.",
                    MejoresHorasSalida = "01:30 PM (salida de atardecer)",
                    Recomienda4x4 = false,
                    Latitud = 9.402700m,
                    Longitud = -84.161900m,
                    ImagenPrincipalUrl = "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?auto=format&fit=crop&w=1200&q=80",
                    Destacado = true,
                    Activo = true
                },
                new Tour
                {
                    TituloEs = "Expedición Catarata Río Celeste y Laguna Azul",
                    TituloEn = "Rio Celeste Waterfall & Turquoise Lagoon",
                    Slug = "catarata-rio-celeste",
                    Zona = "Parque Tenorio",
                    Categoria = "Aventura",
                    Etiquetas = "cataratas, senderismo, naturaleza, fotografia",
                    ResumenEs = "Descubre el fenómeno natural de las aguas turquesas en el Parque Nacional Volcán Tenorio.",
                    ResumenEn = "Discover the natural turquoise waters phenomenon inside Tenorio Volcano National Park.",
                    DescripcionEs = "Camina por el bosque tropical húmedo hasta la famosa catarata de agua celeste, los teñideros donde el río cambia de color y la laguna azul rodeada de naturaleza virgen.",
                    DescripcionEn = "Hike through lush rainforest to the iconic turquoise waterfall, the mineral mixing point and the serene blue lagoon surrounded by pristine jungle.",
                    DuracionMinutos = 360,
                    PrecioAdulto = 110m,
                    PrecioNino = 75m,
                    Capacidad = 14,
                    ItinerarioEs = "07:00 Salida hacia Parque Tenorio\n09:00 Sendero Catarata Río Celeste\n11:30 Los Teñideros y Laguna Azul\n13:00 Almuerzo típico costarricense",
                    QueLlevarEs = "Zapatos con buen agarre\nRopa de cambio\nCámara resistente al agua",
                    EstadoCaminos = "Ruta asfaltada con tramos rurales en buen estado.",
                    MejoresHorasSalida = "07:00 AM para evitar filas en el parque",
                    Recomienda4x4 = false,
                    Latitud = 10.703700m,
                    Longitud = -84.991200m,
                    ImagenPrincipalUrl = "https://images.unsplash.com/photo-1432405972618-c60b0225b8f9?auto=format&fit=crop&w=1200&q=80",
                    Destacado = true,
                    Activo = true
                },
                new Tour
                {
                    TituloEs = "Tour Express Mirador y Café Artesanal (1 Hora)",
                    TituloEn = "Express Viewpoint & Artisan Coffee Tour (1 Hour)",
                    Slug = "tour-express-mirador-1h",
                    Zona = "La Fortuna",
                    Categoria = "Aventura",
                    Etiquetas = "express, mirador, cafe, 1 hora, horarios flexibles",
                    ResumenEs = "Recorrido guiado de 1 hora con salidas cada hora de 08:00 AM a 05:00 PM. Ideal para elegir la hora exacta que prefieras.",
                    ResumenEn = "1-hour guided experience with hourly departures from 08:00 AM to 05:00 PM. Pick the exact hour that fits your itinerary.",
                    DescripcionEs = "Disfruta un recorrido dinámico de 1 hora por miradores panorámicos y plantación de café artesanal en La Fortuna. Cuenta con 9 horarios distintos al día (de 08:00 a 17:00) y validación real de cupos y guías por hora.",
                    DescripcionEn = "Enjoy a dynamic 1-hour tour through scenic viewpoints and an artisan coffee plantation in La Fortuna. Features 9 hourly departure slots per day (08:00 to 17:00) with real-time seat and guide availability.",
                    DuracionMinutos = 60,
                    HoraApertura = "08:00",
                    HoraCierre = "17:00",
                    HorariosSalida = null,
                    PrecioAdulto = 35m,
                    PrecioNino = 20m,
                    Capacidad = 16,
                    GuiasRequeridos = 1,
                    ItinerarioEs = "00 min Bienvenida en mirador principal\n20 min Recorrido guiado por sendero panorámico\n45 min Degustación de café artesanal costarricense",
                    QueLlevarEs = "Zapatos cómodos\nBloqueador solar\nCámara o celular",
                    EstadoCaminos = "Acceso 100% asfaltado apto para cualquier vehículo.",
                    MejoresHorasSalida = "Salidas cada hora de 08:00 AM a 04:00 PM",
                    Recomienda4x4 = false,
                    Latitud = 10.471800m,
                    Longitud = -84.645300m,
                    ImagenPrincipalUrl = "https://images.unsplash.com/photo-1501785888041-af3ef285b470?auto=format&fit=crop&w=1200&q=80",
                    Destacado = true,
                    Activo = true
                }
            );

            db.Articulos.AddRange(
                new ArticuloBlog
                {
                    Titulo = "Guía práctica para manejar en ruta hacia el Volcán Arenal",
                    TituloEn = "Practical Driving Guide to Arenal Volcano & La Fortuna",
                    Slug = "guia-ruta-volcan-arenal",
                    Extracto = "Consejos de carreteras, paradas estratégicas, combustible y mejores horas para salir sin presas.",
                    ExtractoEn = "Road tips, scenic viewpoints, fuel stops and the best departure times to avoid traffic.",
                    Contenido = "Si viajas en carro rentado hacia La Fortuna y el Volcán Arenal, salir antes de las 7:30 AM te permitirá disfrutar vistas despejadas y menos tráfico. Recuerda cargar combustible en Ciudad Quesada y aprovechar los miradores en ruta.",
                    ContenidoEn = "If you are driving a rental car to La Fortuna and Arenal Volcano, departing before 7:30 AM gives you clear volcano views and light traffic. Refuel in Ciudad Quesada and enjoy the scenic viewpoints along the route.",
                    ZonaRelacionada = "Volcán Arenal",
                    Publicado = true
                },
                new ArticuloBlog
                {
                    Titulo = "¿Necesito carro 4x4 para visitar Monteverde y Río Celeste?",
                    TituloEn = "Do I Need a 4x4 Car to Visit Monteverde and Rio Celeste?",
                    Slug = "necesito-4x4-monteverde-rio-celeste",
                    Extracto = "Todo lo que debes saber sobre el estado de las rutas en época seca y lluviosa antes de alquilar tu vehículo.",
                    ExtractoEn = "Everything you need to know about road conditions in dry and green seasons before renting your car.",
                    Contenido = "Para Río Celeste un sedán alto es suficiente durante casi todo el año, mientras que en Monteverde durante la época lluviosa (mayo a noviembre) un 4x4 brinda mucha mayor comodidad y seguridad en pendientes.",
                    ContenidoEn = "For Rio Celeste a high-clearance sedan is enough most of the year, while in Monteverde during the rainy season (May to November) a 4x4 SUV provides much better comfort and traction on mountain slopes.",
                    ZonaRelacionada = "Monteverde",
                    Publicado = true
                },
                new ArticuloBlog
                {
                    Titulo = "Qué hacer en Costa Rica en 7 días: itinerario completo de volcanes, selva y playas",
                    TituloEn = "What to Do in Costa Rica in 7 Days: Volcanoes, Rainforest & Beaches Itinerary",
                    Slug = "que-hacer-en-costa-rica-7-dias-itinerario",
                    Extracto = "Ruta día a día diseñada para turistas nacionales e internacionales: Volcán Arenal, Monteverde, Río Celeste y Manuel Antonio.",
                    ExtractoEn = "Day-by-day route designed for international and local travelers: Arenal Volcano, Monteverde, Rio Celeste and Manuel Antonio.",
                    Contenido = "Día 1-2: Llegada y traslado a La Fortuna para recorrer los senderos de lava del Volcán Arenal y disfrutar aguas termales.\n\nDía 3: Excursión a la Catarata Río Celeste en el Parque Nacional Volcán Tenorio.\n\nDía 4-5: Bosque nuboso de Monteverde con puentes colgantes y avistamiento de quetzales y perezosos.\n\nDía 6-7: Costa Pacífica en Manuel Antonio, catamarán al atardecer, snorkel en arrecife y playas de arena blanca.",
                    ContenidoEn = "Days 1-2: Arrive and head to La Fortuna for Arenal Volcano lava trails and natural hot springs.\n\nDay 3: Hike to the turquoise Rio Celeste Waterfall in Tenorio National Park.\n\nDays 4-5: Monteverde cloud forest hanging bridges and wildlife spotting.\n\nDays 6-7: Pacific coast in Manuel Antonio with a sunset catamaran, reef snorkeling and white-sand beaches.",
                    ZonaRelacionada = "Costa Rica",
                    Publicado = true
                },
                new ArticuloBlog
                {
                    Titulo = "Mejor época para viajar a Costa Rica: clima mes a mes y consejos de temporada",
                    TituloEn = "Best Time to Visit Costa Rica: Month-by-Month Weather & Season Tips",
                    Slug = "mejor-epoca-para-viajar-a-costa-rica-clima",
                    Extracto = "Compara la temporada seca (diciembre a abril) y la temporada verde (mayo a noviembre) para elegir las mejores fechas y tarifas.",
                    ExtractoEn = "Compare the dry season (December to April) and green season (May to November) to choose the best dates and rates.",
                    Contenido = "Costa Rica es un destino espectacular todo el año. De diciembre a abril (temporada seca) predominan los cielos despejados ideales para volcanes y playas del Pacífico.\n\nDe mayo a noviembre (temporada verde) las mañanas suelen ser soleadas con lluvias refrescantes por la tarde: los bosques lucen más verdes, las cataratas llevan mayor caudal y hay menos aglomeración en parques nacionales.",
                    ContenidoEn = "Costa Rica is a year-round paradise. From December to April (dry season), sunny skies are ideal for volcanoes and Pacific beaches.\n\nFrom May to November (green season), mornings are usually bright with refreshing afternoon showers, lush forests, powerful waterfalls and smaller crowds.",
                    ZonaRelacionada = "Costa Rica",
                    Publicado = true
                },
                new ArticuloBlog
                {
                    Titulo = "Cómo llegar a La Fortuna y Volcán Arenal desde San José o Liberia (Waze y peajes)",
                    TituloEn = "How to Get to La Fortuna & Arenal Volcano from San Jose or Liberia (Waze & Tolls)",
                    Slug = "como-llegar-la-fortuna-volcan-arenal-rutas",
                    Extracto = "Tiempos reales de manejo, mejores rutas escénicas, paradas recomendadas y consejos para manejar sin estrés hacia el Arenal.",
                    ExtractoEn = "Real driving times, best scenic routes, recommended stops and stress-free driving tips to Arenal.",
                    Contenido = "Desde el Aeropuerto Juan Santamaría (SJO) el recorrido toma aproximadamente 2 horas y 45 minutos vía San Ramón o Vara Blanca. Desde el Aeropuerto de Liberia (LIR) en Guanacaste el trayecto dura unas 2 horas y 30 minutos bordeando el Lago Arenal con miradores espectaculares.",
                    ContenidoEn = "From Juan Santamaria Airport (SJO) the drive takes about 2 hours 45 minutes via San Ramon or Vara Blanca. From Liberia Airport (LIR) in Guanacaste it takes around 2 hours 30 minutes skirting Lake Arenal with stunning viewpoints.",
                    ZonaRelacionada = "Volcán Arenal",
                    Publicado = true
                },
                new ArticuloBlog
                {
                    Titulo = "Top tours en Costa Rica para familias, parejas y amantes de la fauna silvestre",
                    TituloEn = "Top Costa Rica Tours for Families, Couples & Wildlife Lovers",
                    Slug = "top-tours-costa-rica-familias-parejas-fauna",
                    Extracto = "Guía comparativa para elegir excursiones según duración (desde 1 hora hasta día completo), dificultad y edad recomendada.",
                    ExtractoEn = "Comparison guide to pick excursions by duration (from 1 hour to full day), difficulty and recommended age.",
                    Contenido = "Si viajas con niños o dispones de poco tiempo, los tours express de 1 a 2 horas y los puentes colgantes de Monteverde son accesibles y seguros. Para parejas y viajeros de aventura, el catamarán al atardecer en Manuel Antonio, la caminata por campos de lava del Arenal y la expedición a Río Celeste ofrecen fotografía y biodiversidad.",
                    ContenidoEn = "For families with kids or tight schedules, our 1-hour express tours and Monteverde hanging bridges are safe and accessible. For couples and adventure travelers, the Manuel Antonio sunset catamaran, Arenal lava hike and Rio Celeste expedition deliver unforgettable photography and wildlife.",
                    ZonaRelacionada = "Costa Rica",
                    Publicado = true
                },
                new ArticuloBlog
                {
                    Titulo = "Guía completa de Manuel Antonio: Parque Nacional, catamarán y avistamiento de delfines",
                    TituloEn = "Complete Manuel Antonio Guide: National Park, Catamaran & Dolphin Watching",
                    Slug = "guia-manuel-antonio-parque-catamaran-delfines",
                    Extracto = "Horarios clave, qué llevar a la playa, recomendaciones para observar perezosos y monos, y cómo aprovechar el atardecer en altamar.",
                    ExtractoEn = "Best times to visit, what to pack for the beach, tips for spotting sloths and monkeys, and sunset sailing.",
                    Contenido = "Manuel Antonio combina selva tropical frente al mar con algunas de las playas más famosas de Centroamérica. Te aconsejamos visitar los senderos en la mañana cuando la fauna está más activa y reservar el tour en catamarán para la tarde (13:30) para hacer snorkel, observar delfines y disfrutar el atardecer sobre el Pacífico.",
                    ContenidoEn = "Manuel Antonio blends tropical rainforest with world-famous Pacific beaches. Visit the park trails in the morning when wildlife is most active, and book the 1:30 PM sunset catamaran for snorkeling, dolphin watching and golden views over the coast.",
                    ZonaRelacionada = "Manuel Antonio",
                    Publicado = true
                },
                new ArticuloBlog
                {
                    Titulo = "Consejos esenciales para turistas en Costa Rica: moneda, seguridad y qué empacar",
                    TituloEn = "Essential Costa Rica Travel Tips: Currency, Safety & Packing List",
                    Slug = "consejos-turistas-costa-rica-moneda-seguridad-equipaje",
                    Extracto = "Todo lo que necesitas saber antes de volar a Costa Rica: colones vs dólares, tarjetas, clima tropical y equipo recomendado para tours.",
                    ExtractoEn = "Everything you need to know before flying to Costa Rica: USD vs Colones, cards, tropical weather and tour gear.",
                    Contenido = "En Costa Rica se aceptan ampliamente dólares estadounidenses (USD), tarjetas sin contacto y colones costarricenses (CRC). Empaca calzado cerrado con buen agarre, capa impermeable ligera, repelente biodegradable, traje de baño y protector solar.",
                    ContenidoEn = "US dollars, contactless cards and Costa Rican colones are widely accepted. Pack closed-toe hiking shoes, a light rain jacket, biodegradable repellent, swimwear and reef-safe sunscreen.",
                    ZonaRelacionada = "Costa Rica",
                    Publicado = true
                }
            );

            await db.SaveChangesAsync();
        }
    }
}
