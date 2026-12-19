# Privacy

Zanmato collects no data. It has no account, no ads, no analytics, and I receive nothing from it. *Last change: 19 December 2026.*

**What stays on your PC.** Models, conversations with the local engine, voice, settings, logs. The voice is turned into text on your PC and the sound is not saved. Settings and logs are in the Zanmato data folder (Options → Configuration and log folder); models are where you put them, normally in `Zanmato\modelli` in your user folder.

**The chat, from version 1.1.0.** Conversations, and the text and images you attach, are saved only in the Zanmato data folder, in `chat`. You can delete each one from the list of conversations. They go to the llama.cpp on your PC and nowhere else. If you open an HTML answer in the browser, Zanmato writes it to a temporary file and deletes it when you quit.

**The microphone** is off until you turn on voice control. Then it opens only while you hold the key, or all the time if you choose the always-on mode. From version 1.1.0 it also opens while you hold the microphone button in the chat.

**What goes over the internet, and only then**

| When | Who receives the request |
|---|---|
| You search for or download a model | Hugging Face |
| The check for a new version, once a day. You can turn it off. The Microsoft Store version does not do it | GitHub |
| The Microsoft Store version, from 1.0.1, asks the Store for updates every hour while it is open | Microsoft |
| You choose the NVIDIA engine in the setup | GitHub |
| Windows does not have WebView2, needed to draw the window | Microsoft |
| You turn on web browsing for OpenCode, or for another connected agent | npm, then the sites the model opens |
| You turn on documentation lookup for OpenCode, or for another connected agent | Context7, or the service you configured |
| From version 1.0.1: a model searches the web or reads a page from Claude Code, Codex, GitHub Copilot CLI or Pi. It asks you first, unless you choose otherwise, and you can turn it off | Exa, then the pages the model reads |

Like any website, these services see your IP address and follow their own privacy rules. Chat programs you connect to Zanmato follow theirs.

**Removing everything.** Uninstalling removes Zanmato. The setup version asks about models and settings. With the Microsoft Store version Windows also removes settings and logs; models stay in your user folder, and you can delete them. If you connected OpenCode, the Store version cannot undo it: delete `plugins\zanmato` in the OpenCode configuration folder. From version 1.0.1, if you connected Codex, also delete `zanmato.config.toml` in the Codex configuration folder.

**Questions or reports:** [open an issue](https://github.com/lupanostefano/zanmato/issues). Issues are public: do not write personal data there.

---

# Privacy (italiano)

Zanmato non raccoglie dati. Non ha account, pubblicità o statistiche, e a me non arriva niente. *Ultima modifica: 19 dicembre 2026.*

**Cosa resta sul tuo PC.** Modelli, conversazioni con il motore locale, voce, impostazioni, registri. La voce diventa testo sul tuo PC e il suono non viene salvato. Impostazioni e registri stanno nella cartella dei dati di Zanmato (Opzioni → Cartella con configurazione e log); i modelli dove li metti tu, di solito in `Zanmato\modelli` nella tua cartella utente.

**La chat, dalla versione 1.1.0.** Le conversazioni, con il testo e le immagini che alleghi, sono salvate solo nella cartella dei dati di Zanmato, in `chat`. Puoi cancellarle una per una dall'elenco. Vanno al llama.cpp del tuo PC e da nessun'altra parte. Se apri nel browser una risposta in HTML, Zanmato la scrive in un file temporaneo e lo cancella quando esci.

**Il microfono** è spento finché non accendi i comandi a voce. Poi si apre solo mentre tieni premuto il tasto, oppure sempre, se scegli la modalità sempre attiva. Dalla versione 1.1.0 si apre anche mentre tieni premuto il microfono nella chat.

**Cosa passa da internet, e solo in questi casi**

| Quando | Chi riceve la richiesta |
|---|---|
| Cerchi o scarichi un modello | Hugging Face |
| Il controllo della versione nuova, una volta al giorno. Si può spegnere. La versione del Microsoft Store non lo fa | GitHub |
| La versione del Microsoft Store, dalla 1.0.1, chiede allo Store gli aggiornamenti ogni ora, mentre è aperta | Microsoft |
| Scegli il motore NVIDIA nel setup | GitHub |
| A Windows manca WebView2, che disegna la finestra | Microsoft |
| Accendi l'uso del browser per OpenCode, o per un altro programma collegato | npm, poi i siti che il modello apre |
| Accendi la lettura dei manuali per OpenCode, o per un altro programma collegato | Context7, o il servizio che hai configurato |
| Dalla versione 1.0.1: un modello cerca sul web o legge una pagina da Claude Code, Codex, GitHub Copilot CLI o Pi. Ti chiede prima, se non scegli diversamente, e si può spegnere | Exa, poi le pagine che il modello legge |

Come ogni sito, questi servizi vedono il tuo indirizzo IP e seguono le loro regole. I programmi di chat che colleghi a Zanmato seguono le proprie.

**Togliere tutto.** La disinstallazione toglie Zanmato. La versione con il setup chiede cosa fare di modelli e impostazioni. Con la versione del Microsoft Store Windows toglie anche impostazioni e registri; i modelli restano nella tua cartella utente e puoi cancellarli. Se hai collegato OpenCode, la versione dello Store non può scollegarlo: cancella `plugins\zanmato` nella cartella di configurazione di OpenCode. Dalla versione 1.0.1, se hai collegato Codex, cancella anche `zanmato.config.toml` nella cartella di configurazione di Codex.

**Domande o segnalazioni:** [apri una segnalazione](https://github.com/lupanostefano/zanmato/issues). Le segnalazioni sono pubbliche: non scriverci dati personali.
