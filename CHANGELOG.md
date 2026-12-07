# Changelog / Cambios

The first block (from the first `## ` to the next one) is what the launcher shows when it offers an update.
Before pushing a version with news, add a new block at the top with its two sections, `### English` and
`### Español`. If you push a fix without touching this file, the launcher shows the commit message.

El primer bloque (desde el primer `## ` hasta el siguiente) es el que el lanzador enseña al ofrecer una
actualización.

## 1.4 (update / actualización) · Saved replays fixed / Repeticiones guardadas arregladas

### English

- **Saved replays from other rooms**: a replay from a match with a different number of fuse boxes than your last match could open as a broken match, with no replay controls and nothing working. It now plays normally, older replays included. New replays also keep their match's wild dogs, gas leaks and secret passages.
- **Right click in the Replays list**: it now closes the list (or the Delete question), like Esc. Before, it also took the Play menu behind it back a step.

### Español

- **Repeticiones guardadas de otras salas**: una repetición de una partida con un número de cajas de fusibles distinto al de tu última partida podía abrirse como una partida rota, sin los controles de repetición y sin que nada funcionara. Ahora se ve con normalidad, también las antiguas. Las repeticiones nuevas guardan además los perros salvajes, las fugas de gas y los pasadizos secretos de su partida.
- **Clic derecho en la lista de Repeticiones**: ahora cierra la lista (o la pregunta de Eliminar), como Esc. Antes también hacía retroceder el menú Jugar que hay detrás.

## 1.4 (update / actualización) · The AI doesn't waste orders on items / La IA no malgasta órdenes con objetos

### English

- **Items the AI can't carry**: AI players no longer pick up a weapon from the floor, or search out one they know about, with a character who already has a weapon. They also leave food, medicine and Tear Gas Spray alone when the character's two other slots are full. Before, they wasted the order on swapping one item for another.
- **The killer's food**: when Moriarty's AI killer is hungry and already carries food, it eats its own instead of going for more. While it has room, it sometimes takes a second one to keep as a spare.

### Español

- **Objetos que la IA no puede llevar**: los jugadores IA ya no recogen un arma del suelo, ni registran en busca de una que conocen, con un personaje que ya tiene arma. Tampoco van a por comida, medicina o gas lacrimógeno cuando el personaje tiene llenos sus otros dos huecos. Antes malgastaban la orden en cambiar un objeto por otro.
- **La comida del asesino**: cuando el asesino IA de Moriarty tiene hambre y ya lleva comida, se come la suya en vez de ir a por más. Mientras le quede hueco, a veces coge una segunda para tenerla de reserva.

## 1.4 (update / actualización) · Smarter AI and Scenario Creator polish / IA más lista y Creador de escenarios pulido

### English

- **The AI uses every order**: besides moving, searching and Assailing, AI players now pick up items, heal, give food, use Tear Gas Spray, attack wild dogs and traitors, break and fix fuse boxes, fix gas leaks and open secret passages. AI teammates never send two characters to the same thing in one turn.
- **Each difficulty plays to its name**: Easy makes many mistakes, Normal some, Hard fewer, Expert rarely and Nightmare none, for every role.
- **No cheating**: an AI only plans with what a player in its role can know.
- **Nightmare**: it learns from your matches of at least 3 turns. Until you have 3 of them in that role, it plays like Expert.
- **Scenario Creator**: saving keeps you on the same scenario, and it asks before leaving with unsaved changes or deleting. Undo and redo, rooms from every scenario, a list grouped by size with names, right-click for doors, windows and gas, and a Starting area you can drag. Quick test is gone.
- **Revival Guide**: the Scenario Creator page shows the creator as it is now.
- **Same version to play together**: you can only join a server running the same release as your launcher. If they differ, the launcher tells you.
- **Guests' mods**: when someone joins your room, their stamps and avatars are always added. Only their 3D models depend on "Guests' mods" in the Mods window, which now has a third choice, Never accept, next to Ask me and Always accept.
- **The 3D models question in the game**: it now uses the game's own window, sized to its text, and only shows while you're in the room. It closes by itself if the guest leaves.

### Español

- **La IA usa todas las órdenes**: además de mover, registrar y Atacar, los jugadores IA ahora recogen objetos, curan, dan comida, usan el gas lacrimógeno, atacan a perros salvajes y traidores, rompen y arreglan cajas de fusibles, arreglan fugas de gas y abren pasadizos secretos. Los compañeros IA nunca mandan a dos personajes a lo mismo en un turno.
- **Cada dificultad juega como dice su nombre**: Fácil comete muchos errores, Normal algunos, Difícil menos, Experto pocas veces y Pesadilla ninguno, en todos los papeles.
- **Sin trampas**: una IA solo planea con lo que puede saber un jugador en su papel.
- **Pesadilla**: aprende de tus partidas de al menos 3 turnos. Hasta que tengas 3 en ese papel, juega como Experto.
- **Creador de escenarios**: guardar te deja en el mismo escenario, y pregunta antes de salir con cambios sin guardar o de borrar. Deshacer y rehacer, salas de todos los escenarios, una lista agrupada por tamaño con nombres, clic derecho para puertas, ventanas y gas, y un Área de salida que puedes arrastrar. La prueba rápida ya no está.
- **Guía Revival**: la página del Creador de escenarios enseña el creador tal como es ahora.
- **Misma versión para jugar juntos**: solo puedes entrar en un servidor con la misma versión que tu lanzador. Si no coinciden, el lanzador te lo dice.
- **Mods de los invitados**: cuando alguien entra en tu sala, sus stickers y avatares se añaden siempre. Solo sus modelos 3D dependen de «Mods de los invitados» en la ventana de Mods, que ahora tiene una tercera opción, No aceptar nunca, junto a Preguntarme y Aceptar siempre.
- **La pregunta de los modelos 3D en el juego**: ahora usa la ventana del propio juego, del tamaño de su texto, y solo sale mientras estás en la sala. Se cierra sola si el invitado se va.

## 1.3 (update / actualización) · Shorter turns and a new wiki / Turnos más cortos y una wiki nueva

### English

- **Shorter turns**: Time Limit now goes from 10 to 999 seconds in every room. Before, it couldn't go below 60. The Revival Guide says so too.
- **Revival Guide**: the Launcher page shows the launcher as it looks now.
- **New wiki**: the wiki has one page per topic now, in English and Spanish, from getting started to async matches, mods and points. The Wiki link is on the project's GitHub page.

### Español

- **Turnos más cortos**: el Límite de tiempo ahora va de 10 a 999 segundos en cualquier sala. Antes no bajaba de 60. La Guía Revival también lo dice.
- **Guía Revival**: la página del Lanzador enseña el lanzador tal como es ahora.
- **Wiki nueva**: la wiki ahora tiene una página por tema, en inglés y español, desde los primeros pasos hasta las partidas asíncronas, los mods y los puntos. El enlace a la wiki está en la página del proyecto en GitHub.

## 1.3 (update / actualización) · Replays and fewer controller icons / Repeticiones y menos iconos de mando

### English

