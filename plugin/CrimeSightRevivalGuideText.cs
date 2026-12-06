// CRIMESIGHT Revival - texts of the Revival Guide (see CrimeSightRevivalGuide.cs).
//
// One entry per topic; {PAGE} splits a long topic into pages (turned with the screen's arrows).
// In the texts:
//   {A} {B} {X} {Y} {LB} {RB} {LT} {RT} {LBRB} {LTRT} {START} {BACK} {LS} {RS} {DPAD} {DUP} {DDOWN} {DLEFT} {DRIGHT}:
//   icon of the button of the gamepad in use (Xbox, PlayStation or Switch);
//   {ST_IRENE} {ST_SUS} {ST_NOSUS}: the game's stamp image ("Here is your killer", "I suspect they are the killer",
//   "I don't think they are the killer");
//   {H}...{/H}: highlighted in green; {GAP}: a small gap line (the same size on every page, see Guide.Gapped).
// One version per game language, in TextManager order: ja, en, fr, it, de, es, pt, ru, ko, zh-CN, zh-TW.
// Some pages have a screenshot on top, from side to side, and the text below (see Images and tools/guide_images.py).
namespace CrimeSightRevival.Mods
{
    static class GuideText
    {
        // Guide name in each language (same order as the arrays below)
        static readonly string[] Names = { "Revivalガイド", "Revival Guide", "Guide Revival", "Guida Revival", "Revival-Leitfaden", "Guía Revival", "Guia Revival", "Гид Revival", "Revival 가이드", "Revival 指南", "Revival 指南" };
        public static string Title(int lang) => Names[L(lang)];

        /// <summary>Game language (TextManager order) -> array index; anything unknown shows English.</summary>
        static int L(int lang) => lang >= 0 && lang <= 10 ? lang : 1;

        static readonly string[] TitlesEs =
        {
            "¿Qué es Revival?",
            "Lanzador",
            "Mando",
            "Dificultad de la IA",
            "Irene: dar órdenes a Moriarty",
            "Watson: guiar a Sherlock",
            "Rendirse y salir de una partida",
            "Partidas asíncronas",
            "Repeticiones",
            "Ajustes de la sala",
            "Mods: stickers, avatares y cursor",
            "Modelos 3D y personajes",
            "Escenarios propios",
        };
        static readonly string[] TitlesEn =
        {
            "What is Revival?",
            "Launcher",
            "Controller",
            "AI difficulty",
            "Irene: giving Moriarty orders",
            "Watson: guiding Sherlock",
            "Forfeiting and leaving a match",
            "Async matches",
            "Replays",
            "Room settings",
            "Mods: stamps, avatars and cursor",
            "3D models and characters",
            "Custom scenarios",
        };

        static readonly string[] PagesEs =
        {
            "{H}CRIMESIGHT Revival{/H} devuelve el juego en línea con servidores de la comunidad y le añade funciones nuevas. Esta guía explica cómo se usan.\n\n" +
                "• Se juega desde el {H}lanzador{/H}: contra la IA, con amigos o en servidores de la comunidad.\n" +
                "• Hay soporte de mando, cinco dificultades de IA, stickers, avatares y escenarios propios, y más.\n\n" +
                "Revival no incluye archivos de Konami: necesitas tener CRIMESIGHT en Steam.",
            "Elige uno de los {H}cuatro modos{/H} y pulsa {H}«Jugar»{/H}: el juego se abre ya conectado.\n\n" +
                "• {H}«Terminar sesión»{/H} o cerrar el juego termina la sesión.\n" +
                "• Una {H}campana{/H} arriba avisa de una actualización.\n" +
                "• {H}«Tu progreso»{/H}: partidas, victorias, puntos y {H}«Reiniciar perfil»{/H}.\n" +
                "• {H}«Reabrir el juego»{/H}: vuelve a tu partida si se cerró el juego.",
            "{PAGE}Los botones que puedes usar muestran su icono en pantalla, salvo {B}, que siempre vuelve o cierra.\n" +
                "{GAP}• {H}Menús{/H}: {START} acepta.\n" +
                "{GAP}• {H}Sala{/H}:\n" +
                "<indent=3.3em>{Y} elige jugador.\n" +
                "{GAP}{DLEFT} lo expulsa (en una IA, cambia su dificultad).\n" +
                "{GAP}{DRIGHT} añade jugadores.\n" +
                "{GAP}{DDOWN} quita los huecos vacíos.</indent>\n" +
                "{GAP}• {H}Ajustes y perfil{/H}: {LB} y {RB} cambian de pestaña; {Y} cambia el avatar.\n" +
                "{GAP}• {H}Partida{/H}: {B} omite los diálogos.\n" +
                "{GAP}• {H}Velocidad{/H}: pulsa {LS} para cambiar la velocidad del cursor, o {RS} para la de la cámara: lenta, media o rápida (el mando vibra 1, 2 o 3 veces).\n" +
                "{GAP}Funciona con mandos de Xbox, PlayStation, Switch y Steam Deck a través de Steam Input.",
            "En la sala, pulsa {H}«Expulsar»{/H} sobre una IA para elegir su dificultad, aplicarla a {H}todas las IA{/H} o {H}dejar el hueco libre{/H} para otro jugador.\n\n" +
                "• {H}Fácil{/H}: comete errores; ideal para aprender.\n" +
                "• {H}Normal{/H}: juega con cabeza, sin pasarse.\n" +
                "• {H}Difícil{/H}: como asesino, solo ataca si es seguro; como detective, nunca deja a un personaje solo.\n" +
                "• {H}Experto{/H}: piensa más, sin trampas; prevé tus órdenes y usa señuelos.\n" +
                "• {H}Pesadilla{/H}: como Experto, pero aprende de tus partidas anteriores en ese servidor (necesita al menos 3 partidas tuyas en ese papel).\n\n" +
                "Cuanto más difícil, más puntos al ganar: de 200 (Fácil) a 1200 (Pesadilla).",
            "Si llevas a Irene y Moriarty lo controla la IA, le das órdenes con tus stickers:\n\n" +
                "{ST_IRENE}  Pon el sticker {H}«¡Aquí tienes a tu asesino!»{/H} sobre un personaje y luego el indicador {H}«Moverse»{/H} en el suelo, donde quieras que vaya: Moriarty lo mueve este turno y te contesta «Entendido». Puedes hacerlo con {H}hasta dos personajes por turno{/H}.\n\n" +
                "• {H}Para matar{/H}: pon el sticker sobre el asesino y {H}«Moverse»{/H} en la casilla del objetivo. Si lleva arma y llega este turno, ataca.\n" +
                "• Pon {H}«Yo controlaré a…»{/H} sobre un personaje: Moriarty no lo toca este turno.\n" +
                "• Si no le das órdenes, Moriarty juega solo y ataca cuando puede hacerlo sin que lo vean.\n\n" +
                "Tu compañero IA juega en Difícil (en Experto contra Experto o Pesadilla).",
            "Si llevas a Watson y Sherlock lo controla la IA, lo guías con tus stickers:\n\n" +
                "{ST_SUS}  Pon {H}«Sospecho que es el asesino»{/H} sobre un personaje (o el indicador {H}«Peligro»{/H}): Sherlock aparta de él a quien esté en su habitación, turno tras turno, y al final lo acusa a él. Te contesta «Entendido».\n\n" +
                "{ST_NOSUS}  Pon {H}«No creo que sea el asesino»{/H} sobre el mismo personaje: Sherlock deja de sospechar de él.\n\n" +
                "Tu compañero IA juega en Difícil (en Experto contra Experto o Pesadilla).",
            "Para rendirte durante la fase de mando, abre el menú {H}«Ajustes del sistema»{/H} y elige {H}«Penalización»{/H}. Vale para cualquier papel, desde el primer turno, y cuenta como derrota.\n\n" +
                "• {H}Con otra persona en tu equipo{/H}: se le pregunta primero y tiene 20 segundos para aceptar; si no, la partida sigue.\n" +
                "• {H}Si se te cierra el juego o pierdes la conexión{/H}: tu sitio se guarda 15 minutos y, si quedan otras personas, una IA lleva tu papel. Para volver, pulsa {H}«Reabrir el juego»{/H} en el lanzador (anfitrión o solo) o vuelve a unirte al anfitrión (invitado), y elige {H}«Volver»{/H}: la partida se pone al día y recuperas tu papel.\n" +
                "• {H}«Abandonar»{/H}, o no volver a tiempo: cuenta como derrota.",
            "En una {H}partida asíncrona{/H} cada uno manda sus órdenes cuando tiene tiempo, y la partida le espera.\n\n" +
                "• {H}Crear una{/H}: marca {H}«Partida asíncrona»{/H} al crear la sala, en un servidor de la comunidad que lo permita.\n" +
                "• {H}Salir por ahora{/H}: en {H}«Ajustes del sistema»{/H}, junto a «Penalización». No cuenta como derrota.\n" +
                "• {H}Volver{/H}: desde {H}Selección de sala{/H}, donde tus partidas enseñan {H}«Tu turno»{/H}. La partida se pone al día y recuperas tu papel.\n" +
                "• {H}3 días por turno{/H}, o tu bando se rinde. {H}Hasta 5{/H} partidas a la vez.\n" +
                "• {H}Rendirse desde la lista{/H}: clic derecho en la partida, o {Y} (si estás solo en tu bando).\n" +
                "• {H}Discord{/H}: {H}«Vincular Discord»{/H} en el panel de Servidor propio del lanzador, si el servidor lo tiene. Te avisa cuando es tu turno y cuando acaba una partida.",
            "Tus 10 últimas partidas se guardan en tu PC. Ábrelas con el botón {H}«Repeticiones»{/H} de este menú.\n\n" +
                "• Elige una para verla, o {H}«Eliminar»{/H} para borrarla.\n" +
                "• Mientras la ves, las flechas cambian de turno y {H}«Abandonar»{/H} vuelve.\n\n" +
                "Las repeticiones muestran el juego original, sin mods.",
            "En la sala, {H}«Modificar ajustes del juego»{/H} tiene tres cambios respecto al original:\n\n" +
                "• {H}Máximo de turnos{/H}: el original lo escondía; ahora se ve, de 1 a 99 (por defecto 10). Útil en mapas grandes y escenarios propios.\n" +
                "• {H}Límite de tiempo{/H}: de 60 a 999 segundos en cualquier sala (en las públicas antes llegaba solo a 180), para jugar con calma.\n" +
                "• {H}Revelar compañero (equipo detective){/H}: nuevo, desactivado por defecto como en el original. Si el anfitrión lo activa, Sherlock y Watson ven el icono del otro en la lista de jugadores.\n\n" +
                "Los elige el anfitrión y se aplican a todos.",
            "En el lanzador, abre {H}Mods{/H} para convertir cualquier imagen en un sticker, un avatar o un cursor. Los stickers y los avatares están en la pestaña {H}«Stickers y avatares»{/H}, cada uno con su interruptor; el cursor, en {H}«Ajustes»{/H}.\n\n" +
                "• {H}Stickers{/H}: una lámina con varios stickers se separa en stickers sueltos, sin fondo. Puedes añadir a cada uno un texto para el registro de la partida.\n" +
                "• {H}Avatares{/H}: la imagen llena el marco que elijas, sin huecos.\n" +
                "• {H}Cursor{/H}: elige si hace clic con la punta o con el centro. Solo lo ves tú.\n" +
                "• {H}En una sala{/H}: todos reciben los mods del anfitrión. Si un invitado trae los suyos, el anfitrión elige {H}«Descargar»{/H}, {H}«Aceptar siempre»{/H} o {H}«No, gracias»{/H}.\n\n" +
                "Los mods nunca modifican los stickers ni avatares originales del juego, tampoco los de pago.",
            "Activa la {H}«Recarga en caliente»{/H} en {H}Mods → «Ajustes»{/H} y abre la pestaña {H}«Modelos»{/H}:\n\n" +
                "• {H}Skins{/H}: dale a un personaje otro modelo 3D, del juego o tuyo ({H}.fbx{/H} o {H}.glb{/H}). Solo cambia su aspecto.\n" +
                "• {H}«Animaciones»{/H}: cambia el reposo, el andar o el correr de un personaje por los tuyos (por ejemplo, de Mixamo).\n" +
                "• {H}«Personajes nuevos»{/H}: añade un modelo como personaje nuevo, con su nombre, imagen y frases, en vez de sustituir a uno.\n" +
                "• {H}«Selección de personajes»{/H}: un botón en la sala. El anfitrión marca qué personajes pueden salir (al menos 6); cada partida sortea 6.\n" +
                "• {H}En una sala{/H}: todos ven los modelos y personajes del anfitrión. Los de los invitados se le ofrecen al anfitrión, como los stickers.",
            "En el lanzador, abre {H}Mods → «Creador de escenarios»{/H} para recolocar las habitaciones de un escenario y guardarlo como uno nuevo.\n\n" +
                "• Mueve, gira, quita o repite habitaciones, y elige puertas, ventanas de los perros salvajes, gas y casillas de salida.\n" +
                "• Pulsa {H}«Prueba rápida»{/H} para probarlo en el {H}«Escenario de pruebas (CSR)»{/H} sin guardarlo.\n" +
                "• Los escenarios guardados salen en la lista de escenarios de la sala, y todos en la sala reciben los del anfitrión antes de empezar.\n\n" +
                "Todos los jugadores de la sala deben activar {H}«Recarga en caliente»{/H} en {H}Mods → «Ajustes»{/H} del lanzador.",
        };

