# Privacy

Zanmato collects no data. It has no account, no ads and no analytics, and nothing is sent to its author. *Last change: 22 December 2026.*

**What stays on your PC.** Models, conversations with the local engine, voice, settings, logs. The voice is turned into text on your PC and the sound is not saved. Settings and logs are in the Zanmato data folder (Options → Configuration and log folder); models are where you put them, normally in `Zanmato\modelli` in your user folder.

**The chat, from version 1.1.0.** Conversations, and the text and images you attach, are saved only in the Zanmato data folder, in `chat`. You can delete each one from the list of conversations. They go to the llama.cpp on your PC and nowhere else, unless you turn on Internet in the chat (see below). If you open an HTML answer in the browser, Zanmato writes it to a temporary file and deletes it when you quit.

**Files in the chat, from version 1.2.0.** The model can read and change files in the folder you allow. Outside it, it can only read a file or a folder, and only if you say yes each time. The permission ends when you close Zanmato, except for a project: it keeps its folder and the permission you chose until you change them or remove the project from the list. Before a change Zanmato keeps a copy of the file in its data folder, in `copie-chat`, so that you can undo it, and it deletes the copies older than 30 days. The conversation keeps a note of what was changed. Files you bin go to the Windows Recycle Bin. What the model reads goes to the llama.cpp on your PC and nowhere else.

**Internet in the chat, from version 1.2.0**, is off until you turn it on. Then, when the model wants to search or to read a page, Zanmato shows you the exact words or the exact address and waits: nothing leaves without your yes, every time, unless you turn on Automatic mode (from version 1.3.0, off by default): then searches and pages go ahead without asking. **From version 1.3.0** Zanmato searches Wikipedia, through the access Wikipedia offers to programs, and opens pages itself from your PC, with SilverFly, its own page reader: no service in between, no cookies, and the page's own program never runs. The site sees your internet address, as it does with a browser. If you want to search the whole web you can turn on Exa in Options, off by default: then the words searched go to Exa, an outside service that says it may also use them to train its models. In versions 1.2.x words and addresses always went to Exa. Do not say yes to words that contain personal details.

**Use the PC, from version 1.2.0**, is off until you turn it on. The commands you write are understood and carried out on your PC, and nothing leaves it. With a model on, it can also use an app for you: it reads the text of that window, and for apps that do not describe themselves a picture of it, after you say yes to that app. What it reads stays in the conversation on your PC. Password fields are never read.

**Your name, from version 1.3.0**, is optional. If you type it, it is saved in Zanmato's settings on your PC and given to the model you are talking to, on your PC. You can change it or remove it in Options.

**Images seen for another model.** When a program connected in the Harness tab sends an image to a model that cannot see, another model on your PC describes it. From version 1.3.0 the descriptions are deleted after 30 days, or as soon as you disconnect a program. Before, they stayed in the Zanmato data folder, in `harness\immagini`.

**The microphone** is off until you turn on voice control. Then it opens only while you hold the key, or all the time if you choose the always-on mode. From version 1.1.0 it also opens while you hold the microphone button in the chat.

**What goes over the internet, and only then**

| When | Who receives the request |
|---|---|
| You open the Hugging Face page, search for or download a model. Once you have a model, the Models page asks for the list of popular models and their file sizes, again every half hour while you look at it; what you type is sent only when you search | Hugging Face |
| The check for a new version, once a day. You can turn it off. The Microsoft Store version does not do it | GitHub |
| The Microsoft Store version, from 1.0.1, asks the Store for updates while it is open: every hour, every three hours from version 1.2.0 | Microsoft |
| You choose the NVIDIA engine in the setup | GitHub |
| Windows does not have WebView2, needed to draw the window | Microsoft |
| You turn on web browsing for OpenCode, or for another connected agent | npm, then the sites the model opens |
| You turn on documentation lookup for OpenCode, or for another connected agent | Context7, or the service you configured |
| From version 1.0.1: a model searches the web or reads a page from Claude Code, Codex, GitHub Copilot CLI or Pi. It asks you first, unless you choose otherwise, and you can turn it off | Up to 1.2.x: Exa, then the pages the model reads. From 1.3.0: Wikipedia and the pages the model reads; Exa only if you turn it on |
| From version 1.2.0: you turn on Internet in the chat and say yes to a search or to a page | Up to 1.2.x: Exa, which gets the words or the address. From 1.3.0: Wikipedia and the page itself; Exa gets the words only if you turn it on |
| From version 1.2.0: you open a page that the model found | The site you open, in your browser |