- **Replays**: every match you finish is saved on your PC, the last 10. Open them with the new Replays button in the Play menu. Each one shows the date, the scenario, who played which role and your result, and Delete removes one after asking. The Results screen's Replay button works again too.
- **Replays use the original look**: no 3D models, new characters or avatar cursor while you watch.
- **Replays with a controller**: in the list, the D-pad moves between replays and their Delete buttons. While watching, the D-pad changes the turn, X shows or hides the orders and B quits.
- **Fewer controller icons**: B (back, close, cancel) no longer shows an icon, and neither do the D-pad arrows beside arrow buttons and the match's character portraits. The buttons work as before.
- **Revival Guide**: a new Replays page. The help text of its button in the Play menu now shows right beside the button.
- **Credits**: the launcher, the Revival Credits window and the title screen now credit both Amras95 and Ashen, and the Revival Credits window has a cleaner look. The Ko-fi and X links are gone.
- **New home on GitHub**: the project moved to github.com/AshenAF92/crimesight-revival, and the launcher now gets its updates from there. Old links still work.

### Español

- **Repeticiones**: cada partida que terminas se guarda en tu PC, las 10 últimas. Ábrelas con el nuevo botón Repeticiones del menú Jugar. Cada una muestra la fecha, el escenario, quién llevó cada papel y tu resultado, y Eliminar borra una tras preguntar. El botón Repetición de la pantalla de resultados también vuelve a funcionar.
- **Las repeticiones usan el aspecto original**: sin modelos 3D, personajes nuevos ni cursor con avatar mientras las ves.
- **Repeticiones con mando**: en la lista, la cruceta pasa de una repetición a otra y a sus botones Eliminar. Mientras la ves, la cruceta cambia de turno, X muestra u oculta las órdenes y B sale.
- **Menos iconos de mando**: B (volver, cerrar, cancelar) ya no muestra icono, y tampoco las flechas de la cruceta junto a los botones de flecha y los retratos de los personajes en la partida. Los botones funcionan igual que antes.
- **Guía Revival**: una página nueva de Repeticiones. El texto de ayuda de su botón en el menú Jugar ahora sale justo al lado del botón.
- **Créditos**: el lanzador, la ventana de Créditos de Revival y la pantalla de título ahora acreditan a Amras95 y a Ashen, y la ventana de Créditos de Revival tiene un aspecto más limpio. Los enlaces a Ko-fi y X ya no están.
- **Nuevo hogar en GitHub**: el proyecto se ha mudado a github.com/AshenAF92/crimesight-revival, y el lanzador ahora se actualiza desde ahí. Los enlaces antiguos siguen funcionando.

## 1.3 (update / actualización) · Fewer questions about 3D models, fixes / Menos preguntas sobre modelos 3D, arreglos

### English

- **Fewer questions about 3D models**: when you join a room with 3D models and animations, the launcher only asks to download them if some aren't on your PC yet, and the size it shows is what will really download. Before, it asked every time, even when the models were all yours or already downloaded.
- **Rematch after an async match**: if the player who created an async room left it while nobody else was there, pressing Rematch at the end of the match could leave your game waiting forever. Now whoever presses Rematch takes the room over.
- **Bigger mod sets**: a server now takes stamps and avatars up to 24 MB in all when you bring them to a room. Before, sets over 8 MB failed with an unclear error.

### Español

- **Menos preguntas sobre modelos 3D**: al entrar en una sala con modelos 3D y animaciones, el lanzador solo pregunta si quieres descargarlos cuando alguno aún no está en tu PC, y el tamaño que muestra es lo que de verdad se descarga. Antes preguntaba siempre, aunque los modelos fueran todos tuyos o ya estuvieran descargados.
- **Revancha tras una partida asíncrona**: si quien creó una sala asíncrona la dejaba sin nadie más dentro, pulsar Revancha al final de la partida podía dejar tu juego esperando para siempre. Ahora quien pulsa Revancha se queda con la sala.
- **Mods más grandes**: un servidor acepta ahora stickers y avatares de hasta 24 MB en total cuando los llevas a una sala. Antes, los de más de 8 MB fallaban con un error poco claro.

## 1.3 (update / actualización) · Edited mods reach the room / Los mods editados llegan a la sala

### English

- **Edited stamps and avatars reach the room**: if you leave a room, change a stamp's message or an image and come back within 2 minutes, the room now gets your new version. Before, it kept the old one and the launcher asked you to download it, undoing your change.

### Español

- **Los stickers y avatares editados llegan a la sala**: si sales de una sala, cambias el mensaje de un sticker o una imagen y vuelves antes de 2 minutos, la sala recibe tu versión nueva. Antes se quedaba con la antigua y el lanzador te pedía descargarla, deshaciendo tu cambio.

## 1.3 (update / actualización) · Discord Rich Presence, invites and each player's mods / Discord Rich Presence, invitaciones y los mods de cada jugador

### English

- **Discord Rich Presence**: while the game is open from the launcher, your Discord friends see "Playing CRIMESIGHT Revival" and what you're doing: in the menus, in a room (with how many players) or in a match and which turn. Your role is never shown. It needs the Discord app open on your PC, and you can turn it off in Mods > Settings > Discord Rich Presence.
- **Discord invites**: while your room waits for players, use "Invite to CRIMESIGHT Revival" from the + button in any Discord chat. When your friend accepts, their launcher joins your server, downloads your room's mods without asking and opens the game. Once they're on the home screen, the game shows its own Match Invitation window, the same one a Steam invite shows, and they click Join. Their launcher needs to be open, or Discord opens it on Windows. If they're already playing on another server, or the game is open without the launcher, their launcher asks them to finish first.
- **Mods leave with their player**: on a community server, a player's stamps, avatars and 3D models are removed 2 minutes after they leave, unless they still have a seat in a match that hasn't ended. Before, everyone's mods stayed until the server was empty, so a busy server could fill up and ignore the mods of players who joined later.
- **Changed mods replace your old ones**: if you change your stamps or avatars and join again, the server swaps your old ones for the new ones instead of keeping both.

### Español

- **Discord Rich Presence**: mientras el juego está abierto desde el lanzador, tus amigos de Discord ven «Jugando a CRIMESIGHT Revival» y qué haces: en los menús, en una sala (con cuántos jugadores) o en una partida y en qué turno. Tu rol nunca se muestra. Necesita la app de Discord abierta en tu PC, y puedes desactivarlo en Mods > Ajustes > Discord Rich Presence.
- **Invitaciones de Discord**: mientras tu sala espera jugadores, usa «Invitar a CRIMESIGHT Revival» desde el botón + de cualquier chat de Discord. Cuando tu amigo acepta, su lanzador entra en tu servidor, descarga los mods de tu sala sin preguntar y abre el juego. Al llegar a la pantalla principal, el juego muestra su propia ventana de invitación a la partida, la misma que una invitación de Steam, y solo tiene que aceptarla. Su lanzador tiene que estar abierto, o en Windows Discord lo abre. Si ya está jugando en otro servidor, o tiene el juego abierto sin el lanzador, su lanzador le pide que termine primero.
- **Los mods se van con su jugador**: en un servidor de la comunidad, los stickers, avatares y modelos 3D de un jugador se quitan 2 minutos después de que se va, salvo que aún tenga sitio en una partida que no ha terminado. Antes, los mods de todos se quedaban hasta que el servidor se vaciaba, así que un servidor con mucha gente podía llenarse e ignorar los mods de quien entraba después.
- **Los mods que cambias sustituyen a los antiguos**: si cambias tus stickers o avatares y vuelves a entrar, el servidor cambia los antiguos por los nuevos en vez de guardar los dos.