        static readonly string[] PagesEn =
        {
            "{H}CRIMESIGHT Revival{/H} brings online play back with community servers and adds new features. This guide explains how to use them.\n\n" +
                "• You play from the {H}launcher{/H}: against the AI, with friends or on community servers.\n" +
                "• There's controller support, five AI difficulties, your own stamps, avatars and scenarios, and more.\n\n" +
                "Revival includes no Konami files: you need to own CRIMESIGHT on Steam.",
            "Pick one of the {H}four modes{/H} and click {H}\"Play\"{/H}: the game opens already connected.\n\n" +
                "• {H}\"End session\"{/H} or closing the game ends the session.\n" +
                "• A {H}bell{/H} at the top means there's an update.\n" +
                "• {H}\"Your progress\"{/H}: matches, wins, points and {H}\"Reset profile\"{/H}.\n" +
                "• {H}\"Reopen game\"{/H}: back to your match if the game closed.",
            "{PAGE}Buttons you can use show their icon on screen, except {B}, which always goes back or closes.\n" +
                "{GAP}• {H}Menus{/H}: {START} accepts.\n" +
                "{GAP}• {H}Room{/H}:\n" +
                "<indent=4.1em>{Y} picks a player.\n" +
                "{GAP}{DLEFT} kicks them (on an AI, it changes the difficulty).\n" +
                "{GAP}{DRIGHT} adds players.\n" +
                "{GAP}{DDOWN} removes empty seats.</indent>\n" +
                "{GAP}• {H}Settings and profile{/H}: {LB} and {RB} switch tabs; {Y} changes your avatar.\n" +
                "{GAP}• {H}Match{/H}: {B} skips dialogue.\n" +
                "{GAP}• {H}Speed{/H}: press {LS} to change the cursor speed, or {RS} for the camera: slow, medium or fast (the controller vibrates 1, 2 or 3 times).\n" +
                "{GAP}It works with Xbox, PlayStation, Switch and Steam Deck controllers through Steam Input.",
            "In the room, click {H}\"Kick\"{/H} on an AI to pick its difficulty, apply it to {H}every AI{/H}, or {H}free the seat{/H} for another player.\n\n" +
                "• {H}Easy{/H}: makes mistakes; good for learning.\n" +
                "• {H}Normal{/H}: plays sensibly, without going overboard.\n" +
                "• {H}Hard{/H}: as the villain, only strikes when it's safe; as a detective, never leaves a character alone.\n" +
                "• {H}Expert{/H}: thinks harder, no cheating; predicts your orders and uses decoys.\n" +
                "• {H}Nightmare{/H}: like Expert, but learns from your previous matches on that server (it needs at least 3 of yours in that role).\n\n" +
                "The harder the AI, the more points you get for winning: from 200 (Easy) to 1200 (Nightmare).",
            "If you play Irene and Moriarty is controlled by the AI, you give him orders with your stamps:\n\n" +
                "{ST_IRENE}  Place the {H}\"Here is your villain!\"{/H} stamp on a character, then the {H}\"Move\"{/H} ping on the floor where you want them to go: Moriarty moves them this turn and answers \"Understood\". You can do this with {H}up to two characters per turn{/H}.\n\n" +
                "• {H}To kill{/H}: place the stamp on the villain and {H}\"Move\"{/H} on the target's tile. If they're armed and can get there this turn, they strike.\n" +
                "• Place {H}\"I'll command…\"{/H} on a character: Moriarty leaves them alone this turn.\n" +
                "• If you give no orders, Moriarty plays on his own and strikes when he can do so unseen.\n\n" +
                "Your AI partner plays on Hard (Expert against Expert or Nightmare).",
            "If you play Watson and Sherlock is controlled by the AI, you guide him with your stamps:\n\n" +
                "{ST_SUS}  Place {H}\"I suspect they are the villain\"{/H} on a character (or the {H}\"Danger\"{/H} ping): Sherlock moves everyone in their room away from them, turn after turn, and accuses them at the end. He answers \"Understood\".\n\n" +
                "{ST_NOSUS}  Place {H}\"I don't think they are the villain\"{/H} on the same character: Sherlock stops suspecting them.\n\n" +
                "Your AI partner plays on Hard (Expert against Expert or Nightmare).",
            "To forfeit during the command phase, open the {H}\"System Settings\"{/H} menu and choose {H}\"Forfeit\"{/H}. It works for any role, from the first turn, and counts as a loss.\n\n" +
                "• {H}With another person on your team{/H}: they're asked first and have 20 seconds to agree; otherwise the match goes on.\n" +
                "• {H}If your game closes or you lose your connection{/H}: your seat is kept for 15 minutes, and if others are still playing, an AI covers your role. To go back, click {H}\"Reopen game\"{/H} in the launcher (host or solo) or join the host again (guest), then choose {H}\"Rejoin\"{/H}: the match catches up and you take your role back.\n" +
                "• {H}\"Abandon\"{/H}, or not back in time: it counts as a loss.",
            "In an {H}async match{/H} everyone sends their commands when they have time, and the match waits for them.\n\n" +
                "• {H}Create one{/H}: tick {H}\"Async match\"{/H} when you create the room, on a community server that allows it.\n" +
                "• {H}Leave for now{/H}: in {H}\"System Settings\"{/H}, next to \"Forfeit\". It isn't a loss.\n" +
                "• {H}Come back{/H}: from {H}Room Selection{/H}, where your matches show {H}\"Your turn\"{/H}. The match catches up and you take your role back.\n" +
                "• {H}3 days per turn{/H}, or your side forfeits. {H}Up to 5{/H} matches at once.\n" +
                "• {H}Forfeit from the list{/H}: right-click the match, or {Y} (when you're alone on your side).\n" +
                "• {H}Discord{/H}: {H}\"Link Discord\"{/H} in the launcher's Custom server panel, if the server has it. It pings you when it's your turn and when a match ends.",
            "Your last 10 matches are saved on your PC. Open them with the {H}\"Replays\"{/H} button in this menu.\n\n" +
                "• Pick one to watch it, or {H}\"Delete\"{/H} to remove it.\n" +
                "• While watching, the arrows change the turn and {H}\"Quit\"{/H} goes back.\n\n" +
                "Replays show the original game, without mods.",
            "In the room, {H}\"Edit Game Settings\"{/H} has three changes from the original:\n\n" +
                "• {H}Max. Turns{/H}: the original hid it; now it's shown, from 1 to 99 (10 by default). Handy for big maps and custom scenarios.\n" +
                "• {H}Time Limit{/H}: from 60 to 999 seconds in any room (public rooms used to stop at 180), to play at your own pace.\n" +
                "• {H}Reveal Partner (Detective Team){/H}: new, off by default as in the original. If the host turns it on, Sherlock and Watson see each other's icon in the player list.\n\n" +
                "The host sets them, and they apply to everyone.",
            "In the launcher, open {H}Mods{/H} to turn any image into a stamp, an avatar or a cursor. Stamps and avatars are in the {H}\"Stamps & avatars\"{/H} tab, each with its own switch; the cursor is in {H}\"Settings\"{/H}.\n\n" +
                "• {H}Stamps{/H}: a sheet of several stamps is split into separate stamps, with the background removed. You can add a caption to each one for the match log.\n" +
                "• {H}Avatars{/H}: the image fills the frame you choose, with no gaps.\n" +
                "• {H}Cursor{/H}: choose whether it clicks at the tip or the centre. Only you see it.\n" +
                "• {H}In a room{/H}: everyone gets the host's mods. If a guest brings their own, the host chooses {H}\"Download\"{/H}, {H}\"Always accept\"{/H} or {H}\"No thanks\"{/H}.\n\n" +
                "Mods never change the game's original stamps or avatars, including paid ones.",
            "Turn on {H}\"Hot reload\"{/H} in {H}Mods → \"Settings\"{/H}, then open the {H}\"Models\"{/H} tab:\n\n" +
                "• {H}Skins{/H}: give a character another 3D model, from the game or your own ({H}.fbx{/H} or {H}.glb{/H}). Only its look changes.\n" +
                "• {H}\"Animations\"{/H}: replace a character's idle, walk or run with your own (for example from Mixamo).\n" +
                "• {H}\"New characters\"{/H}: add a model as a new character, with its own name, image and lines, instead of replacing one.\n" +
                "• {H}\"Character Selection\"{/H}: a button in the room. The host ticks which characters can appear (at least 6); each match draws 6 of them.\n" +
                "• {H}In a room{/H}: everyone sees the host's models and characters. Guests' models are offered to the host, like stamps.",
            "In the launcher, open {H}Mods → \"Scenario Creator\"{/H} to rearrange the rooms of a scenario and save it as a new one.\n\n" +
                "• Move, rotate, remove or repeat rooms, and choose doors, wild dog windows, gas and starting cells.\n" +
                "• Click {H}\"Quick test\"{/H} to try it in the {H}\"Test Stage (CSR)\"{/H} without saving it.\n" +
                "• Saved scenarios appear in the room's scenario list, and everyone in the room gets the host's scenarios before the match starts.\n\n" +
                "Every player in the room must turn on {H}\"Hot reload\"{/H} in the launcher's {H}Mods → \"Settings\"{/H}.",
        };

        static readonly string[] Helps =
        {
            "Revivalで追加された機能の使い方：ランチャー、コントローラー、AI、スタンプなど。",
            "How everything Revival adds works: launcher, controller, AI, stamps and more.",
            "Comment marche tout ce qu'ajoute Revival : lanceur, manette, IA, stickers et plus.",
            "Come funziona tutto ciò che aggiunge Revival: launcher, controller, IA, sticker e altro.",
            "So funktioniert alles, was Revival hinzufügt: Launcher, Controller, KI, Sticker und mehr.",
            "Cómo funciona lo que añade Revival: lanzador, mando, IA, stickers y más.",
            "Como funciona tudo o que o Revival adiciona: launcher, controle, IA, emojis e mais.",
            "Как работает все, что добавляет Revival: лаунчер, геймпад, ИИ, шаблоны и не только.",
            "Revival이 더한 기능의 사용법: 런처, 컨트롤러, AI, 스탬프 등.",
            "Revival新增功能的用法：启动器、手柄、AI、表情等。",
            "Revival新增功能的用法：啟動器、控制器、AI、貼圖等。",
        };
        public static string Help(int lang) => Helps[L(lang)];

        // Topic -> picture shown above the text: a screenshot (name in GuideImages) or the gamepad drawing
        // (PadImage). If the topics are reordered, this table goes with them.
        public const string PadImage = "controller";
        static readonly System.Collections.Generic.Dictionary<int, string> Images = new()
        {
            [1] = "launcher",         // The launcher
            [2] = PadImage,           // Controller (drawing in plugin/guide_controller.png, see tools/guide_controller.py)
        };

        // What each button does, at the end of its line in the gamepad drawing ("Gamepad" page): first the 8 on the
        // left (LT, LB, Back, D-pad up / right / left / down, left stick) and then the 8 on the
        // right (RT, RB, Start, Y, X, B, A, right stick). Short so they read well; the room and menu ones go
        // on the second page.
        static readonly string[] PadEs =
        {
            "Alejar", "Girar · Pestaña", "Registro", "Ajustes",
            "Personaje siguiente", "Personaje anterior", "Quitar huecos", "Cursor",
            "Acercar", "Girar · Pestaña", "Fin turno · Aceptar", "Sospechosos",
            "Stickers", "Cancelar · Atrás", "Clic", "Cámara",
        };
        static readonly string[] PadEn =
        {
            "Zoom out", "Rotate · Tab", "Log", "Settings",
            "Next character", "Previous character", "Remove seats", "Cursor",
            "Zoom in", "Rotate · Tab", "End turn · Accept", "Suspects",
            "Stamps", "Cancel · Back", "Click", "Camera",
        };

        static readonly string[] TitlesJa =
        {
            "Revivalとは？",
            "ランチャー",
            "コントローラー",
            "AIの難易度",
            "Irene：Moriartyに指示する",
            "Watson：Sherlockを導く",
            "降参と対戦からの退出",
            "非同期対戦",
            "リプレイ",
            "ルーム設定",
            "MOD：スタンプ・アバター・カーソル",
            "3Dモデルとキャラクター",
            "オリジナルステージ",
        };

        static readonly string[] PagesJa =
        {
            "{H}CRIMESIGHT Revival{/H}は、コミュニティサーバーでオンライン対戦を復活させ、新しい機能を追加します。このガイドではその使い方を説明します。\n\n" +
                "• {H}ランチャー{/H}から遊びます：AIと、友達と、またはコミュニティサーバーで。\n" +
                "• コントローラー対応、5段階のAI難易度、オリジナルのスタンプ・アバター・ステージなどがあります。\n\n" +
                "RevivalにKONAMIのファイルは含まれていません：SteamでCRIMESIGHTを持っている必要があります。",
            "{H}4つのモード{/H}から1つ選んで{H}「プレイ」{/H}を押すと、接続済みのゲームが開きます。\n\n" +
                "• {H}「セッションを終了」{/H}かゲームを閉じると、セッションが終わります。\n" +
                "• 上の{H}ベル{/H}は更新のお知らせです。\n" +
                "• {H}「進行状況」{/H}：対戦数、勝利数、ポイントと{H}「プロフィールをリセット」{/H}。\n" +
                "• {H}「ゲームを再度開く」{/H}：ゲームが閉じたとき、対戦に戻ります。",
            "{PAGE}画面上の操作できる場所には、使うボタンのアイコンが表示されます（{B}は常に戻る・閉じるなので表示されません）。\n" +
                "{GAP}• {H}メニュー{/H}：{START}で決定。\n" +
                "{GAP}• {H}ルーム{/H}：\n" +
                "<indent=5.5em>{Y}でプレイヤーを選択。\n" +
                "{GAP}{DLEFT}でキック（AIなら難易度を変更）。\n" +
                "{GAP}{DRIGHT}でプレイヤーを追加。\n" +
                "{GAP}{DDOWN}で空き枠を削除。</indent>\n" +
                "{GAP}• {H}設定とプロフィール{/H}：{LB}と{RB}でタブを切り替え、{Y}でアバターを変更。\n" +
                "{GAP}• {H}対戦{/H}：{B}で会話をスキップ。\n" +
                "{GAP}• {H}速度{/H}：{LS}を押すとカーソル、{RS}を押すとカメラの速度が変わります：遅い・普通・速い（コントローラーが1・2・3回振動）。\n" +
                "{GAP}Steam入力を通じて、Xbox、PlayStation、Switch、Steam Deckのコントローラーに対応しています。",
            "ルームでAIの{H}「キック」{/H}を押すと、難易度を選んだり、{H}すべてのAI{/H}に適用したり、{H}枠を空けて{/H}他のプレイヤーを入れたりできます。\n\n" +
                "• {H}かんたん{/H}：ミスをします。慣れるのに最適です。\n" +
                "• {H}ふつう{/H}：無理をせず、よく考えて遊びます。\n" +
                "• {H}むずかしい{/H}：Moriarty側では安全なときだけ襲い、Sherlock側ではキャラを決して1人にしません。\n" +
                "• {H}エキスパート{/H}：ズルなしでより深く考え、あなたの指示を読んでおとりも使います。\n" +
                "• {H}ナイトメア{/H}：エキスパートと同じですが、そのサーバーでのあなたの過去の対戦から学びます（その役でのあなたの対戦が3回以上必要）。\n\n" +
                "難しいほど勝利時のポイントが増えます：200（かんたん）から1200（ナイトメア）まで。",
            "IreneでプレイしていてMoriartyをAIが操作している場合、スタンプで指示を出せます：\n\n" +
                "{ST_IRENE}  キャラに{H}「キラーは任せろ！」{/H}スタンプを置き、行かせたい床に{H}「移動」{/H}Pingを置きます：Moriartyはこのターンそのキャラを動かし、「了解」と答えます。{H}1ターンに2キャラまで{/H}指示できます。\n\n" +
                "• {H}殺害するには{/H}：キラーにスタンプを置き、ターゲットのマスに{H}「移動」{/H}を置きます。武器を持っていてこのターンにたどり着ければ襲います。\n" +
                "• キャラに{H}「〜を制御します」{/H}を置くと、Moriartyはこのターンそのキャラを動かしません。\n" +
                "• 指示を出さなければ、Moriartyは自分で動き、見られずに襲えるときに襲います。\n\n" +
                "AIの味方はむずかしいでプレイします（相手がエキスパートかナイトメアならエキスパート）。",
            "WatsonでプレイしていてSherlockをAIが操作している場合、スタンプで導けます：\n\n" +
                "{ST_SUS}  キャラに{H}「キラーだと疑っています」{/H}（または{H}「危険」{/H}Ping）を置くと、Sherlockは毎ターン同じ部屋の人をそのキャラから離し、最後にそのキャラを指名します。「了解」と答えます。\n\n" +
                "{ST_NOSUS}  同じキャラに{H}「キラーではないと言っています」{/H}を置くと、Sherlockは疑うのをやめます。\n\n" +
                "AIの味方はむずかしいでプレイします（相手がエキスパートかナイトメアならエキスパート）。",
            "コマンドフェイズ中に降参するには、{H}「システム設定」{/H}メニューを開いて{H}「降参」{/H}を選びます。どの役でも1ターン目からでき、敗北になります。\n\n" +
                "• {H}チームに他の人がいる場合{/H}：先にその人に確認し、20秒以内に同意がなければ対戦は続きます。\n" +
                "• {H}ゲームが閉じたり接続が切れたりした場合{/H}：席は15分間残り、他の人がプレイしていればAIがあなたの役を務めます。戻るには、ランチャーで{H}「ゲームを再度開く」{/H}を押すか（オーナー・ソロ）、もう一度オーナーに参加して（ゲスト）、{H}「復帰する」{/H}を選びます：対戦が追いつき、あなたの役に戻ります。\n" +
                "• {H}「放棄する」{/H}、または時間内に戻らなかった場合：敗北になります。",
            "{H}非同期対戦{/H}では、各自が空いた時間にコマンドを送り、対戦はそれを待ちます。\n\n" +
                "• {H}作り方{/H}：対応しているコミュニティサーバーで、ルーム作成時に{H}「非同期対戦」{/H}にチェック。\n" +
                "• {H}いったん抜ける{/H}：{H}「システム設定」{/H}の「降参」の隣。敗北にはなりません。\n" +
                "• {H}戻る{/H}：{H}ルーム選択{/H}から。あなたを待つ対戦には{H}「あなたの番」{/H}と出ます。対戦が追いつき、あなたの役に戻ります。\n" +
                "• {H}1ターンにつき3日{/H}、過ぎるとその側の降参。{H}同時に5つまで{/H}。\n" +
                "• {H}一覧から降参{/H}：対戦を右クリック、または{Y}（自分の側にあなたしかいない場合）。\n" +
                "• {H}Discord{/H}：サーバーが対応していれば、ランチャーの独自サーバー欄の{H}「Discordを連携」{/H}。あなたの番のときと対戦が終わったときに通知します。",
            "最新10件の対戦がPCに保存されます。このメニューの{H}「リプレイ」{/H}ボタンから開けます。\n\n" +
                "• 選ぶと再生、{H}「削除」{/H}で消せます。\n" +
                "• 再生中は矢印でターンを切り替え、{H}「終了」{/H}で戻ります。\n\n" +
                "リプレイはMODなしの本来のゲームで再生されます。",
            "ルームの{H}「ゲーム設定変更」{/H}には、オリジナルとの違いが3つあります：\n\n" +
                "• {H}最大ターン数{/H}：オリジナルでは隠れていましたが、表示されるようになりました。1〜99（標準は10）。広いマップやオリジナルステージに便利です。\n" +
                "• {H}制限時間{/H}：どのルームでも60〜999秒（以前は公開ルームでは180秒まで）。じっくり遊べます。\n" +
                "• {H}パートナーを表示（探偵チーム）{/H}：新しい設定で、オリジナルと同じく標準はオフ。オーナーがオンにすると、SherlockとWatsonはプレイヤー一覧で互いのアイコンが見えます。\n\n" +
                "オーナーが決め、全員に適用されます。",
            "ランチャーで{H}MOD{/H}を開くと、どんな画像もスタンプ、アバター、カーソルにできます。スタンプとアバターは{H}「スタンプとアバター」{/H}タブにあり、それぞれにスイッチがあります。カーソルは{H}「設定」{/H}にあります。\n\n" +
                "• {H}スタンプ{/H}：複数のスタンプが並んだ画像は、背景を消して1つずつに分けられます。それぞれに対戦ログ用のテキストを付けられます。\n" +
                "• {H}アバター{/H}：選んだ枠いっぱいに、すき間なく画像が入ります。\n" +
                "• {H}カーソル{/H}：先端と中央のどちらでクリックするか選べます。見えるのはあなただけです。\n" +
                "• {H}ルームでは{/H}：全員がオーナーのMODを受け取ります。ゲストが自分のMODを持っていれば、オーナーは{H}「ダウンロード」{/H}、{H}「常に受け入れる」{/H}、{H}「いいえ」{/H}から選びます。\n\n" +
                "MODがゲーム本来のスタンプやアバター（有料のものも含む）を変えることはありません。",
            "{H}MOD →「設定」{/H}で{H}「ホットリロード」{/H}をオンにして、{H}「モデル」{/H}タブを開きます：\n\n" +
                "• {H}スキン{/H}：キャラに別の3Dモデルを付けます。ゲームのものでも自作（{H}.fbx{/H}か{H}.glb{/H}）でも使えます。見た目だけが変わります。\n" +
                "• {H}「アニメーション」{/H}：キャラの待機・歩き・走りを自分のものに変えます（Mixamoなど）。\n" +
                "• {H}「新キャラクター」{/H}：誰かと置き換えずに、名前・画像・セリフを持つ新しいキャラとしてモデルを加えます。\n" +
                "• {H}「キャラクター選択」{/H}：ルームにあるボタンです。オーナーが登場できるキャラにチェックを入れ（6人以上）、対戦ごとに6人が選ばれます。\n" +
                "• {H}ルームでは{/H}：全員がオーナーのモデルとキャラを見ます。ゲストのモデルは、スタンプと同じようにオーナーに提案されます。",
            "ランチャーで{H}MOD →「ステージクリエイター」{/H}を開くと、ステージの部屋を並べ替えて新しいステージとして保存できます。\n\n" +
                "• 部屋の移動・回転・削除・複製ができ、ドア、野犬の窓、ガス、開始マスも選べます。\n" +
                "• {H}「クイックテスト」{/H}を押すと、保存せずに{H}「テスト用ステージ (CSR)」{/H}で試せます。\n" +
                "• 保存したステージはルームのステージ一覧に表示され、ルームの全員が開始前にオーナーのステージを受け取ります。\n\n" +
                "ルームの全員が、ランチャーの{H}MOD →「設定」{/H}で{H}「ホットリロード」{/H}をオンにする必要があります。",
        };