Like any website, these services see your IP address and follow their own privacy rules. Chat programs you connect to Zanmato follow theirs.

**Removing everything.** Uninstalling removes Zanmato. The setup version asks about models and settings. With the Microsoft Store version Windows also removes settings and logs; models stay in your user folder, and you can delete them. If you connected OpenCode, the Store version cannot undo it: delete `plugins\zanmato` in the OpenCode configuration folder. From version 1.0.1, if you connected Codex, also delete `zanmato.config.toml` in the Codex configuration folder.

**Questions or reports:** [open an issue](https://github.com/lupanostefano/zanmato/issues). Issues are public: do not write personal data there.

---

# Privacy (italiano)

Zanmato non raccoglie dati. Non ha account, pubblicità o statistiche, e al suo autore non arriva niente. *Ultima modifica: 22 dicembre 2026.*

**Cosa resta sul tuo PC.** Modelli, conversazioni con il motore locale, voce, impostazioni, registri. La voce diventa testo sul tuo PC e il suono non viene salvato. Impostazioni e registri stanno nella cartella dei dati di Zanmato (Opzioni → Cartella con configurazione e log); i modelli dove li metti tu, di solito in `Zanmato\modelli` nella tua cartella utente.

**La chat, dalla versione 1.1.0.** Le conversazioni, con il testo e le immagini che alleghi, sono salvate solo nella cartella dei dati di Zanmato, in `chat`. Puoi cancellarle una per una dall'elenco. Vanno al llama.cpp del tuo PC e da nessun'altra parte, a meno che tu non accenda Internet nella chat (vedi sotto). Se apri nel browser una risposta in HTML, Zanmato la scrive in un file temporaneo e lo cancella quando esci.

**I file nella chat, dalla versione 1.2.0.** Il modello può leggere e cambiare file nella cartella che gli concedi. Fuori può solo leggere un file o una cartella, e solo se ogni volta dici di sì. Il permesso finisce quando chiudi Zanmato, tranne per un progetto: tiene la sua cartella e il permesso che hai scelto finché non li cambi o togli il progetto dall’elenco. Prima di una modifica Zanmato tiene una copia del file nella sua cartella dei dati, in `copie-chat`, per poterla annullare, e cancella le copie più vecchie di 30 giorni. La conversazione conserva una nota di cosa è cambiato. I file che butti vanno nel Cestino di Windows. Quello che il modello legge va al llama.cpp del tuo PC e da nessun'altra parte.

**Internet nella chat, dalla versione 1.2.0**, è spento finché non lo accendi. Da allora, quando il modello vuole cercare o leggere una pagina, Zanmato ti mostra le parole esatte o l'indirizzo esatto e aspetta: senza il tuo sì non esce niente, ogni volta, a meno che tu non accenda la modalità Automatica (dalla versione 1.3.0, spenta di base): allora ricerche e pagine partono senza chiedere. **Dalla versione 1.3.0** Zanmato cerca su Wikipedia, con l'accesso che Wikipedia offre ai programmi, e apre le pagine da solo, dal tuo PC, con SilverFly, il suo navigatore: nessun servizio in mezzo, niente cookie, e il programma della pagina non parte mai. Il sito vede il tuo indirizzo internet, come con un browser. Se vuoi cercare su tutto il web puoi accendere Exa nelle Opzioni, spento di base: allora le parole cercate vanno a Exa, un servizio esterno che dichiara di poterle usare anche per addestrare i suoi modelli. Nelle versioni 1.2.x parole e indirizzi andavano sempre a Exa. Non dire di sì a parole che contengono dati personali.

**Usa il PC, dalla versione 1.2.0**, è spento finché non lo accendi. I comandi che scrivi vengono capiti ed eseguiti sul tuo PC, e non esce niente. Con un modello acceso può anche usare un’app al posto tuo: legge il testo di quella finestra, e per le app che non si descrivono una sua foto, dopo il tuo sì per quell’app. Quello che legge resta nella conversazione, sul tuo PC. I campi delle password non si leggono mai.

**Il tuo nome, dalla versione 1.3.0**, è facoltativo. Se lo scrivi, è salvato nelle impostazioni di Zanmato sul tuo PC e detto al modello con cui parli, sul tuo PC. Puoi cambiarlo o toglierlo nelle Opzioni.

**Immagini guardate per un altro modello.** Quando un programma collegato nella scheda Harness manda un’immagine a un modello che non vede, la descrive un altro modello del tuo PC. Dalla versione 1.3.0 le descrizioni si cancellano dopo 30 giorni, o appena scolleghi un programma. Prima restavano nella cartella dei dati di Zanmato, in `harness\immagini`.

**Il microfono** è spento finché non accendi i comandi a voce. Poi si apre solo mentre tieni premuto il tasto, oppure sempre, se scegli la modalità sempre attiva. Dalla versione 1.1.0 si apre anche mentre tieni premuto il microfono nella chat.

**Cosa passa da internet, e solo in questi casi**

| Quando | Chi riceve la richiesta |
|---|---|
| Apri la pagina Hugging Face, cerchi o scarichi un modello. Quando hai già un modello, la pagina Modelli chiede l’elenco dei modelli più noti e quanto pesano, di nuovo ogni mezz’ora mentre la guardi; quello che scrivi parte solo quando cerchi | Hugging Face |
| Il controllo della versione nuova, una volta al giorno. Si può spegnere. La versione del Microsoft Store non lo fa | GitHub |
| La versione del Microsoft Store, dalla 1.0.1, chiede allo Store gli aggiornamenti mentre è aperta: ogni ora, ogni tre ore dalla 1.2.0 | Microsoft |
| Scegli il motore NVIDIA nel setup | GitHub |
| A Windows manca WebView2, che disegna la finestra | Microsoft |
| Accendi l'uso del browser per OpenCode, o per un altro programma collegato | npm, poi i siti che il modello apre |
| Accendi la lettura dei manuali per OpenCode, o per un altro programma collegato | Context7, o il servizio che hai configurato |
| Dalla versione 1.0.1: un modello cerca sul web o legge una pagina da Claude Code, Codex, GitHub Copilot CLI o Pi. Ti chiede prima, se non scegli diversamente, e si può spegnere | Fino alla 1.2.x: Exa, poi le pagine che il modello legge. Dalla 1.3.0: Wikipedia e le pagine che il modello legge; Exa solo se lo accendi |
| Dalla versione 1.2.0: accendi Internet nella chat e dici di sì a una ricerca o a una pagina | Fino alla 1.2.x: Exa, che riceve le parole o l'indirizzo. Dalla 1.3.0: Wikipedia e la pagina stessa; Exa riceve le parole solo se lo accendi |
| Dalla versione 1.2.0: apri una pagina trovata dal modello | Il sito che apri, nel tuo browser |

Come ogni sito, questi servizi vedono il tuo indirizzo IP e seguono le loro regole. I programmi di chat che colleghi a Zanmato seguono le proprie.

**Togliere tutto.** La disinstallazione toglie Zanmato. La versione con il setup chiede cosa fare di modelli e impostazioni. Con la versione del Microsoft Store Windows toglie anche impostazioni e registri; i modelli restano nella tua cartella utente e puoi cancellarli. Se hai collegato OpenCode, la versione dello Store non può scollegarlo: cancella `plugins\zanmato` nella cartella di configurazione di OpenCode. Dalla versione 1.0.1, se hai collegato Codex, cancella anche `zanmato.config.toml` nella cartella di configurazione di Codex.

**Domande o segnalazioni:** [apri una segnalazione](https://github.com/lupanostefano/zanmato/issues). Le segnalazioni sono pubbliche: non scriverci dati personali.
