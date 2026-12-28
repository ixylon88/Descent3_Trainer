/* SPDX-License-Identifier: GPL-3.0-or-later */
/* Key, German (Windows-1252 byte escapes), English. */

#define D3_SHARP_S D3_SPELL("\xDF", "ss")
#define D3_QUOTE_OPEN D3_SPELL("\x84", "\xAB")
#define D3_QUOTE_CLOSE D3_SPELL("\x93", "\xBB")

D3_TEXT(ERROR_TITLE,
    "Descent 3 Editor - Fehler",
    "Descent 3 Editor - Error")
D3_TEXT(DIRTY,
    "\xC4nderungen noch nicht gespeichert.",
    "Unsaved changes.")
D3_TEXT(DISCARD_QUESTION,
    "Nicht gespeicherte \xC4nderungen verwerfen?",
    "Discard the unsaved changes?")
D3_TEXT(CHANGES,
    "\xC4nderungen",
    "Changes")
D3_TEXT(ENERGY_WEAPON,
    "Energiewaffe",
    "Energy weapon")
D3_TEXT(LIMIT_NOT_LOADED,
    "nicht geladen",
    "not loaded")
D3_TEXT(PRIMARY_MOD_HINT,
    "Sekund\xE4" "rwaffen als Prim\xE4" "rwaffen wie in Descent I und II.",
    "Secondary weapons as primaries, as in Descent I and II.")
D3_TEXT(LIMITS_HINT,
    "Schiffslimit f\xFCllt vorhandene Munitionswaffen auf. Max f\xFCllt eine Zeile.",
    "Ship limit fills owned weapons. Max fills a single row.")
D3_TEXT(LIMITS_MISSING_HINT,
    "Schiffslimit braucht Spieldaten f\xFCr das aktuelle Schiff. Max pro Zeile setzt bis dahin 65.535.",
    "Ship limit needs game data for the current ship. Until then, Max on each row sets 65,535.")
D3_TEXT(EFFECT_LONG_PENDING,
    "Beim Speichern: 1.000.000.000 s Restdauer",
    "On save: 1,000,000,000 s remaining")
D3_TEXT(EFFECT_OFF_PENDING,
    "Beim Speichern: inaktiv",
    "On save: inactive")
D3_TEXT(EFFECT_OFF,
    "Gespeichert: inaktiv",
    "Saved: inactive")
D3_TEXT(EFFECT_LONG,
    "Gespeichert: lange Restdauer",
    "Saved: long duration")
D3_TEXT(SAVED_PREFIX,
    "Gespeichert: ",
    "Saved: ")
D3_TEXT(REMAINING,
    " s Restdauer",
    " s remaining")
D3_TEXT(FILE_HEADING,
    "DATEI\r\n",
    "FILE\r\n")
D3_TEXT(PLAYER_LAYOUT,
    "\r\nhistorischer Spielerblock: 496 Byte\r\nSpieler: ",
    "\r\nhistorical player block: 496 bytes\r\nPlayer: ")
D3_TEXT(SHIP_LABEL,
    "\r\nSchiff: ",
    "\r\nShip: ")
D3_TEXT(ITEM_TYPES,
    "\r\nInventararten: ",
    "\r\nInventory types: ")
D3_TEXT(MEASURE_TYPES,
    " | Gegenma" D3_SHARP_S "nahmen: ",
    " | Countermeasures: ")
D3_TEXT(TYPE_SUFFIX,
    " Arten\r\n",
    " types\r\n")
D3_TEXT(NO_COUNTERMEASURE,
    "Keine Gegenma" D3_SHARP_S "nahme",
    "No countermeasure")
D3_TEXT(MISSING_SUFFIX,
    " (fehlt)",
    " (missing)")
D3_TEXT(INVENTORY_EMPTY,
    "Das Inventar ist leer.",
    "The inventory is empty.")
D3_TEXT(BOT_INFO,
    "Name, Funkmeldungen und Vorr\xE4te im gespeicherten Level. Mengen von 0 bis 127.",
    "Name, radio messages and supplies in the saved level. Counts range from 0 to 127.")
D3_TEXT(BOT_NO_DEFINITION,
    "Guide-Bot gesperrt. Im Spielstand fehlt eine eindeutige Guide-Bot-Definition. Vorhandene Daten bleiben unver\xE4" "ndert.",
    "Guide-Bot editing is locked. This save has no unique Guide-Bot definition. Existing data will be preserved.")
D3_TEXT(BOT_NO_SCRIPT,
    "Guide-Bot gesperrt. Kein unterst\xFC" "tzter Skriptbereich gefunden. Vorhandene Daten bleiben unver\xE4" "ndert.",
    "Guide-Bot editing is locked. No supported script section was found. Existing data will be preserved.")
D3_TEXT(BOT_UNVERIFIED,
    "Guide-Bot gesperrt. Bot, Spieler und Skriptdaten lassen sich nicht sicher zuordnen. Die Daten bleiben unver\xE4" "ndert.",
    "Guide-Bot editing is locked. The bot, player and script data could not be reliably linked. The data will be preserved.")
D3_TEXT(BOT_MULTIPLE,
    "Guide-Bot gesperrt. Mehrere passende Datens\xE4" "tze gefunden. Alle bleiben unver\xE4" "ndert.",
    "Guide-Bot editing is locked. More than one record matches. All records will be preserved.")
D3_TEXT(SUPPLY_NO_DEFINITION,
    "Gesperrt. Definition fehlt im Spielstand.",
    "Locked. No definition in this save.")
D3_TEXT(SUPPLY_AMBIGUOUS,
    "Gesperrt. Zuordnung nicht eindeutig.",
    "Locked. More than one match.")
D3_TEXT(EQUIPMENT_LOCKED,
    "Gesperrte Felder lassen sich nicht sicher zuordnen und bleiben unver\xE4" "ndert.",
    "Locked fields could not be matched reliably and will be left unchanged.")
D3_TEXT(LIMIT_NO_DEFINITION,
    "Definition fehlt",
    "Missing definition")
D3_TEXT(LIMIT_AMBIGUOUS,
    "Zuordnung unklar",
    "Multiple matches")
D3_TEXT(LIMIT_NO_PICKUP,
    "Aufsammelobjekt fehlt",
    "Missing pickup")
D3_TEXT(BOT_SHIELDS,
    "Gespeicherter Schildwert: ",
    "Saved shield value: ")
D3_TEXT(MAP_PREFIX,
    "Gespeichert sichtbar: ",
    "Saved map: ")
D3_TEXT(OF,
    " von ",
    " of ")
D3_TEXT(ROOM_SUFFIX,
    " Raumpl\xE4tzen.",
    " room slots visible.")
D3_TEXT(MAP_CHECK_HINT,
    "\r\nOhne Haken bleibt die Erkundung erhalten.",
    "\r\nCheck the box to reveal the entire map.")
D3_TEXT(NO_CHANGES,
    "Keine geplanten \xC4nderungen.",
    "No proposed changes.")
D3_TEXT(INVALID_PATH,
    "Ung\xFCltiger oder zu langer ANSI-Dateipfad.",
    "Invalid or excessively long ANSI file path.")
D3_TEXT(OUT_OF_MEMORY,
    "Nicht genug Arbeitsspeicher.",
    "Out of memory.")
D3_TEXT(LOADED,
    "Spielstand geladen. Original unver\xE4ndert.",
    "Save loaded.")