        static readonly string[] PadJa =
        {
            "ズームアウト", "回転 · タブ", "ログ", "設定",
            "次のキャラ", "前のキャラ", "空き枠を削除", "カーソル",
            "ズームイン", "回転 · タブ", "ターン終了 · 決定", "容疑者",
            "スタンプ", "キャンセル · 戻る", "クリック", "カメラ",
        };

        static readonly string[] TitlesFr =
        {
            "Qu'est-ce que Revival ?",
            "Lanceur",
            "Manette",
            "Difficulté de l'IA",
            "Irene : donner des ordres à Moriarty",
            "Watson : guider Sherlock",
            "Abandonner et quitter une partie",
            "Parties asynchrones",
            "Rediffusions",
            "Paramètres du salon",
            "Mods : stickers, avatars et curseur",
            "Modèles 3D et personnages",
            "Scénarios perso",
        };

        static readonly string[] PagesFr =
        {
            "{H}CRIMESIGHT Revival{/H} fait revivre le jeu en ligne grâce à des serveurs communautaires et ajoute de nouvelles fonctions. Ce guide explique comment les utiliser.\n\n" +
                "• On joue depuis le {H}lanceur{/H} : contre l'IA, avec des amis ou sur des serveurs communautaires.\n" +
                "• Prise en charge de la manette, cinq difficultés d'IA, vos propres stickers, avatars et scénarios, et plus encore.\n\n" +
                "Revival ne contient aucun fichier de Konami : vous devez posséder CRIMESIGHT sur Steam.",
            "Choisissez l'un des {H}quatre modes{/H} et cliquez sur {H}\"Jouer\"{/H} : le jeu s'ouvre déjà connecté.\n\n" +
                "• {H}\"Terminer la session\"{/H} ou fermer le jeu termine la session.\n" +
                "• Une {H}cloche{/H} en haut signale une mise à jour.\n" +
                "• {H}\"Votre progression\"{/H} : parties, victoires, points et {H}\"Réinitialiser le profil\"{/H}.\n" +
                "• {H}\"Rouvrir le jeu\"{/H} : retour à votre partie si le jeu s'est fermé.",
            "{PAGE}Les boutons utilisables affichent leur icône à l'écran, sauf {B}, qui revient ou ferme toujours.\n" +
                "{GAP}• {H}Menus{/H} : {START} valide.\n" +
                "{GAP}• {H}Salon{/H} :\n" +
                "<indent=4.3em>{Y} choisit un joueur.\n" +
                "{GAP}{DLEFT} l'expulse (sur une IA, change sa difficulté).\n" +
                "{GAP}{DRIGHT} ajoute des joueurs.\n" +
                "{GAP}{DDOWN} retire les places vides.</indent>\n" +
                "{GAP}• {H}Paramètres et profil{/H} : {LB} et {RB} changent d'onglet ; {Y} change l'avatar.\n" +
                "{GAP}• {H}Partie{/H} : {B} passe les dialogues.\n" +
                "{GAP}• {H}Vitesse{/H} : appuyez sur {LS} pour la vitesse du curseur, ou sur {RS} pour celle de la caméra : lente, moyenne ou rapide (la manette vibre 1, 2 ou 3 fois).\n" +
                "{GAP}Compatible avec les manettes Xbox, PlayStation, Switch et Steam Deck via Steam Input.",
            "Dans le salon, cliquez sur {H}\"Expulser\"{/H} sur une IA pour choisir sa difficulté, l'appliquer à {H}toutes les IA{/H} ou {H}libérer la place{/H} pour un autre joueur.\n\n" +
                "• {H}Facile{/H} : fait des erreurs ; idéal pour apprendre.\n" +
                "• {H}Normal{/H} : joue avec bon sens, sans excès.\n" +
                "• {H}Difficile{/H} : côté Moriarty, n'attaque que sans risque ; côté Sherlock, ne laisse jamais un personnage seul.\n" +
                "• {H}Expert{/H} : réfléchit davantage, sans tricher ; anticipe vos ordres et utilise des leurres.\n" +
                "• {H}Cauchemar{/H} : comme Expert, mais apprend de vos parties précédentes sur ce serveur (il lui faut au moins 3 de vos parties dans ce rôle).\n\n" +
                "Plus l'IA est difficile, plus une victoire rapporte de points : de 200 (Facile) à 1200 (Cauchemar).",
            "Si vous jouez Irene et que Moriarty est contrôlé par l'IA, vous lui donnez des ordres avec vos stickers :\n\n" +
                "{ST_IRENE}  Placez le sticker {H}\"Je contrôle l'assassin !\"{/H} sur un personnage, puis le marquage {H}\"Déplacement\"{/H} au sol, là où il doit aller : Moriarty le déplace ce tour-ci et répond \"Compris\". {H}Deux personnages par tour au maximum{/H}.\n\n" +
                "• {H}Pour tuer{/H} : placez le sticker sur l'assassin et {H}\"Déplacement\"{/H} sur la case de la cible. S'il est armé et l'atteint ce tour-ci, il attaque.\n" +
                "• Placez {H}\"Je vais contrôler…\"{/H} sur un personnage : Moriarty n'y touche pas ce tour-ci.\n" +
                "• Sans ordres, Moriarty joue seul et attaque sans être vu.\n\n" +
                "Votre partenaire IA joue en Difficile (en Expert face à Expert ou Cauchemar).",
            "Si vous jouez Watson et que Sherlock est contrôlé par l'IA, vous le guidez avec vos stickers :\n\n" +
                "{ST_SUS}  Placez {H}\"Je pense que c'est l'assassin.\"{/H} sur un personnage (ou le marquage {H}\"Danger\"{/H}) : tour après tour, Sherlock éloigne de lui tous ceux de sa pièce, puis l'accuse à la fin. Il répond \"Compris\".\n\n" +
                "{ST_NOSUS}  Placez {H}\"Je ne pense pas que ce soit l'assassin.\"{/H} sur le même personnage : Sherlock cesse de le soupçonner.\n\n" +
                "Votre partenaire IA joue en Difficile (en Expert face à Expert ou Cauchemar).",
            "Pour abandonner pendant la phase d'ordre, ouvrez le menu {H}\"Configuration\"{/H} et choisissez {H}\"Abandonner\"{/H}. C'est possible dans tous les rôles dès le premier tour, et cela compte comme une défaite.\n\n" +
                "• {H}Avec une autre personne dans votre équipe{/H} : on lui demande d'abord, et elle a 20 secondes pour accepter ; sinon, la partie continue.\n" +
                "• {H}Si votre jeu se ferme ou si vous perdez la connexion{/H} : votre place est gardée 15 minutes et, s'il reste d'autres personnes, une IA tient votre rôle. Pour revenir, cliquez sur {H}\"Rouvrir le jeu\"{/H} dans le lanceur (hôte ou seul) ou rejoignez de nouveau l'hôte (invité), puis choisissez {H}\"Rejoindre\"{/H} : la partie se rattrape et vous reprenez votre rôle.\n" +
                "• {H}\"Abandonner\"{/H}, ou pas de retour à temps : cela compte comme une défaite.",
            "Dans une {H}partie asynchrone{/H}, chacun envoie ses ordres quand il a le temps, et la partie l'attend.\n\n" +
                "• {H}En créer une{/H} : cochez {H}\"Partie asynchrone\"{/H} en créant le salon, sur un serveur communautaire qui l'autorise.\n" +
                "• {H}Partir pour l'instant{/H} : dans {H}\"Configuration\"{/H}, à côté de \"Abandonner\". Ce n'est pas une défaite.\n" +
                "• {H}Revenir{/H} : depuis le {H}choix du salon{/H}, où vos parties affichent {H}\"À vous de jouer\"{/H}. La partie se rattrape et vous reprenez votre rôle.\n" +
                "• {H}3 jours par tour{/H}, sinon votre camp abandonne. {H}Jusqu'à 5{/H} parties à la fois.\n" +
                "• {H}Abandonner depuis la liste{/H} : clic droit sur la partie, ou {Y} (si vous êtes seul dans votre camp).\n" +
                "• {H}Discord{/H} : {H}\"Lier Discord\"{/H} dans le panneau Serveur privé du lanceur, si le serveur le propose. Il vous prévient quand c'est à vous et quand une partie se termine.",
            "Vos 10 dernières parties sont enregistrées sur votre PC. Ouvrez-les avec le bouton {H}\"Rediffusions\"{/H} de ce menu.\n\n" +
                "• Choisissez-en une pour la regarder, ou {H}\"Supprimer\"{/H} pour l'effacer.\n" +
                "• Pendant la rediffusion, les flèches changent de tour et {H}\"Quitter\"{/H} revient.\n\n" +
                "Les rediffusions montrent le jeu d'origine, sans mods.",
            "Dans le salon, {H}\"Modifier les paramètres de partie\"{/H} apporte trois changements par rapport à l'original :\n\n" +
                "• {H}Tours max{/H} : l'original le cachait ; il est maintenant affiché, de 1 à 99 (10 par défaut). Pratique pour les grandes cartes et les scénarios perso.\n" +
                "• {H}Limite de temps{/H} : de 60 à 999 secondes dans tous les salons (les salons publics s'arrêtaient à 180), pour jouer à votre rythme.\n" +
                "• {H}Révéler le partenaire (équipe des détectives){/H} : nouveau, désactivé par défaut comme dans l'original. Si l'hôte l'active, Sherlock et Watson voient l'icône l'un de l'autre dans la liste des joueurs.\n\n" +
                "L'hôte les choisit, et ils s'appliquent à tous.",
            "Dans le lanceur, ouvrez {H}Mods{/H} pour transformer n'importe quelle image en sticker, en avatar ou en curseur. Les stickers et les avatars sont dans l'onglet {H}\"Stickers et avatars\"{/H}, chacun avec son interrupteur ; le curseur, dans {H}\"Paramètres\"{/H}.\n\n" +
                "• {H}Stickers{/H} : une planche de plusieurs stickers est découpée en stickers séparés, sans fond. Vous pouvez ajouter à chacun un texte pour le journal de la partie.\n" +
                "• {H}Avatars{/H} : l'image remplit le cadre choisi, sans vide.\n" +
                "• {H}Curseur{/H} : choisissez s'il clique avec la pointe ou le centre. Vous seul le voyez.\n" +
                "• {H}Dans un salon{/H} : tout le monde reçoit les mods de l'hôte. Si un invité apporte les siens, l'hôte choisit {H}\"Télécharger\"{/H}, {H}\"Toujours accepter\"{/H} ou {H}\"Non merci\"{/H}.\n\n" +
                "Les mods ne modifient jamais les stickers ni les avatars d'origine du jeu, payants compris.",
            "Activez le {H}\"Rechargement à chaud\"{/H} dans {H}Mods → \"Paramètres\"{/H}, puis ouvrez l'onglet {H}\"Modèles\"{/H} :\n\n" +
                "• {H}Skins{/H} : donnez à un personnage un autre modèle 3D, du jeu ou le vôtre ({H}.fbx{/H} ou {H}.glb{/H}). Seule son apparence change.\n" +
                "• {H}\"Animations\"{/H} : remplacez l'attente, la marche ou la course d'un personnage par les vôtres (par exemple de Mixamo).\n" +
                "• {H}\"Nouveaux personnages\"{/H} : ajoutez un modèle comme nouveau personnage, avec son nom, son image et ses répliques, au lieu d'en remplacer un.\n" +
                "• {H}\"Sélection des personnages\"{/H} : un bouton dans le salon. L'hôte coche les personnages qui peuvent apparaître (au moins 6) ; chaque partie en tire 6.\n" +
                "• {H}Dans un salon{/H} : tout le monde voit les modèles et les personnages de l'hôte. Ceux des invités sont proposés à l'hôte, comme les stickers.",
            "Dans le lanceur, ouvrez {H}Mods → \"Créateur de scénarios\"{/H} pour réorganiser les pièces d'un scénario et l'enregistrer comme nouveau scénario.\n\n" +
                "• Déplacez, tournez, retirez ou dupliquez des pièces, et choisissez les portes, les fenêtres des chiens sauvages, le gaz et les cases de départ.\n" +
                "• Cliquez sur {H}\"Test rapide\"{/H} pour l'essayer dans le {H}\"Scénario de test (CSR)\"{/H} sans l'enregistrer.\n" +
                "• Les scénarios enregistrés apparaissent dans la liste des scénarios du salon, et tout le monde reçoit ceux de l'hôte avant le début.\n\n" +
                "Tous les joueurs du salon doivent activer le {H}\"Rechargement à chaud\"{/H} dans {H}Mods → \"Paramètres\"{/H} du lanceur.",
        };

        static readonly string[] PadFr =
        {
            "Zoom arrière", "Pivoter · Onglet", "Journal", "Paramètres",
            "Perso suivant", "Perso précédent", "Retirer places", "Curseur",
            "Zoom avant", "Pivoter · Onglet", "Fin du tour · Valider", "Suspects",
            "Stickers", "Annuler · Retour", "Clic", "Caméra",
        };

        static readonly string[] TitlesIt =
        {
            "Cos'è Revival?",
            "Launcher",
            "Controller",
            "Difficoltà dell'IA",
            "Irene: dare ordini a Moriarty",
            "Watson: guidare Sherlock",
            "Forfait e uscita da una partita",
            "Partite asincrone",
            "Replay",
            "Impostazioni della stanza",
            "Mod: sticker, avatar e cursore",
            "Modelli 3D e personaggi",
            "Scenari personalizzati",
        };