## 1.3 (update / actualización) · Mods kept in async matches / Mods guardados en partidas asíncronas

### English

- **Mods stay while an async match is going**: the server no longer removes players' stamps, avatars and 3D models while everyone is away from an async match. When you come back, the other players' avatars, stamps and characters are still there, even if they haven't come back yet.

### Español

- **Los mods se quedan mientras sigue una partida asíncrona**: el servidor ya no quita los stickers, avatares y modelos 3D de los jugadores mientras todos están fuera de una partida asíncrona. Cuando vuelves, los avatares, stickers y personajes de los demás siguen ahí, aunque ellos aún no hayan vuelto.

## 1.3 (update / actualización) · Async matches and controller menus / Partidas asíncronas y menús con mando

### English

- **Async matches**: on a community server, tick "Async match" when you create a room. Nobody has to play in one sitting: everyone sends their commands when they have time, and the match waits for them. No AI takes your role while you're away.
  - "Leave for now", next to "Forfeit" in System Settings, takes you back to the home screen. It doesn't count as a loss.
  - Your async matches are listed first in Room Selection, marked "Your turn" when they're waiting for you. Pointing at one shows its players, who it's waiting for and the time left. Click it to go back in.
  - Each turn, a side has 3 days to send its commands, or it forfeits. You can be in up to 5 async matches at once.
  - To forfeit from Room Selection, right-click the match (Y on a controller). This works when you're alone on your side.
  - Back on the home screen, the game tells you which matches are waiting for you and how the ones that ended while you were away went.
  - Hosting from the launcher ("Host a game", "Play solo") has no async matches, because the server has to stay on for days.
- **Discord pings**: on servers that have them, "Link Discord" appears in the launcher's Custom server panel. Once you've linked your account, the server mentions you on its Discord channel when an async match is waiting for you and when one ends.
- **Who's in a room**: in Room Selection, pointing at a room that's waiting for players shows who's in it.
- **Controller in menus and windows**: each button you can press shows your controller's icon right in front of its text. These windows now work with a controller too: a teammate's forfeit vote, a guest's stamps and avatars, Character Selection and quitting the game. The D-pad icons for switching characters stay at the ends of the character row.
- **Revival Guide**: new topic, "Async matches".

### Español

- **Partidas asíncronas**: en un servidor de la comunidad, marca «Partida asíncrona» al crear la sala. Nadie tiene que jugar de una sentada: cada uno manda sus órdenes cuando tiene tiempo, y la partida le espera. Ninguna IA ocupa tu papel mientras no estás.
  - «Salir por ahora», junto a «Penalización» en los Ajustes del sistema, te devuelve a la pantalla de inicio. No cuenta como derrota.
  - Tus partidas asíncronas salen las primeras en Selección de sala, con «Tu turno» cuando te esperan. Al señalar una ves sus jugadores, a quién espera y el tiempo que queda. Púlsala para volver.
  - En cada turno, un bando tiene 3 días para mandar sus órdenes, o se rinde. Puedes estar en hasta 5 partidas asíncronas a la vez.
  - Para rendirte desde Selección de sala, haz clic derecho en la partida (Y con el mando). Funciona cuando estás solo en tu bando.
  - Al volver a la pantalla de inicio, el juego te dice qué partidas te esperan y cómo acabaron las que terminaron mientras no estabas.
  - Al jugar desde el lanzador («Ser anfitrión», «Jugar solo») no hay partidas asíncronas, porque el servidor tiene que estar encendido durante días.
- **Avisos por Discord**: en los servidores que los tienen, aparece «Vincular Discord» en el panel de Servidor propio del lanzador. Cuando vinculas tu cuenta, el servidor te menciona en su canal de Discord cuando una partida asíncrona te espera y cuando acaba una.
- **Quién está en una sala**: en Selección de sala, al señalar una sala que espera jugadores ves quién está en ella.
- **Mando en menús y ventanas**: cada botón que puedes pulsar enseña el icono de tu mando justo delante de su texto. Estas ventanas ahora también funcionan con mando: la votación de rendición de tu compañero, los stickers y avatares de un invitado, Selección de personajes y salir del juego. Los iconos de la cruceta para cambiar de personaje se quedan en los extremos de la fila de personajes.
- **Guía Revival**: tema nuevo, «Partidas asíncronas».

## 1.3 (update / actualización) · Revival Guide update / Guía Revival al día

### English

- **The Revival Guide opens on its first topic**: like the Tutorial list, the guide now opens with "What is Revival?" already selected instead of an empty page.
- **Up to date with what Revival has now**:
  - New topic, "3D models and characters": skins, animations, new characters and Character Selection.
  - "Forfeiting and leaving a match" explains how to rejoin a match after your game closes.
  - "Launcher" covers "Your progress", "Reset profile" and "Reopen game".
  - "Room settings" adds "Reveal Partner (Detective Team)", and "Mods" and "Custom scenarios" follow the new Mods tabs.
- **Easier to read**: every page uses the same text size, with a small gap between bullets. Topics that fit on one page no longer show "1/1".
- **Page arrows**: the arrows play the game's hover and click sounds, like its other buttons.

### Español

- **La Guía Revival se abre en su primer tema**: como la lista del Tutorial, la guía se abre con «¿Qué es Revival?» ya elegido en vez de una página vacía.
- **Al día con lo que tiene Revival ahora**:
  - Tema nuevo, «Modelos 3D y personajes»: skins, animaciones, personajes nuevos y Selección de personajes.
  - «Rendirse y salir de una partida» explica cómo volver a una partida si se te cierra el juego.
  - «Lanzador» incluye «Tu progreso», «Reiniciar perfil» y «Reabrir el juego».
  - «Ajustes de la sala» añade «Revelar compañero (equipo detective)», y «Mods» y «Escenarios propios» siguen las pestañas nuevas del menú de Mods.
- **Más fácil de leer**: todas las páginas usan el mismo tamaño de letra, con un pequeño espacio entre puntos. Los temas que caben en una página ya no muestran «1/1».
- **Flechas de página**: las flechas suenan como los demás botones del juego al pasar el ratón y al pulsarlas.

## 1.3 (update / actualización) · Irene's orders / Órdenes de Irene

### English

- **Irene no longer always beats the detectives**: when Irene and Sherlock or Watson order the same character, which order runs is now drawn at random, as it is between Sherlock and Watson. When Irene's order wins, the detectives still aren't told. Moriarty's orders still win over everyone's.

### Español

- **Irene ya no gana siempre a los detectives**: cuando Irene y Sherlock o Watson dan órdenes al mismo personaje, ahora se sortea qué orden se cumple, como entre Sherlock y Watson. Cuando gana la orden de Irene, los detectives siguen sin enterarse. Las órdenes de Moriarty siguen ganando a las de todos.

## 1.3 (update / actualización) · New rooms on Random / Salas nuevas en Aleatorio

### English

- **New rooms start on "Random"**: when you create a room, "Random" is selected in the scenario list. A scenario is only drawn when the match starts.
- **Test stage only while testing**: "Test Stage (CSR)" only appears in the room's scenario list after you click "Quick test" in the Scenario Creator. After "Stop testing" it disappears again.