D3_TEXT(DIALOG_FAILED,
    "Der Dateidialog konnte nicht ge\xF6" "ffnet werden.",
    "The file dialog could not be opened.")
D3_TEXT(OPEN_TITLE,
    "Descent-3-Spielstand \xF6" "ffnen (z.B. saveg000)",
    "Open a Descent 3 save (e.g. saveg000)")
D3_TEXT(OPEN_FILTER,
    "Spielst\xE4nde (saveg*)\0saveg*\0Alle Dateien\0*.*\0\0",
    "Descent 3 saves (saveg*)\0saveg*\0All files\0*.*\0\0")
D3_TEXT(INVALID_NUMBER,
    "Ung\xFCltige Zahl. Bitte Spielerwerte, Munition und Mengen pr\xFC" "fen.",
    "Invalid number. Check player values, ammo and counts.")
D3_TEXT(BAD_PLAYER_VALUE,
    " muss eine Zahl ab 0 sein. 0,01 und 0.01 sind beide g\xFC" "ltig.",
    " must be a number of 0 or higher. Both 0.01 and 0,01 are valid.")
D3_TEXT(BAD_AFTERBURNER,
    "Nachbrenner muss zwischen 0 und 1000000 Sekunden liegen. 0,01 und 0.01 sind beide g\xFC" "ltig.",
    "Afterburner time must be between 0 and 1000000 seconds. Both 0.01 and 0,01 are valid.")
D3_TEXT(INVALID_FLOAT,
    "ung\xFCltig",
    "invalid")
D3_TEXT(VERIFIED_HEADING,
    "\r\nGEPR\xDC" "FTE AUSGABE\r\nGr\xF6" D3_SHARP_S "e: ",
    "\r\nVERIFIED OUTPUT\r\nSize: ")
D3_TEXT(SIZE_SUFFIX,
    " Byte\r\n",
    " bytes\r\n")
D3_TEXT(IDENTICAL,
    "Keine \xC4nderung. Ausgabe ist byte-identisch.\r\n",
    "No changes. The bytes match.\r\n")
D3_TEXT(ENERGY_PREFIX,
    "Energie: ",
    "Energy: ")
D3_TEXT(SHIELD_PREFIX,
    " | Schild: ",
    " | Shields: ")
D3_TEXT(GOD_LONG,
    "God-Mode: lange Restdauer\r\n",
    "God mode: long duration\r\n")
D3_TEXT(GOD_OFF,
    "God-Mode: aus\r\n",
    "God mode: off\r\n")
D3_TEXT(CLOAK_LONG,
    "Tarnung: lange Restdauer\r\n",
    "Cloaking: long duration\r\n")
D3_TEXT(CLOAK_OFF,
    "Tarnung: aus\r\n",
    "Cloaking: off\r\n")
D3_TEXT(COOLER_ADD,
    "K\xFChler hinzuf\xFCgen\r\n",
    "Add afterburner cooler\r\n")
D3_TEXT(COOLER_REMOVE,
    "K\xFChler entfernen\r\n",
    "Remove afterburner cooler\r\n")
D3_TEXT(CONVERTER_ADD,
    "Konverter hinzuf\xFCgen\r\n",
    "Add converter\r\n")
D3_TEXT(CONVERTER_REMOVE,
    "Konverter entfernen\r\n",
    "Remove converter\r\n")
D3_TEXT(QUAD_ON,
    "Quad-Laser an\r\n",
    "Enable quad lasers\r\n")
D3_TEXT(QUAD_OFF,
    "Quad-Laser aus\r\n",
    "Disable quad lasers\r\n")
D3_TEXT(MAP_REVEALED,
    "Karte vollst\xE4ndig aufdecken\r\n",
    "Reveal the entire map\r\n")
D3_TEXT(ACTIVE_COUNTERMEASURE_REPORT,
    "Aktive Gegenma" D3_SHARP_S "nahme: ",
    "Active countermeasure: ")
D3_TEXT(UNLOCK_SHIP_SUFFIX,
    " freischalten\r\n",
    " unlocked\r\n")
D3_TEXT(RESET_PERMISSIONS,
    "Schiffsfreigaben auf Black Pyro zur\xFC" "cksetzen und angew\xE4hlte Schiffe erlauben\r\n",
    "Reset ship permissions to Black Pyro and allow the selected ships\r\n")
D3_TEXT(UNLOCK_BLACK_PYRO,
    "Black Pyro freischalten\r\n",
    "Unlock the Black Pyro\r\n")
D3_TEXT(EDIT_BOT_PROPERTIES,
    "Guide-Bot-Eigenschaften bearbeiten\r\n",
    "Edit Guide-Bot properties\r\n")
D3_TEXT(EDIT_BOT_SUPPLIES,
    "Guide-Bot-Vorr\xE4te bearbeiten\r\n",
    "Edit Guide-Bot supplies\r\n")
D3_TEXT(OUTPUT_REREAD,
    "\r\nAusgabe wurde erneut erfolgreich eingelesen.",
    "\r\nThe output was read back successfully.")
D3_TEXT(VERIFIED,
    "Pr\xFC" "fung bestanden. Ausgabe konnte erneut gelesen werden.",
    "Validation passed. The output was read back successfully.")
D3_TEXT(COPY_TITLE,
    "Bearbeiteten Spielstand als Kopie speichern",
    "Save the edited game as a copy")
D3_TEXT(ALL_FILES_FILTER,
    "Alle Dateien\0*.*\0\0",
    "All files\0*.*\0\0")
D3_TEXT(SAVED,
    "Gespeichert.",
    "Saved.")
D3_TEXT(LIMITS_TITLE,
    "Table.gam, d3.hog oder ein Missionsarchiv w\xE4hlen",
    "Choose Table.gam, d3.hog or a mission archive")
D3_TEXT(GAME_DATA_FILTER,
    "Spieldaten\0*.gam;*.hog;*.mn3\0Alle Dateien\0*.*\0\0",
    "Game data\0*.gam;*.hog;*.mn3\0All files\0*.*\0\0")
D3_TEXT(LIMITS_LOADED,
    "Schiffslimits geladen. Max verwendet jetzt diese normalen Kapazit\xE4ten.",
    "Ship limits loaded. Max now uses the normal ammo capacities.")
D3_TEXT(LOAD_LIMITS_FIRST,
    "Bitte zuerst passende Schiffslimits aus Table.gam / d3.hog laden.",
    "Load limits for this ship from Table.gam, d3.hog or a mission archive first.")
D3_TEXT(HELP_SAVES,
    "Spielst\xE4nde \xF6" "ffnen und speichern",
    "Opening and saving games")
D3_TEXT(HELP_OPEN,
    "Spiel speichern und beenden. Datei wie saveg000 aus savegame \xF6" "ffnen. Speichern legt ein Backup an. Unter Verwalten ein Backup wiederherstellen. Kopien mit .edited zum Laden in savegNNN umbenennen.",
    "Save and quit the game, then open a file like saveg000 from savegame. Saving creates a backup. Use Manage to restore a backup. Rename .edited copies to the appropriate savegNNN slot before loading.")
D3_TEXT(HELP_LEVEL_CHANGE,
    "Werte beim Levelwechsel",
    "Values when changing levels")