        static readonly string[] PagesIt =
        {
            "{H}CRIMESIGHT Revival{/H} riporta il gioco online con server della community e aggiunge nuove funzioni. Questa guida spiega come usarle.\n\n" +
                "• Si gioca dal {H}launcher{/H}: contro l'IA, con gli amici o sui server della community.\n" +
                "• Supporto per controller, cinque difficoltà dell'IA, sticker, avatar e scenari tuoi, e altro ancora.\n\n" +
                "Revival non include file di Konami: devi possedere CRIMESIGHT su Steam.",
            "Scegli una delle {H}quattro modalità{/H} e premi {H}\"Gioca\"{/H}: il gioco si apre già connesso.\n\n" +
                "• {H}\"Termina sessione\"{/H} o chiudere il gioco termina la sessione.\n" +
                "• Una {H}campanella{/H} in alto segnala un aggiornamento.\n" +
                "• {H}\"I tuoi progressi\"{/H}: partite, vittorie, punti e {H}\"Reimposta profilo\"{/H}.\n" +
                "• {H}\"Riapri il gioco\"{/H}: torni alla partita se il gioco si è chiuso.",
            "{PAGE}I tasti che puoi usare mostrano la loro icona sullo schermo, tranne {B}, che torna sempre indietro o chiude.\n" +
                "{GAP}• {H}Menu{/H}: {START} conferma.\n" +
                "{GAP}• {H}Stanza{/H}:\n" +
                "<indent=4.6em>{Y} sceglie un giocatore.\n" +
                "{GAP}{DLEFT} lo espelle (su un'IA, ne cambia la difficoltà).\n" +
                "{GAP}{DRIGHT} aggiunge giocatori.\n" +
                "{GAP}{DDOWN} toglie i posti vuoti.</indent>\n" +
                "{GAP}• {H}Impostazioni e profilo{/H}: {LB} e {RB} cambiano scheda; {Y} cambia l'avatar.\n" +
                "{GAP}• {H}Partita{/H}: {B} salta i dialoghi.\n" +
                "{GAP}• {H}Velocità{/H}: premi {LS} per la velocità del cursore, o {RS} per quella della telecamera: lenta, media o veloce (il controller vibra 1, 2 o 3 volte).\n" +
                "{GAP}Funziona con i controller Xbox, PlayStation, Switch e Steam Deck tramite Steam Input.",
            "Nella stanza, premi {H}\"Espelli\"{/H} su un'IA per sceglierne la difficoltà, applicarla a {H}tutte le IA{/H} o {H}liberare il posto{/H} per un altro giocatore.\n\n" +
                "• {H}Facile{/H}: commette errori; ideale per imparare.\n" +
                "• {H}Normale{/H}: gioca con criterio, senza esagerare.\n" +
                "• {H}Difficile{/H}: con Moriarty attacca solo se è sicuro; con Sherlock non lascia mai solo un personaggio.\n" +
                "• {H}Esperto{/H}: ragiona di più, senza barare; prevede i tuoi ordini e usa esche.\n" +
                "• {H}Incubo{/H}: come Esperto, ma impara dalle tue partite precedenti su quel server (servono almeno 3 tue partite in quel ruolo).\n\n" +
                "Più è difficile, più punti ottieni vincendo: da 200 (Facile) a 1200 (Incubo).",
            "Se giochi con Irene e Moriarty è controllato dall'IA, gli dai ordini con i tuoi sticker:\n\n" +
                "{ST_IRENE}  Metti lo sticker {H}\"Ecco l'aggressore!\"{/H} su un personaggio, poi il segnale {H}\"Sposta\"{/H} sul pavimento, dove vuoi che vada: Moriarty lo muove in questo turno e risponde \"Capito\". {H}Al massimo due personaggi per turno{/H}.\n\n" +
                "• {H}Per uccidere{/H}: metti lo sticker sull'aggressore e {H}\"Sposta\"{/H} sulla casella del bersaglio. Se è armato e ci arriva in questo turno, attacca.\n" +
                "• Metti {H}\"Io impartirò comandi a…\"{/H} su un personaggio: Moriarty non lo tocca in questo turno.\n" +
                "• Senza ordini, Moriarty gioca da solo e attacca senza farsi vedere.\n\n" +
                "Il tuo compagno IA gioca a Difficile (a Esperto contro Esperto o Incubo).",
            "Se giochi con Watson e Sherlock è controllato dall'IA, lo guidi con i tuoi sticker:\n\n" +
                "{ST_SUS}  Metti {H}\"Sospetto che sia l'aggressore.\"{/H} su un personaggio (o il segnale {H}\"Pericolo\"{/H}): turno dopo turno, Sherlock allontana da lui chi si trova nella sua stessa stanza e alla fine lo accusa. Risponde \"Capito\".\n\n" +
                "{ST_NOSUS}  Metti {H}\"Non penso che sia l'aggressore.\"{/H} sullo stesso personaggio: Sherlock smette di sospettare di lui.\n\n" +
                "Il tuo compagno IA gioca a Difficile (a Esperto contro Esperto o Incubo).",
            "Per dichiarare forfait durante la fase di comando, apri il menu {H}\"Impostazioni sistema\"{/H} e scegli {H}\"Forfait\"{/H}. Vale per qualsiasi ruolo, dal primo turno, e conta come sconfitta.\n\n" +
                "• {H}Con un'altra persona nella tua squadra{/H}: prima viene chiesto a lei, che ha 20 secondi per accettare; altrimenti la partita continua.\n" +
                "• {H}Se il gioco si chiude o perdi la connessione{/H}: il tuo posto viene tenuto per 15 minuti e, se restano altre persone, un'IA copre il tuo ruolo. Per tornare, premi {H}\"Riapri il gioco\"{/H} nel launcher (host o da solo) o unisciti di nuovo all'host (ospite), poi scegli {H}\"Rientra\"{/H}: la partita si mette in pari e riprendi il tuo ruolo.\n" +
                "• {H}\"Abbandona\"{/H}, o se non torni in tempo: conta come sconfitta.",
            "In una {H}partita asincrona{/H} ognuno invia i suoi comandi quando ha tempo, e la partita lo aspetta.\n\n" +
                "• {H}Crearne una{/H}: spunta {H}\"Partita asincrona\"{/H} quando crei la stanza, su un server della community che lo permette.\n" +
                "• {H}Esci per ora{/H}: in {H}\"Impostazioni sistema\"{/H}, accanto a \"Forfait\". Non è una sconfitta.\n" +
                "• {H}Tornare{/H}: da {H}Selezione stanza{/H}, dove le tue partite mostrano {H}\"Tocca a te\"{/H}. La partita si mette in pari e riprendi il tuo ruolo.\n" +
                "• {H}3 giorni per turno{/H}, altrimenti la tua squadra dichiara forfait. {H}Fino a 5{/H} partite alla volta.\n" +
                "• {H}Forfait dalla lista{/H}: clic destro sulla partita, o {Y} (se sei solo nella tua squadra).\n" +
                "• {H}Discord{/H}: {H}\"Collega Discord\"{/H} nel pannello Server privato del launcher, se il server lo offre. Ti avvisa quando tocca a te e quando una partita finisce.",
            "Le tue ultime 10 partite vengono salvate sul tuo PC. Aprile con il pulsante {H}\"Replay\"{/H} di questo menu.\n\n" +
                "• Scegline uno per guardarlo, oppure {H}\"Elimina\"{/H} per cancellarlo.\n" +
                "• Durante il replay, le frecce cambiano turno ed {H}\"Esci\"{/H} torna indietro.\n\n" +
                "I replay mostrano il gioco originale, senza mod.",
            "Nella stanza, {H}\"Modifica impostazioni gioco\"{/H} ha tre novità rispetto all'originale:\n\n" +
                "• {H}Numero max turni{/H}: l'originale lo nascondeva; ora è visibile, da 1 a 99 (10 di base). Utile per mappe grandi e scenari personalizzati.\n" +
                "• {H}Limite di tempo{/H}: da 60 a 999 secondi in qualsiasi stanza (nelle stanze pubbliche prima si arrivava solo a 180), per giocare con calma.\n" +
                "• {H}Mostra il partner (squadra dei detective){/H}: nuova, disattivata di base come nell'originale. Se l'host la attiva, Sherlock e Watson vedono l'icona l'uno dell'altro nell'elenco dei giocatori.\n\n" +
                "Le sceglie l'host e valgono per tutti.",
            "Nel launcher, apri {H}Mod{/H} per trasformare qualsiasi immagine in uno sticker, un avatar o un cursore. Sticker e avatar sono nella scheda {H}\"Sticker e avatar\"{/H}, ognuno con il suo interruttore; il cursore è in {H}\"Impostazioni\"{/H}.\n\n" +
                "• {H}Sticker{/H}: un foglio con più sticker viene diviso in sticker singoli, senza sfondo. A ognuno puoi aggiungere un testo per il registro della partita.\n" +
                "• {H}Avatar{/H}: l'immagine riempie la cornice che scegli, senza spazi vuoti.\n" +
                "• {H}Cursore{/H}: scegli se clicca con la punta o con il centro. Lo vedi solo tu.\n" +
                "• {H}In una stanza{/H}: tutti ricevono le mod dell'host. Se un ospite porta le sue, l'host sceglie {H}\"Scarica\"{/H}, {H}\"Accetta sempre\"{/H} o {H}\"No, grazie\"{/H}.\n\n" +
                "Le mod non cambiano mai gli sticker e gli avatar originali del gioco, nemmeno quelli a pagamento.",
            "Attiva la {H}\"Ricarica a caldo\"{/H} in {H}Mod → \"Impostazioni\"{/H}, poi apri la scheda {H}\"Modelli\"{/H}:\n\n" +
                "• {H}Skin{/H}: dai a un personaggio un altro modello 3D, del gioco o tuo ({H}.fbx{/H} o {H}.glb{/H}). Cambia solo l'aspetto.\n" +
                "• {H}\"Animazioni\"{/H}: sostituisci la posa da fermo, la camminata o la corsa di un personaggio con le tue (per esempio da Mixamo).\n" +
                "• {H}\"Nuovi personaggi\"{/H}: aggiungi un modello come nuovo personaggio, con nome, immagine e battute sue, invece di sostituirne uno.\n" +
                "• {H}\"Selezione dei personaggi\"{/H}: un pulsante nella stanza. L'host spunta i personaggi che possono comparire (almeno 6); ogni partita ne estrae 6.\n" +
                "• {H}In una stanza{/H}: tutti vedono i modelli e i personaggi dell'host. Quelli degli ospiti vengono proposti all'host, come gli sticker.",
            "Nel launcher, apri {H}Mod → \"Creatore di scenari\"{/H} per risistemare le stanze di uno scenario e salvarlo come nuovo.\n\n" +
                "• Sposta, ruota, togli o ripeti le stanze, e scegli porte, finestre dei cani selvatici, gas e caselle di partenza.\n" +
                "• Premi {H}\"Prova rapida\"{/H} per provarlo nello {H}\"Scenario di prova (CSR)\"{/H} senza salvarlo.\n" +
                "• Gli scenari salvati compaiono nell'elenco degli scenari della stanza, e tutti nella stanza ricevono quelli dell'host prima di iniziare.\n\n" +
                "Tutti i giocatori nella stanza devono attivare la {H}\"Ricarica a caldo\"{/H} in {H}Mod → \"Impostazioni\"{/H} nel launcher.",
        };

        static readonly string[] PadIt =
        {
            "Riduci zoom", "Ruota · Scheda", "Registro", "Impostazioni",
            "Personaggio succ.", "Personaggio prec.", "Togli posti", "Cursore",
            "Aumenta zoom", "Ruota · Scheda", "Fine turno · Conferma", "Sospettati",
            "Sticker", "Annulla · Indietro", "Clic", "Telecamera",
        };

        static readonly string[] TitlesDe =
        {
            "Was ist Revival?",
            "Launcher",
            "Controller",
            "KI-Schwierigkeit",
            "Irene: Moriarty Befehle geben",
            "Watson: Sherlock lenken",
            "Aufgeben und Spiel verlassen",
            "Asynchrone Spiele",
            "Wiederholungen",
            "Raumeinstellungen",
            "Mods: Sticker, Avatare und Cursor",
            "3D-Modelle und Figuren",
            "Eigene Szenarien",
        };