### Español

- **Las salas nuevas empiezan en «Aleatorio»**: al crear una sala, «Aleatorio» queda elegido en la lista de escenarios. El escenario solo se sortea cuando empieza la partida.
- **El escenario de pruebas, solo mientras pruebas**: «Escenario de pruebas (CSR)» solo aparece en la lista de escenarios de la sala después de pulsar «Prueba rápida» en el Creador de escenarios. Después de «Dejar de probar» vuelve a desaparecer.

## 1.3 (update / actualización) · Messages in your language / Mensajes en tu idioma

### English

- **Messages in your language**: some errors and notices only appeared in Spanish. They now appear in your language, like the rest of the launcher. This covers the game not starting, the Scenario Creator, installing mods and setting up the game.
- **Server messages in the game**: "Unknown account" and the message when you contact support from the game also appear in your language.
- **Skeletons for Blender**: the small mesh you delete after importing a skeleton is now called "CSR_delete_this_mesh". The skeletons in your models folder are made again the next time you open the game.
- **Same words as the game**: the launcher and the Revival Guide now use the game's own words in every language: for the villain and the target (the match log said "The victim has been killed"), the Traitor, matches and the host.

### Español

- **Mensajes en tu idioma**: algunos errores y avisos solo salían en español. Ahora salen en el idioma de cada jugador, como el resto del lanzador. Son los de cuando el juego no arranca, el Creador de escenarios, la instalación de mods y la preparación del juego.
- **Mensajes del servidor en el juego**: «Cuenta desconocida» y el mensaje al contactar con soporte desde el juego también salen en el idioma de cada jugador.
- **Esqueletos para Blender**: la malla pequeña que borras después de importar un esqueleto ahora se llama «CSR_delete_this_mesh». Los esqueletos de tu carpeta de modelos se vuelven a crear la próxima vez que abras el juego.
- **Las mismas palabras que el juego**: el lanzador y la Guía de Revival usan las palabras del propio juego en todos los idiomas: para el asesino y el objetivo (el registro de la partida decía «La víctima ha muerto»), el Traidor, las partidas y el anfitrión.

## 1.3 (update / actualización) · Reset profile and Mods menu / Reiniciar perfil y menú de Mods

### English

- **Reset profile** (in "Your progress"): start from zero, with no matches, wins or points. Servers and friends' PCs drop your old profile the next time they sync with you, so it never comes back. It can't be undone.
- **A tidier Mods menu**: its tabs are now Settings, Stamps & avatars, and Models. The custom cursor is in Settings, and stamps and avatars each have their own switch.
- **Solo points**: as Irene or Watson, your AI teammate plays on Hard to help you, but that no longer makes the win count as a Hard win. The level of the AIs on the other side counts.
- **Transparent 3D models**: glass, lenses and other see-through parts of `.fbx` models stay see-through in the game.
- **Character Selection**: models without a skeleton now show properly in the preview (the camera used to end up inside the model).
- **Profile**: Watson's points total lines up like the other roles'.

### Español

- **Reiniciar perfil** (en «Tu progreso»): empieza de cero, sin partidas, victorias ni puntos. Los servidores y los PC de tus amigos descartan tu perfil antiguo la próxima vez que se sincronizan contigo, así que no vuelve nunca. No se puede deshacer.
- **El menú de Mods, más ordenado**: sus pestañas ahora son Ajustes, Stickers y avatares, y Modelos. El cursor propio está en Ajustes, y los stickers y los avatares tienen cada uno su interruptor.
- **Puntos en solitario**: jugando como Irene o Watson, tu compañero IA juega en Difícil para ayudarte, pero ya no hace que la victoria cuente como de Difícil. Cuenta el nivel de las IA del otro bando.
- **Modelos 3D transparentes**: el cristal, las lentes y otras partes transparentes de los modelos `.fbx` se ven transparentes en el juego.
- **Selección de personajes**: los modelos sin esqueleto ya se ven bien en la vista previa (antes la cámara quedaba dentro del modelo).
- **Perfil**: los puntos totales de Watson quedan alineados como los de los demás papeles.

## 1.3 (update / actualización) · New characters and Character selector / Personajes nuevos y Selector de personajes

### English

- **Every model can be a new character** (Mods > Models > New characters) instead of always replacing one:
  - It joins the draw of every match with the same chance as the originals: each match picks 6 of the enabled characters, in any combination. So mods no longer clash with each other.
  - Give it a name, an image (for the portraits, inside the shape of the game's ones; without one, a silhouette), lines for each situation and which game character it takes its animations from ("Animations of"), or your own. It plays like the character whose place it takes.
  - To have a model always replace a character (a skin), the usual list is still there.
- **Character selector**: a new button in the game's waiting room. You see every character in the room with its image, its name and its 3D model spinning, and tick who can appear (at least 6). The host decides for their room and it's saved for next time; everyone else sees it without being able to change it.
- **New characters in the room**: they're shared with the room just like models.
- **Images in dialogues**: their dialogues show their image, whole and fitted to the frame. You can set one image for when they're worried and another for when they're attacked (the faces the game uses in those lines), or one for any single line.
- **Skipping dialogue**: skipping a dialogue in a scene (like the end-of-match ones) now plays the rest of the scene at once instead of sitting a few seconds on a black screen.

### Español

- **Cada modelo puede ser un personaje nuevo** (Mods > Modelos > Personajes nuevos), en vez de sustituir siempre a uno:
  - Entra en el sorteo de cada partida con la misma probabilidad que los originales: cada partida salen 6 de los personajes activados, en cualquier combinación. Así varios mods ya no se pisan entre ellos.
  - Le pones nombre, imagen (para los retratos, dentro de la forma de los del juego; sin imagen, una silueta), frases para cada situación y de qué personaje del juego toma las animaciones («Animaciones de»), o las tuyas propias. Juega como el personaje cuyo sitio ocupa.
  - Para que un modelo sustituya siempre a un personaje (una skin), sigue estando la lista de siempre.
- **Selector de personajes**: botón nuevo en la sala de espera del juego. Ves a todos los personajes de la sala con su imagen, su nombre y su modelo 3D girando, y marcas quién puede salir (mínimo 6). Lo decide el anfitrión para su sala y se guarda para la próxima vez; los demás lo ven sin poder cambiarlo.
- **Personajes nuevos en la sala**: se comparten con la sala igual que los modelos.
- **Imágenes en los diálogos**: sus diálogos llevan su imagen, entera y ajustada al recuadro. Puedes poner una imagen para cuando está preocupado y otra para cuando le atacan (las caras que pone el juego en esas frases), o una para cualquier frase.
- **Saltar diálogos**: al omitir un diálogo de una escena (como las del final de la partida), el resto de la escena pasa al momento en vez de quedarse unos segundos en negro.

## 1.3 (update / actualización) · Shared 3D models in the room / Modelos 3D compartidos en la sala

### English

- **3D models and animations are shared with the room, like stamps**:
  - **Host**: whatever you've set in Mods > Models is seen by everyone in your room, and changes reach players already inside without restarting.
  - **Guests**: when you join, the room's models are downloaded (only the files you don't have) and your own models are set aside meanwhile; when you leave, yours come back and the downloads are deleted.
  - **Guest models**: they're offered to the host, who gets the prompt inside the game (with "Always accept"). If they accept, the files are sent and the whole room sees them on the characters the host hasn't changed (if they clash, the host wins). If the host answers late, they show up by themselves with the game already open.
  - **Safe files**: every file is fully checked before use (a real model, everything embedded, within size limits), so nobody can slip in a broken or huge file.