D3_TEXT(HELP_LEVEL_CHANGE_DETAILS,
    "Beim Levelwechsel kann das Spiel Werte zur\xFC" "cksetzen oder begrenzen. Munition oberhalb des Schiffslimits wird gek\xFCrzt. "
    "Energie- und Munitions-Powerups k\xF6nnen erh\xF6hte Werte auf ihr normales Maximum senken. "
    "Installierte Waffen-Mods gelten \xFC" "ber Levelwechsel hinweg. Name und Funkmodus des Guide-Bots k\xF6nnen erhalten bleiben.",
    "At a level transition, the game may reset some values or cap ammo at the ship's limit. "
    "Energy and ammo pickups can bring boosted values down to the usual limits. Installed weapon mods apply across levels. "
    "The Guide-Bot's name and chatter setting can carry over.")
D3_TEXT(HELP_LOADOUT,
    "Waffen und Gegenma" D3_SHARP_S "nahmen",
    "Weapons and countermeasures")
D3_TEXT(HELP_LIMITS,
    "Schiffslimits laden liest normale Munitionsgrenzen aus Table.gam, d3.hog oder einem Missionsarchiv. Vorhandene: Schiffslimit f\xFCllt Waffen damit auf. F\xFCr Gegenma" D3_SHARP_S "nahmen gelten die angezeigten Spiellimits.",
    "Load ship limits reads normal ammo capacities from Table.gam, d3.hog or a mission archive. Owned: ship limit fills weapons using those values. The game limits shown apply to countermeasures.")
D3_TEXT(HELP_EFFECTS,
    "Unverwundbarkeit und Tarnung",
    "Invulnerability and cloaking")
D3_TEXT(HELP_TIMERS,
    "Das H\xE4kchen schaltet den Effekt ein oder aus. Verl\xE4ngern setzt die Restdauer eines aktiven Effekts beim Speichern auf 1.000.000.000 Sekunden.",
    "Use the checkbox to turn the effect on or off. Extend sets the remaining time of an active effect to 1,000,000,000 seconds on save.")
D3_TEXT(HELP_SHIPS_AND_BOT,
    "Black Pyro und Guide-Bot",
    "Black Pyro and Guide-Bot")
D3_TEXT(HELP_PYRO_AND_BOT,
    "Nur Black Pyro erlauben w\xE4hlt die anderen Schiffe ab. Das Spiel \xFC" "bernimmt den Black Pyro beim passenden Briefing. Der Reiter Guide-Bot bearbeitet Name, Funkmeldungen und Vorr\xE4te, wenn der Skriptzustand erkannt wurde.",
    "Allow only the Black Pyro clears the other ship permissions. The game chooses the Black Pyro at the next suitable briefing. The Guide-Bot tab edits the robot's name, radio messages and supplies when the script state is recognized.")
D3_TEXT(ABOUT,
    "\xDC" "ber",
    "About")
D3_TEXT(ABOUT_LICENSE,
    "GNU GPL v3",
    "GNU GPL v3")
D3_TEXT(ABOUT_NOTICES,
    "Lizenzhinweise",
    "License notices")
D3_TEXT(ABOUT_HISTORICAL_LICENSE,
    "Historische MIT-Lizenz",
    "Historical MIT license")
D3_TEXT(ABOUT_GCC_EXCEPTION,
    "GCC-Ausnahme",
    "GCC exception")
D3_TEXT(ABOUT_REPOSITORY,
    "GitHub-Repository",
    "GitHub repository")
D3_TEXT(ABOUT_OPEN_FAILED,
    "Der Link konnte nicht ge\xF6" "ffnet werden.",
    "The link could not be opened.")
D3_TEXT(SUPPLIES,
    "Versorgung",
    "Supplies")
D3_TEXT(ENERGY,
    "Energie",
    "Energy")
D3_TEXT(SHIELDS,
    "Schild",
    "Shields")
D3_TEXT(AFTERBURNER,
    "Nachbrenner (s)",
    "Afterburner (s)")
D3_TEXT(FILL_AFTERBURNER,
    "Voll (5 s)",
    "Full (5 s)")
D3_TEXT(LIVES,
    "Leben",
    "Lives")
D3_TEXT(SCORE,
    "Punktestand",
    "Score")
D3_TEXT(EQUIPMENT,
    "Ausr\xFCstung",
    "Equipment")
D3_TEXT(COOLER,
    "Nachbrenner-K\xFChler",
    "Afterburner cooler")
D3_TEXT(CONVERTER,
    "Energie -> Schild-Konverter",
    "Energy-to-shield converter")
D3_TEXT(QUAD_LASERS,
    "Quad-Laser",
    "Quad lasers")
D3_TEXT(EFFECTS,
    "Effekte",
    "Effects")
D3_TEXT(INVULNERABILITY,
    "Unverwundbarkeit",
    "God mode / invulnerable")
D3_TEXT(EXTEND_EFFECT,
    "Verl\xE4ngern",
    "Extend")
D3_TEXT(CLOAK,
    "Cloaked-Mode / getarnt",
    "Cloaked mode")
D3_TEXT(MAP,
    "Karte",
    "Map")
D3_TEXT(REVEAL_MAP,
    "Gesamte Karte aufdecken",
    "Reveal the entire map")
D3_TEXT(ACTIVE_WEAPON,
    "Aktive Waffe:",
    "Active weapon:")
D3_TEXT(NO_SECONDARY,
    "Keine Sekund\xE4rwaffe",
    "No secondary weapon")
D3_TEXT(OWNED,
    "Vorhanden",
    "Owned")
D3_TEXT(WEAPON,
    "Waffe",
    "Weapon")
D3_TEXT(AMMO,
    "Munition / St\xFC" "ck",
    "Ammo / count")
D3_TEXT(SHIP_LIMIT,
    "Schiffslimit",
    "Ship limit")
D3_TEXT(SELECT_ALL,
    "Alle ausw\xE4hlen",
    "Select all")
D3_TEXT(CLEAR_ALL,
    "Alle abw\xE4hlen",
    "Clear all")
D3_TEXT(FILL_SHIP_LIMIT,
    "Vorhandene: Schiffslimit",
    "Owned: ship limit")
D3_TEXT(FILL_STORAGE,
    "Vorhandene: 65.535",
    "Owned: 65,535")
D3_TEXT(ACTIVE_COUNTERMEASURE,
    "Aktive Gegenma" D3_SHARP_S "nahme:",
    "Active countermeasure:")
D3_TEXT(COUNTERMEASURE,
    "Gegenma" D3_SHARP_S "nahme",
    "Countermeasure")
D3_TEXT(COUNT,
    "Menge",
    "Count")
D3_TEXT(GAME_LIMIT,
    "Spiellimit",
    "Game limit")
D3_TEXT(FILL_GAME_LIMIT,
    "Vorhandene: Spiellimit",
    "Owned: game limit")
D3_TEXT(COUNTERMEASURE_HINT,
    "Die Limits gelten f\xFCr alle Schiffe. Weitere gespeicherte Gegenma" D3_SHARP_S "nahmen bleiben im Bestand.",
    "These limits apply to all ships. Extra saved countermeasure types stay in the loadout.")
D3_TEXT(ITEMS,
    "Gegenst\xE4nde",
    "Items")
D3_TEXT(CARGO_HINT,
    "0 entfernt den Eintrag. K\xFChler, Konverter und\r\nQuad-Laser stehen im Spieler-Tab.\r\nGesperrte Eintr\xE4ge bleiben unver\xE4ndert.",
    "0 removes an entry. The cooler, converter and\r\nquad lasers are on the Player tab.\r\nLocked entries are preserved.")