        static readonly string[] PagesDe =
        {
            "{H}CRIMESIGHT Revival{/H} bringt das Online-Spiel mit Community-Servern zurück und fügt neue Funktionen hinzu. Diese Anleitung erklärt, wie sie funktionieren.\n\n" +
                "• Gespielt wird über den {H}Launcher{/H}: gegen die KI, mit Freunden oder auf Community-Servern.\n" +
                "• Controller-Unterstützung, fünf KI-Schwierigkeitsgrade, eigene Sticker, Avatare und Szenarien und mehr.\n\n" +
                "Revival enthält keine Dateien von Konami: Du brauchst CRIMESIGHT auf Steam.",
            "Wähle einen der {H}vier Modi{/H} und klicke auf {H}„Spielen“{/H}: Das Spiel öffnet sich bereits verbunden.\n\n" +
                "• {H}„Sitzung beenden“{/H} oder das Schließen des Spiels beendet die Sitzung.\n" +
                "• Eine {H}Glocke{/H} oben zeigt ein Update an.\n" +
                "• {H}„Dein Fortschritt“{/H}: Spiele, Siege, Punkte und {H}„Profil zurücksetzen“{/H}.\n" +
                "• {H}„Spiel erneut öffnen“{/H}: zurück in dein Spiel, wenn es sich geschlossen hat.",
            "{PAGE}Tasten, die du benutzen kannst, zeigen ihr Symbol auf dem Bildschirm, außer {B}: Sie geht immer zurück oder schließt.\n" +
                "{GAP}• {H}Menüs{/H}: {START} bestätigt.\n" +
                "{GAP}• {H}Raum{/H}:\n" +
                "<indent=4.0em>{Y} wählt einen Spieler.\n" +
                "{GAP}{DLEFT} wirft ihn raus (bei einer KI: ändert die Schwierigkeit).\n" +
                "{GAP}{DRIGHT} fügt Spieler hinzu.\n" +
                "{GAP}{DDOWN} entfernt leere Plätze.</indent>\n" +
                "{GAP}• {H}Einstellungen und Profil{/H}: {LB} und {RB} wechseln den Reiter; {Y} ändert den Avatar.\n" +
                "{GAP}• {H}Spiel{/H}: {B} überspringt Dialoge.\n" +
                "{GAP}• {H}Tempo{/H}: Drücke {LS} für das Cursortempo oder {RS} für das Kameratempo: langsam, mittel oder schnell (der Controller vibriert 1-, 2- oder 3-mal).\n" +
                "{GAP}Funktioniert mit Xbox-, PlayStation-, Switch- und Steam-Deck-Controllern über Steam Input.",
            "Klicke im Raum bei einer KI auf {H}„Rauswerfen“{/H}, um ihre Schwierigkeit zu wählen, sie auf {H}alle KIs{/H} anzuwenden oder {H}den Platz freizugeben{/H}.\n\n" +
                "• {H}Leicht{/H}: macht Fehler; ideal zum Lernen.\n" +
                "• {H}Normal{/H}: spielt mit Verstand, ohne zu übertreiben.\n" +
                "• {H}Schwer{/H}: auf Moriartys Seite greift sie nur an, wenn es sicher ist; auf Sherlocks Seite lässt sie nie eine Figur allein.\n" +
                "• {H}Experte{/H}: denkt mehr nach, ohne zu schummeln; sieht deine Befehle voraus und nutzt Köder.\n" +
                "• {H}Albtraum{/H}: wie Experte, lernt aber aus deinen bisherigen Spielen auf diesem Server (braucht mindestens 3 deiner Spiele in dieser Rolle).\n\n" +
                "Je schwerer die KI, desto mehr Punkte gibt ein Sieg: von 200 (Leicht) bis 1200 (Albtraum).",
            "Wenn du Irene spielst und Moriarty von der KI gesteuert wird, gibst du ihm mit deinen Stickern Befehle:\n\n" +
                "{ST_IRENE}  Setze den Sticker {H}„Das ist der Schurke!“{/H} auf eine Figur und dann den Ping {H}„Bewegen“{/H} auf den Boden, wohin sie gehen soll: Moriarty bewegt sie in dieser Runde und antwortet „Verstanden“. {H}Bis zu zwei Figuren pro Runde{/H}.\n\n" +
                "• {H}Zum Töten{/H}: Setze den Sticker auf den Schurken und {H}„Bewegen“{/H} auf das Feld des Ziels. Ist er bewaffnet und kommt in dieser Runde hin, greift er an.\n" +
                "• Setze {H}„Ich kontrolliere …“{/H} auf eine Figur: Moriarty rührt sie in dieser Runde nicht an.\n" +
                "• Ohne Befehle spielt Moriarty allein und greift unbemerkt an.\n\n" +
                "Dein KI-Partner spielt auf Schwer (gegen Experte oder Albtraum auf Experte).",
            "Wenn du Watson spielst und Sherlock von der KI gesteuert wird, lenkst du ihn mit deinen Stickern:\n\n" +
                "{ST_SUS}  Setze {H}„Ich glaube, dass diese Figur der Schurke ist.“{/H} auf eine Figur (oder den Ping {H}„Gefahr“{/H}): Sherlock bringt Runde für Runde alle in ihrem Zimmer von ihr weg und beschuldigt sie am Ende. Er antwortet „Verstanden“.\n\n" +
                "{ST_NOSUS}  Setze {H}„Ich glaube nicht, dass diese Figur der Schurke ist.“{/H} auf dieselbe Figur: Sherlock verdächtigt sie nicht mehr.\n\n" +
                "Dein KI-Partner spielt auf Schwer (gegen Experte oder Albtraum auf Experte).",
            "Um in der Befehlsphase aufzugeben, öffne das Menü {H}„Systemeinstellungen“{/H} und wähle {H}„Aufgeben“{/H}. Das geht mit jeder Rolle ab der ersten Runde und zählt als Niederlage.\n\n" +
                "• {H}Mit einer anderen Person im Team{/H}: Sie wird zuerst gefragt und hat 20 Sekunden zum Zustimmen; sonst geht das Spiel weiter.\n" +
                "• {H}Wenn sich dein Spiel schließt oder die Verbindung abbricht{/H}: Dein Platz wird 15 Minuten freigehalten, und wenn noch andere spielen, übernimmt eine KI deine Rolle. Zum Zurückkehren klickst du im Launcher auf {H}„Spiel erneut öffnen“{/H} (Host oder allein) oder trittst dem Host wieder bei (Gast) und wählst {H}„Wieder beitreten“{/H}: Das Spiel holt auf, und du übernimmst wieder deine Rolle.\n" +
                "• {H}„Aufgeben“{/H} oder nicht rechtzeitig zurück: Es zählt als Niederlage.",
            "In einem {H}asynchronen Spiel{/H} schickt jeder seine Befehle, wenn er Zeit hat, und das Spiel wartet auf ihn.\n\n" +
                "• {H}Erstellen{/H}: Hake beim Erstellen des Raums {H}„Asynchrones Spiel“{/H} an, auf einem Community-Server, der es erlaubt.\n" +
                "• {H}Vorerst verlassen{/H}: in den {H}„Systemeinstellungen“{/H}, neben „Aufgeben“. Das ist keine Niederlage.\n" +
                "• {H}Zurückkehren{/H}: über {H}„Raum wählen“{/H}, wo deine Spiele {H}„Du bist dran“{/H} zeigen. Das Spiel holt auf, und du übernimmst wieder deine Rolle.\n" +
                "• {H}3 Tage pro Runde{/H}, sonst gibt deine Seite auf. {H}Bis zu 5{/H} Spiele gleichzeitig.\n" +
                "• {H}Aus der Liste aufgeben{/H}: Rechtsklick auf das Spiel oder {Y} (wenn du allein auf deiner Seite bist).\n" +
                "• {H}Discord{/H}: {H}„Discord verknüpfen“{/H} im Bereich Eigener Server des Launchers, falls der Server es anbietet. Er meldet sich, wenn du dran bist und wenn ein Spiel endet.",
            "Deine letzten 10 Spiele werden auf deinem PC gespeichert. Öffne sie mit der Schaltfläche {H}„Wiederholungen“{/H} in diesem Menü.\n\n" +
                "• Wähle eine aus, um sie anzusehen, oder {H}„Löschen“{/H}, um sie zu entfernen.\n" +
                "• Beim Ansehen wechseln die Pfeile die Runde, und {H}„Beenden“{/H} geht zurück.\n\n" +
                "Wiederholungen zeigen das Originalspiel, ohne Mods.",
            "Im Raum hat {H}„Spieleinstellungen bearbeiten“{/H} drei Änderungen gegenüber dem Original:\n\n" +
                "• {H}Max. Runden{/H}: Das Original hat sie versteckt; jetzt wird sie angezeigt, 1 bis 99 (Standard: 10). Praktisch für große Karten und eigene Szenarien.\n" +
                "• {H}Zeitlimit{/H}: 60 bis 999 Sekunden in jedem Raum (öffentliche Räume gingen früher nur bis 180), um in Ruhe zu spielen.\n" +
                "• {H}Partner anzeigen (Detektiv-Team){/H}: neu, standardmäßig aus wie im Original. Schaltet der Host es ein, sehen Sherlock und Watson in der Spielerliste das Symbol des anderen.\n\n" +
                "Der Host legt sie fest, und sie gelten für alle.",
            "Öffne im Launcher {H}Mods{/H}, um jedes Bild in einen Sticker, einen Avatar oder einen Cursor zu verwandeln. Sticker und Avatare sind im Tab {H}„Sticker & Avatare“{/H}, jeweils mit eigenem Schalter; der Cursor ist in {H}„Einstellungen“{/H}.\n\n" +
                "• {H}Sticker{/H}: Ein Bogen mit mehreren Stickern wird in einzelne Sticker ohne Hintergrund zerlegt. Zu jedem kannst du einen Text für das Spielprotokoll hinzufügen.\n" +
                "• {H}Avatare{/H}: Das Bild füllt den gewählten Rahmen ohne Lücken.\n" +
                "• {H}Cursor{/H}: Wähle, ob er mit der Spitze oder der Mitte klickt. Nur du siehst ihn.\n" +
                "• {H}In einem Raum{/H}: Alle bekommen die Mods des Hosts. Bringt ein Gast eigene mit, wählt der Host {H}„Herunterladen“{/H}, {H}„Immer annehmen“{/H} oder {H}„Nein, danke“{/H}.\n\n" +
                "Mods ändern nie die Original-Sticker oder -Avatare des Spiels, auch nicht die kostenpflichtigen.",
            "Schalte unter {H}Mods → „Einstellungen“{/H} den {H}„Hot Reload“{/H} ein und öffne den Tab {H}„Modelle“{/H}:\n\n" +
                "• {H}Skins{/H}: Gib einer Figur ein anderes 3D-Modell, aus dem Spiel oder dein eigenes ({H}.fbx{/H} oder {H}.glb{/H}). Nur das Aussehen ändert sich.\n" +
                "• {H}„Animationen“{/H}: Ersetze Stehen, Gehen oder Laufen einer Figur durch deine eigenen (zum Beispiel von Mixamo).\n" +
                "• {H}„Neue Figuren“{/H}: Füge ein Modell als neue Figur mit eigenem Namen, Bild und Sätzen hinzu, statt eine zu ersetzen.\n" +
                "• {H}„Figurenauswahl“{/H}: ein Knopf im Raum. Der Host hakt an, welche Figuren vorkommen dürfen (mindestens 6); jedes Spiel lost 6 davon aus.\n" +
                "• {H}In einem Raum{/H}: Alle sehen die Modelle und Figuren des Hosts. Die der Gäste werden dem Host angeboten, wie Sticker.",
            "Öffne im Launcher {H}Mods → „Szenario-Editor“{/H}, um die Zimmer eines Szenarios neu anzuordnen und es als neues zu speichern.\n\n" +
                "• Verschiebe, drehe, entferne oder wiederhole Zimmer und wähle Türen, Fenster für wilde Hunde, Gas und Startfelder.\n" +
                "• Klicke auf {H}„Schnelltest“{/H}, um es ohne Speichern im {H}„Testszenario (CSR)“{/H} auszuprobieren.\n" +
                "• Gespeicherte Szenarien erscheinen in der Szenarioliste des Raums, und alle im Raum bekommen vor dem Start die Szenarien des Hosts.\n\n" +
                "Alle Spieler im Raum müssen im Launcher unter {H}Mods → „Einstellungen“{/H} den {H}„Hot Reload“{/H} einschalten.",
        };

        static readonly string[] PadDe =
        {
            "Rauszoomen", "Drehen · Reiter", "Protokoll", "Einstellungen",
            "Nächste Figur", "Vorherige Figur", "Plätze entfernen", "Cursor",
            "Reinzoomen", "Drehen · Reiter", "Rundenende · OK", "Verdächtige",
            "Sticker", "Abbrechen · Zurück", "Klick", "Kamera",
        };

        static readonly string[] TitlesPt =
        {
            "O que é o Revival?",
            "Launcher",
            "Controle",
            "Dificuldade da IA",
            "Irene: dar ordens a Moriarty",
            "Watson: guiar Sherlock",
            "Desistir e sair de uma partida",
            "Partidas assíncronas",
            "Replays",
            "Configurações da sala",
            "Mods: emojis, avatares e cursor",
            "Modelos 3D e personagens",
            "Cenários próprios",
        };

        static readonly string[] PagesPt =
        {
            "O {H}CRIMESIGHT Revival{/H} traz de volta o jogo on-line com servidores da comunidade e adiciona novos recursos. Este guia explica como usá-los.\n\n" +
                "• Você joga pelo {H}launcher{/H}: contra a IA, com amigos ou em servidores da comunidade.\n" +
                "• Há suporte a controle, cinco dificuldades de IA, seus próprios emojis, avatares e cenários, e mais.\n\n" +
                "O Revival não inclui arquivos da Konami: você precisa ter CRIMESIGHT na Steam.",
            "Escolha um dos {H}quatro modos{/H} e clique em {H}\"Jogar\"{/H}: o jogo abre já conectado.\n\n" +
                "• {H}\"Encerrar sessão\"{/H} ou fechar o jogo encerra a sessão.\n" +
                "• Um {H}sino{/H} no topo avisa de uma atualização.\n" +
                "• {H}\"Seu progresso\"{/H}: partidas, vitórias, pontos e {H}\"Redefinir perfil\"{/H}.\n" +
                "• {H}\"Reabrir o jogo\"{/H}: volta à sua partida se o jogo fechou.",
            "{PAGE}Os botões que você pode usar mostram seu ícone na tela, exceto {B}, que sempre volta ou fecha.\n" +
                "{GAP}• {H}Menus{/H}: {START} confirma.\n" +
                "{GAP}• {H}Sala{/H}:\n" +
                "<indent=3.3em>{Y} escolhe um jogador.\n" +
                "{GAP}{DLEFT} o expulsa (em uma IA, muda a dificuldade).\n" +
                "{GAP}{DRIGHT} adiciona jogadores.\n" +
                "{GAP}{DDOWN} remove as vagas vazias.</indent>\n" +
                "{GAP}• {H}Configurações e perfil{/H}: {LB} e {RB} trocam de aba; {Y} muda o avatar.\n" +
                "{GAP}• {H}Partida{/H}: {B} pula os diálogos.\n" +
                "{GAP}• {H}Velocidade{/H}: aperte {LS} para mudar a velocidade do cursor, ou {RS} para a da câmera: lenta, média ou rápida (o controle vibra 1, 2 ou 3 vezes).\n" +
                "{GAP}Funciona com controles de Xbox, PlayStation, Switch e Steam Deck pelo Steam Input.",
            "Na sala, clique em {H}\"Expulsar\"{/H} em uma IA para escolher a dificuldade, aplicá-la a {H}todas as IAs{/H} ou {H}liberar a vaga{/H} para outro jogador.\n\n" +
                "• {H}Fácil{/H}: comete erros; ideal para aprender.\n" +
                "• {H}Normal{/H}: joga com bom senso, sem exageros.\n" +
                "• {H}Difícil{/H}: do lado de Moriarty, só ataca quando é seguro; do lado de Sherlock, nunca deixa um personagem sozinho.\n" +
                "• {H}Especialista{/H}: pensa mais, sem trapacear; prevê suas ordens e usa iscas.\n" +
                "• {H}Pesadelo{/H}: como Especialista, mas aprende com suas partidas anteriores naquele servidor (precisa de pelo menos 3 partidas suas naquele papel).\n\n" +
                "Quanto mais difícil, mais pontos por vitória: de 200 (Fácil) a 1200 (Pesadelo).",
            "Se você joga com Irene e Moriarty é controlado pela IA, você dá ordens a ele com seus emojis:\n\n" +
                "{ST_IRENE}  Coloque o emoji {H}\"Aqui está o assassino!\"{/H} em um personagem e depois a marca {H}\"Mover\"{/H} no chão, onde quer que ele vá: Moriarty o move nesta rodada e responde \"Entendido\". {H}Até dois personagens por rodada{/H}.\n\n" +
                "• {H}Para matar{/H}: coloque o emoji no assassino e {H}\"Mover\"{/H} no espaço do alvo. Se ele estiver armado e chegar lá nesta rodada, ataca.\n" +
                "• Coloque {H}\"Vou controlar…\"{/H} em um personagem: Moriarty não mexe nele nesta rodada.\n" +
                "• Sem ordens, Moriarty joga sozinho e ataca sem ser visto.\n\n" +
                "Seu parceiro IA joga no Difícil (no Especialista contra Especialista ou Pesadelo).",
            "Se você joga com Watson e Sherlock é controlado pela IA, você o guia com seus emojis:\n\n" +
                "{ST_SUS}  Coloque {H}\"Suspeito que seja o assassino.\"{/H} em um personagem (ou a marca {H}\"Perigo\"{/H}): rodada após rodada, Sherlock afasta dele quem estiver no mesmo cômodo e, no final, o acusa. Ele responde \"Entendido\".\n\n" +
                "{ST_NOSUS}  Coloque {H}\"Não acho que seja o assassino.\"{/H} no mesmo personagem: Sherlock deixa de suspeitar dele.\n\n" +
                "Seu parceiro IA joga no Difícil (no Especialista contra Especialista ou Pesadelo).",
            "Para desistir durante a fase de comando, abra o menu {H}\"Configurações do sistema\"{/H} e escolha {H}\"Desistir\"{/H}. Vale para qualquer papel, desde a primeira rodada, e conta como derrota.\n\n" +
                "• {H}Com outra pessoa na sua equipe{/H}: ela é consultada primeiro e tem 20 segundos para aceitar; se não, a partida continua.\n" +
                "• {H}Se o jogo fechar ou você perder a conexão{/H}: seu lugar fica guardado por 15 minutos e, se ainda houver outras pessoas, uma IA cobre o seu papel. Para voltar, clique em {H}\"Reabrir o jogo\"{/H} no launcher (host ou sozinho) ou entre de novo na sala do host (convidado) e escolha {H}\"Voltar\"{/H}: a partida se atualiza e você retoma o seu papel.\n" +
                "• {H}\"Abandonar\"{/H}, ou não voltar a tempo: conta como derrota.",
            "Em uma {H}partida assíncrona{/H} cada um envia seus comandos quando tem tempo, e a partida espera.\n\n" +
                "• {H}Criar uma{/H}: marque {H}\"Partida assíncrona\"{/H} ao criar a sala, em um servidor da comunidade que permita.\n" +
                "• {H}Sair por enquanto{/H}: em {H}\"Configurações do sistema\"{/H}, ao lado de \"Desistir\". Não conta como derrota.\n" +
                "• {H}Voltar{/H}: pela {H}Seleção de sala{/H}, onde suas partidas mostram {H}\"Sua vez\"{/H}. A partida se atualiza e você retoma o seu papel.\n" +
                "• {H}3 dias por rodada{/H}, ou o seu lado desiste. {H}Até 5{/H} partidas ao mesmo tempo.\n" +
                "• {H}Desistir pela lista{/H}: clique direito na partida, ou {Y} (se você estiver sozinho no seu lado).\n" +
                "• {H}Discord{/H}: {H}\"Vincular Discord\"{/H} no painel Servidor próprio do launcher, se o servidor tiver. Ele avisa quando é sua vez e quando uma partida termina.",
            "Suas 10 últimas partidas ficam salvas no seu PC. Abra-as pelo botão {H}\"Replays\"{/H} deste menu.\n\n" +
                "• Escolha um para assistir, ou {H}\"Excluir\"{/H} para apagá-lo.\n" +
                "• Durante o replay, as setas mudam a rodada e {H}\"Sair\"{/H} volta.\n\n" +
                "Os replays mostram o jogo original, sem mods.",
            "Na sala, {H}\"Editar configurações do jogo\"{/H} tem três mudanças em relação ao original:\n\n" +
                "• {H}Máximo de rodadas{/H}: o original a escondia; agora ela aparece, de 1 a 99 (10 por padrão). Útil em mapas grandes e cenários próprios.\n" +
                "• {H}Limite de tempo{/H}: de 60 a 999 segundos em qualquer sala (nas salas públicas ia só até 180), para jogar com calma.\n" +
                "• {H}Revelar parceiro (equipe de detetives){/H}: nova, desligada por padrão como no original. Se o host a ligar, Sherlock e Watson veem o ícone um do outro na lista de jogadores.\n\n" +
                "O host define essas opções, e elas valem para todos.",
            "No launcher, abra {H}Mods{/H} para transformar qualquer imagem em emoji, avatar ou cursor. Emojis e avatares ficam na aba {H}\"Emojis e avatares\"{/H}, cada um com seu interruptor; o cursor fica em {H}\"Configurações\"{/H}.\n\n" +
                "• {H}Emojis{/H}: uma folha com vários emojis é separada em emojis avulsos, sem fundo. Você pode adicionar a cada um deles um texto para o registro da partida.\n" +
                "• {H}Avatares{/H}: a imagem preenche a moldura escolhida, sem espaços vazios.\n" +
                "• {H}Cursor{/H}: escolha se ele clica com a ponta ou com o centro. Só você o vê.\n" +
                "• {H}Em uma sala{/H}: todos recebem os mods do host. Se um convidado trouxer os seus, o host escolhe {H}\"Baixar\"{/H}, {H}\"Aceitar sempre\"{/H} ou {H}\"Não, obrigado\"{/H}.\n\n" +
                "Os mods nunca alteram os emojis nem os avatares originais do jogo, nem mesmo os pagos.",
            "Ative a {H}\"Recarga instantânea\"{/H} em {H}Mods → \"Configurações\"{/H} e abra a aba {H}\"Modelos\"{/H}:\n\n" +
                "• {H}Skins{/H}: dê a um personagem outro modelo 3D, do jogo ou seu ({H}.fbx{/H} ou {H}.glb{/H}). Só a aparência muda.\n" +
                "• {H}\"Animações\"{/H}: troque a pose parada, o andar ou a corrida de um personagem pelos seus (por exemplo, do Mixamo).\n" +
                "• {H}\"Novos personagens\"{/H}: adicione um modelo como personagem novo, com nome, imagem e falas próprios, em vez de substituir um.\n" +
                "• {H}\"Seleção de personagens\"{/H}: um botão na sala. O host marca quais personagens podem aparecer (pelo menos 6); cada partida sorteia 6.\n" +
                "• {H}Em uma sala{/H}: todos veem os modelos e personagens do host. Os dos convidados são oferecidos ao host, como os emojis.",
            "No launcher, abra {H}Mods → \"Criador de cenários\"{/H} para reorganizar os cômodos de um cenário e salvá-lo como um novo.\n\n" +
                "• Mova, gire, remova ou repita cômodos, e escolha portas, janelas dos cães selvagens, gás e casas de partida.\n" +
                "• Clique em {H}\"Teste rápido\"{/H} para testá-lo no {H}\"Cenário de testes (CSR)\"{/H} sem salvar.\n" +
                "• Os cenários salvos aparecem na lista de cenários da sala, e todos na sala recebem os do host antes de começar.\n\n" +
                "Todos os jogadores da sala devem ativar a {H}\"Recarga instantânea\"{/H} em {H}Mods → \"Configurações\"{/H} no launcher.",
        };