### Español

- **Los modelos 3D y las animaciones se comparten con la sala, como los stickers**:
  - **Anfitrión**: lo que tengas puesto en Mods > Modelos lo ve todo el mundo en tu sala, y los cambios llegan en caliente a quien ya esté dentro.
  - **Invitados**: al unirte se descargan los modelos de la sala (solo los archivos que no tengas) y tus propios modelos se apartan mientras dure; al salir vuelven los tuyos y lo descargado se borra.
  - **Modelos del invitado**: se ofrecen al anfitrión, al que le sale el aviso dentro del juego (con «Aceptar siempre»). Si acepta, se le envían y los ve toda la sala en los personajes que el anfitrión no haya cambiado (si chocan, manda el anfitrión). Si contesta tarde, aparecen solos con el juego ya abierto.
  - **Archivos seguros**: cada archivo se comprueba entero antes de usarlo (que sea un modelo de verdad, con todo dentro y sin pasarse de tamaño), así que nadie puede colar un archivo roto o gigante.

## 1.3 · Your own 3D models and animations / Modelos 3D y animaciones propios

### English

- **Give the characters your own 3D models** (Mods > Models, with BepInEx hot reload). Put a `.fbx` or `.glb` file in the models folder (or a subfolder with the model and its textures) and pick it in the character's list. Only you see it.
  - **Almost any humanoid works**: Mixamo, Ready Player Me, VRoid/VRM, VRChat/Unity, Blender, 3ds Max Biped, DAZ, Unreal or MMD. Its bones are recognised by name and the model is stood up, scaled to the character and put in its pose, even with another scale, other axes or an A pose.
  - **It keeps its proportions**: it gets its own skeleton, which copies the character's animations every frame, so it doesn't get distorted even with longer arms or legs. The shoulders follow the arms so they don't look square.
  - **Textures**: each material's colour texture, inside the `.fbx` or next to it (PNG, JPG, TGA, BMP, PSD…).
  - **Formats**: reads binary and text FBX, including the old 6.1 ones Mixamo gives with "FBX for Unity".
  - **Reference skeletons**: for a perfect fit, the game leaves each character's skeleton (bones only) in the `esqueletos` folder to build the model on in Blender. The folder's `README.txt` explains it.
  - **Limits**: animals, busts and models without a skeleton can't be used (Mixamo rigs a mesh for free). Hair and skirts are rigid.
- **Your own animations**: in the same tab, replace each character's idle, walk or run with your own animation (`.fbx` or `.glb`, e.g. from Mixamo with "Without Skin" and "In Place") from the `animaciones` folder. It fits itself to the skeleton and works with the game's models and with yours.

### Español

- **Pon tus propios modelos 3D a los personajes** (Mods > Modelos, con la recarga en caliente de BepInEx). Mete un archivo `.fbx` o `.glb` en la carpeta de modelos (o una subcarpeta con el modelo y sus texturas) y elígelo en la lista del personaje. Solo lo ves tú.
  - **Vale casi cualquier humanoide**: Mixamo, Ready Player Me, VRoid/VRM, VRChat/Unity, Blender, Biped de 3ds Max, DAZ, Unreal o MMD. Sus huesos se reconocen por el nombre y el modelo se pone de pie, a la altura del personaje y en su postura, aunque venga en otra escala, con otros ejes o en postura A.
  - **Conserva sus proporciones**: lleva su propio esqueleto, que copia en cada fotograma las animaciones del personaje, así que no se deforma aunque tenga los brazos o las piernas más largos. Los hombros acompañan a los brazos para que no queden cuadrados.
  - **Texturas**: la de color de cada material, dentro del `.fbx` o junto a él (PNG, JPG, TGA, BMP, PSD…).
  - **Formatos**: lee FBX binarios y de texto, también los antiguos 6.1 que da Mixamo con «FBX for Unity».
  - **Esqueletos de referencia**: para que encaje perfecto, el juego deja en la carpeta `esqueletos` el esqueleto de cada personaje (solo los huesos) para hacer el modelo encima en Blender. El `README.txt` de la carpeta lo explica.
  - **Límites**: los animales, los bustos y los modelos sin esqueleto no se pueden poner (a una malla sin esqueleto se le puede poner gratis en Mixamo). El pelo y las faldas van rígidos.
- **Animaciones propias**: en la misma pestaña, cambia el reposo, el andar o el correr de cada personaje por una animación tuya (`.fbx` o `.glb`, por ejemplo de Mixamo con «Without Skin» e «In Place») de la carpeta `animaciones`. Se adapta sola a su esqueleto y funciona con los modelos del juego y con los tuyos.

## 1.2 · Expert and Nightmare AI / IA Experto y Pesadilla

### English