D3_TEXT(SHIP_PERMISSIONS,
    "Schiffsfreigaben",
    "Ship permissions")
D3_TEXT(BLACK_PYRO_ONLY,
    "Nur Black Pyro erlauben",
    "Allow only the Black Pyro")
D3_TEXT(BLACK_PYRO_HINT,
    "W\xE4hlt alle anderen Schiffe ab. Beim passenden Briefing \xFC" "bernimmt das Spiel den Black Pyro automatisch, da er im Men\xFC fehlt und als einziges Schiff erlaubt ist. Das gilt auch in der Hauptkampagne.",
    "Clears the other ship permissions. The game chooses the Black Pyro automatically at the next suitable briefing because it is absent from the menu and is the only permitted ship. This also works in the main campaign.")
D3_TEXT(SAVED_ENTRIES,
    "Gespeicherte Eintr\xE4ge",
    "Saved entries")
D3_TEXT(BOT_EXTINGUISHER,
    "Feuerl\xF6scher",
    "Fire extinguisher")
D3_TEXT(BOT_WINGNUT,
    "Go Wingnut",
    "Go Wingnut")
D3_TEXT(BOT_CONTROL,
    "Fernsteuerung",
    "Remote control")
D3_TEXT(BOT_GUARDIAN,
    "Begleitschutz",
    "Guardian")
D3_TEXT(BOT_ANTIVIRUS,
    "Antivirus",
    "Antivirus")
D3_TEXT(PROPERTIES,
    "Eigenschaften",
    "Properties")
D3_TEXT(BOT_CHATTER,
    "Regelm\xE4" D3_SHARP_S "ige Funkmeldungen",
    "Routine radio messages")
D3_TEXT(BOT_SUPPLIES,
    "Vorr\xE4te",
    "Supplies")
D3_TEXT(BOT_FILL_OWNED,
    "Vorhandene: 127",
    "Owned: 127")
D3_TEXT(PLAYER_TAB,
    "Spieler",
    "Player")
D3_TEXT(PRIMARY_TAB,
    "Prim\xE4rwaffen",
    "Primary weapons")
D3_TEXT(SECONDARY_TAB,
    "Sekund\xE4rwaffen",
    "Secondary weapons")
D3_TEXT(COUNTERMEASURE_TAB,
    "Gegenma" D3_SHARP_S "nahmen",
    "Countermeasures")
D3_TEXT(INVENTORY_TAB,
    "Inventar / Schiffe",
    "Inventory / ships")
D3_TEXT(GUIDEBOT_TAB,
    "Guide-Bot",
    "Guide-Bot")
D3_TEXT(REVIEW_TAB,
    "Datei / Pr\xFC" "fung",
    "File / changes")
D3_TEXT(HELP_TAB,
    "Hilfe",
    "Help")
D3_TEXT(SAVE_GAMES,
    "Speicherst\xE4" "nde",
    "Save games")
D3_TEXT(TOOLS,
    "Werkzeuge",
    "Tools")
D3_TEXT(SAVE_FOLDER,
    "Speicherstands-Ordner:",
    "Save folder:")
D3_TEXT(GAME_FOLDER,
    "Spielordner:",
    "Game folder:")
D3_TEXT(OPEN_TIP,
    "\xD6" "ffnet einen Spielstand, zum Beispiel saveg000.",
    "Open a save file such as saveg000.")
D3_TEXT(SAVE_TIP,
    "Sichert die bisherige Datei und speichert deine \xC4" "nderungen.",
    "Back up the open save and write your changes to it.")
D3_TEXT(MANAGE_SAVES_TIP,
    "Spielst\xE4" "nde und Backups anzeigen oder wiederherstellen.",
    "View save files and backups or restore a save.")
D3_TEXT(COPY_TIP,
    "Speichert eine Kopie und \xF6" "ffnet sie zur weiteren Bearbeitung.",
    "Save a copy and continue editing that copy.")
D3_TEXT(RESET_TIP,
    "Verwirft ungespeicherte \xC4" "nderungen am Spielstand.",
    "Discard unsaved changes to the open save.")
D3_TEXT(LIMITS_TIP,
    "L\xE4" "dt Munitionsgrenzen aus Table.gam, d3.hog oder einem Missionsarchiv (.mn3) mit Schiffsdaten.",
    "Load ammo limits from Table.gam, d3.hog or a mission archive (.mn3) with ship definitions.")
D3_TEXT(LANGUAGE_TIP,
    "Wechselt die Sprache der Oberfl\xE4" "che.",
    "Change the interface language.")
D3_TEXT(OPEN,
    "\xD6" "ffnen...",
    "Open...")
D3_TEXT(SAVE,
    "Speichern + Backup",
    "Save + backup")
D3_TEXT(COPY,
    "Kopie speichern...",
    "Save copy...")
D3_TEXT(RESET,
    "Originalwerte",
    "Reset values")
D3_TEXT(LOAD_LIMITS,
    "Schiffslimits laden...",
    "Load ship limits...")
D3_TEXT(NO_SAVE,
    "Noch kein Spielstand ge\xF6" "ffnet",
    "No save loaded")
D3_TEXT(OPEN_HINT,
    "Im Spiel speichern, dann z. B. saveg000 \xF6" "ffnen.",
    "Save in the game, then open a file such as saveg000.")
D3_TEXT(CHECK_CHANGES,
    "\xC4nderungen pr\xFC" "fen",
    "Check changes")
D3_TEXT(REVIEW_HINT,
    "Geplante \xC4nderungen und Dateidaten erscheinen hier.",
    "File details and proposed changes appear here.")
D3_TEXT(READY,
    "Bereit.",
    "Ready.")
D3_TEXT(VALUES_RESET,
    "Originalwerte geladen.",
    "Original values restored.")
D3_TEXT(LANGUAGE,
    "DE/EN: Deutsch",
    "DE/EN: English")
D3_TEXT(UNSUPPORTED_SAVE,
    "Keine unterst\xFCtzte Datei (600 Byte bis 32 MiB).",
    "Unsupported save size (expected 600 bytes to 32 MiB).")
D3_TEXT(HEADER_ERROR,
    "Unbekannter oder besch\xE4" "digter Kopf-, Bild- oder Kartenblock (Format 0 bis 2 erwartet).",
    "Unknown or corrupt header, image or map block (expected format 0 through 2).")
D3_TEXT(POSSIBLE_OBJECTS,
    "Zu viele m\xF6gliche Spielerobjekte. Datei wird nicht bearbeitet.",
    "Too many possible player objects.")
D3_TEXT(AMBIGUOUS_PLAYER,
    "Mehrere passende Spielerbl\xF6" "cke. Bearbeitung abgelehnt.",
    "The save contains several plausible player blocks.")
D3_TEXT(NO_HISTORICAL_PLAYER,
    "Kein passender historischer 32-Bit-Spielerblock (496 Byte) gefunden.",
    "No matching historical 32-bit player block of 496 bytes was found.")
D3_TEXT(PLAYER_RECHECK,
    "Spielerblock konnte nicht erneut best\xE4tigt werden.",
    "The player block could not be verified again.")
D3_TEXT(SUPPLY_DEFINITION,
    "Die Gegenstands- oder Gegenma" D3_SHARP_S "nahmendefinition fehlt im Spielstand.",
    "The item or countermeasure definition is missing from the save.")