        static readonly string[] PadPt =
        {
            "Afastar", "Girar · Aba", "Registro", "Configurações",
            "Próximo personagem", "Personagem anterior", "Remover vagas", "Cursor",
            "Aproximar", "Girar · Aba", "Fim da rodada · OK", "Suspeitos",
            "Emojis", "Cancelar · Voltar", "Clique", "Câmera",
        };

        static readonly string[] TitlesRu =
        {
            "Что такое Revival?",
            "Лаунчер",
            "Геймпад",
            "Сложность ИИ",
            "Irene: приказы для Moriarty",
            "Watson: подсказки для Sherlock",
            "Сдаться и выйти из партии",
            "Асинхронные партии",
            "Повторы",
            "Настройки комнаты",
            "Моды: шаблоны, аватары, курсор",
            "3D-модели и персонажи",
            "Свои сценарии",
        };

        static readonly string[] PagesRu =
        {
            "{H}CRIMESIGHT Revival{/H} возвращает онлайн-игру на серверах сообщества и добавляет новые функции. Это руководство объясняет, как ими пользоваться.\n\n" +
                "• Играют через {H}лаунчер{/H}: против ИИ, с друзьями или на серверах сообщества.\n" +
                "• Поддержка геймпада, пять уровней сложности ИИ, свои шаблоны, аватары и сценарии и многое другое.\n\n" +
                "Revival не содержит файлов Konami: вам нужна своя копия CRIMESIGHT в Steam.",
            "Выберите один из {H}четырех режимов{/H} и нажмите {H}«Играть»{/H}: игра откроется уже подключенной.\n\n" +
                "• {H}«Завершить сеанс»{/H} или закрытие игры завершает сеанс.\n" +
                "• {H}Колокольчик{/H} вверху сообщает об обновлении.\n" +
                "• {H}«Ваш прогресс»{/H}: партии, победы, очки и {H}«Сбросить профиль»{/H}.\n" +
                "• {H}«Открыть игру снова»{/H}: возврат в партию, если игра закрылась.",
            "{PAGE}У кнопок, которые можно нажать, на экране видна иконка, кроме {B}: она всегда возвращает назад или закрывает.\n" +
                "{GAP}• {H}Меню{/H}: {START} подтверждает.\n" +
                "{GAP}• {H}Комната{/H}:\n" +
                "<indent=5.6em>{Y} выбирает игрока.\n" +
                "{GAP}{DLEFT} выгоняет его (у ИИ — меняет сложность).\n" +
                "{GAP}{DRIGHT} добавляет игроков.\n" +
                "{GAP}{DDOWN} убирает пустые места.</indent>\n" +
                "{GAP}• {H}Настройки и профиль{/H}: {LB} и {RB} переключают вкладки; {Y} меняет аватар.\n" +
                "{GAP}• {H}Партия{/H}: {B} пропускает диалоги.\n" +
                "{GAP}• {H}Скорость{/H}: нажмите {LS}, чтобы сменить скорость курсора, или {RS} — скорость камеры: медленно, средне или быстро (геймпад вибрирует 1, 2 или 3 раза).\n" +
                "{GAP}Работает с геймпадами Xbox, PlayStation, Switch и Steam Deck через Steam Input.",
            "В комнате нажмите {H}«Выгнать»{/H} у ИИ, чтобы выбрать его сложность, применить ее ко {H}всем ИИ{/H} или {H}освободить место{/H} для другого игрока.\n\n" +
                "• {H}Легко{/H}: ошибается; подходит для обучения.\n" +
                "• {H}Нормально{/H}: играет разумно, без крайностей.\n" +
                "• {H}Сложно{/H}: за Moriarty нападает, только когда это безопасно; за Sherlock никогда не оставляет персонажа одного.\n" +
                "• {H}Эксперт{/H}: думает дольше, без жульничества; предугадывает ваши приказы и использует приманки.\n" +
                "• {H}Кошмар{/H}: как Эксперт, но учится на ваших прошлых партиях на этом сервере (нужно минимум 3 ваши партии в этой роли).\n\n" +
                "Чем сложнее ИИ, тем больше очков за победу: от 200 (Легко) до 1200 (Кошмар).",
            "Если вы играете за Irene, а Moriarty управляет ИИ, вы отдаете ему приказы шаблонами:\n\n" +
                "{ST_IRENE}  Поставьте шаблон {H}«вот он, злодей!»{/H} на персонажа, а затем сигнал {H}«Перемещение»{/H} на пол, куда он должен пойти: Moriarty передвинет его в этот ход и ответит «Ясно». Так можно сделать {H}не более чем с двумя персонажами за ход{/H}.\n\n" +
                "• {H}Чтобы убить{/H}: поставьте шаблон на убийцу и {H}«Перемещение»{/H} на клетку жертвы. Если он вооружен и дойдет туда в этот ход, он нападет.\n" +
                "• Поставьте {H}«Я отдам приказ…»{/H} на персонажа: Moriarty не тронет его в этот ход.\n" +
                "• Без приказов Moriarty играет сам и нападает, когда его никто не видит.\n\n" +
                "Ваш напарник-ИИ играет на уровне Сложно (против Эксперта или Кошмара — на уровне Эксперт).",
            "Если вы играете за Watson, а Sherlock управляет ИИ, вы направляете его шаблонами:\n\n" +
                "{ST_SUS}  Поставьте {H}«Я подозреваю, что этот фигурант — убийца.»{/H} на персонажа (или сигнал {H}«Опасность»{/H}): ход за ходом Sherlock уводит от него всех, кто с ним в одной комнате, а в конце обвиняет его. Он отвечает «Ясно».\n\n" +
                "{ST_NOSUS}  Поставьте {H}«Я не думаю, что этот фигурант — убийца.»{/H} на того же персонажа: Sherlock перестанет его подозревать.\n\n" +
                "Ваш напарник-ИИ играет на уровне Сложно (против Эксперта или Кошмара — на уровне Эксперт).",
            "Чтобы сдаться в фазе команд, откройте меню {H}«Системные настройки»{/H} и выберите {H}«Сдаться»{/H}. Это можно сделать в любой роли с первого хода, и это считается поражением.\n\n" +
                "• {H}Если в вашей команде есть другой человек{/H}: сначала спрашивают его, и у него 20 секунд, чтобы согласиться; иначе партия продолжится.\n" +
                "• {H}Если игра закрылась или пропала связь{/H}: ваше место сохраняется 15 минут, и если остались другие люди, вашу роль ведет ИИ. Чтобы вернуться, нажмите {H}«Открыть игру снова»{/H} в лаунчере (организатор или один) или снова присоединитесь к организатору (гость) и выберите {H}«Вернуться»{/H}: партия догонится, и вы снова получите свою роль.\n" +
                "• {H}«Покинуть»{/H} или не успели вернуться: это поражение.",
            "В {H}асинхронной партии{/H} каждый отправляет команды, когда есть время, и партия его ждет.\n\n" +
                "• {H}Как создать{/H}: при создании комнаты отметьте {H}«Асинхронная партия»{/H} — на сервере сообщества, где это разрешено.\n" +
                "• {H}Выйти пока{/H}: в {H}«Системных настройках»{/H}, рядом со «Сдаться». Это не поражение.\n" +
                "• {H}Вернуться{/H}: через {H}«Выберите комнату»{/H}, где у ваших партий стоит {H}«Ваш ход»{/H}. Партия догонится, и вы снова получите свою роль.\n" +
                "• {H}3 дня на ход{/H}, иначе ваша сторона сдается. {H}До 5{/H} партий одновременно.\n" +
                "• {H}Сдаться из списка{/H}: правый клик по партии или {Y} (если вы один на своей стороне).\n" +
                "• {H}Discord{/H}: {H}«Привязать Discord»{/H} в панели «Свой сервер» лаунчера, если сервер это поддерживает. Он сообщит, когда ваш ход и когда партия закончится.",
            "Ваши последние 10 партий сохраняются на ПК. Откройте их кнопкой {H}«Повторы»{/H} в этом меню.\n\n" +
                "• Выберите повтор, чтобы посмотреть его, или {H}«Удалить»{/H}, чтобы стереть.\n" +
                "• Во время просмотра стрелки меняют ход, а {H}«Выйти»{/H} возвращает назад.\n\n" +
                "Повторы показывают оригинальную игру, без модов.",
            "В комнате в окне {H}«Изменить настройки игры»{/H} три отличия от оригинала:\n\n" +
                "• {H}Макс. ходов{/H}: в оригинале эта настройка была скрыта; теперь она видна, от 1 до 99 (по умолчанию 10). Удобно для больших карт и своих сценариев.\n" +
                "• {H}Лимит времени{/H}: от 60 до 999 секунд в любой комнате (в публичных раньше было максимум 180), чтобы играть без спешки.\n" +
                "• {H}Показать напарника (команда детективов){/H}: новая настройка, по умолчанию выключена, как в оригинале. Если организатор ее включит, Sherlock и Watson видят значок друг друга в списке игроков.\n\n" +
                "Их выбирает организатор, и они действуют для всех.",
            "В лаунчере откройте {H}Моды{/H}, чтобы превратить любое изображение в шаблон, аватар или курсор. Шаблоны и аватары — на вкладке {H}«Шаблоны и аватары»{/H}, у каждого свой переключатель; курсор — в {H}«Настройках»{/H}.\n\n" +
                "• {H}Шаблоны{/H}: лист с несколькими шаблонами делится на отдельные шаблоны без фона. К каждому можно добавить текст для журнала партии.\n" +
                "• {H}Аватары{/H}: изображение заполняет выбранную рамку без пустых мест.\n" +
                "• {H}Курсор{/H}: выберите, чем он нажимает — кончиком или центром. Его видите только вы.\n" +
                "• {H}В комнате{/H}: все получают моды организатора. Если гость приносит свои, организатор выбирает {H}«Скачать»{/H}, {H}«Всегда принимать»{/H} или {H}«Нет, спасибо»{/H}.\n\n" +
                "Моды никогда не меняют оригинальные шаблоны и аватары игры, в том числе платные.",
            "Включите {H}«Горячую перезагрузку»{/H} в {H}Моды → «Настройки»{/H} и откройте вкладку {H}«Модели»{/H}:\n\n" +
                "• {H}Скины{/H}: дайте персонажу другую 3D-модель, из игры или свою ({H}.fbx{/H} или {H}.glb{/H}). Меняется только внешний вид.\n" +
                "• {H}«Анимации»{/H}: замените стойку, ходьбу или бег персонажа своими (например, из Mixamo).\n" +
                "• {H}«Новые персонажи»{/H}: добавьте модель как нового персонажа со своим именем, изображением и репликами, а не вместо другого.\n" +
                "• {H}«Выбор персонажей»{/H}: кнопка в комнате. Организатор отмечает, кто может появиться (не меньше 6); в каждой партии выбираются 6 из них.\n" +
                "• {H}В комнате{/H}: все видят модели и персонажей организатора. Модели гостей предлагаются организатору, как шаблоны.",
            "В лаунчере откройте {H}Моды → «Редактор сценариев»{/H}, чтобы переставить комнаты сценария и сохранить его как новый.\n\n" +
                "• Перемещайте, поворачивайте, убирайте или повторяйте комнаты, выбирайте двери, окна для диких собак, газ и стартовые клетки.\n" +
                "• Нажмите {H}«Быстрый тест»{/H}, чтобы без сохранения опробовать его: он появится как {H}«Тестовый сценарий (CSR)»{/H}.\n" +
                "• Сохраненные сценарии появляются в списке сценариев комнаты, и перед началом все в комнате получают сценарии организатора.\n\n" +
                "Все игроки в комнате должны включить {H}«Горячую перезагрузку»{/H} в лаунчере: {H}Моды → «Настройки»{/H}.",
        };

        static readonly string[] PadRu =
        {
            "Отдалить", "Поворот · Вкладка", "Журнал", "Настройки",
            "След. персонаж", "Пред. персонаж", "Убрать места", "Курсор",
            "Приблизить", "Поворот · Вкладка", "Конец хода · ОК", "Подозреваемые",
            "Шаблоны", "Отмена · Назад", "Клик", "Камера",
        };

        static readonly string[] TitlesKo =
        {
            "Revival이란?",
            "런처",
            "컨트롤러",
            "AI 난이도",
            "Irene: Moriarty에게 지시하기",
            "Watson: Sherlock 이끌기",
            "기권과 대전 나가기",
            "비동기 대전",
            "리플레이",
            "방 설정",
            "모드: 스탬프, 아바타, 커서",
            "3D 모델과 캐릭터",
            "나만의 스테이지",
        };

