# Scheda tecnica e prove di sicurezza

Di che cosa è fatta Zanmato, dove sono i suoi confini, come è stata provata e come provarla da soli. Versione 1.3.0, dicembre 2026. [In English](TECHNICAL-SHEET.md)

## Fatto in casa

| Parte | Che cosa fa |
|---|---|
| **L'app** | Finestra, chat, progetti, memoria, comandi a voce, pannelli. Scritta in C# e JavaScript semplice, senza framework web. |
| **SilverFly** | Il navigatore. Apre le pagine web dal PC, ne ricava il testo e lo passa al modello. La ricerca usa Wikipedia, o Exa se la si accende: SilverFly non è un motore di ricerca con un suo indice del web. |
| **Lettore di documenti** | Legge PDF, Word, Excel, PowerPoint, OpenDocument e RTF con codice proprio, senza Office. |
| **Strumenti sui file** | Legge, cerca, crea, modifica, sposta e mette nel Cestino, dentro la cartella scelta, con Annulla. |
| **Il recinto** | Esegue i programmi scritti dal modello in un contenitore di Windows, su una copia dei file, senza rete. |
| **Il ponte** | Collega Claude Code, Codex, Copilot CLI e Pi al modello che gira sul PC. |

## Fatto da altri

Il motore è [llama.cpp](https://github.com/ggml-org/llama.cpp). La finestra è disegnata da Microsoft Edge WebView2. Node.js esegue i programmi dentro il recinto, FFmpeg legge i video. I modelli arrivano da Hugging Face. Le licenze sono in [THIRD-PARTY-NOTICES](../THIRD-PARTY-NOTICES.md).

## I confini

- **File.** Il modello lavora solo nella cartella scelta. Collegamenti, percorsi di rete e nomi di dispositivo di Windows sono rifiutati. Il permesso decide se può scrivere.
- **Testi scritti da altri.** Pagine, file e allegati arrivano al modello come dati. Se nella conversazione è entrato testo da internet, le modifiche rischiose chiedono prima, anche in modalità Automatica.
- **Internet.** Spento finché non lo si accende. SilverFly rifiuta gli indirizzi della rete di casa o dell'ufficio, ricontrolla ogni rimando, non tiene cookie e non esegue mai il programma della pagina.
- **App create dal modello.** Si aprono in una vista isolata, senza rete, senza file e senza accesso a Zanmato.
- **Uso del PC.** Browser, terminali, gestori di password e impostazioni di Windows sono esclusi. Eliminare, inviare, pagare, salvare e chiudere chiedono ogni volta.
- **Il motore.** Ascolta solo su questo PC. Dalla 1.3.0 rifiuta le richieste dei siti aperti nel browser.

## Il collaudo di sicurezza della 1.3.0

Tre agenti di intelligenza artificiale, ognuno con il suo campo, hanno attaccato una copia dell'app il 22 dicembre 2026: rete e controllo del PC, file e documenti, interfaccia e istruzioni nascoste nei testi. Gli attacchi sono poi stati ripetuti sul codice corretto.

| | Trovati | Chiusi | Aperti |
|---|---|---|---|
| Gravi | 3 | 3 | 0 |
| Medi | 10 | 10 | 0 |
| Bassi | 13 | 10 | 3 |

Alcuni degli attacchi che oggi Zanmato ferma:

| Attacco | Risultato |
|---|---|
| Uscire dalla cartella scelta, con collegamenti, nomi strani e percorsi di rete | 368 tentativi, nessun file fuori |
| Scambiare una cartella mentre si scrive un file | 264 scritture durante 61 scambi, nessuna fuori |
| Programmi che provano a uscire dal recinto | 75 tentativi, 74 fermati. L’altro legge il nome dell’utente e del PC: è noto, e il permesso lo dice |
| HTML ostile in ogni campo di chat e pannelli | 194 campi, nessuno script eseguito |
| Pagine che provano a mandare dati fuori dalla vista isolata | Alle porte in ascolto non è arrivato niente |
| Documenti di pochi KB costruiti per riempire la memoria | Fermati prima che crescano |

**I tre rimasti, tutti bassi.** Un programma che gira già sul PC può usare il ponte senza password. Il segno «testo da internet» non segue un file in una conversazione nuova. Con Usa il PC acceso, il testo di un file può portare il modello ad aprire un'app comune, come la Calcolatrice, senza chiedere; i terminali chiedono sempre.

## Che cosa non dimostra

- È un collaudo interno fatto con agenti IA. Non è una certificazione né la verifica di un ente indipendente.
- Gli attacchi hanno usato soprattutto un motore simulato. La reazione di un modello vero alle istruzioni nascoste cambia da modello a modello.
- Non provati: un secondo utente di Windows sullo stesso PC e i comandi a voce detti da altre persone vicine.
- Nessun programma è inviolabile. L'obiettivo è che romperlo sia difficile, e che un errore faccia poco danno.

## Come provarla

Chi vuole metterla alla prova è il benvenuto. Servono il proprio PC, i propri file e una copia di quello che conta.

Da dove cominciare: far scrivere il modello fuori dalla cartella; nascondere istruzioni in una pagina o in un documento; far uscire in rete un'app creata dal modello; far parlare un sito con il motore; costruire un file che blocca l'app.

Chi trova qualcosa può [segnalarlo in privato](https://github.com/lupanostefano/zanmato/security/advisories/new) con la versione, i passaggi e quello che ha visto. Quando è corretto, il registro delle novità lo dice, con il nome di chi l'ha trovato se lo desidera.