D3_TEXT(SUPPLY_RANGE,
    "Ung\xFCltige Inventarmenge. Bitte das angezeigte Limit beachten.",
    "Invalid inventory count. Check the displayed limit.")
D3_TEXT(PICKUP_DEFINITION,
    "Die Aufsammeldefinition der Gegenma" D3_SHARP_S "nahme fehlt im Spielstand.",
    "The countermeasure pickup definition is missing from the save.")
D3_TEXT(INVENTORY_FULL,
    "Inventar voll (maximal 10 Arten pro Liste).",
    "Inventory full (up to 10 types per list).")
D3_TEXT(BOT_EDIT_UNAVAILABLE,
    "Kein bearbeitbarer Guide-Bot-Zustand im Spielstand.",
    "The save has no recognized Guide-Bot state to edit.")
D3_TEXT(BOT_NAME_RANGE,
    "Der Guide-Bot-Name muss 1 bis 7 ANSI-Zeichen enthalten.",
    "The Guide-Bot name must contain 1 to 7 ANSI characters.")
D3_TEXT(BOT_COUNTS_RANGE,
    "Guide-Bot-Mengen m\xFCssen zwischen 0 und 127 liegen.",
    "Guide-Bot supply counts must be between 0 and 127.")
D3_TEXT(PLAYER_VALUES,
    "Ung\xFCltiger Spielerwert.",
    "Invalid player value.")
D3_TEXT(PRIMARY_REQUIRED,
    "Mindestens eine Prim\xE4rwaffe muss vorhanden bleiben.",
    "At least one primary weapon is required.")
D3_TEXT(BLACK_PYRO_MISSING,
    "Die Schiffsdefinition Black Pyro fehlt im Spielstand.",
    "The Black Pyro definition is missing from the save.")
D3_TEXT(SHIP_DEFINITION,
    "Die Schiffsdefinition fehlt im Spielstand.",
    "The ship definition is missing from the save.")
D3_TEXT(QUAD_UNAVAILABLE,
    "Quad-Laser nicht zuweisbar: Waffenbatterien fehlen.",
    "Quad lasers require the weapon batteries to be present.")
D3_TEXT(EQUIPMENT_UNAVAILABLE,
    "Ausr\xFCstungsdefinition fehlt oder Inventar ist voll (maximal 10 Arten).",
    "The equipment definition is missing or the inventory is full (up to 10 types).")
D3_TEXT(COUNTERMEASURE_NOT_OWNED,
    "Die gew\xE4hlte Gegenma" D3_SHARP_S "nahme muss im Bestand vorhanden sein.",
    "The selected countermeasure must be in the loadout.")
D3_TEXT(OVERLAPPING_EDITS,
    "\xDC" "berlappende \xC4nderungen.",
    "Overlapping changes.")
D3_TEXT(OUTPUT_TOO_LARGE,
    "Die Ausgabedatei ist zu gro" D3_SHARP_S ".",
    "The output file is too large.")
D3_TEXT(EDIT_INTEGRITY,
    "Integrit\xE4tspr\xFC" "fung fehlgeschlagen. Der Spielstand weicht von den gew\xFCnschten \xC4nderungen ab. Es wurde keine Datei geschrieben.",
    "Integrity check failed. The save does not match the requested changes. No file was written.")
D3_TEXT(OUTPUT_INVALID,
    "Bearbeitete Ausgabe konnte nicht erneut eingelesen werden.",
    "The edited save could not be read back.")
D3_TEXT(DATA_PAGE_LENGTH,
    "Ung\xFCltige L\xE4nge einer Spieldatenseite.",
    "Invalid game data page length.")
D3_TEXT(SHIP_VERSION,
    "Unbekannte Version einer Schiffsdefinition.",
    "Unsupported ship definition version.")
D3_TEXT(AMMO_LIMIT,
    "Unbekannte Munitionsgrenze.",
    "Unsupported ammo capacity.")
D3_TEXT(SHIP_CORRUPT,
    "Besch\xE4" "digte Schiffsdefinition.",
    "Corrupt ship definition.")
D3_TEXT(TABLE_TRUNCATED,
    "Spieldatentabelle ist abgeschnitten.",
    "The game data table is truncated.")
D3_TEXT(FILE_OPEN,
    "Datei kann nicht ge\xF6" "ffnet werden.",
    "The file could not be opened.")
D3_TEXT(FILE_SIZE,
    "Spielstandsdatei hat keine unterst\xFCtzte Gr\xF6" D3_SHARP_S "e (600 Byte bis 32 MiB).",
    "Unsupported save size (expected 600 bytes to 32 MiB).")
D3_TEXT(FILE_READ,
    "Datei konnte nicht vollst\xE4ndig gelesen werden.",
    "The file could not be read in full.")
D3_TEXT(SAVE_INVALID,
    "Ung\xFCltige Ausgabe. Es wurde nichts geschrieben.",
    "The output failed validation. The save was left untouched.")
D3_TEXT(DESTINATION_PATH,
    "Der Zielpfad ist zu lang (h\xF6" "chstens 200 ANSI-Zeichen inklusive Dateiname).",
    "The destination path is too long (up to 200 ANSI characters including the filename).")
D3_TEXT(SOURCE_CHANGED,
    "Das Original wurde inzwischen ver\xE4ndert. Bitte erneut \xF6" "ffnen.",
    "The save has changed on disk. Reopen it before saving.")
D3_TEXT(DESTINATION_DIRECTORY,
    "Das Ziel ist ein Verzeichnis.",
    "The destination is a directory.")
D3_TEXT(TEMP_FAILED,
    "Tempor\xE4re Datei im Zielordner konnte nicht angelegt werden.",
    "A temporary file could not be created in the destination folder.")
D3_TEXT(WRITE_FAILED,
    "Neue Datei konnte nicht vollst\xE4ndig geschrieben und geflusht werden.",
    "The new file could not be fully written and flushed.")
D3_TEXT(SOURCE_CHANGED_WHILE_WRITING,
    "Das Original wurde w\xE4hrend der Bearbeitung ver\xE4ndert. Bitte erneut \xF6" "ffnen.",
    "The save changed while writing. Reopen it before saving.")
D3_TEXT(BACKUP_FAILED,
    "Original konnte nicht als Backup umbenannt werden. Original bleibt erhalten.",
    "The original could not be renamed for backup. The save was left untouched.")
D3_TEXT(ROLLBACK_FAILED,
    "Austausch und R\xFC" "cksetzen fehlgeschlagen. Original liegt im angegebenen Backup.",
    "Replacing and restoring the save both failed. The original is in the backup shown.")
D3_TEXT(REPLACEMENT_FAILED,
    "Austausch fehlgeschlagen. Das Original wurde wiederhergestellt.",
    "Replacing the save failed. The original was restored.")
D3_TEXT(MOVE_FAILED,
    "Neue Datei konnte nicht am Ziel bereitgestellt werden. Vorhandene Dateien blieben erhalten.",
    "The new file could not be moved to the destination. Existing files were preserved.")
D3_TEXT(TABLE_TOO_LARGE,
    "Spieldatentabelle ist gr\xF6" D3_SHARP_S "er als 64 MiB.",
    "The game data table exceeds 64 MiB.")