        static readonly string[] PagesKo =
        {
            "{H}CRIMESIGHT Revival{/H}은 커뮤니티 서버로 온라인 대전을 되살리고 새로운 기능을 더합니다. 이 가이드에서 사용법을 설명합니다.\n\n" +
                "• {H}런처{/H}에서 플레이합니다: AI와, 친구와, 또는 커뮤니티 서버에서.\n" +
                "• 컨트롤러 지원, 5단계 AI 난이도, 나만의 스탬프·아바타·스테이지 등이 있습니다.\n\n" +
                "Revival에는 Konami 파일이 포함되어 있지 않습니다: Steam에서 CRIMESIGHT를 보유해야 합니다.",
            "{H}네 가지 모드{/H} 중 하나를 고르고 {H}'플레이'{/H}를 누르면 연결된 게임이 열립니다.\n\n" +
                "• {H}'세션 종료'{/H}를 누르거나 게임을 닫으면 세션이 끝납니다.\n" +
                "• 위쪽의 {H}종{/H}은 업데이트 알림입니다.\n" +
                "• {H}'내 진행 상황'{/H}: 대전 수, 승리, 포인트와 {H}'프로필 초기화'{/H}.\n" +
                "• {H}'게임 다시 열기'{/H}: 게임이 닫혔을 때 대전으로 돌아갑니다.",
            "{PAGE}화면에서 조작할 수 있는 곳에는 사용할 버튼의 아이콘이 표시됩니다({B}는 항상 뒤로 가기·닫기라서 표시되지 않습니다).\n" +
                "{GAP}• {H}메뉴{/H}: {START}로 결정.\n" +
                "{GAP}• {H}방{/H}:\n" +
                "<indent=2.4em>{Y}로 플레이어 선택.\n" +
                "{GAP}{DLEFT}로 추방(AI는 난이도 변경).\n" +
                "{GAP}{DRIGHT}로 플레이어 추가.\n" +
                "{GAP}{DDOWN}로 빈자리 제거.</indent>\n" +
                "{GAP}• {H}설정과 프로필{/H}: {LB}와 {RB}로 탭 전환, {Y}로 아바타 변경.\n" +
                "{GAP}• {H}대전{/H}: {B}로 대화 건너뛰기.\n" +
                "{GAP}• {H}속도{/H}: {LS}를 누르면 커서 속도, {RS}를 누르면 카메라 속도가 바뀝니다: 느림, 보통, 빠름(컨트롤러가 1, 2, 3번 진동).\n" +
                "{GAP}Steam 입력을 통해 Xbox, PlayStation, Switch, Steam Deck 컨트롤러를 지원합니다.",
            "방에서 AI의 {H}'추방'{/H}을 누르면 난이도를 고르거나, {H}모든 AI{/H}에 적용하거나, {H}자리를 비워{/H} 다른 플레이어를 받을 수 있습니다.\n\n" +
                "• {H}쉬움{/H}: 실수를 합니다. 배우기에 좋습니다.\n" +
                "• {H}보통{/H}: 무리하지 않고 생각하며 플레이합니다.\n" +
                "• {H}어려움{/H}: Moriarty 쪽에서는 안전할 때만 공격하고, Sherlock 쪽에서는 캐릭터를 절대 혼자 두지 않습니다.\n" +
                "• {H}전문가{/H}: 속임수 없이 더 깊이 생각하며, 당신의 지시를 예측하고 미끼를 씁니다.\n" +
                "• {H}악몽{/H}: 전문가와 같지만, 그 서버에서 당신이 했던 대전에서 배웁니다(그 역할로 최소 3번 대전해야 함).\n\n" +
                "어려울수록 승리 시 포인트가 많습니다: 200(쉬움)부터 1200(악몽)까지.",
            "Irene으로 플레이하고 Moriarty를 AI가 조종할 때, 스탬프로 지시를 내릴 수 있습니다:\n\n" +
                "{ST_IRENE}  캐릭터에 {H}'킬러는 내가 맡겠어!'{/H} 스탬프를 놓고, 보내고 싶은 바닥에 {H}'이동'{/H} Ping을 놓으세요: Moriarty가 이번 턴에 그 캐릭터를 움직이고 '알겠습니다'라고 답합니다. {H}한 턴에 캐릭터 2명까지{/H} 가능합니다.\n\n" +
                "• {H}살해하려면{/H}: 킬러에게 스탬프를, 타깃이 있는 칸에 {H}'이동'{/H}을 놓으세요. 무기를 들고 있고 이번 턴에 도착할 수 있으면 공격합니다.\n" +
                "• 캐릭터에 {H}'~(을)를 제어합니다'{/H}를 놓으면, Moriarty는 이번 턴에 그 캐릭터를 건드리지 않습니다.\n" +
                "• 지시가 없으면 Moriarty는 혼자 플레이하며, 들키지 않을 때 공격합니다.\n\n" +
                "AI 파트너는 어려움으로 플레이합니다(상대가 전문가나 악몽이면 전문가).",
            "Watson으로 플레이하고 Sherlock을 AI가 조종할 때, 스탬프로 이끌 수 있습니다:\n\n" +
                "{ST_SUS}  캐릭터에 {H}'킬러로 의심하고 있습니다.'{/H}(또는 {H}'위험'{/H} Ping)를 놓으면, Sherlock이 매 턴 같은 방에 있는 사람들을 그 캐릭터에게서 떼어 놓고, 마지막에 그 캐릭터를 지목합니다. '알겠습니다'라고 답합니다.\n\n" +
                "{ST_NOSUS}  같은 캐릭터에 {H}'킬러가 아니라고 생각합니다.'{/H}를 놓으면 Sherlock이 의심을 멈춥니다.\n\n" +
                "AI 파트너는 어려움으로 플레이합니다(상대가 전문가나 악몽이면 전문가).",
            "지시 단계 중에 기권하려면 {H}'시스템 설정'{/H} 메뉴를 열고 {H}'기권'{/H}을 고르세요. 어떤 역할이든 첫 턴부터 할 수 있으며, 패배로 처리됩니다.\n\n" +
                "• {H}팀에 다른 사람이 있으면{/H}: 먼저 그 사람에게 묻고, 20초 안에 동의하지 않으면 대전은 계속됩니다.\n" +
                "• {H}게임이 닫히거나 연결이 끊기면{/H}: 자리는 15분 동안 유지되고, 다른 사람이 플레이 중이면 AI가 역할을 맡습니다. 돌아가려면 런처에서 {H}'게임 다시 열기'{/H}를 누르거나(방장·혼자) 방장에게 다시 참가한 뒤(게스트) {H}'다시 참가'{/H}를 고르세요. 대전을 따라잡고 역할을 되찾습니다.\n" +
                "• {H}'포기'{/H}하거나 제시간에 돌아오지 않으면: 패배로 처리됩니다.",
            "{H}비동기 대전{/H}에서는 각자 시간이 날 때 지시를 보내고, 대전은 그것을 기다립니다.\n\n" +
                "• {H}만들기{/H}: 허용하는 커뮤니티 서버에서 방을 만들 때 {H}'비동기 대전'{/H}에 체크.\n" +
                "• {H}잠시 나가기{/H}: {H}'시스템 설정'{/H}의 '기권' 옆. 패배가 아닙니다.\n" +
                "• {H}돌아가기{/H}: {H}방 선택{/H}에서. 당신을 기다리는 대전에는 {H}'당신의 차례'{/H}가 뜹니다. 대전을 따라잡고 역할을 되찾습니다.\n" +
                "• {H}턴마다 3일{/H}, 넘기면 그쪽이 기권. {H}동시에 5개까지{/H}.\n" +
                "• {H}목록에서 기권{/H}: 대전을 우클릭하거나 {Y}(내 편에 나 혼자일 때).\n" +
                "• {H}Discord{/H}: 서버가 지원하면 런처 개인 서버 패널의 {H}'Discord 연동'{/H}. 당신의 차례일 때와 대전이 끝날 때 알려 줍니다.",
            "최근 10개의 대전이 PC에 저장됩니다. 이 메뉴의 {H}'리플레이'{/H} 버튼으로 엽니다.\n\n" +
                "• 하나를 골라 보거나, {H}'삭제'{/H}로 지웁니다.\n" +
                "• 보는 중에는 화살표로 턴을 바꾸고, {H}'종료'{/H}로 돌아갑니다.\n\n" +
                "리플레이는 모드 없이 원래 게임으로 재생됩니다.",
            "방의 {H}'게임 설정 변경'{/H}에는 원작과 다른 점이 3가지 있습니다:\n\n" +
                "• {H}최대 턴 수{/H}: 원작에서는 숨겨져 있었지만 이제 표시됩니다. 1~99(기본 10). 큰 맵과 나만의 스테이지에 유용합니다.\n" +
                "• {H}제한 시간{/H}: 어떤 방에서든 60~999초(예전에는 공개 방에서 180초까지). 여유롭게 플레이할 수 있습니다.\n" +
                "• {H}파트너 공개 (탐정 팀){/H}: 새 설정으로, 원작처럼 기본은 꺼져 있습니다. 방장이 켜면 Sherlock과 Watson이 플레이어 목록에서 서로의 아이콘을 볼 수 있습니다.\n\n" +
                "방장이 정하며 모두에게 적용됩니다.",
            "런처에서 {H}모드{/H}를 열면 어떤 이미지든 스탬프, 아바타, 커서로 만들 수 있습니다. 스탬프와 아바타는 {H}'스탬프와 아바타'{/H} 탭에 있고 각각 스위치가 있습니다. 커서는 {H}'설정'{/H}에 있습니다.\n\n" +
                "• {H}스탬프{/H}: 여러 스탬프가 담긴 이미지는 배경 없이 하나씩 나뉩니다. 각각에 대전 기록용 텍스트를 붙일 수 있습니다.\n" +
                "• {H}아바타{/H}: 이미지가 고른 틀을 빈틈없이 채웁니다.\n" +
                "• {H}커서{/H}: 끝으로 클릭할지 가운데로 클릭할지 고릅니다. 나에게만 보입니다.\n" +
                "• {H}방에서는{/H}: 모두가 방장의 모드를 받습니다. 게스트가 자기 모드를 가져오면 방장이 {H}'내려받기'{/H}, {H}'항상 수락'{/H}, {H}'괜찮습니다'{/H} 중에서 고릅니다.\n\n" +
                "모드는 게임의 원래 스탬프나 아바타(유료 포함)를 절대 바꾸지 않습니다.",
            "{H}모드 → '설정'{/H}에서 {H}'실시간 반영'{/H}을 켜고 {H}'모델'{/H} 탭을 여세요:\n\n" +
                "• {H}스킨{/H}: 캐릭터에 다른 3D 모델을 입힙니다. 게임의 모델이나 직접 만든 모델({H}.fbx{/H} 또는 {H}.glb{/H})을 쓸 수 있습니다. 모습만 바뀝니다.\n" +
                "• {H}'애니메이션'{/H}: 캐릭터의 대기, 걷기, 달리기를 내 것으로 바꿉니다(예: Mixamo).\n" +
                "• {H}'새 캐릭터'{/H}: 다른 캐릭터를 바꾸지 않고, 이름·이미지·대사를 가진 새 캐릭터로 모델을 추가합니다.\n" +
                "• {H}'캐릭터 선택'{/H}: 방에 있는 버튼입니다. 방장이 나올 수 있는 캐릭터를 체크하면(6명 이상), 대전마다 6명이 뽑힙니다.\n" +
                "• {H}방에서는{/H}: 모두가 방장의 모델과 캐릭터를 봅니다. 게스트의 모델은 스탬프처럼 방장에게 제안됩니다.",
            "런처에서 {H}모드 → '스테이지 제작기'{/H}를 열면 스테이지의 방 배치를 바꿔 새 스테이지로 저장할 수 있습니다.\n\n" +
                "• 방을 옮기고, 돌리고, 지우고, 반복할 수 있으며, 문, 들개 창문, 가스, 시작 칸도 고를 수 있습니다.\n" +
                "• {H}'빠른 테스트'{/H}를 누르면 저장하지 않고 {H}'테스트 스테이지 (CSR)'{/H}에서 시험해 볼 수 있습니다.\n" +
                "• 저장한 스테이지는 방의 스테이지 목록에 나오며, 시작 전에 방의 모두가 방장의 스테이지를 받습니다.\n\n" +
                "방의 모든 플레이어가 런처의 {H}모드 → '설정'{/H}에서 {H}'실시간 반영'{/H}을 켜야 합니다.",
        };

        static readonly string[] PadKo =
        {
            "축소", "회전 · 탭", "대화 내역", "설정",
            "다음 캐릭터", "이전 캐릭터", "빈자리 제거", "커서",
            "확대", "회전 · 탭", "턴 종료 · 결정", "용의자",
            "스탬프", "취소 · 뒤로", "클릭", "카메라",
        };

        static readonly string[] TitlesZhCn =
        {
            "什么是Revival？",
            "启动器",
            "手柄",
            "AI难度",
            "Irene：向Moriarty下令",
            "Watson：引导Sherlock",
            "认输与退出对战",
            "异步对战",
            "回放",
            "房间设置",
            "模组：表情、头像与光标",
            "3D模型与角色",
            "自制场景",
        };

