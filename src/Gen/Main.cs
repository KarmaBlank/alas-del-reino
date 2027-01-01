// Traducido de main.dart.
#nullable disable
namespace Worldloom;
using Worlds = global::Worldloom.Features.Worlds.Presentation.Worlds;

public static partial class MainLib
{

    /// <summary>
    /// `--parcela`: abre directo la parcela de prueba de voxels
    /// (`docs/specs/micro_voxels.md` §7.1).
    /// `--prueba-vuelo`: el viajero vuela solo, rápido y bajo (para medir).
    /// `--galeria-aves`: un ave de cada linaje frente al viajero (capturas).
    /// `--registro`: anota los tirones en `perf_log.txt`.
    /// `--medir [--calidad alta|media|baja]`: vuelo fijo que mide el
    /// rendimiento y escribe `perf_medicion.json` (`rendimiento.md` §3).
    /// `--hora N`: empieza a la hora N (0–24) donde aparece el viajero, para
    /// ver el atardecer sin esperar.
    /// `--sala-local`: el coop usa la sala local (dos copias en esta PC).
    /// `--jugador N`: otro nombre guardado, para la segunda copia.
    /// `--crear-sala` / `--unirse CÓDIGO`: entra al coop sin pasar por el
    /// inicio (para probar).
    /// `--prueba`: arranca con todas las herramientas, materiales de obra,
    /// semillas, cebo, una fogata al lado y una criatura domada, en un
    /// guardado aparte que se borra en cada arranque (`guia.md` §6).
    /// </summary>
    public static Task MainOf(DartList<string> args)
    {
        return SlowZone.Run<Task>(() => MainLib._main(args));
    }