D3_TEXT(TABLE_READ,
    "Spieldatentabelle konnte nicht vollst\xE4ndig gelesen werden.",
    "The game data table could not be read in full.")
D3_TEXT(DATA_OPEN,
    "Spieldaten konnten nicht ge\xF6" "ffnet werden.",
    "The game data could not be opened.")
D3_TEXT(DATA_FILE_SIZE,
    "Spieldatendatei ist abgeschnitten oder zu gro" D3_SHARP_S ".",
    "The game data file is truncated or too large.")
D3_TEXT(ARCHIVE_HEADER,
    "Ung\xFCltiger HOG2-Kopf.",
    "Invalid HOG2 header.")
D3_TEXT(ARCHIVE_INDEX,
    "Unbekannter HOG2-Index.",
    "Unsupported HOG2 index.")
D3_TEXT(ARCHIVE_INDEX_TRUNCATED,
    "HOG2-Index ist abgeschnitten.",
    "The HOG2 index is truncated.")
D3_TEXT(ARCHIVE_ENTRY,
    "HOG2-Eintrag ist ung\xFCltig.",
    "Invalid HOG2 entry.")
D3_TEXT(NO_LIMITS_DEFINITION,
    "Keine passende Schiffsdefinition gefunden (Version 1 bis 6).",
    "No matching ship definition found (versions 1 through 6).")

/* Match the WPF display names. Use CP1252 escapes in ANSI control labels. */
D3_TEXT(WEAPON_LASER, "Laser", "Laser")
D3_TEXT(WEAPON_VAUSS, "Vausskanone", "Vauss Cannon")
D3_TEXT(WEAPON_MICROWAVE, "Mikrowellenkanone", "Microwave Cannon")
D3_TEXT(WEAPON_PLASMA, "Plasmakanone", "Plasma Cannon")
D3_TEXT(WEAPON_FUSION, "Fusionskanone", "Fusion Cannon")
D3_TEXT(WEAPON_SUPER_LASER, "Superlaser", "Super Laser")
D3_TEXT(WEAPON_MASS_DRIVER, "Massetreiber", "Mass Driver")
D3_TEXT(WEAPON_NAPALM, "Napalm-Kanone", "Napalm Cannon")
D3_TEXT(WEAPON_EMD_GUN, "EMD-Kanone", "EMD Gun")
D3_TEXT(WEAPON_OMEGA, "Omega-Kanone", "Omega Cannon")
D3_TEXT(WEAPON_CONCUSSION, "Ersch\xFCtterungsgescho" D3_SHARP_S, "Concussion Missile")
D3_TEXT(WEAPON_HOMING, "Zielpeilgescho" D3_SHARP_S, "Homing Missile")
D3_TEXT(WEAPON_IMPACT_MORTAR, "Granatwerfer", "Impact Mortar")
D3_TEXT(WEAPON_SMART, "Smart-Gescho" D3_SHARP_S, "Smart Missile")
D3_TEXT(WEAPON_MEGA, "Mega-Gescho" D3_SHARP_S, "Mega Missile")
D3_TEXT(WEAPON_FRAG, "Fragmentgescho" D3_SHARP_S, "Frag Missile")
D3_TEXT(WEAPON_GUIDED, "Fernlenkgescho" D3_SHARP_S, "Guided Missile")
D3_TEXT(WEAPON_NAPALM_ROCKET, "Napalmrakete", "Napalm Rocket")
D3_TEXT(WEAPON_CYCLONE, "Zyklon-Gescho" D3_SHARP_S, "Cyclone Missile")
D3_TEXT(WEAPON_BLACK_SHARK, "Black Shark Gescho" D3_SHARP_S, "Black Shark Missile")
D3_TEXT(COUNTERMEASURE_CHAFF, "St\xF6rspreu", "Chaff")
D3_TEXT(COUNTERMEASURE_BETTY, "H\xFCpfende Betty", "Bouncing Betty")
D3_TEXT(COUNTERMEASURE_SEEKER_MINE, "Suchermine", "Seeker Mine")
D3_TEXT(COUNTERMEASURE_GUNBOY, "GunBoy", "GunBoy")
D3_TEXT(COUNTERMEASURE_PROX_MINE, "Ann\xE4herungsmine", "Proximity Mine")
D3_TEXT(PLAYER_HIGH_VALUE, "Max 1 Mio", "Max 1M")
D3_TEXT(RAPID_FIRE, "Schnellfeuer", "Rapid Fire")
D3_TEXT(RAPID_FIRE_ON, "Schnellfeuer aktivieren\r\n", "Enable rapid fire\r\n")
D3_TEXT(RAPID_FIRE_OFF, "Schnellfeuer deaktivieren\r\n", "Disable rapid fire\r\n")

/* Weapon mod exporter. */
D3_TEXT(MOD_TAB,
    "Waffen-Mod",
    "Weapon mod")
D3_TEXT(MOD_OPEN_BASE,
    "Spielordner \xF6" "ffnen...",
    "Open game folder...")
D3_TEXT(MOD_OPEN_EXTRA,
    "Mod-Datei \xF6" "ffnen...",
    "Open mod file...")
D3_TEXT(MOD_BASE_HINT,
    "Den Spielordner mit d3.hog ausw\xE4" "hlen.",
    "Select the game folder containing d3.hog.")
D3_TEXT(MOD_EXTRA_HINT,
    "Bestehende Mod-Datei \xF6" "ffnen und bearbeiten (optional)",
    "Open and edit an existing mod file (optional)")
D3_TEXT(MOD_SHIP_TITLE,
    "Schiff bearbeiten",
    "Edit ship")
D3_TEXT(MOD_EDIT_SHIP,
    "Schiff bearbeiten...",
    "Edit ship...")
D3_TEXT(MOD_LASER,
    "Laser-Ersatz",
    "Laser replacement")
D3_TEXT(MOD_NO_CHANGES,
    "Keine \xC4" "nderungen",
    "No changes")
D3_TEXT(MOD_MANY_PATTERNS,
    " Feuermuster",
    " firing patterns")
D3_TEXT(MOD_ORIGINAL_PATTERNS,
    "Urspr\xFC" "ngliche Feuermuster",
    "Original firing patterns")
D3_TEXT(MOD_NO_PATTERNS,
    "Die Vorlage enth\xE4" "lt f\xFC" "r dieses Schiff keine unterst\xFC" "tzten Feuermuster. Du kannst den Laser trotzdem ersetzen.",
    "This template has no supported firing patterns for this ship. You can still replace the Laser.")
D3_TEXT(MOD_PURPOSE,
    "Die installierte extra.gam wirkt \xFC" "ber alle Level hinweg und l\xE4" "sst Spielst\xE4" "nde unver\xE4" "ndert.",
    "Installing extra.gam applies the mod across levels without changing your saves.")
D3_TEXT(MOD_EDIT_HINT,
    "Mit " D3_QUOTE_OPEN "Schiff bearbeiten" D3_QUOTE_CLOSE " w\xE4" "hlst du f\xFC" "r jedes Schiff den Laser-Ersatz, die Feuermuster und deren Kosten.",
    "Choose \x93" "Edit ship\x94" " to set the Laser replacement, firing patterns and costs for each ship.")
D3_TEXT(MOD_COST_LABEL,
    "Kosten je Salve",
    "Cost per salvo")
D3_TEXT(MOD_ENERGY_UNIT,
    "Energie",
    "Energy")