        static readonly string[] PagesZhCn =
        {
            "{H}CRIMESIGHT Revival{/H}通过社区服务器恢复在线对战，并加入新功能。本指南介绍它们的用法。\n\n" +
                "• 通过{H}启动器{/H}游玩：与AI对战、与好友一起，或在社区服务器上。\n" +
                "• 支持手柄、五种AI难度、自制表情、头像和场景等。\n\n" +
                "Revival不含任何Konami文件：你需要在Steam上拥有CRIMESIGHT。",
            "从{H}四种模式{/H}中选择一种，点击{H}“开始游戏”{/H}：游戏会以已连接状态打开。\n\n" +
                "• 点击{H}“结束会话”{/H}或关闭游戏即结束会话。\n" +
                "• 顶部的{H}铃铛{/H}表示有更新。\n" +
                "• {H}“我的进度”{/H}：对战数、胜场、积分和{H}“重置档案”{/H}。\n" +
                "• {H}“重新打开游戏”{/H}：游戏关闭后回到对战。",
            "{PAGE}屏幕上可操作的地方会显示对应按钮的图标（{B}始终是返回或关闭，因此不显示）。\n" +
                "{GAP}• {H}菜单{/H}：{START}确认。\n" +
                "{GAP}• {H}房间{/H}：\n" +
                "<indent=4.4em>{Y}选择玩家。\n" +
                "{GAP}{DLEFT}踢出（对AI则更改难度）。\n" +
                "{GAP}{DRIGHT}添加玩家。\n" +
                "{GAP}{DDOWN}移除空位。</indent>\n" +
                "{GAP}• {H}设置与个人资料{/H}：{LB}和{RB}切换标签页；{Y}更换头像。\n" +
                "{GAP}• {H}对战{/H}：{B}跳过对话。\n" +
                "{GAP}• {H}速度{/H}：按下{LS}更改光标速度，按下{RS}更改视角速度：慢、中、快（手柄振动1、2或3次）。\n" +
                "{GAP}通过Steam输入支持Xbox、PlayStation、Switch和Steam Deck手柄。",
            "在房间中对AI点击{H}“踢出房间”{/H}，可以选择其难度、应用到{H}所有 AI{/H}，或{H}空出位置{/H}给其他玩家。\n\n" +
                "• {H}简单{/H}：会犯错，适合学习。\n" +
                "• {H}普通{/H}：认真思考，但不过分。\n" +
                "• {H}困难{/H}：在Moriarty一方时只在安全时出手；在Sherlock一方时绝不让任何角色落单。\n" +
                "• {H}专家{/H}：想得更多，绝不作弊；会预判你的指令并使用诱饵。\n" +
                "• {H}噩梦{/H}：与专家相同，但会从你在该服务器上的过往对战中学习（需要你以该身份至少玩过3局）。\n\n" +
                "难度越高，获胜积分越多：从200（简单）到1200（噩梦）。",
            "如果你扮演Irene，而Moriarty由AI控制，你可以用表情向他下令：\n\n" +
                "{ST_IRENE}  把{H}“我来控制杀手！”{/H}表情放在一个角色上，再把{H}“移动”{/H}Ping放在希望其前往的地面上：Moriarty会在本回合移动该角色，并回答“明白”。{H}每回合最多两个角色{/H}。\n\n" +
                "• {H}刺杀{/H}：把表情放在杀手身上，并把{H}“移动”{/H}放在刺杀目标所在的格子上。若杀手持有武器且本回合能到达，就会出手。\n" +
                "• 把{H}“我要控制……”{/H}放在角色上：Moriarty本回合不会动该角色。\n" +
                "• 若你不下令，Moriarty会自行行动，在不被看到时出手。\n\n" +
                "你的AI搭档以困难难度游玩（若对手为专家或噩梦，则为专家）。",
            "如果你扮演Watson，而Sherlock由AI控制，你可以用表情引导他：\n\n" +
                "{ST_SUS}  把{H}“怀疑是杀手。”{/H}（或{H}“危险”{/H}Ping）放在一个角色上：Sherlock会每回合把同一房间里的人从该角色身边带走，最后指认该角色。他会回答“明白”。\n\n" +
                "{ST_NOSUS}  把{H}“声称不是杀手。”{/H}放在同一角色上：Sherlock就不再怀疑该角色。\n\n" +
                "你的AI搭档以困难难度游玩（若对手为专家或噩梦，则为专家）。",
            "要在指令阶段认输，请打开{H}“系统设置”{/H}菜单并选择{H}“认输”{/H}。任何身份从第一回合起都可以认输，计为失败。\n\n" +
                "• {H}队伍中有其他真人玩家时{/H}：会先询问对方，对方20秒内未同意则对战继续。\n" +
                "• {H}如果游戏关闭或断线{/H}：你的位置会保留15分钟，若仍有其他真人玩家，AI会接替你的身份。要回来，请在启动器中点击{H}“重新打开游戏”{/H}（房主或单人），或再次加入房主（客人），然后选择{H}“重新加入”{/H}：对战会追上进度，你接回自己的身份。\n" +
                "• {H}“放弃”{/H}或未及时回来：计为失败。",
            "在{H}异步对战{/H}中，每个人有空时再发送指令，对战会等他们。\n\n" +
                "• {H}创建{/H}：在允许的社区服务器上，创建房间时勾选{H}“异步对战”{/H}。\n" +
                "• {H}暂时离开{/H}：在{H}“系统设置”{/H}中“认输”的旁边。不算失败。\n" +
                "• {H}回来{/H}：从{H}选择房间{/H}进入，等你的对战会显示{H}“轮到你了”{/H}。对战会追上进度，你接回自己的身份。\n" +
                "• {H}每回合3天{/H}，超时则该方认输。最多{H}同时5场{/H}。\n" +
                "• {H}从列表认输{/H}：右键点击对战，或按{Y}（你方只有你一人时）。\n" +
                "• {H}Discord{/H}：如果服务器支持，点击启动器自建服务器栏中的{H}“关联Discord”{/H}。轮到你时和对战结束时会通知你。",
            "最近10场对战会保存在你的电脑上。可从本菜单的{H}“回放”{/H}按钮打开。\n\n" +
                "• 选择一场即可观看，{H}“删除”{/H}可将其删除。\n" +
                "• 观看时，箭头切换回合，{H}“结束”{/H}返回。\n\n" +
                "回放显示的是原版游戏，不含模组。",
            "在房间中，{H}“变更游戏设置”{/H}与原版相比有三处变化：\n\n" +
                "• {H}最大回合数{/H}：原版中被隐藏，现在会显示，可设为1到99（默认10）。适合大地图和自制场景。\n" +
                "• {H}限制时间{/H}：任何房间都可设为60到999秒（原本公开房间最多只能设到180秒），慢慢玩。\n" +
                "• {H}显示搭档（侦探阵营）{/H}：新增设置，与原版一样默认关闭。房主开启后，Sherlock和Watson能在玩家列表中看到彼此的图标。\n\n" +
                "由房主设定，对所有人生效。",
            "在启动器中打开{H}模组{/H}，可以把任何图片变成表情、头像或光标。表情和头像在{H}“表情与头像”{/H}标签页中，各有自己的开关；光标在{H}“设置”{/H}中。\n\n" +
                "• {H}表情{/H}：包含多个表情的图片会被拆分成单独的表情并去除背景。可为每个表情添加用于对战记录的文字。\n" +
                "• {H}头像{/H}：图片会填满你选择的边框，不留空隙。\n" +
                "• {H}光标{/H}：选择用尖端还是中心点击。只有你能看到。\n" +
                "• {H}在房间中{/H}：所有人都会收到房主的模组。若客人带了自己的模组，房主可选择{H}“下载”{/H}、{H}“总是接受”{/H}或{H}“不用了”{/H}。\n\n" +
                "模组绝不会更改游戏原有的表情和头像，包括付费的。",
            "在{H}模组 → “设置”{/H}中开启{H}“热重载”{/H}，再打开{H}“模型”{/H}标签页：\n\n" +
                "• {H}皮肤{/H}：给角色换上另一个3D模型，游戏中的或你自己的（{H}.fbx{/H}或{H}.glb{/H}）均可。只改变外观。\n" +
                "• {H}“动画”{/H}：把角色的待机、行走或奔跑换成你自己的（例如来自Mixamo）。\n" +
                "• {H}“新角色”{/H}：把模型作为新角色加入，拥有自己的名字、图片和台词，而不是替换某个角色。\n" +
                "• {H}“角色选择”{/H}：房间中的一个按钮。房主勾选可以出场的角色（至少6个），每场对战抽取6个。\n" +
                "• {H}在房间中{/H}：所有人都会看到房主的模型和角色。客人的模型会像表情一样提供给房主。",
            "在启动器中打开{H}模组 → “场景编辑器”{/H}，可以重新排列场景中的房间，并另存为新场景。\n\n" +
                "• 可移动、旋转、删除或重复房间，并选择门、野狗窗、燃气和起始格。\n" +
                "• 点击{H}“快速测试”{/H}，无需保存即可在{H}“测试场景 (CSR)”{/H}中试玩。\n" +
                "• 保存的场景会出现在房间的场景列表中，开始前房间里所有人都会收到房主的场景。\n\n" +
                "房间里所有玩家都必须在启动器的{H}模组 → “设置”{/H}中开启{H}“热重载”{/H}。",
        };

        static readonly string[] PadZhCn =
        {
            "缩小", "旋转 · 标签页", "记录", "设置",
            "下一个角色", "上一个角色", "移除空位", "光标",
            "放大", "旋转 · 标签页", "结束回合 · 确认", "嫌疑人",
            "表情", "取消 · 返回", "点击", "视角",
        };

        static readonly string[] TitlesZhTw =
        {
            "什麼是Revival？",
            "啟動器",
            "控制器",
            "AI難度",
            "Irene：對Moriarty下指示",
            "Watson：引導Sherlock",
            "投降與退出對戰",
            "非同步對戰",
            "重播",
            "房間設定",
            "模組：貼圖、頭像與游標",
            "3D模型與角色",
            "自製場景",
        };

        static readonly string[] PagesZhTw =
        {
            "{H}CRIMESIGHT Revival{/H}透過社群伺服器讓線上對戰復活，並加入新功能。本指南說明這些功能的用法。\n\n" +
                "• 從{H}啟動器{/H}遊玩：與AI對戰、和好友一起，或在社群伺服器上。\n" +
                "• 支援控制器、五種AI難度、自製貼圖、頭像與場景等。\n\n" +
                "Revival不含任何Konami檔案：你需要在Steam上擁有CRIMESIGHT。",
            "從{H}四種模式{/H}中選一種，點擊{H}「開始遊戲」{/H}：遊戲會以已連線狀態開啟。\n\n" +
                "• 點擊{H}「結束工作階段」{/H}或關閉遊戲即結束工作階段。\n" +
                "• 上方的{H}鈴鐺{/H}表示有更新。\n" +
                "• {H}「我的進度」{/H}：對戰數、勝場、點數與{H}「重設檔案」{/H}。\n" +
                "• {H}「重新開啟遊戲」{/H}：遊戲關閉後回到對戰。",
            "{PAGE}畫面上可操作的地方會顯示對應按鈕的圖示（{B}一律是返回或關閉，因此不顯示）。\n" +
                "{GAP}• {H}選單{/H}：{START}確認。\n" +
                "{GAP}• {H}房間{/H}：\n" +
                "<indent=4.4em>{Y}選擇玩家。\n" +
                "{GAP}{DLEFT}踢出（對AI則變更難度）。\n" +
                "{GAP}{DRIGHT}新增玩家。\n" +
                "{GAP}{DDOWN}移除空位。</indent>\n" +
                "{GAP}• {H}設定與個人檔案{/H}：{LB}和{RB}切換分頁；{Y}更換頭像。\n" +
                "{GAP}• {H}對戰{/H}：{B}略過對話。\n" +
                "{GAP}• {H}速度{/H}：按下{LS}變更游標速度，按下{RS}變更鏡頭速度：慢、中、快（控制器震動1、2或3次）。\n" +
                "{GAP}透過Steam輸入支援Xbox、PlayStation、Switch與Steam Deck控制器。",
            "在房間中對AI點擊{H}「踢出」{/H}，可選擇其難度、套用到{H}所有 AI{/H}，或{H}空出位置{/H}給其他玩家。\n\n" +
                "• {H}簡單{/H}：會犯錯，適合學習。\n" +
                "• {H}普通{/H}：用心思考，但不過頭。\n" +
                "• {H}困難{/H}：在Moriarty這方時只在安全時出手；在Sherlock這方時絕不讓角色落單。\n" +
                "• {H}專家{/H}：想得更多，絕不作弊；會預判你的指示並使用誘餌。\n" +
                "• {H}噩夢{/H}：與專家相同，但會從你在該伺服器的過往對戰中學習（需要你以該角色對戰至少3次）。\n\n" +
                "難度越高，獲勝點數越多：從200（簡單）到1200（噩夢）。",
            "如果你扮演Irene，而Moriarty由AI操控，你可以用貼圖對他下指示：\n\n" +
                "{ST_IRENE}  把{H}「兇手交給我！」{/H}貼圖放在角色上，再把{H}「移動」{/H}Ping放在希望其前往的地面上：Moriarty會在本回合移動該角色，並回答「了解」。{H}每回合最多兩個角色{/H}。\n\n" +
                "• {H}殺害{/H}：把貼圖放在兇手身上，並把{H}「移動」{/H}放在目標所在的格子。若兇手持有武器且本回合能抵達，就會出手。\n" +
                "• 把{H}「我要指揮……」{/H}放在角色上：Moriarty本回合不會動該角色。\n" +
                "• 若你不下指示，Moriarty會自行行動，在不被看見時出手。\n\n" +
                "你的AI夥伴以困難難度遊玩（若對手為專家或噩夢，則為專家）。",
            "如果你扮演Watson，而Sherlock由AI操控，你可以用貼圖引導他：\n\n" +
                "{ST_SUS}  把{H}「懷疑是兇手。」{/H}（或{H}「危險」{/H}Ping）放在角色上：Sherlock會每回合把同一房間的人從該角色身邊帶開，最後指認該角色。他會回答「了解」。\n\n" +
                "{ST_NOSUS}  把{H}「澄清不是兇手。」{/H}放在同一角色上：Sherlock便不再懷疑該角色。\n\n" +
                "你的AI夥伴以困難難度遊玩（若對手為專家或噩夢，則為專家）。",
            "要在指令階段投降，請開啟{H}「系統設定」{/H}選單並選擇{H}「投降」{/H}。任何角色從第一回合起都能投降，並記為敗北。\n\n" +
                "• {H}隊伍中有其他真人玩家時{/H}：會先詢問對方，對方20秒內未同意則對戰繼續。\n" +
                "• {H}如果遊戲關閉或斷線{/H}：你的位置會保留15分鐘，若還有其他真人玩家，AI會接替你的角色。要回來，請在啟動器中點擊{H}「重新開啟遊戲」{/H}（房主或單人），或再次加入房主（客人），然後選擇{H}「重新加入」{/H}：對戰會追上進度，你接回自己的角色。\n" +
                "• {H}「放棄」{/H}或未及時回來：記為敗北。",
            "在{H}非同步對戰{/H}中，每個人有空時再送出指令，對戰會等他們。\n\n" +
                "• {H}建立{/H}：在允許的社群伺服器上，建立房間時勾選{H}「非同步對戰」{/H}。\n" +
                "• {H}暫時離開{/H}：在{H}「系統設定」{/H}中「投降」的旁邊。不算敗北。\n" +
                "• {H}回來{/H}：從{H}選擇房間{/H}進入，等你的對戰會顯示{H}「輪到你了」{/H}。對戰會追上進度，你接回自己的角色。\n" +
                "• {H}每回合3天{/H}，逾時則該方投降。最多{H}同時5場{/H}。\n" +
                "• {H}從列表投降{/H}：按右鍵點擊對戰，或按{Y}（己方只有你一人時）。\n" +
                "• {H}Discord{/H}：如果伺服器支援，點擊啟動器自架伺服器欄中的{H}「連結Discord」{/H}。輪到你時和對戰結束時會通知你。",
            "最近10場對戰會保存在你的電腦上。可從本選單的{H}「重播」{/H}按鈕開啟。\n\n" +
                "• 選擇一場即可觀看，{H}「刪除」{/H}可將其刪除。\n" +
                "• 觀看時，箭頭切換回合，{H}「結束」{/H}返回。\n\n" +
                "重播顯示的是原版遊戲，不含模組。",
            "在房間中，{H}「變更遊戲設定」{/H}與原版相比有三處不同：\n\n" +
                "• {H}最多回合數{/H}：原版中被隱藏，現在會顯示，可設為1到99（預設10）。適合大地圖與自製場景。\n" +
                "• {H}限制時間{/H}：任何房間都能設為60到999秒（原本公開房間最多只能設到180秒），慢慢遊玩。\n" +
                "• {H}顯示搭檔（偵探陣營）{/H}：新增設定，與原版一樣預設關閉。房主開啟後，Sherlock與Watson能在玩家列表中看到彼此的圖示。\n\n" +
                "由房主設定，套用到所有人。",
            "在啟動器中開啟{H}模組{/H}，就能把任何圖片做成貼圖、頭像或游標。貼圖與頭像在{H}「貼圖與頭像」{/H}分頁中，各有自己的開關；游標在{H}「設定」{/H}中。\n\n" +
                "• {H}貼圖{/H}：含有多張貼圖的圖片會被拆成單張貼圖並去除背景。可為每張貼圖加上用於對戰記錄的文字。\n" +
                "• {H}頭像{/H}：圖片會填滿你選擇的框，不留空隙。\n" +
                "• {H}游標{/H}：選擇用尖端還是中心點擊。只有你看得到。\n" +
                "• {H}在房間中{/H}：所有人都會收到房主的模組。若客人帶了自己的模組，房主可選擇{H}「下載」{/H}、{H}「總是接受」{/H}或{H}「不用了」{/H}。\n\n" +
                "模組絕不會更改遊戲原本的貼圖和頭像，包括付費的。",
            "在{H}模組 →「設定」{/H}中開啟{H}「熱重載」{/H}，再開啟{H}「模型」{/H}分頁：\n\n" +
                "• {H}外觀{/H}：替角色換上另一個3D模型，遊戲中的或你自己的（{H}.fbx{/H}或{H}.glb{/H}）皆可。只改變外觀。\n" +
                "• {H}「動畫」{/H}：把角色的待機、走路或跑步換成你自己的（例如來自Mixamo）。\n" +
                "• {H}「新角色」{/H}：把模型作為新角色加入，擁有自己的名字、圖片與台詞，而不是取代某個角色。\n" +
                "• {H}「角色選擇」{/H}：房間中的一個按鈕。房主勾選可以登場的角色（至少6個），每場對戰抽出6個。\n" +
                "• {H}在房間中{/H}：所有人都會看到房主的模型與角色。客人的模型會像貼圖一樣提供給房主。",
            "在啟動器中開啟{H}模組 →「場景編輯器」{/H}，即可重新排列場景的房間並另存為新場景。\n\n" +
                "• 可移動、旋轉、移除或重複房間，並選擇門、野狗窗、瓦斯與起始格。\n" +
                "• 點擊{H}「快速測試」{/H}，不必儲存就能在{H}「測試場景 (CSR)」{/H}中試玩。\n" +
                "• 儲存的場景會出現在房間的場景列表中，開始前房間內所有人都會收到房主的場景。\n\n" +
                "房間內所有玩家都必須在啟動器的{H}模組 →「設定」{/H}中開啟{H}「熱重載」{/H}。",
        };

        static readonly string[] PadZhTw =
        {
            "縮小", "旋轉 · 分頁", "履歷", "設定",
            "下一個角色", "上一個角色", "移除空位", "游標",
            "放大", "旋轉 · 分頁", "結束回合 · 確認", "嫌疑人",
            "貼圖", "取消 · 返回", "點擊", "鏡頭",
        };

        static readonly string[][] TitlesAll = { TitlesJa, TitlesEn, TitlesFr, TitlesIt, TitlesDe, TitlesEs, TitlesPt, TitlesRu, TitlesKo, TitlesZhCn, TitlesZhTw };
        static readonly string[][] PagesAll = { PagesJa, PagesEn, PagesFr, PagesIt, PagesDe, PagesEs, PagesPt, PagesRu, PagesKo, PagesZhCn, PagesZhTw };
        static readonly string[][] PadAll = { PadJa, PadEn, PadFr, PadIt, PadDe, PadEs, PadPt, PadRu, PadKo, PadZhCn, PadZhTw };

        public static string[] PadLabels(int lang) => PadAll[L(lang)];

        /// <summary>The page's screenshot, or null if it has none.</summary>
        public static string Image(int t) => Images.TryGetValue(t, out var n) ? n : null;

        public static int Count => TitlesEs.Length;
        public static string TopicTitle(int t, int lang) => TitlesAll[L(lang)][t];
        public static string Page(int t, int lang) => PagesAll[L(lang)][t];
    }
}