- **New AI difficulty: Expert** (above Hard; you pick it in the room, with the window below or by kicking the AI). It plays with the same information a person would have, no cheating, but thinks harder:
  - **Sherlock / Watson**: sharper suspicion (running without Sherlock's order gives it away, since characters acting on their own never run; so do overridden orders, getting close to possible targets and carrying a weapon). They move the clear suspect away from every possible target first, never bring them back to the group, and go all-in on protection in the last turns.
  - **Moriarty**: predicts Sherlock's orders and doesn't give its villain orders that would clash and give it away. If its villain is already the main suspect, it lies low and makes an innocent run towards another possible target to frame them. In the last turns it hunts for the kill using that prediction, and on the final one it goes for it.
  - **Irene**: lures witnesses towards hazards and, if there's nothing better, frames an innocent.
  - Beating the Expert AI gives 1000 points. Playing solo as Irene or Watson against Expert rivals, your AI partner is Expert too.
- **New difficulty: Nightmare** (after Expert in the cycle). It's the Expert AI, but it learns from your previous matches on that server, like an opponent who has already played against you:
  - **Against your Moriarty**: it learns what gives your villain away (whether it tends to run, search, get close to possible targets…) by comparing it with how innocents move, and on which turns you usually strike; on those turns it goes all-in on protection.
  - **Against your Sherlock or Watson**: it learns whether you fall for decoys (whether you accuse the innocent who ran) and whether you watch the villain with your orders. If you fall for them, Moriarty uses decoys almost always; if not, hardly ever, and it hides its villain earlier if you watch it. It also hunts for the kill from four turns before the end.
  - It needs at least 3 of your matches in that role; until then it plays like Expert, a bit more aggressive. Beating it gives 1200 points.
- **Pick the AI difficulty from a window** (with the BepInEx plugin): in the room, clicking "Kick" on an AI opens a window with all five difficulties in view (hover to see what each one does), the option to apply it to every AI in the room and to free the seat. Works with mouse, controller and Esc to cancel. Without the plugin, kicking still cycles the difficulty like before.
- **Mixed-up stamps in the room when another player joins with mods**: when their stamps arrived, your room stamp wheel (usually closed) kept the old positions, so using "your" stamp showed someone else's until the match started. Now closed wheels are recalculated too and, just in case, each wheel when it opens.
- **The plugin's windows** (guests' mods prompt and AI difficulty) are copies of the game's own windows (green title band, paper, frame and chevron buttons that light up the same way on hover); only their texts and buttons change. The chosen option is amber, like "Start match".
- **Match records**: the server saves what happens in each match (who played each role, every turn's orders, the murder and the accusations) in its data folder, under `match_logs`. It stays on the host's PC and it's what the Nightmare difficulty learns from.
- **The server no longer closes on its own after a match**: the launcher checked whether the game was still open and, if Windows was slow to answer (it happens with a busy PC), assumed it was closed and ended the session. Now it checks again before closing anything.

### Español

- **Nueva dificultad de la IA: Experto** (por encima de Difícil; se elige en la sala, con la ventana de abajo o expulsando a la IA). Juega con lo mismo que vería una persona, sin trampas, pero piensa más:
  - **Sherlock / Watson**: sospechan con más criterio (correr sin que lo mande Sherlock delata, porque quien va por su cuenta nunca corre; también las órdenes pisadas, acercarse a los posibles objetivos y llevar arma). Alejan primero al sospechoso claro de todos los posibles objetivos, nunca lo acercan al grupo, y en los últimos turnos lo dan todo por proteger.
  - **Moriarty**: prevé lo que va a ordenar Sherlock y no le da a su asesino órdenes que chocarían y le delatarían. Si su asesino ya es el principal sospechoso, se esconde y hace correr a un inocente hacia otro posible objetivo para que parezca el culpable. En los últimos turnos busca el asesinato con lo previsto, y en el último se la juega.
  - **Irene**: aparta testigos hacia los peligros y, si no hay nada mejor, hace parecer culpable a un inocente.
  - Ganar contra la IA Experta da 1000 puntos. En solitario con Irene o Watson, si los rivales son Expertos, tu compañero IA también lo es.
- **Nueva dificultad: Pesadilla** (después de Experto en el ciclo). Es la Experta, pero aprende de tus partidas anteriores en ese servidor, como haría un rival que ya ha jugado contra ti:
  - **Contra tu Moriarty**: aprende qué delata a tu asesino (si suele correr, registrar, acercarse a los posibles objetivos…) comparándolo con cómo se mueven los inocentes, y en qué turnos sueles atacar; en esos turnos lo da todo por proteger.
  - **Contra tu Sherlock o Watson**: aprende si te tragas los señuelos (si acusas al inocente que corrió) y si vigilas al asesino con tus órdenes. Si te los tragas, Moriarty usa señuelos casi siempre; si no, casi nunca, y esconde antes a su asesino si le vigilas. Además busca el asesinato desde cuatro turnos antes del final.
  - Necesita al menos 3 partidas tuyas en ese papel; hasta entonces juega como Experta, algo más agresiva. Ganarle da 1200 puntos.
- **Elegir la dificultad de la IA con una ventana** (con el plugin de BepInEx): en la sala, al pulsar «Expulsar» sobre una IA sale una ventana con las cinco dificultades a la vista (al pasar el ratón explica qué hace cada una), la opción de aplicarla a todas las IA de la sala y la de dejar el hueco libre. Funciona con ratón, mando y Esc para cancelar. Sin el plugin, expulsar sigue cambiando la dificultad en ciclo como antes.
- **Stickers cruzados en la sala al unirse otro jugador con mods**: cuando llegaban sus stickers, tu rueda de la sala (que suele estar cerrada) se quedaba con las posiciones de antes y al usar «tu» sticker salía el de otro hasta empezar la partida. Ahora se recalculan también las ruedas cerradas y, por si acaso, cada rueda al abrirse.
- **Las ventanas del plugin** (aviso de mods de los invitados y dificultad de la IA) son una copia de las ventanas del propio juego (banda verde con el título, papel, recuadro y botones en chevrón, que se iluminan igual al pasar el ratón); solo cambian sus textos y botones. La opción elegida va en ámbar, como «Iniciar partida».
- **Registro de partidas**: el servidor guarda lo que pasa en cada partida (quién llevaba cada papel, las órdenes de cada turno, el asesinato y las acusaciones) en la carpeta de datos, en `match_logs`. Solo se queda en el PC de quien hace de servidor y es de donde aprende la dificultad Pesadilla.
- **El servidor ya no se cierra solo al acabar una partida**: el lanzador comprobaba si el juego seguía abierto y, si Windows tardaba en responder (pasa con el PC cargado), lo daba por cerrado y terminaba la sesión. Ahora vuelve a mirar antes de cerrar nada.

## 1.1 (update / actualización) · Irene, training and leaving matches / Irene, entrenamiento y salir de partidas

### English

- **Irene can now really direct an AI Moriarty** (solo: you're Irene and Moriarty is the AI). It didn't work before: the server stopped listening to your pings after the first order of the match and didn't recognise Irene's stamp. How it works:
  1. Put Irene's **"Here is your villain!"** stamp on a character. The AI Moriarty moves it this turn and answers "Understood". If the stamp doesn't land right on top, the nearest character counts.
  2. Right after, put Irene's **"Move"** ping on the floor where you want it to go. If you don't, Moriarty moves it its own way.
  3. You can do it with **two characters per turn**: stamp and "Move" for the first one, then the same for the second.
  4. **To kill**: stamp on the villain and "Move" on the target's tile. If the villain is armed and can get there this turn, it attacks. Make sure there are no witnesses: Moriarty does what you ask even if there are.
  5. If you don't give orders, Moriarty plays on its own and attacks when it can do it unseen (before, once you asked for two characters it never attacked).
  6. **"I'll command…"** on a character = Moriarty leaves it alone this turn.
- **Your teammate's replies**: when you direct it, only it answers (before, any AI answered with a random stamp).
- **Your AI teammate, "(Hard)"**: when playing solo as Irene or Watson it's called that in the match, which is how it plays. Back in the room it returns to its difficulty.
- **AI pings**: the AIs ping which characters they're going to move again, and respect your "I'll command…" for the whole match (they stopped after the first order).
- **Reply stamps**: the AIs answer your stamp with the same one ("Hello" → "Hello"). If it's a paid or modded one, with a random free one.
- **Solo training** (game menu): the game no longer closes when you start it, and Moriarty now moves the villain and kills, like in the original (nothing happened during the whole match before).
- **Leaving a match**: if you're the only person in the room (against AIs or in training), the match settings (the wrench) always have the **"Surrender"** button, with any role and from the first turn. It takes you to the results and back to the room (counts as a loss). With more people in the room it stays as in the original game: Moriarty only, from turn 4.
- **Avatars**: no more gaps in any frame. If the image is cut off on one side (like a bust's clothes), it's continued to the edge of the frame without distorting the face. Images no longer get holes when the "background" is removed. No need to add your avatars again.
- **Guests' stamps**: when you join a room with your own stamps, the launcher waits for the host to accept them before opening the game. Also, stamps cut from a sheet with a long file name got different ids in the room than on your PC and didn't show up. Before, you only saw the host's.
- **Leaving mid-match counts as a loss**: if someone closes the game, disconnects or surrenders, their side loses and the other one wins; the game shows the ending to everyone else. If the one who disappears is the host (closes the launcher or loses connection), the guests get the win recorded on their PC, as long as they still have internet.
- **Max. Turns**: the room settings have the original game's hidden option back, now from 1 to 99 turns (10 by default). Handy with custom scenarios and on big maps, where you need more time to explore.
- **Turn time**: now goes from **60 to 999 seconds** in any room (public rooms used to stop at 180), for anyone who wants to take it slow.
- **Custom cursor**: in the launcher, Mods → "Custom cursor": choose an image and it becomes the game's cursor (it's fitted to 32×32 and its background removed if it has no transparency). You can choose where it clicks (tip or centre), turn it on or off, and see which one you have. Only you see it and it needs the BepInEx plugin.
- **Controller: smoother cursor**: the left stick no longer moves the cursor in a "grid". The direction is exactly your thumb's (circles and fine diagonals work), with a round dead zone, and Windows mouse acceleration no longer bends it.
- **Controller: smoother camera**: the right stick moves the camera without stutter, in the stick's exact direction and faster the more you tilt it, just like the cursor. It eases in and out, and you can still change its speed (R3).
- **Guests' mods in the game**: when someone joins your room with their own stamps or avatars, the prompt to download them also shows up inside the game (before it was only in the launcher and went unnoticed). You can answer in either.
- **"Always accept" guests' mods**: from the prompt or in Mods → "Guests' mods", so they're added without asking every time.
- **Update notice with the launcher open**: it checks for a new version every half hour and, if there is one, a bell appears at the top. Click it to see what's new and update right away; if the game, a session or another launcher is open, it warns you and closes them first.
- **The server no longer closes on start if the game was already open**: it now tells you to close the game (the launcher opens it already connected). The credits line on the title screen can't bring the session down either if Windows won't let it touch the file.
- **"Access denied" when starting a session**: if the game's files were marked read-only (it happens when copying or restoring the game folder), the launcher clears that before touching them. If Windows still refuses, it tells you what to check instead of just closing the server.
- **Final vote**: the game no longer closes when it gets the same player's answer twice (it happened with an AI Sherlock and a human Watson or Irene).
- **Update notices**: they now show only what's new in each version, not the whole changelog.
- **Controller**:
  - The help bar shows the controller icons (it kept showing the keys before), with no repeated icons or odd colours.
  - With Steam Input, PlayStation and Switch controllers get their own icons: Revival asks Steam which controller it really is.
  - Start (Options / +) really presses "Commit Command".
  - The right stick scrolls lists in menus, in the room settings and in the Log.

### Español

- **Irene ya puede dirigir a Moriarty IA de verdad** (en solitario: tú eres Irene y Moriarty es la IA). Antes no funcionaba: el servidor dejaba de hacer caso a tus avisos después de la primera orden de la partida y no reconocía el sticker de Irene. Cómo se hace:
  1. Pon el sticker de Irene **«¡Aquí tienes a tu asesino!»** sobre un personaje. Moriarty IA lo mueve este turno y te contesta «Entendido». Si el sticker no cae justo encima, cuenta el personaje más cercano.
  2. Justo después, pon el ping de Irene **«Moverse»** en el suelo, donde quieras que vaya. Si no pones ninguno, Moriarty lo mueve a su manera.
  3. Puedes hacerlo con **dos personajes por turno**: sticker y «Moverse» para el primero, y luego lo mismo para el segundo.
  4. **Para matar**: sticker sobre el asesino y «Moverse» en la casilla del objetivo. Si el asesino lleva arma y llega este turno, ataca. Asegúrate de que no hay testigos: Moriarty hace lo que le pides aunque los haya.
  5. Si no le das órdenes, Moriarty juega solo y ataca cuando puede hacerlo sin que le vean (antes, si le pedías dos personajes, ya no atacaba nunca).
  6. **«Yo controlaré a…»** sobre un personaje = Moriarty no lo toca este turno.
- **Respuestas de tu compañero**: cuando lo diriges, solo contesta él (antes contestaba cualquier IA con un sticker al azar).
- **Tu compañero IA, «(Difícil)»**: en solitario con Irene o Watson se llama así en la partida, que es como juega. En la sala vuelve a su dificultad.
- **Pings de las IA**: ya vuelven a avisarte de qué personajes van a mover y a hacer caso de tus «Yo controlaré a…» durante toda la partida (dejaban de hacerlo tras la primera orden).
- **Stickers de respuesta**: las IA contestan a tu sticker con el mismo («Hola» → «Hola»). Si es uno de pago o de un mod, con uno gratuito al azar.
- **Entrenamiento en solitario** (menú del juego): ya no se cierra el juego al empezarlo, y Moriarty mueve al asesino y mata, como en el original (antes no pasaba nada en toda la partida).
- **Salir de una partida**: si eres la única persona de la sala (contra IAs o en el entrenamiento), en los ajustes de la partida (la llave inglesa) está siempre el botón **«Rendirse»**, con cualquier papel y desde el primer turno. Te lleva a los resultados y de vuelta a la sala (cuenta como derrota). Con más personas en la sala sigue como en el juego original: solo Moriarty y desde el turno 4.
- **Avatares**: ya no quedan huecos en ningún marco. Si la imagen se corta por un lado (como la ropa de un busto), se continúa hasta el borde del marco sin deformar la cara. Las imágenes ya no se agujerean al quitar el «fondo». No hace falta volver a añadir los avatares.
- **Stickers de los invitados**: al unirte a una sala con tus propios stickers, el lanzador espera a que el anfitrión los acepte antes de abrir el juego. Además, los stickers sacados de una lámina con nombre largo recibían en la sala otros ids que en tu PC y no salían. Antes solo veías los del anfitrión.
- **Salir a mitad de partida cuenta como derrota**: si alguien cierra el juego, se desconecta o se rinde, pierde su bando y gana el otro; a los demás el juego les enseña el final. Si el que desaparece es el anfitrión (cierra el lanzador o se queda sin conexión), los invitados se apuntan la victoria en su PC, siempre que ellos sí tengan internet.
- **Máximo de turnos**: en los ajustes de la sala vuelve a estar el ajuste escondido del juego original, ahora de 1 a 99 turnos (por defecto 10). Útil con escenarios propios y en mapas grandes, donde hace falta más tiempo para explorar.
- **Tiempo por turno**: ahora va de **60 a 999 segundos** en cualquier sala (antes, en las públicas, el máximo era 180), por si quieres jugar con calma.
- **Cursor propio**: en el lanzador, Mods → «Cursor propio»: eliges una imagen y será el cursor del juego (se ajusta sola a 32×32 y se le quita el fondo si no tiene transparencia). Puedes elegir dónde hace clic (punta o centro), activarlo o desactivarlo, y ver cuál tienes puesto. Solo lo ves tú y necesita el plugin de BepInEx.
- **Mando: cursor más suave**: el stick izquierdo ya no mueve el cursor «a cuadros». La dirección es exactamente la del dedo (se pueden hacer círculos y diagonales finas), con una zona muerta redonda, y la aceleración del ratón de Windows ya no lo tuerce.
- **Mando: cámara más suave**: el stick derecho mueve la cámara sin tirones, en la dirección exacta del stick y más rápido cuanto más lo inclinas, igual que el cursor. Arranca y frena con suavidad, y la velocidad (R3) se sigue pudiendo cambiar.
- **Mods de los invitados en el juego**: cuando alguien entra en tu sala con sus stickers o avatares, el aviso para descargarlos sale también dentro del juego (antes solo en el lanzador y pasaba desapercibido). Puedes contestar en cualquiera de los dos.
- **«Aceptar siempre» los mods de los invitados**: en el aviso o en Mods → «Mods de los invitados». Así se añaden sin preguntar cada vez.
- **Aviso de actualización con el lanzador abierto**: cada media hora mira si hay versión nueva y, si la hay, aparece una campana arriba. Al pulsarla ves las novedades y puedes actualizar al momento; si el juego, una sesión u otro lanzador están abiertos, te avisa y los cierra antes de actualizar.
- **El servidor ya no se cierra al empezar si el juego estaba abierto**: ahora te dice que cierres el juego (el lanzador lo abre ya conectado). La línea de créditos de la pantalla de título tampoco puede tumbar la sesión si Windows no deja tocar el archivo.
- **«Acceso denegado» al empezar una sesión**: si los archivos del juego estaban marcados como de solo lectura (pasa al copiar o restaurar la carpeta del juego), el lanzador les quita esa marca antes de tocarlos. Si Windows sigue sin dejar, te explica qué revisar en vez de cerrar el servidor sin más.
- **Votación final**: el juego ya no se cierra cuando le llega dos veces la respuesta de un jugador (pasaba con Sherlock IA y Watson o Irene humanos).
- **Avisos de actualización**: ahora enseñan solo lo nuevo de cada versión, no todo el registro de cambios.
- **Mando**:
  - La barra de ayuda enseña los iconos del mando (antes seguía enseñando las teclas), sin iconos repetidos ni colores raros.
  - Con Steam Input, los mandos de PlayStation y Switch salen con sus propios iconos: Revival le pregunta a Steam qué mando es de verdad.
  - Start (Options / +) pulsa «Finalizar turno» de verdad.
  - El stick derecho desplaza las listas en los menús, en los ajustes de la sala y en el Registro.

## 1.1 · Scenario creator / Creador de escenarios

### English

- **Scenario creator** (Mods → Scenario creator): rearrange the rooms of one of the game's scenarios and save it as a new one. It shows up in the game's scenario list with its name; the originals are never changed. Needs hot reload.
- **Sharing scenarios**: export and import scenarios as `.csrstage` files, and turn on or off the ones you want (up to 20 at once).
- **Scenarios in the room**: everyone gets the host's scenarios. The match doesn't start until everyone has the selected one.
- **AI replies**: the AI players answer your stamps with a random one.
- **You can play with a controller** (Xbox, DualSense, DualShock, Switch, Steam Deck…): left stick for the cursor, A/B to click, right stick, triggers and bumpers for the camera, and Start to commit your turn. The help bar shows your controller's buttons (Xbox, PlayStation or Switch). With rumble: when you select a character and give an order, a heartbeat when the villain and someone else are left alone (until they talk, or until the blow if it's an execution) and when Sherlock makes his deduction. Needs hot reload.
- **Custom avatars**: they're no longer cut into a circle; they fill the frame and take the shape of the frame you pick in the game. Avatars you had already imported need to be added again.
- **Watson**: now discovers a piece of furniture with food every turn, like in the original game.
- **"I'll control…"**: if you ping that you're taking a character, the AI on your side leaves it to you and answers "Understood". Irene can now play with an AI Moriarty without it overriding her orders.
- **Pings from your AI teammates**: they ping which characters they're going to move each turn.
- **Irene**: sees where all the food is from the start, as she says at the beginning.
- **Solo with Irene or Watson** (you against AIs): your AI teammate plays on "Hard" and you can direct it:
  - Irene: "Here is your villain!" on a character, then a ping on the floor ("Move") = Moriarty takes that character there (up to two per turn). If it's the armed villain and you send it to the target's tile, it attacks.
  - Watson: "I suspect they are the villain" on someone = Sherlock moves everyone in their room away from them; "I don't think they are the villain" = forgets it.
- **Walking through the void**: after playing a custom scenario, characters can no longer walk through the void in the next one.
- **Frozen turn**: fixed a bug in the game itself that sometimes left the villain walking endlessly and froze the turn.
- **Updates**: the launcher no longer updates by itself; it shows you what's new and you decide when.

### Español

- **Creador de escenarios** (Mods → Creador de escenarios): recoloca las habitaciones de un escenario del juego y guárdalo como uno nuevo. Aparece en la lista de escenarios del juego con su nombre; los originales no se tocan. Necesita la recarga en caliente.
- **Compartir escenarios**: exporta e importa escenarios como archivos `.csrstage`, y activa o desactiva los que quieras (hasta 20 a la vez).
- **Escenarios en la sala**: todos reciben los escenarios del anfitrión. La partida no empieza hasta que todos tienen el escenario elegido.
- **Respuestas de la IA**: las IA contestan a tus stickers con otro al azar.
- **Se puede jugar con mando** (Xbox, DualSense, DualShock, Switch, Steam Deck…): stick izquierdo para el cursor, A/B para hacer clic, stick derecho, gatillos y bumpers para la cámara, y Start para finalizar el turno. La barra de ayuda muestra los botones de tu mando (Xbox, PlayStation o Switch). Con vibración: al elegir un personaje y darle una orden, un latido cuando el asesino y otro personaje se quedan a solas (hasta que hablan, o hasta el golpe si hay ejecución) y cuando Sherlock hace su deducción. Necesita la recarga en caliente.
- **Avatares personalizados**: ya no se recortan en un círculo; llenan el cuadro y toman la forma del marco que elijas en el juego. Los que ya tenías importados hay que volver a añadirlos.
- **Watson**: ya descubre cada turno un mueble con comida, como en el juego original.
- **«Yo controlaré a…»**: si avisas con un ping de que llevas un personaje, la IA de tu bando lo deja y te contesta «Entendido». Irene ya puede jugar con un Moriarty IA sin que le pise las órdenes.
- **Pings de tus compañeros IA**: te avisan con un ping de qué personajes van a mover cada turno.
- **Irene**: ve dónde está toda la comida desde el principio, como dice ella al empezar.
- **En solitario con Irene o Watson** (tú contra IAs): tu compañero IA juega en «Difícil» y puedes dirigirlo:
  - Irene: «¡Aquí tienes a tu asesino!» sobre un personaje y luego un ping en el suelo («Moverse») = Moriarty lleva a ese personaje allí (hasta dos por turno). Si es el asesino armado y lo mandas a la casilla del objetivo, ataca.
  - Watson: «Sospecho que es el asesino» sobre alguien = Sherlock aparta de él a quien esté en su habitación; «No creo que sea el asesino» = lo olvida.
- **Andar por el vacío**: tras jugar un escenario personalizado, en el siguiente los personajes ya no pueden andar por el vacío.
- **Turno colgado**: arreglado un fallo del propio juego que a veces dejaba al asesino andando sin parar y colgaba el turno.
- **Actualizaciones**: el lanzador ya no se actualiza solo; te enseña las novedades y tú decides cuándo.

## 1.0 · First public version / Primera versión pública

### English

- **First public version**: matches solo or with friends, AI for all four roles, local progress, and stamp and avatar mods.

### Español

- **Primera versión pública**: partidas en solitario y con amigos, IA para los cuatro papeles, progreso local y mods de stickers y avatares.