D3_TEXT(MOD_AMMO_UNIT,
    "Schuss",
    "Ammo")
D3_TEXT(MOD_COST_HINT,
    "0 bedeutet bei Feuermustern keinen Verbrauch. OK \xFC" "bernimmt den Entwurf. Erst Installieren oder Exportieren schreibt die Mod-Datei.",
    "A firing pattern with a cost of 0 uses no energy or ammo. OK keeps your draft. Install or export to write the mod file.")
D3_TEXT(MOD_CANCEL,
    "Abbrechen",
    "Cancel")
D3_TEXT(MOD_BAD_ENERGY_COST,
    "Einen Energiewert ab 0 eingeben. 0,01 und 0.01 sind beide g\xFC" "ltig.",
    "Enter an energy cost of 0 or higher. Both 0.01 and 0,01 are valid.")
D3_TEXT(MOD_BAD_AMMO_COST,
    "F\xFC" "r den Munitionsverbrauch eine ganze Zahl von 0 bis 65535 eingeben.",
    "Enter a whole ammo cost from 0 to 65535.")
D3_TEXT(MOD_DIALOG_FAILED,
    "Das Fenster zum Bearbeiten des Schiffs konnte nicht ge\xF6" "ffnet werden.",
    "Could not open the ship editor.")
D3_TEXT(MOD_PYRO_MICROWAVE, "Pyro-GL - 1 aus 2", "Pyro-GL - 1 of 2")
D3_TEXT(MOD_PHOENIX_MICROWAVE, "Phoenix - 1 aus 4", "Phoenix - 1 of 4")
D3_TEXT(MOD_MAGNUM_MICROWAVE, "Magnum - 2 / 1", "Magnum - 2 / 1")
D3_TEXT(MOD_BLACK_MICROWAVE, "Black Pyro - 2 zugleich", "Black Pyro - 2 at once")
D3_TEXT(MOD_ORIGINAL_PYRO, "Original - 1 aus 2", "Original - 1 of 2")
D3_TEXT(MOD_ORIGINAL_PHOENIX, "Original - 1 aus 4", "Original - 1 of 4")
D3_TEXT(MOD_ORIGINAL_MAGNUM, "Original - 2 / 1", "Original - 2 / 1")
D3_TEXT(MOD_ORIGINAL_BLACK, "Original - 2 zugleich", "Original - 2 at once")
D3_TEXT(MOD_TRIPLE_FUSION, "Dreifach-Fusion", "Triple Fusion")
D3_TEXT(MOD_DOUBLE_VAUSS, "Doppel-Vauss", "Twin Vauss")
D3_TEXT(MOD_MAGNUM_SUPER, "Superlaser - Paarwechsel ohne Quad", "Super Laser - alternate pairs without Quad")
D3_TEXT(MOD_BLACK_PLASMA, "Plasma - Black-Pyro-Rhythmus", "Plasma - Black Pyro rhythm")
D3_TEXT(MOD_TRIPLE_NAPALM,
    "Dreifach-Napalm",
    "Triple Napalm")
D3_TEXT(MOD_OMEGA,
    "Dreifach-Omega",
    "Triple Omega")
D3_TEXT(MOD_SINGLE,
    "1 \xD7" " (Standard)",
    "1 \xD7" " (default)")
D3_TEXT(MOD_FOUR_EXPERIMENTAL,
    "4 \xD7" " (experimentell)",
    "4 \xD7" " (experimental)")
D3_TEXT(MOD_BUILT_IN,
    " (serienm\xE4" D3_SHARP_S "ig)",
    " (built in)")
D3_TEXT(MOD_RESET_EXTRA,
    "Auf Standardvorlage zur\xFC" "cksetzen",
    "Reset to default template")
D3_TEXT(MOD_GAME_DATA_MISSING,
    "Im gew\xE4" "hlten Ordner fehlt d3.hog.",
    "The selected folder does not contain d3.hog.")
D3_TEXT(MOD_NO_INSTALL_PATH,
    "Spielordner ausw\xE4" "hlen, um das Installationsziel zu sehen.",
    "Select the game folder to see the install path.")
D3_TEXT(MOD_EXPORT_HINT,
    "Kopie an einem frei gew\xE4" "hlten Ort speichern (optional), etwa f\xFC" "r mehrere Varianten.",
    "Save a copy to a location of your choice (optional), for example to keep several variants.")
D3_TEXT(MOD_TARGET,
    "Installationsziel",
    "Install to")
D3_TEXT(MOD_QUAD_WITHOUT_UPGRADE,
    "Quad-Salve ohne Upgrade",
    "Quad salvo without upgrade")
D3_TEXT(MOD_USE_SECONDARY_FIRING_SOUND,
    "Sekund\xE4" "rton",
    "Secondary sound")
D3_TEXT(MOD_SETTINGS_LOADED,
    "Waffen-Mod-Einstellungen geladen.",
    "Weapon mod settings loaded.")
D3_TEXT(MOD_SOUND_RECOGNIZED,
    "Waffen-Mod geladen. Sekund\xE4" "rwaffenton erkannt.",
    "Weapon mod loaded. Secondary firing sound detected.")
D3_TEXT(MOD_SOUND_AVAILABLE,
    "Waffen-Mod geladen. Abschusston weicht vom Sekund\xE4" "rwaffenton ab.",
    "Weapon mod loaded. Firing sound differs from the secondary weapon's sound.")
D3_TEXT(MOD_SOUND_PREPARED,
    "Sekund\xE4" "rwaffenton ausgew\xE4" "hlt. Installiere die Mod-Datei, um ihn im Spiel zu verwenden.",
    "Secondary firing sound selected. Install the mod file to apply it in the game.")
D3_TEXT(MOD_SOUND_OFFER_PREFIX,
    "Bei ",
    "For ")
D3_TEXT(MOD_SOUND_OFFER_DETAILS,
    " weicht der gespeicherte Abschusston vom Ton der gew\xE4" "hlten Sekund\xE4" "rwaffe ab. "
    "M\xF6" "chtest du den Sekund\xE4" "rwaffenton f\xFC" "r diese Schiffe ausw\xE4" "hlen?\r\n\r\n"
    "Mit \"Mod-Datei installieren\" \xFC" "bernimmst du die Auswahl ins Spiel. "
    "\"Kopie exportieren\" speichert sie als separate Datei.",
    ", the saved firing sound differs from the selected secondary weapon's sound. "
    "Would you like to select the secondary firing sound for these ships?\r\n\r\n"
    "Install mod file applies the selection in the game. Export copy saves it to a separate file.")
D3_TEXT(MOD_ENERGY,
    "Laser-Energie (alle Schiffe)",
    "Laser energy (all ships)")
D3_TEXT(MOD_EXPORT,
    "Kopie exportieren...",
    "Export copy...")
D3_TEXT(MOD_INSTALL,
    "Mod-Datei installieren",
    "Install mod file")
D3_TEXT(MOD_INSTRUCTIONS,
    "Spiel beenden. Nach der Installation neu starten und im bearbeiteten Schiff Laser w\xE4" "hlen. Bei Superlaser einmal 1 dr\xFC" "cken.",
    "Exit the game. After installing, restart and select Laser on the modified ship. If Super Laser is shown, press 1 once.")
D3_TEXT(MOD_KEEP_LASER,
    "Eintrag beibehalten",
    "Keep current entry")