    public static async Task _main(DartList<string> args)
    {
        NativeLoading.MarkStart();
        TestMode.On = args.Contains("--prueba");
        // `--choques`: dibuja las formas sólidas cercanas (`granja.md` §6.1).
        ObstacleDebugView.On = args.Contains("--choques");
        // `--foto-arco <carpeta>`: guion de capturas del arco (`combate.md`
        // §18.18); va con `--prueba` (no toca el guardado).
        long photo = args.IndexOf("--foto-arco");
        if (photo >= 0 && photo + 1 < args.Length)
        {
            BowPhoto.Dir = args[photo + 1];
            TestMode.On = true;
        }
        // `--foto-armas <carpeta>`: lo mismo con reposo, golpe y bloqueo de
        // cada arma y herramienta (§18.23).
        // `--foto-mano <carpeta>`: cada arma mirando al suelo (§18.27).
        long ground = args.IndexOf("--foto-mano");
        if (ground >= 0 && ground + 1 < args.Length)
        {
            BowPhoto.Dir = args[ground + 1];
            BowPhoto.Ground = true;
            TestMode.On = true;
        }
        // `--foto-balde <carpeta>`: el balde colgado del asa (§18.28).
        long bucket = args.IndexOf("--foto-balde");
        if (bucket >= 0 && bucket + 1 < args.Length)
        {
            BowPhoto.Dir = args[bucket + 1];
            BowPhoto.Bucket = true;
            TestMode.On = true;
        }
        // `--foto-flecha <carpeta>`: la flecha con física y el fuego
        // (`combate.md` §18.30, `fuego.md`).
        long arrow = args.IndexOf("--foto-flecha");
        if (arrow >= 0 && arrow + 1 < args.Length)
        {
            ArrowPhoto.Dir = args[arrow + 1];
            // `--foto-flecha-tiers`: clavadas desde 3 ángulos y 2 tiers de arco.
            ArrowPhoto.Tiers = args.Contains("--foto-flecha-tiers");
            TestMode.On = true;
        }
        // `--foto-hechizos <carpeta>`: cada hechizo en carga, disparo e
        // impacto (`combate.md` §18.31).
        long spells = args.IndexOf("--foto-hechizos");
        if (spells >= 0 && spells + 1 < args.Length)
        {
            SpellPhoto.Dir = args[spells + 1];
            TestMode.On = true;
        }
        // `--foto-forja <carpeta>`: hojas a la medida y escudos (`forja_y_hechizos.md` §2.5).
        long forge = args.IndexOf("--foto-forja");
        if (forge >= 0 && forge + 1 < args.Length)
        {
            BowPhoto.Dir = args[forge + 1];
            BowPhoto.Forge = true;
            TestMode.On = true;
        }
        long arms = args.IndexOf("--foto-armas");
        if (arms >= 0 && arms + 1 < args.Length)
        {
            BowPhoto.Dir = args[arms + 1];
            BowPhoto.Weapons = true;
            TestMode.On = true;
        }
        // `--foto-titanes <carpeta>`: vistas fijas de los titanes (el lomo a
        // pie, desde 300 u, desde abajo y la sombra; `colosales.md` §12.7).
        long titans = args.IndexOf("--foto-titanes");
        if (titans >= 0 && titans + 1 < args.Length)
        {
            ColossusController.PhotoDir = args[titans + 1];
            if (ColossusController.CampPhotos)
            {
                TrailerCapture.Dir = ColossusController.PhotoDir;
            }
            ColossusController.CrossPhoto = args.Contains("--foto-titan-cruza");
            ColossusController.PlanetPhotos = args.Contains("--foto-titanes-planeta") || ColossusController.CrossPhoto;
            // Cielo despejado: se juzgan siluetas (`fauna_por_planeta.md` §7.1).
            if (ColossusController.PlanetPhotos)
            {
                WeatherRig.PhotoCoverage = 0.04;
            }
            TestMode.On = true;
        }
        // `--foto-titan-sol <carpeta>`: la Manta delante del sol y su sombra
        // proyectada (`colosales.md` §12.7).
        long titanSun = args.IndexOf("--foto-titan-sol");
        if (titanSun >= 0 && titanSun + 1 < args.Length)
        {
            ColossusController.PhotoDir = args[titanSun + 1];
            ColossusController.SunPhotos = true;
            // Cielo despejado: que ninguna nube tape la sombra ni el cuerpo.
            WeatherRig.PhotoCoverage = 0.04;
            TestMode.On = true;
        }
        // `--foto-titan-pie <carpeta>`: a pie en la sombra de uno de tierra.
        long titanFoot = args.IndexOf("--foto-titan-pie");
        if (titanFoot >= 0 && titanFoot + 1 < args.Length)
        {
            ColossusController.PhotoDir = args[titanFoot + 1];
            ColossusController.FootPhotos = true;
            WeatherRig.PhotoCoverage = 0.04;
            TestMode.On = true;
        }
        // `--sombra-titan-roja`: la sombra del titán en el suelo en rojo puro.
        TitanGroundShadow.DebugRed = args.Contains("--sombra-titan-roja");
        // `--sombra-titan-suave`: la sombra del suelo con el perfil de antes.
        TitanGroundShadow.OldProfile = args.Contains("--sombra-titan-suave");
        // `--sombra-agua N`: la sombra en el agua (0 sin, 1 color, 2 y brillo).
        long waterShade = args.IndexOf("--sombra-agua");
        if (waterShade >= 0 && waterShade + 1 < args.Length)
        {
            TitanGroundShadow.WaterStage = DartInt.TryParse(args[waterShade + 1]) ?? TitanGroundShadow.WaterStage;
        }
        // `--neblina-titan N`: etapa de la neblina a la sombra de un titán
        // (0: como antes; fotos lado a lado, `colosales.md` §12.3).
        long hazeCut = args.IndexOf("--neblina-titan");
        if (hazeCut >= 0 && hazeCut + 1 < args.Length)
        {
            WorldGame.TitanHazeStage = DartInt.TryParse(args[hazeCut + 1]) ?? WorldGame.TitanHazeStage;
        }
        // `--foto-rocas <carpeta>`: vistas fijas de las piedras cerca del
        // inicio (`scenery_v2.md` §20.4).
        long rocks = args.IndexOf("--foto-rocas");
        if (rocks >= 0 && rocks + 1 < args.Length)
        {
            RockPhoto.Dir = args[rocks + 1];
            TestMode.On = true;
        }
        // `--foto-losa <carpeta>`: pegado a la losa más grande, a pie en 1.ª y
        // 3.ª persona (`scenery_v2.md` §20.6).
        long slab = args.IndexOf("--foto-losa");
        if (slab >= 0 && slab + 1 < args.Length)
        {
            RockPhoto.Dir = SlabPhoto.Dir = args[slab + 1];
            TestMode.On = true;
        }
        // `--foto-muneco <carpeta>`: el muñeco de brazo del tutorial de
        // combate: la diana de frente, el aviso del brazo y la esquiva
        // (`tutorial_combate.md` §3).
        long muneco = args.IndexOf("--foto-muneco");
        if (muneco >= 0 && muneco + 1 < args.Length)
        {
            MunecoPhoto.Dir = args[muneco + 1];
            TestMode.On = true;
            MunecoPhoto.Start();
        }
        // `--foto-tala <carpeta>`: tala el árbol más grueso del inicio y saca
        // la muesca, la caída y el botín (`recursos.md` §5.11).
        long tala = args.IndexOf("--foto-tala");
        if (tala >= 0 && tala + 1 < args.Length)
        {
            TalaPhoto.Dir = args[tala + 1];
            long kind = args.IndexOf("--foto-tala-especie");
            if (kind >= 0 && kind + 1 < args.Length)
            {
                TalaPhoto.Kind = PlantKind.Values.AsNameMap()[args[kind + 1]];
            }
            // `--foto-tala-altura 0.4`: mira para pegarle a esa altura (§5.13).
            long at = args.IndexOf("--foto-tala-altura");
            if (at >= 0 && at + 1 < args.Length)
            {
                TalaPhoto.HitAt = DartDouble.TryParse(args[at + 1]);
            }
            TestMode.On = true;
            TalaPhoto.Start();
        }
        // `--foto-filo <carpeta>`: el filo del hacha tocando el tronco de
        // verdad (`recursos.md` §5.17).
        long filo = args.IndexOf("--foto-filo");
        if (filo >= 0 && filo + 1 < args.Length)
        {
            FiloPhoto.Dir = args[filo + 1];
            TestMode.On = true;
            FiloPhoto.Start();
        }
        // `--foto-hacha <carpeta>`: el filo que se ve en 1.ª persona contra la
        // corteza (`recursos.md` §5.18).
        long hacha = args.IndexOf("--foto-hacha");
        if (hacha >= 0 && hacha + 1 < args.Length)
        {
            HachaPhoto.Dir = args[hacha + 1];
            TestMode.On = true;
            HachaPhoto.Start();
        }
        // `--foto-dev <carpeta>`: la pantalla de mundos y el panel de
        // herramientas de desarrollo (`herramientas_dev.md` §7).
        long devPhoto = args.IndexOf("--foto-dev");
        if (devPhoto >= 0 && devPhoto + 1 < args.Length)
        {
            WorldPage.DevPhotoDir = args[devPhoto + 1];
            TestMode.On = true;
        }
        // `--foto-piedra <carpeta>`: pica la piedra mediana más cercana al
        // inicio y saca antes, a medio picar, partiéndose y el botín
        // (`recursos.md` §5.12).
        long piedra = args.IndexOf("--foto-piedra");
        if (piedra >= 0 && piedra + 1 < args.Length)
        {
            PiedraPhoto.Dir = args[piedra + 1];
            PiedraPhoto.Big = args.Contains("--foto-piedra-grande");
            TestMode.On = true;
            PiedraPhoto.Start();
        }
        // `--foto-doma-cuerpo <carpeta>`: la doma que se entiende por el cuerpo (`criaturas.md` §17.10.7).
        long cuerpo = args.IndexOf("--foto-doma-cuerpo");
        if (cuerpo >= 0 && cuerpo + 1 < args.Length)
        {
            CuerpoPhoto.Dir = args[cuerpo + 1];
            TestMode.On = true;
            CuerpoPhoto.Start();
        }
        // `--foto-lomo <carpeta>`: montado sobre un titán que camina (`colosales.md` §12.6.10).
        long lomo = args.IndexOf("--foto-lomo");
        if (lomo >= 0 && lomo + 1 < args.Length)
        {
            Worldloom.Features.Colossi.Presentation.LomoPhoto.Dir = args[lomo + 1];
            TestMode.On = true;
            Worldloom.Features.Colossi.Presentation.LomoPhoto.Start();
        }
        // `--foto-lomo-vivo <carpeta>`: cuánto tiemblan tú y tus criaturas sobre un titán
        // que avanza (`colosales.md` §12.6.11).
        int lomoVivo = System.Array.IndexOf(System.Linq.Enumerable.ToArray(args), "--foto-lomo-vivo");
        if (lomoVivo >= 0 && lomoVivo + 1 < System.Linq.Enumerable.Count(args))
        {
            Worldloom.Features.Colossi.Presentation.LomoVivoPhoto.Dir = args[lomoVivo + 1];
            TestMode.On = true;
            Worldloom.Features.Colossi.Presentation.LomoVivoPhoto.Start();
        }
        // `--terreno <n>`: con qué terreno sale el mundo de prueba (`worldgen.md` §22.5).
        // `--foto-macizo <carpeta>`: las vistas de su montaña grande o, sin ella, de la más alta.
        long terreno = args.IndexOf("--terreno");
        if (terreno >= 0 && terreno + 1 < args.Length) Worldloom.Features.Worlds.Presentation.Worlds.TerrainOverride = long.Parse(args[terreno + 1]);
        long macizo = args.IndexOf("--foto-macizo");
        if (macizo >= 0 && macizo + 1 < args.Length)
        {
            Worldloom.Features.Planet.Presentation.MacizoPhoto.Dir = args[macizo + 1];
            TestMode.On = true;
            Worldloom.Features.Planet.Presentation.MacizoPhoto.Start();
        }
        // `--foto-mira sol|tormenta|contra`: la cámara quieta mirando el cielo.
        long mira = args.IndexOf("--foto-mira");
        if (mira >= 0 && mira + 1 < args.Length)
        {
            TestMode.On = true;
            Worldloom.Features.Sky.Presentation.MiraPhoto.Start(args[mira + 1]);
        }
        // `--foto-orden <carpeta>`: mandar a tu criatura en la pelea (`combate.md` §7.3).
        long orden = args.IndexOf("--foto-orden");
        if (orden >= 0 && orden + 1 < args.Length)
        {
            OrdenPhoto.Dir = args[orden + 1];
            TestMode.On = true;
            OrdenPhoto.Start();
        }
        // `--foto-llamada <carpeta>`: llamar con un titán encima y en el aire (`criaturas.md` §7.1.1).
        long llamada = args.IndexOf("--foto-llamada");
        if (llamada >= 0 && llamada + 1 < args.Length)
        {
            LlamadaPhoto.Dir = args[llamada + 1];
            TestMode.On = true;
            LlamadaPhoto.Start();
        }
        // `--foto-guarida <carpeta>`: la guarida y su bestia (`mazmorras_v2.md` §12).
        long guarida = args.IndexOf("--foto-guarida");
        if (guarida >= 0 && guarida + 1 < args.Length)
        {
            GuaridaPhoto.Dir = args[guarida + 1];
            TestMode.On = true;
            GuaridaPhoto.Start();
        }
        // `--foto-arbusto <carpeta>`: golpea y corta un arbusto (§5.7.2).
        long arbusto = args.IndexOf("--foto-arbusto");
        if (arbusto >= 0 && arbusto + 1 < args.Length)
        {
            ArbustoPhoto.Dir = args[arbusto + 1];
            TestMode.On = true;
            ArbustoPhoto.Start();
        }
        // `--foto-recoger <carpeta>`: recoge tres guijarros (antes y después).
        // `--prueba-romper <carpeta>`: lo roto y lo recogido se va de verdad (`recursos.md` §5.25).
        long romper = args.IndexOf("--prueba-romper");
        if (romper >= 0 && romper + 1 < args.Length)
        {
            RomperProbe.Dir = args[romper + 1];
            TestMode.On = true;
            RomperProbe.Start();
        }
        long recoger = args.IndexOf("--foto-recoger");
        if (recoger >= 0 && recoger + 1 < args.Length)
        {
            RecogerPhoto.Dir = args[recoger + 1];
            TestMode.On = true;
            RecogerPhoto.Start();
        }
        // `--foto-flora <carpeta>`: el sauce (cerca, de lado, lejos y junto a
        // otro árbol), una planta de luz de noche y nenúfares
        // (`scenery_v2.md` §21–22, `water.md` §13).
        long flora = args.IndexOf("--foto-flora");
        if (flora >= 0 && flora + 1 < args.Length)
        {
            FloraPhoto.Dir = args[flora + 1];
            TestMode.On = true;
            FloraPhoto.Start();
        }
        // `--foto-bosque <carpeta>`: pinos, arbustos, rocas y un árbol con
        // viento fuerte, para comparar antes y después (`scenery_v2.md` §24).
        long bosque = args.IndexOf("--foto-bosque");
        if (bosque >= 0 && bosque + 1 < args.Length)
        {
            BosquePhoto.Dir = args[bosque + 1];
            // `--roble`: la secuencia del roble nuevo (§26.5) en vez de pinos.
            BosquePhoto.Oaks = args.Contains("--roble");
            if (args.Contains("--pino"))
            {
                BosquePhoto.Species = PlantKind.Pine;
            }
            // `--especie birch`: la secuencia de distancias sobre otra especie.
            long especie = args.IndexOf("--especie");
            if (especie >= 0 && especie + 1 < args.Length)
            {
                BosquePhoto.Species = PlantKind.Values.AsNameMap()[args[especie + 1]] ?? BosquePhoto.Species;
            }
            long steps = args.IndexOf("--distancias");
            if (steps >= 0 && steps + 1 < args.Length)
            {
                BosquePhoto.Steps = D.Build(new DartList<double>(), l1_ =>
                {
                    foreach (var s in DartString.Split(args[steps + 1], ","))
                    {
                        l1_.Add(DartDouble.Parse(s));
                    }
                });
            }
            // `--normales-copa`: las hojas de plano pintan su normal como color.
            SceneryRenderer.DebugNormals = args.Contains("--normales-copa");
            SceneryRenderer.DebugFacing = args.Contains("--facing-copa");
            SceneryRenderer.NoSingleLeaves = args.Contains("--sin-hojas-sueltas");
            TestMode.On = true;
            BosquePhoto.Start();
        }
        // `--foto-pareja <carpeta>`: un roble y un abedul juntos en la pradera,
        // de día y de noche (`vegetacion_matematica.md` §3.16).
        long pareja = args.IndexOf("--foto-pareja");
        if (pareja >= 0 && pareja + 1 < args.Length)
        {
            ParejaPhoto.Dir = args[pareja + 1];
            TestMode.On = true;
            ParejaPhoto.Start();
        }
        // `--foto-copa <carpeta>`: el sol a través de una copa, mirando desde
        // abajo (`vegetacion_matematica.md` §3.17).
        long copa = args.IndexOf("--foto-copa");
        if (copa >= 0 && copa + 1 < args.Length)
        {
            CopaPhoto.Dir = args[copa + 1];
            TestMode.On = true;
            CopaPhoto.Start();
        }
        // `--olas N`: hasta qué etapa van las olas (`water.md` §19).
        long sea = args.IndexOf("--olas");
        if (sea >= 0 && sea + 1 < args.Length)
        {
            SeaWaves.Stage = DartInt.TryParse(args[sea + 1]) ?? SeaWaves.Stage;
        }
        // `--foto-olas <carpeta>`: el mar abierto, etapa por etapa, desde los
        // mismos lugares (`water.md` §19.3).
        long olas = args.IndexOf("--foto-olas");
        if (olas >= 0 && olas + 1 < args.Length)
        {
            OlasPhoto.Dir = args[olas + 1];
            TestMode.On = true;
            OlasPhoto.Start();
        }
        // `--foto-doma <carpeta>`: patos junto al viajero y una acuática domada
        // de punta a punta, nadando (`criaturas.md` §6.1.1).
        long doma = args.IndexOf("--foto-doma");
        if (doma >= 0 && doma + 1 < args.Length)
        {
            DomaPhoto.Dir = args[doma + 1];
            // `--jinete 40,42,87,27`: montado en esas especies (§7.3.7–§7.3.8).
            long jinete = args.IndexOf("--jinete");
            if (jinete >= 0 && jinete + 1 < args.Length)
            {
                DomaPhoto.Riders = D.Build(new DartList<long>(), l2_ =>
                {
                    foreach (var n2 in DartString.Split(args[jinete + 1], ","))
                    {
                        l2_.Add(DartInt.Parse(DartString.Trim(n2)));
                    }
                });
            }
            TestMode.On = true;
            DomaPhoto.Start();
        }
        // `--foto-montura-quieta <carpeta> [--segundos 300] [--jinete 40]`:
        // montado sin tocar nada (3 min, o lo que diga `--segundos`) en una de
        // tierra y en dos de agua junto a la orilla, o en las de `--jinete`
        // (`criaturas.md` §7.3.8): fotos cada 30 s y el rumbo, la silla y la
        // columna cada 1 s.
        long quieta = args.IndexOf("--foto-montura-quieta");
        if (quieta >= 0 && quieta + 1 < args.Length)
        {
            RiderPhoto.Own = args.Contains("--primera");
            DomaPhoto.Dir = args[quieta + 1];
            // La de tierra primero: después de guardar una de agua, V no la sacaba.
            long only = args.IndexOf("--jinete");
            DomaPhoto.Riders = (only >= 0 && only + 1 < args.Length) ? D.Build(new DartList<long>(), l3_ =>
            {
                foreach (var n2 in DartString.Split(args[only + 1], ","))
                {
                    l3_.Add(DartInt.Parse(DartString.Trim(n2)));
                }
            }) : DartList<long>.Of(new long[] { 40L, 27L, 25L });
            long secs = args.IndexOf("--segundos");
            RiderPhoto.IdleSeconds = (secs >= 0 && secs + 1 < args.Length) ? DartDouble.TryParse(args[secs + 1]) ?? 180.0 : 180.0;
            TestMode.On = true;
            DomaPhoto.Start();
        }
        // `--foto-salto <carpeta> [--jinete 40,46,21]`: montado, salta quieto y
        // corriendo; el mundo se congela en cada instante del salto para la foto
        // de lado (`criaturas.md` §4.3.2).
        long salto = args.IndexOf("--foto-salto");
        if (salto >= 0 && salto + 1 < args.Length)
        {
            DomaPhoto.Dir = args[salto + 1];
            long only = args.IndexOf("--jinete");
            DomaPhoto.Riders = (only >= 0 && only + 1 < args.Length) ? D.Build(new DartList<long>(), l4_ =>
            {
                foreach (var n2 in DartString.Split(args[only + 1], ","))
                {
                    l4_.Add(DartInt.Parse(DartString.Trim(n2)));
                }
            }) : DartList<long>.Of(new long[] { 40L, 46L, 21L });
            RiderPhoto.JumpMode = true;
            TestMode.On = true;
            DomaPhoto.Start();
        }
        // `--foto-doma-clara <carpeta>`: la doma que se entiende, de principio
        // a fin, con una salvaje curiosa en un llano (`criaturas.md` §17.10.6).
        long clara = args.IndexOf("--foto-doma-clara");
        if (clara >= 0 && clara + 1 < args.Length)
        {
            DomaPhoto.Dir = args[clara + 1];
            DomaClaraPhoto.On = true;
            TestMode.On = true;
            DomaPhoto.Start();
        }
        // `--foto-monturas <carpeta>`: domar con su comida, el Códice con la
        // pista y la estamina de la montura (`loop_criaturas.md` §4.2).
        long monturas = args.IndexOf("--foto-monturas");
        if (monturas >= 0 && monturas + 1 < args.Length)
        {
            MonturasPhoto.On = args[monturas + 1];
            MonturasPhoto.Alas = args.Contains("--alas");
            TestMode.On = true;
            MonturasPhoto.Start();
        }
        // `--foto-vuelo <carpeta>`: una montura del planeta que vuela con
        // jinete despega, sube, va a su crucero y aterriza (`criaturas.md` §20.3).
        long vuelo = args.IndexOf("--foto-vuelo");
        if (vuelo >= 0 && vuelo + 1 < args.Length)
        {
            VueloPhoto.On = args[vuelo + 1];
            VueloPhoto.Glide = args.Contains("--planeo");
            VueloPhoto.Stand = args.Contains("--parado");
            long parte = args.IndexOf("--parte");
            if (parte >= 0 && parte + 1 < args.Length)
            {
                VueloPhoto.Part = GlidePart.Values.ByName(args[parte + 1]);
            }
            long especie = args.IndexOf("--especie");
            if (especie >= 0 && especie + 1 < args.Length)
            {
                VueloPhoto.Species = args[especie + 1];
            }
            TestMode.On = true;
            VueloPhoto.Start();
        }
        // `--silueta`: las criaturas y la fauna en negro plano (juzgar el
        // contorno, `fauna_por_planeta.md` §6).
        if (args.Contains("--silueta"))
        {
            CreatureModel.Silhouette = true;
        }
        // `--foto-cuerpos <carpeta>`: 12 criaturas de lado y de tres cuartos,
        // para la hoja de proporciones (`criaturas.md` §19.5).
        long cuerpos = args.IndexOf("--foto-cuerpos");
        if (cuerpos >= 0 && cuerpos + 1 < args.Length)
        {
            DomaPhoto.Dir = args[cuerpos + 1];
            CuerposPhoto.On = true;
            CuerposPhoto.Trot = args.Contains("--trote");
            // `--foto-cuerpos-especies 79,72,38`: otras especies que las de la hoja.
            // `--foto-planetas 20261214,777001`: las generadas de cada semilla
            // (`fauna_por_planeta.md` §6).
            long planets = args.IndexOf("--foto-planetas");
            if (planets >= 0 && planets + 1 < args.Length)
            {
                CuerposPhoto.PlanetSeeds = D.Build(new DartList<long>(), l5_ =>
                {
                    foreach (var s in DartString.Split(args[planets + 1], ","))
                    {
                        l5_.Add(DartInt.Parse(s));
                    }
                });
            }
            long pick = args.IndexOf("--foto-cuerpos-especies");
            if (pick >= 0 && pick + 1 < args.Length)
            {
                CuerposPhoto.Species = D.Build(new DartList<long>(), l6_ =>
                {
                    foreach (var s in DartString.Split(args[pick + 1], ","))
                    {
                        l6_.Add(DartInt.Parse(DartString.Trim(s)));
                    }
                });
            }
            TestMode.On = true;
            DomaPhoto.Start();
        }
        // `--foto-mano-quieta <carpeta>`: bayas y pez en la mano, el aviso de
        // doma con su botón y la mano quieta al saltar (`primera_persona.md`
        // §12).
        long mano = args.IndexOf("--foto-mano-quieta");
        if (mano >= 0 && mano + 1 < args.Length)
        {
            ManoPhoto.On = args[mano + 1];
            TestMode.On = true;
            ManoPhoto.Start();
        }
        // `--foto-caida <carpeta>`: fijar la fogata con R, caer 25 m y reaparecer
        // en la fogata (`loop_criaturas.md` §14.1).
        long caida = args.IndexOf("--foto-caida");
        if (caida >= 0 && caida + 1 < args.Length)
        {
            CaidaPhoto.On = args[caida + 1];
            TestMode.On = true;
            CaidaPhoto.Start();
        }
        // `--foto-semillas <carpeta>`: plantar una bellota, sus etapas y talar
        // el adulto (`recursos.md` §5.16).
        long semillas = args.IndexOf("--foto-semillas");
        if (semillas >= 0 && semillas + 1 < args.Length)
        {
            SemillasPhoto.On = args[semillas + 1];
            TestMode.On = true;
            SemillasPhoto.Start();
        }
        // `--foto-comida-clic <carpeta>`: bayas en tierra y un pez nadando con el
        // clic de verdad; sube la confianza y no hay pelea (§17.10.4).
        long comida = args.IndexOf("--foto-comida-clic");
        if (comida >= 0 && comida + 1 < args.Length)
        {
            ComidaClicPhoto.On = args[comida + 1];
            TestMode.On = true;
            ComidaClicPhoto.Start();
        }
        // `--foto-vadeo <carpeta>`: caminar, vadear y nadar con la espada en la
        // mano, y la playa a ras del mar (`pesca_y_cocina.md` §5.4.2).
        long vadeo = args.IndexOf("--foto-vadeo");
        if (vadeo >= 0 && vadeo + 1 < args.Length)
        {
            VadeoPhoto.Dir = args[vadeo + 1];
            TestMode.On = true;
            VadeoPhoto.Start();
        }
        // `--foto-nado <carpeta>`: flotar, bucear a pie, el oxígeno y el pez a
        // mano (`pesca_y_cocina.md` §5.2–§5.5, §11).
        long nado = args.IndexOf("--foto-nado");
        if (nado >= 0 && nado + 1 < args.Length)
        {
            NadoPhoto.Dir = args[nado + 1];
            TestMode.On = true;
            NadoPhoto.Start();
        }
        // `--foto-ave <carpeta>`: el ave posada y el viajero en 3.ª y 1.ª
        // persona, de día y de noche (`rendimiento.md` §4.5).
        long ave = args.IndexOf("--foto-ave");
        if (ave >= 0 && ave + 1 < args.Length)
        {
            BirdPhoto.Dir = args[ave + 1];
            TestMode.On = true;
            BirdPhoto.Start();
        }
        // `--foto-correr <carpeta>`: arrancar, girar, saltar, frenar y rodar a
        // pie con inercia (`flight.md` «Momentum a pie»).
        long hilos = args.IndexOf("--foto-hilos");
        if (hilos >= 0 && hilos + 1 < args.Length)
        {
            HilosPhoto.Dir = args[hilos + 1];
            TestMode.On = true;
            HilosPhoto.Start();
        }
        // `--foto-templo <carpeta>`: recorre el templo más cercano
        // (`mazmorras.md`).
        long yunque = args.IndexOf("--foto-yunque");
        if (yunque >= 0 && yunque + 1 < args.Length)
        {
            ForjaPhoto.Dir = args[yunque + 1];
            ForjaPhoto.Start();
        }
        long aguaPelea = args.IndexOf("--foto-agua-pelea");
        if (aguaPelea >= 0 && aguaPelea + 1 < args.Length)
        {
            AguaPhoto.Dir = args[aguaPelea + 1];
            AguaPhoto.Start();
        }
        long golpe = args.IndexOf("--foto-golpe");
        if (golpe >= 0 && golpe + 1 < args.Length)
        {
            GolpePhoto.Dir = args[golpe + 1];
            TestMode.On = true;
            GolpePhoto.Start();
        }
        // `--foto-energia <carpeta>`: molino, hilo, taladro y horno sobre una veta
        // (`energia_y_maquinas.md` §12).
        long energia = args.IndexOf("--foto-energia");
        if (energia >= 0 && energia + 1 < args.Length)
        {
            EnergiaPhoto.Dir = args[energia + 1];
            TestMode.On = true;
            EnergiaPhoto.Start();
        }
        // `--foto-postes <carpeta>`: postes y piso arrastrados con el martillo
        // en una ladera brava, y la copia pegada (`construccion_v3.md` §13).
        long postes = args.IndexOf("--foto-postes");
        long piso = args.IndexOf("--foto-piso");
        if (piso >= 0)
        {
            PostesPhoto.OnlyFloor = true;
            postes = piso;
        }
        if (postes >= 0 && postes + 1 < args.Length)
        {
            PostesPhoto.Dir = args[postes + 1];
            TestMode.On = true;
            PostesPhoto.Start();
        }
        // `--foto-obra-grande <carpeta>`: una torre del hilo de punta a punta
        // (`obras_grandes.md` §8).
        long obraGrande = args.IndexOf("--foto-obra-grande");
        if (obraGrande >= 0 && obraGrande + 1 < args.Length)
        {
            ObraPhoto.Dir = args[obraGrande + 1];
            TestMode.On = true;
            ObraPhoto.Start();
        }
        // `--foto-cintas <carpeta>`: una línea de cintas tendida a mano
        // (`cintas.md` §10).
        long cintas = args.IndexOf("--foto-cintas");
        if (cintas >= 0 && cintas + 1 < args.Length)
        {
            CintasPhoto.Dir = args[cintas + 1];
            TestMode.On = true;
            CintasPhoto.Start();
        }
        long templo = args.IndexOf("--foto-templo");
        if (templo >= 0 && templo + 1 < args.Length)
        {
            TemploPhoto.Dir = args[templo + 1];
            TestMode.On = true;
            TemploPhoto.Start();
        }
        // `--foto-balsa <carpeta>`: armar una balsa, remar, izar la vela y
        // soplar (`balsa_y_viento.md` §9).
        long balsa = args.IndexOf("--foto-balsa");
        if (balsa >= 0 && balsa + 1 < args.Length)
        {
            BalsaPhoto.Dir = args[balsa + 1];
            TestMode.On = true;
            BalsaPhoto.Start();
        }
        // Los guiones de antes doman con H, sin montarla.
        WildRide.Off = args.Contains("--foto-doma") || args.Contains("--foto-doma-clara") || args.Contains("--foto-monturas");
        // `--foto-doma-ganada <carpeta>`: aguantar encima a una de tierra, de
        // agua, una alada y el ave del inicio (`doma_ganada.md`).
        long ganada = args.IndexOf("--foto-doma-ganada");
        if (ganada >= 0 && ganada + 1 < args.Length)
        {
            DomaGanadaPhoto.Dir = args[ganada + 1];
            TestMode.On = true;
            DomaGanadaPhoto.Start();
        }
        long correr = args.IndexOf("--foto-correr");
        if (correr >= 0 && correr + 1 < args.Length)
        {
            CorrerPhoto.Dir = args[correr + 1];
            TestMode.On = true;
            CorrerPhoto.Start();
        }
        // `--foto-tension <carpeta>`: la caña con tensión a cada lado, el cruce
        // y la 1.ª persona (`pesca_y_cocina.md` §4.2.10).
        // `--foto-cocina <carpeta>`: la brocheta, la olla y el plato a la
        // montura (`pesca_y_cocina.md` §6.7).
        long cocina = args.IndexOf("--foto-cocina");
        if (cocina >= 0 && cocina + 1 < args.Length)
        {
            CocinaPhoto.On = args[cocina + 1];
            TestMode.On = true;
            CocinaPhoto.Start();
        }
        long tension = args.IndexOf("--foto-tension");
        if (tension >= 0 && tension + 1 < args.Length)
        {
            TensionPhoto.Dir = args[tension + 1];
            // `--sedal-viejo`: el sedal de antes de la pesca v3, para comparar.
            FishingLine.Legacy = args.Contains("--sedal-viejo");
            TestMode.On = true;
            TensionPhoto.Start();
        }
        // `--foto-codice <carpeta>`: pistas, Códice y Diario (`codice_v2.md`).
        long codiceShot = args.IndexOf("--foto-codice");
        if (codiceShot >= 0 && codiceShot + 1 < args.Length)
        {
            CodicePhoto.Dir = args[codiceShot + 1];
            TestMode.On = true;
            CodicePhoto.Start();
        }
        // `--foto-guia <carpeta>`: el inicio y los avisos de primera vez
        // (`guia.md` §5).
        long guideShot = args.IndexOf("--foto-guia");
        if (guideShot >= 0 && guideShot + 1 < args.Length)
        {
            GuidePhoto.Dir = args[guideShot + 1];
            GuidePhoto.Start();
        }
        // `--foto-recetas <carpeta>`: la mochila con la lista de recetas, sin
        // buscar y buscando (`inventario.md` §2.1).
        long recipesShot = args.IndexOf("--foto-recetas");
        if (recipesShot >= 0 && recipesShot + 1 < args.Length)
        {
            RecipePhoto.Dir = args[recipesShot + 1];
            TestMode.On = true;
            RecipePhoto.Start();
        }
        // `--foto-tiers <carpeta>`: las herramientas de tier, sus recetas y la
        // barra de saciedad (`progresion_y_automatizacion.md` §2.2, §3.1).
        // `--foto-fauna <carpeta>`: cada animal de lado junto al viajero
        // (`fauna_por_planeta.md` §8.2).
        // `--rebano <carpeta>`: 20 animales sueltos a la vista, mide los
        // cuadros (`fauna_por_planeta.md` §6); `--sin-cuerpos`, sin esqueleto.
        FaunaBodies.Off = args.Contains("--sin-cuerpos");
        long herd = args.IndexOf("--rebano");
        if (herd >= 0 && herd + 1 < args.Length)
        {
            HerdBench.On = args[herd + 1];
            TestMode.On = true;
            HerdBench.Start();
        }
        long faunaShot = args.IndexOf("--foto-fauna");
        if (faunaShot >= 0 && faunaShot + 1 < args.Length)
        {
            FaunaPhoto.On = args[faunaShot + 1];
            FaunaPhoto.Trot = args.Contains("--trote");
            FaunaPhoto.Flee = args.Contains("--huida");
            TestMode.On = true;
            FaunaPhoto.Start();
        }
        // `--foto-pulido <carpeta>`: la marca de las que te pueden atacar y la
        // alada que te alcanza volando (`criaturas.md` §5.2.3, §17.13.1).
        long pulidoShot = args.IndexOf("--foto-pulido");
        if (pulidoShot >= 0 && pulidoShot + 1 < args.Length)
        {
            PulidoPhoto.On = args[pulidoShot + 1];
            TestMode.On = true;
            PulidoPhoto.Start();
        }
        // `--foto-equipo <carpeta>`: «Equipo de tu criatura» con el ave y con
        // la compañera (`fauna_por_planeta.md` §5).
        long gearShot = args.IndexOf("--foto-equipo");
        if (gearShot >= 0 && gearShot + 1 < args.Length)
        {
            GearPhoto.Dir = args[gearShot + 1];
            TestMode.On = true;
            GearPhoto.Start();
        }
        long tiersShot = args.IndexOf("--foto-tiers");
        if (tiersShot >= 0 && tiersShot + 1 < args.Length)
        {
            TiersPhoto.Dir = args[tiersShot + 1];
            TestMode.On = true;
            TiersPhoto.Start();
        }
        // `--foto-estaciones <carpeta>`: arma un taller con las cinco estaciones
        // trabajando y pasa por sus vistas (`estaciones.md` §6).
        long stations = args.IndexOf("--foto-estaciones");
        if (stations >= 0 && stations + 1 < args.Length)
        {
            StationController.PhotoDir = args[stations + 1];
            TestMode.On = true;
        }
        // `--prueba-obra [carpeta]`: arma la obra de prueba delante, la recorre
        // a pie y montado, escribe `prueba_obra.txt` y pasa por tres vistas
        // (`construccion.md` §7.2).
        long yard = args.IndexOf("--prueba-obra");
        if (yard >= 0)
        {
            BuildingController.Probe = true;
            if (yard + 1 < args.Length && (!DartString.StartsWith(args[yard + 1], "--")))
            {
                BuildingController.ProbeDir = args[yard + 1];
            }
            TestMode.On = true;
        }
        // `--prueba-casas <carpeta>`: arma las casas de `aldeas_y_liga.md` §17
        // en el terreno y las fotografía de los dos lados.
        long town = args.IndexOf("--prueba-casas");
        if (town >= 0 && town + 1 < args.Length)
        {
            BuildingController.Probe = true;
            BuildingController.TownProbe = true;
            BuildingController.ProbeDir = args[town + 1];
            TestMode.On = true;
        }
        // `--foto-casas <carpeta>`: 3 casas en ladera de frente y de lado, con
        // FPS (`aldeas_y_liga.md` §14.11).
        long casas = args.IndexOf("--foto-casas");
        if (casas >= 0 && casas + 1 < args.Length)
        {
            CasasPhoto.Dir = args[casas + 1];
            TestMode.On = true;
        }
        // `--foto-pueblo <carpeta>`: el pueblo de piezas, la plaza, una puerta,
        // el interior y un aldeano entrando (`aldeas_y_liga.md` §16.9).
        // `--foto-huerta <carpeta>`: las huertas de los vecinos (`granja.md` §4.8).
        long huerta = args.IndexOf("--foto-huerta");
        if (huerta >= 0 && huerta + 1 < args.Length)
        {
            Worldloom.Features.Farm.Presentation.HuertaPhoto.Dir = args[huerta + 1];
            TestMode.On = true;
            Worldloom.Features.Farm.Presentation.HuertaPhoto.Start();
        }
        // `--foto-vida <carpeta>`: el pueblo vivo (`vida_y_economia.md` §13.5).
        long vida = args.IndexOf("--foto-vida");
        if (vida >= 0 && vida + 1 < args.Length)
        {
            VidaPhoto.Dir = args[vida + 1];
            TestMode.On = true;
            VidaPhoto.Start();
        }
        long gente = args.IndexOf("--foto-gente");
        if (gente >= 0 && gente + 1 < args.Length)
        {
            GentePhoto.Dir = args[gente + 1];
            TestMode.On = true;
        }
        long pueblo = args.IndexOf("--foto-pueblo");
        if (pueblo >= 0 && pueblo + 1 < args.Length)
        {
            PuebloPhoto.Dir = args[pueblo + 1];
            // Las fotos de la comparación (§10.8), sin el director del tráiler.
            if ((DartPlatform.Environment["ALAS_ALDEA_AB"] is not null) || (DartPlatform.Environment["ALAS_FOTO_CASAS"] == "1"))
            {
                TrailerCapture.Dir = PuebloPhoto.Dir;
            }
            TestMode.On = true;
        }
        // `--prueba-recluta <carpeta>`: invita a un aldeano a la base de punta a
        // punta y lo mira trabajar (`aldeas_y_liga.md` §15.7).
        long recruit = args.IndexOf("--prueba-recluta");
        if (recruit >= 0 && recruit + 1 < args.Length)
        {
            RecruitProbe.Dir = args[recruit + 1];
            TestMode.On = true;
        }
        // `--prueba-puestos <carpeta>`: la leñera, los hornos y la cadena de la
        // fase B (`progresion_y_automatizacion.md` §4).
        long posts = args.IndexOf("--prueba-puestos");
        if (posts >= 0 && posts + 1 < args.Length)
        {
            PostsProbe.Dir = args[posts + 1];
            TestMode.On = true;
        }
        // `--prueba-aplanar [carpeta]`: nivela una ladera de pasto con el pico,
        // ara una huerta encima y pasa por tres vistas (`picar.md` §12).
        long flat = args.IndexOf("--prueba-aplanar");
        if (flat >= 0)
        {
            DigController.Probe = true;
            if (flat + 1 < args.Length && (!DartString.StartsWith(args[flat + 1], "--")))
            {
                DigController.ProbeDir = args[flat + 1];
            }
            TestMode.On = true;
        }
        // `--foto-cueva <carpeta>`: una caverna con poza, cascada y flores, y
        // un pozo hacia abajo que da con mena (`picar.md` §15.3).
        long cave = args.IndexOf("--foto-cueva");
        if (cave >= 0 && cave + 1 < args.Length)
        {
            DigController.CavePhotoDir = args[cave + 1];
            TestMode.On = true;
        }
        // `--prueba-mundos <carpeta>`: crea dos mundos y va y viene entre ellos
        // sin cerrar el juego, con fotos, FPS y memoria (`mundos.md` §8.6).
        long worldsProbe = args.IndexOf("--prueba-mundos");
        if (worldsProbe >= 0 && worldsProbe + 1 < args.Length)
        {
            WorldSwitchProbe.Dir = args[worldsProbe + 1];
            TestMode.On = true;
        }
        // `--prueba-rendimiento <carpeta> [--minutos N]`: juega sola y mide
        // FPS y memoria cada 30 s (`rendimiento.md` §9.3).
        long perf = args.IndexOf("--prueba-rendimiento");
        if (perf >= 0 && perf + 1 < args.Length)
        {
            PerfProbe.Dir = args[perf + 1];
            long min = args.IndexOf("--minutos");
            if (min >= 0 && min + 1 < args.Length)
            {
                PerfProbe.Minutes = DartDouble.TryParse(args[min + 1]) ?? PerfProbe.Minutes;
            }
            MemLog.Enabled = true;
            TestMode.On = true;
        }
        // `--entrar`: sin la pantalla de inicio (pruebas con teclas reales).
        WorldPage.AutoEnter = args.Contains("--entrar");
        // `--cuadro-lento <ms>`: cada cuadro tarda eso de más, como una PC
        // lenta; prueba de teclas sin cola (`ui.md` §13.8.1).
        long slow = args.IndexOf("--cuadro-lento");
        if (slow >= 0 && slow + 1 < args.Length)
        {
            WorldGame.SlowFrameMs = DartInt.TryParse(args[slow + 1]) ?? 0;
        }
        // `--prueba-lomo`: la prueba del lomo de los titanes al cargar
        // (`colosales.md` §12.6.2), a `prueba_lomo.txt`.
        if (args.Contains("--prueba-lomo"))
        {
            ColossusController.DeckProbe = true;
            TestMode.On = true;
        }
        // `--sin-mapa`: sin cartografía, minimapa ni haces (medir A/B,
        // `mapa_y_marcas.md` §8).
        MapController.Off = args.Contains("--sin-mapa");
        // La liga, en pausa (dueño 2026-12-11): `--con-liga` la muestra.
        Paused.League = !args.Contains("--con-liga");
        // `--foto-mapa <carpeta>`: minimapa, mapa grande, catalejo y haz
        // (`mapa_y_marcas.md` §9).
        long mapShots = args.IndexOf("--foto-mapa");
        if (mapShots >= 0 && mapShots + 1 < args.Length)
        {
            MapPhoto.Dir = args[mapShots + 1];
            TestMode.On = true;
            MapPhoto.Start();
        }
        // `--prueba-temblor`: mide el temblor del viajero quieto en el lomo de
        // tres titanes y escribe prueba_temblor.txt (`colosales.md` §12.6.3).
        if (args.Contains("--prueba-temblor"))
        {
            ColossusController.JitterProbe = true;
            TestMode.On = true;
        }
        // `--temblor-viejo`: el titán se mueve después de dibujar al viajero,
        // como antes (para comparar).
        WorldGame.LateColossus = args.Contains("--temblor-viejo");
        // `--foto-nubes <carpeta>`: una nube cruzando un cerro (tres fotos
        // seguidas), de lejos y la capa alta (`clouds.md` §13.1).
        long cloudShots = args.IndexOf("--foto-nubes");
        if (cloudShots >= 0 && cloudShots + 1 < args.Length)
        {
            CloudPhoto.Dir = args[cloudShots + 1];
            TestMode.On = true;
        }
        // `--foto-rafaga <carpeta>`: una ráfaga pasando por el prado, cinco
        // fotos (`clima.md` §11.5).
        long gustShots = args.IndexOf("--foto-rafaga");
        if (gustShots >= 0 && gustShots + 1 < args.Length)
        {
            WindPhoto.Dir = args[gustShots + 1];
            TestMode.On = true;
        }
        // `--foto-lagos <carpeta>`: el lago del tráiler y tres con cascada,
        // desde la orilla y desde el aire (`worldgen.md` §13.3).
        long lakeShots = args.IndexOf("--foto-lagos");
        if (lakeShots >= 0 && lakeShots + 1 < args.Length)
        {
            LakePhoto.Dir = args[lakeShots + 1];
            TestMode.On = true;
            LakePhoto.Start();
        }
        // `--foto-cielo <carpeta>`: el sol de día, al atardecer y al ponerse, y
        // las estrellas y la luna (`lighting.md`, «Sol de verdad y estrellas»).
        long skyShots = args.IndexOf("--foto-cielo");
        if (skyShots >= 0 && skyShots + 1 < args.Length)
        {
            SkyPhoto.Dir = args[skyShots + 1];
            TestMode.On = true;
        }
        // `--video-trailer [carpeta] [--fotos]`: el tráiler de ~30 s que corre
        // solo, sin HUD, en Alta y despejado (`trailer.md`). Con
        // `--video-cuadros <carpeta>`, a paso fijo y guardando cada cuadro y el
        // audio (§6).
        string argAfter(long i)
        {
            return (i >= 0 && i + 1 < args.Length && (!DartString.StartsWith(args[i + 1], "--"))) ? (string)(args[i + 1]) : (string)(null);
        }
        long trailer = args.IndexOf("--video-trailer");
        var frames = argAfter(args.IndexOf("--video-cuadros"));
        if (trailer >= 0 || (frames is not null))
        {
            TrailerDirector.On = true;
            TrailerDirector.Dir = argAfter(trailer) ?? frames;
            TrailerDirector.Shots = args.Contains("--fotos");
            // `--espejo`: en vez del tráiler, la prueba del espejo de los lagos
            // (`water.md` §14): fotos en calma, sin espejo y con viento, y sus ms.
            TrailerDirector.MirrorTest = args.Contains("--espejo") || args.Contains("--espejo-mar");
            TrailerDirector.SeaTest = args.Contains("--espejo-mar");
            // `--vuelo-sonido`: 60 s de vuelo sobre el agua (`audio.md` §10.9.4).
            TrailerDirector.SoundFlight = args.Contains("--vuelo-sonido");
            // `--clip-vuelo`: un vuelo montado, para las redes (§6.1).
            TrailerDirector.FlightClip = args.Contains("--clip-vuelo");
            // `--toma <a,b>` / `--tomas-fotos`: las tomas de los titanes (§6.2).
            var shot = argAfter(args.IndexOf("--toma"));
            TitanClip.Stills = args.Contains("--tomas-fotos");
            TitanClip.On = (shot is not null) || TitanClip.Stills;
            TitanClip.Wanted = (shot is { } t7_ ? DartString.Split(t7_, ",") : default(DartList<string>)) ?? new DartList<string>();
            TrailerCapture.Vertical = args.Contains("--vertical");
            if (frames is not null)
            {
                TrailerCapture.Dir = frames;
                MusicController.Capture = true;
            }
            TestMode.On = true;
            TrailerDirector.Start();
        }
        // `--sin-hojas`: sin hojas ni briznas al viento (`clima.md` §11.6).
        LeafDriftRenderer.Enabled = !args.Contains("--sin-hojas");
        // `--sin-sol` / `--sin-estrellas`: el cielo de antes (comparar).
        CloudRenderer.SunDisc = !args.Contains("--sin-sol");
        CloudRenderer.Stars = !args.Contains("--sin-estrellas");
        // `--sin-capa-alta` / `--nubes-corte-duro`: las nubes de antes, sin la
        // capa alta o cortadas contra los cerros (`clouds.md` §12–13; comparar).
        CloudRenderer.HighLayer = (!args.Contains("--sin-capa-alta")) && (!ColossusController.PlanetPhotos);
        CloudRenderer.SoftContact = !args.Contains("--nubes-corte-duro");
        // `--sombra-titan-vieja`: la sombra del titán del cielo como antes
        // (comparar, `colosales.md` §12.3).
        ColossusView.OldSkyShadow = args.Contains("--sombra-titan-vieja");
        // `--sin-sombra-nubes`: sin la sombra del titán en las nubes (comparar).
        ColossusController.NoCloudShadow = args.Contains("--sin-sombra-nubes");
        // `--neblina-plana`: la neblina de antes, pareja a toda altura (comparar).
        WorldGame.FlatHaze = args.Contains("--neblina-plana");
        // En las fotos de armas no sale el ave (§18.24).
        if (BowPhoto.On)
        {
            WorldGame.HideBird = true;
        }
        // `--prueba` corre con su propio APPDATA: se relanza aislado y este
        // proceso se cierra antes de abrir la ventana.
        if (TestMode.On && (await TestSandbox.Relaunch(args)))
        {
            D.Exit(0L);
        }
        // El mundo de esta partida (`mundos.md` §4): `--mundo <id>` o el último.
        // Antes de todo lo que lee un guardado.
        Worlds.Args = args;
        Worlds.Choose(args);
        CoopController.ForceLocal = args.Contains("--sala-local");
        long player = args.IndexOf("--jugador");
        if (player >= 0 && player + 1 < args.Length)
        {
            CoopController.Profile = DartInt.TryParse(args[player + 1]) ?? 1;
        }
        // Para probar sin tocar la pantalla de inicio.
        CoopController.AutoCreate = args.Contains("--crear-sala");
        long join = args.IndexOf("--unirse");
        if (join >= 0)
        {
            CoopController.AutoJoin = (join + 1 < args.Length) ? args[join + 1] : "LOCAL";
        }
        WorldGame.Autopilot = args.Contains("--prueba-vuelo");
        WorldGame.PerfLog = args.Contains("--registro");
        WorldGame.LoadOnly = args.Contains("--solo-carga");
        long titanSeed = args.IndexOf("--titanes-semilla");
        if (titanSeed >= 0 && titanSeed + 1 < args.Length)
        {
            WorldGame.TitanSeedOverride = DartInt.TryParse(args[titanSeed + 1]);
        }
        long codice = args.IndexOf("--codice");
        if (codice >= 0 && codice + 1 < args.Length)
        {
            WorldGame.CodexOverride = (args[codice + 1] == "planeta") ? CodexMode.Planet : CodexMode.Classic;
        }
        long slice = args.IndexOf("--precalentar");
        if (slice >= 0 && slice + 1 < args.Length)
        {
            WorldGame.WarmUpSliceUs = DartInt.TryParse(args[slice + 1]) ?? 1;
        }
        long er = args.IndexOf("--escala-render");
        if (er >= 0 && er + 1 < args.Length)
        {
            WorldGame.RenderScaleFactor = DartDouble.TryParse(args[er + 1]) ?? 1.0;
        }
        long q = args.IndexOf("--calidad");
        QualityMode @fixed = (q >= 0 && q + 1 < args.Length) ? QualityMode.Parse(((string)(args[q + 1] switch
        {
            "alta" => "high",
            "media" => "medium",
            "baja" => "low",
            _ => null,
        }))) : QualityMode.Auto;
        // `--calidad` sola fija la calidad (p. ej. con `--solo-carga`); `--medir`
        // sin ella mide en Alta.
        if (@fixed != QualityMode.Auto)
        {
            WorldGame.MeasureQuality = @fixed;
        }
        if (args.Contains("--medir"))
        {
            WorldGame.Autopilot = true;
            WorldGame.MeasureQuality ??= QualityMode.High;
        }
        // `ALAS_ALTERNAR=0`: reflejo y sombras lejanas en todos los cuadros
        // (`rendimiento.md` §10.15).
        Scene.AlternateFarWork = DartPlatform.Environment["ALAS_ALTERNAR"] != "0";
        // `ALAS_COMPARTIR=0`: cada pasada recorta y sube lo suyo (§10.17).
        // `ALAS_PLACA=0`: nada se dibuja entero desde la placa (§10.20).
        if (DartInt.TryParse(DartPlatform.Environment["ALAS_PLACA"] ?? "") is var s9_ && s9_ is { } t10_ && t10_ is var n)
        {
            Scene.DeviceBudget = n;
        }
        // `ALAS_DIBUJOS=1`: cuánto cuesta dibujar cada rama (§10.20).
        DrawCensus.On = DartPlatform.Environment["ALAS_DIBUJOS"] == "1";
        Scene.ShareCuts = DartPlatform.Environment["ALAS_COMPARTIR"] != "0";
        // `ALAS_RECORRIDO=1`: el motor recorre todos los nodos, como el original,
        // para comparar (`rendimiento.md` §10, etapa 2).
        Node.DebugFullPrePass = DartPlatform.Environment["ALAS_RECORRIDO"] == "1";
        // `ALAS_RECEPTORES=0`: las sombras sin recortar por lo que se ve.
        ShadowReceiverCullingLib.DebugDisableShadowReceiverCulling = DartPlatform.Environment["ALAS_RECEPTORES"] == "0";
        // `ALAS_AUDITA=archivo`: en cada cuadro repite el recorrido entero y anota
        // lo que el corto no vio (una vez por nodo).
        if (DartPlatform.Environment["ALAS_AUDITA"] is var s11_ && s11_ is { } t12_ && t12_ is var path)
        {
            var seen = new DartSet<string>();
            var @out = new DartFile(path);
            @out.WriteAsStringSync("audita\n");
            Scene.DebugOnPrePassMiss = (string node, string what) =>
            {
                if (seen.Length < 300 && seen.Add(node))
                {
                    @out.WriteAsStringSync($"{node} | {what}\n", mode: DartFileMode.Append);
                }
            };
        }
        // `--sin-cuerpo`: la 1.ª persona de antes (`primera_persona_v2.md`).
        if (args.Contains("--sin-cuerpo"))
        {
            WorldGame.BodyInView = false;
            HandView.HangFromEyes = true;
        }
        // `--sin-sol-hojas`: copas opacas, para medir cuánto cuesta el sol que
        // las atraviesa (`vegetacion_matematica.md` §3.17).
        if (args.Contains("--sin-sol-hojas"))
        {
            SceneryRenderer.LeafGlow = 0.0;
        }
        // `--toma-bosque` (con `--medir`): la cámara quieta en el bosque más
        // tupido, para medir dos ramas en la misma toma (`scenery_v2.md` §26.5).
        long lap = args.IndexOf("--toma-corriendo");
        if (lap >= 0 && lap + 1 < args.Length)
        {
            TomaFija.Run = args[lap + 1];
        }
        if (args.Contains("--toma-bosque") || TomaFija.Run is not null)
        {
            TomaFija.On = true;
            TomaFija.Start();
        }
        WorldGame.BirdDemo = args.Contains("--prueba-ave");
        // TEMPORAL
        WorldGame.BirdGallery = args.Contains("--galeria-aves");
        // TEMPORAL
        long hour = args.IndexOf("--hora");
        if (hour >= 0 && hour + 1 < args.Length)
        {
            WorldGame.StartHour = DartDouble.TryParse(args[hour + 1]);
        }
        long times = args.IndexOf("--tiempos-carga");
        if (times >= 0 && times + 1 < args.Length)
        {
            NativeLoading.TimesPath = args[times + 1];
        }
        bool voxelLab = args.Contains("--parcela");
        // Pantalla completa, ventana o maximizada (`ui.md` §13.3): la primera
        // vez, pantalla completa; `--prueba` y las fotos, en ventana.
        WidgetsFlutterBinding.EnsureInitialized();
        // Los trabajadores se crean ya, en la carga: crearlos en pleno juego
        // congela la UI (`rendimiento.md` §9.6.2).
        D.Unawaited(WorkerPool.Shared.Start());
        D.Unawaited(WorkerPool.Heavy.Start());
        D.Unawaited(FrameHelper.Shared.Start());
        // Las teclas que cambió el jugador (`ui.md` §13.10).
        KeyMap.Load(CameraSettingsStore.LoadKeys());
        KeyMap.Typing = () => TextField.AnyWriting;
        if (!TestMode.On) KeyMap.Save = CameraSettingsStore.SaveKeys;
        var o13_ = new DisplayController(load: CameraSettingsStore.LoadDisplay, save: CameraSettingsStore.SaveDisplay);
        o13_.Start(test: TestMode.On);
        DisplayController.Live = o13_;
        // `--prueba-pantalla <carpeta>`: pasa por cada modo y mide los FPS.
        long probe = args.IndexOf("--prueba-pantalla");
        if (probe >= 0 && probe + 1 < args.Length)
        {
            DisplayProbe.On = args[probe + 1];
            DisplayProbe.Start();
        }
        BindingLib.RunApp(new AlasDelReinoApp(voxelLab: voxelLab));
        // `--parcela` no carga el planeta: muestra su ventana enseguida (la de
        // carga del runner espera el aviso, `rendimiento.md` §7.0.1).
        if (voxelLab)
        {
            D.Unawaited(NativeLoading.Ready());
        }
    }
}