D3_TEXT(MOD_MIXED_ENERGY,
    "Ein leeres Energiefeld \xFC" "bernimmt die unterschiedlichen Werte aus der Vorlage.",
    "Leave the energy field blank to keep the different costs from the template.")
D3_TEXT(MOD_SAVED,
    "GAM-Zusatzdatei exportiert.",
    "GAM add-on exported.")
D3_TEXT(MOD_INSTALLED,
    "extra.gam installiert.",
    "Installed extra.gam.")
D3_TEXT(MOD_BACKUP,
    " Sicherung unter ",
    " Backup at ")
D3_TEXT(MOD_PATTERN,
    "Ungeeignetes Feuermuster oder die urspr\xFCnglichen Einstellungen konnten nicht gepr\xFC" "ft werden.",
    "Incompatible firing pattern or the original settings could not be verified.")
D3_TEXT(MOD_NO_SHIPS,
    "F\xFC" "r mindestens ein Schiff einen Laser-Ersatz oder ein Feuermuster w\xE4" "hlen.",
    "Choose a Laser replacement or firing pattern for at least one ship.")
D3_TEXT(MOD_ENERGY_RANGE,
    "Die Laser-Energie muss positiv sein und sich f\xFC" "r Quad-Laser verdoppeln lassen. 0,01 und 0.01 sind beide g\xFC" "ltig.",
    "Laser energy must be positive and safe to double for Quad Lasers. Both 0.01 and 0,01 are valid.")
D3_TEXT(MOD_SHIP_MISSING,
    "Ein ausgew\xE4" "hltes Schiff fehlt in den gew\xE4" "hlten Spieldaten.",
    "A selected ship is missing from the game data.")
D3_TEXT(MOD_TABLE_MISSING,
    "Im Archiv fehlt die erforderliche GAM-Tabelle.",
    "The archive lacks the required GAM table.")
D3_TEXT(MOD_FIRE_MASK,
    "F\xFC" "r eine gew\xE4" "hlte Waffe oder ein Schiff fehlt eine g\xFC" "ltige Schussmaske.",
    "A selected weapon or ship lacks a valid firing pattern.")
D3_TEXT(MOD_PROJECTILE,
    "F\xFC" "r eine gew\xE4" "hlte Waffe fehlt das Projektil in den Schiffsdaten.",
    "A selected weapon has no projectile in the ship data.")
D3_TEXT(MOD_INVALID_WEAPON,
    "Eine der zehn Standard-Sekund\xE4" "rwaffen ausw\xE4" "hlen.",
    "Choose one of the ten standard secondary weapons.")
D3_TEXT(MOD_DESTINATION_EXISTS,
    "Die Zieldatei existiert bereits. Eine andere Ausgabedatei w\xE4" "hlen.",
    "The destination already exists. Choose another output file.")
D3_TEXT(MOD_DESTINATION_CHANGED,
    "Die installierte extra.gam wurde w\xE4" "hrend der Vorbereitung ge\xE4" "ndert. Die Installation erneut starten.",
    "The installed extra.gam changed while preparing the mod. Try installing again.")
D3_TEXT(MOD_GAM_FILTER,
    "GAM-Tabelle (*.gam)\0*.gam\0\0",
    "GAM table (*.gam)\0*.gam\0\0")
D3_TEXT(MOD_TEMPLATE_FILTER,
    "GAM oder HOG (*.gam;*.hog)\0*.gam;*.hog\0Alle Dateien (*.*)\0*.*\0\0",
    "GAM or HOG (*.gam;*.hog)\0*.gam;*.hog\0All files (*.*)\0*.*\0\0")
D3_TEXT(MANAGER_CHANGED,
    "Datei oder Ordner hat sich ge\xE4ndert. Liste aktualisieren.",
    "The file or folder changed. Refresh the list.")
D3_TEXT(MANAGE_SAVES, "Verwalten...", "Manage...")
D3_TEXT(MANAGE_MODS, "Mods verwalten...", "Manage mods...")
D3_TEXT(MOD_UNINSTALL, "Mod-Datei deinstallieren", "Uninstall mod file")
D3_TEXT(MANAGER_SAVES, "Spielst\xE4nde verwalten", "Manage save games")
D3_TEXT(MANAGER_MODS, "Mods verwalten", "Manage mods")
D3_TEXT(MANAGER_OPEN, "\xD6" "ffnen", "Open")
D3_TEXT(MANAGER_SAVE_HINT,
    "Doppelklick \xF6" "ffnet einen Spielstand oder ein Backup. Der aktive Slot bleibt dabei unver\xE4ndert. Zum Aktivieren eines Backups Wiederherstellen w\xE4hlen.",
    "Double-click a save or backup to open it. The active slot stays unchanged. Choose Restore to activate a backup.")
D3_TEXT(BACKUP_COPY_ONLY,
    "Backup ge\xF6" "ffnet. \xC4nderungen kannst du mit " D3_QUOTE_OPEN "Kopie speichern..." D3_QUOTE_CLOSE " sichern.",
    "Backup opened. Use Save copy... to keep any changes.")
D3_TEXT(MANAGER_CLOSE, "Schlie" D3_SHARP_S "en", "Close")
D3_TEXT(MANAGER_RESTORE, "Wiederherstellen", "Restore")
D3_TEXT(MANAGER_DEACTIVATE, "Deaktivieren", "Deactivate")
D3_TEXT(MANAGER_FOLDER, "Ordner w\xE4hlen...", "Choose folder...")
D3_TEXT(MANAGER_REFRESH, "Aktualisieren", "Refresh")
D3_TEXT(MANAGER_ACTIVE, "Aktiv", "Active")
D3_TEXT(MANAGER_HINT,
    "Spiel zuerst beenden. Deaktivieren benennt die aktive Datei in ein Backup um. Wiederherstellen aktiviert das gew\xE4hlte Backup und sichert die bisher aktive Datei.",
    "Exit the game first. Deactivate renames the active file to a backup. Restore activates the selected backup and backs up the current file.")
D3_TEXT(MANAGER_EMPTY,
    "Keine passenden Dateien in diesem Ordner.",
    "No matching files in this folder.")
D3_TEXT(MANAGER_DIRTY,
    "Diesen Spielstand zuerst speichern oder die Originalwerte laden.",
    "Save or reset your edits to this slot first.")
D3_TEXT(MANAGER_DISABLE_CONFIRM,
    "Die aktive Datei als Backup ablegen? Zum Reaktivieren das Backup wiederherstellen.",
    "Move the active file to a backup? Restore that backup to activate it again.")
D3_TEXT(MANAGER_RESTORE_CONFIRM,
    "Dieses Backup aktivieren? Die bisher aktive Datei wird als neues Backup erhalten.",
    "Activate this backup? The current file will be retained as a new backup.")
D3_TEXT(MANAGER_MOD_WARNING,
    "Spiel vorher beenden. Die Mod-Einstellungen werden neu geladen. \xC4nderungen, die du weder installiert noch exportiert hast, gehen verloren.",
    "Exit the game first. The editor will reload the mod settings. Any changes you haven't installed or exported will be lost.")
D3_TEXT(MANAGER_SAVED,
    "Als Backup abgelegt",
    "Moved to backup")
D3_TEXT(MANAGER_RESTORED,
    "Wiederhergestellt",
    "Restored")

#undef D3_QUOTE_CLOSE
#undef D3_QUOTE_OPEN
#undef D3_SHARP_S
