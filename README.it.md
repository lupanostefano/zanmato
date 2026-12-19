<div align="center">

<img src="grafica/testa-it.jpg" alt="Zanmato, di Stefano Lupano: l'IA sulla tua scheda video. Un interruttore: acceso, spento." width="900">

<br><br>

[![Scaricalo gratis dal Microsoft Store](https://img.shields.io/badge/Scaricalo_gratis_dal_Microsoft_Store-f5f1e7?style=for-the-badge&logoColor=0b0d0e)](https://apps.microsoft.com/detail/9PDPFZQJMQQV)

![Windows 10 e 11](https://img.shields.io/badge/Windows-10_e_11-1b1f20)
![NVIDIA, AMD, Intel](https://img.shields.io/badge/schede-NVIDIA%2C_AMD%2C_Intel-1b1f20)
![Gratis](https://img.shields.io/badge/prezzo-gratis-1b1f20)

### La tua scheda video sa far girare l'IA. Zanmato le dà un interruttore.

Scegli un modello, premi ON e gira sul tuo PC. Premi OFF e la memoria torna tua.<br>
Niente comandi, niente account, niente abbonamento.

**Progettato e costruito da [Stefano Lupano](https://github.com/lupanostefano)** · [Read it in English](README.md)

</div>

<br>

<table>
<tr>
<td width="33%"><img src="docs/on.png" alt="Riepilogo: il modello è acceso, con la memoria usata su ogni scheda"></td>
<td width="33%"><img src="docs/models.png" alt="Modelli: le versioni di un modello di Hugging Face con il loro peso"></td>
<td width="33%"><img src="docs/tweak.png" alt="Tweak: i valori, la memoria su ogni scheda e la velocità misurata"></td>
</tr>
<tr>
<td align="center"><b>Un interruttore</b><br>Cosa è acceso e quanta memoria occupa</td>
<td align="center"><b>I tuoi modelli</b><br>I file che hai già e il catalogo di Hugging Face</td>
<td align="center"><b>Tweak</b><br>Spiegazioni semplici e velocità misurata</td>
</tr>
</table>

Le immagini sono in inglese, ma Zanmato parla anche italiano.

## Come si prende

1. Installa Zanmato dal [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV). È gratis e ha già dentro tutto quello che serve: circa 770 MB.
2. Aprilo e scegli un modello. Zanmato te ne consiglia uno adatto alla tua scheda, da circa 3 GB da scaricare.
3. Premi ON, apri la linguetta della chat, scrivi.

Lo Store è l'unico posto dove pubblico Zanmato. Se lo trovi altrove, non viene da me.

## Perché ti piacerà

**La scheda video torna tua.** Un modello locale occupa molti gigabyte di memoria video anche quando non lo usi. Premi OFF prima di un gioco o di un render e la memoria è libera. Premi ON e il modello torna.

**Niente comandi.** [llama.cpp](https://github.com/ggml-org/llama.cpp) è uno dei motori migliori per l'IA locale, ma è fatto di comandi e opzioni. Zanmato lo porta con sé, già pronto, e lo mette dietro un interruttore.

**Vedi cosa succede.** Quanta memoria prende il modello su ogni scheda, quanta ne prendono gli altri programmi, quanto è veloce a scrivere e, se qualcosa va storto, cosa è successo in parole semplici.

**Nessuna seconda copia dei modelli.** Zanmato guarda nelle solite cartelle di Ollama, LM Studio, Jan e Hugging Face e usa i file GGUF compatibili dove sono. Alcuni formati di Ollama non si aprono con llama.cpp.

**Cambi un valore, vedi la differenza.** Ogni valore in Tweak dice a cosa serve e, quando motore e scheda lo permettono, quanta memoria chiederà. Poi un pulsante misura la velocità vera.

**Chiaro o scuro.** Scegli un tema, o lascia che Zanmato segua Windows.

## Parla con il tuo modello

<img src="docs/chat.png" alt="La chat: una domanda, la risposta con il codice e il contatore del contesto. Risposta vera di Qwen3.8 27B su una RTX 3090 Ti e una RTX 5060 Ti" width="900">

Apri la linguetta accanto al pannello e scrivi. Se il modello è spento, si accende.

- **Allegati.** Testo e codice, PDF, Word, Excel, PowerPoint, OpenDocument, RTF e immagini, se il modello le vede. Di ognuno vedi il peso in token prima di inviarlo. I PDF scansionati contengono foto di pagine, non testo: non c'è niente da leggere.
- **Contatore del contesto.** Quanti token usa la conversazione, contati dal modello stesso, e cosa li occupa. Quando si riempie puoi riassumere, e tornare indietro se il riassunto non ti piace.
- **Prima e dopo.** Cambi un valore in Tweak e la chat si offre di rispondere di nuovo alla stessa domanda, fianco a fianco, con la velocità misurata. Un clic rimette i valori di prima.
- **Non si perde niente.** Se il motore si ferma a metà, il testo resta e la risposta può continuare da lì.
- **Pagine e codice.** Il codice è colorato. Una pagina scritta dal modello si apre nel browser, con JavaScript spento finché non lo accendi tu.

Le conversazioni sono salvate solo sul tuo PC e puoi cancellarle una per una.

## Parla al tuo PC

<img src="docs/voice.png" alt="Comandi a voce in Opzioni: tieni premuto Ctrl destro, pronto su una RTX 5060 Ti" width="280" align="right">

Tieni premuto **Ctrl destro** e parla. Zanmato scrive quello che dici dove c'è il cursore, oppure esegue il comando: *apri YouTube*, *scorri giù*, *nuova scheda*, *copia*, *annulla*, *alza il volume*. I comandi funzionano in italiano e in inglese, la dettatura nelle lingue che il modello della voce conosce (circa 30).

Puoi anche lasciare il microfono sempre acceso, solo per i comandi. In quel caso può dare comandi anche chi parla vicino a te, o un video: Zanmato te lo ricorda quando lo accendi.

La voce diventa testo sul tuo PC, con un piccolo modello che scarichi una volta (circa 1 GB). Spegni i comandi a voce e la sua memoria torna libera. Windows non permette a un programma normale di scrivere nelle finestre aperte come amministratore, quindi lì la dettatura non arriva.

<br clear="right">

## Usalo dagli altri programmi

Quando è acceso, Zanmato risponde a questo indirizzo, solo dal tuo PC:

```text
http://127.0.0.1:8080/v1
```

Mettilo come indirizzo di base in qualsiasi programma che accetta un indirizzo compatibile con OpenAI. Se la porta 8080 è occupata, Zanmato ne sceglie un'altra: la trovi in Opzioni, con il pulsante per copiarla. Gli altri programmi del tuo PC possono usare questo indirizzo senza password.

**Agenti per programmare.** La scheda Harness trova OpenCode, Claude Code, Codex, GitHub Copilot CLI e Pi sul tuo PC e li collega al tuo modello locale. Con gli interruttori decidi cosa può fare il modello: vedere immagini, navigare, cambiare file, eseguire comandi. Vale per i programmi da terminale, non per le app e le estensioni di VS Code. Questi programmi riempiono una parte del contesto prima della tua prima domanda, e Zanmato ti avvisa quando quello del modello è troppo piccolo.

## Che PC serve?

Windows 10 (versione 1809 o successiva) o Windows 11, a 64 bit. La differenza la fa la scheda video: più memoria ha, più grande può essere il modello.

| Memoria video | Zanmato consiglia |
|---|---|
| 4 GB o più | [Qwen3-VL 4B](https://huggingface.co/Qwen/Qwen3-VL-4B-Instruct-GGUF), 3,0 GB da scaricare |
| 8 GB o più | [Qwen3-VL 8B](https://huggingface.co/Qwen/Qwen3-VL-8B-Instruct-GGUF), 5,8 GB da scaricare |
| 12 GB o più | [Gemma 4 12B](https://huggingface.co/google/gemma-4-12B-it-qat-q4_0-gguf), 7,2 GB da scaricare |
| 24 GB o più | [Qwen3.8 27B](https://huggingface.co/unsloth/Qwen3.8-27B-GGUF), 17,5 GB da scaricare |

Vedono tutti le immagini e hanno una licenza libera (Apache 2.0). Puoi anche cercare su Hugging Face da dentro Zanmato, o usare i file GGUF che hai già. Senza scheda video Zanmato usa il processore: funziona, solo più piano.

L'ho provato su una RTX 3090 Ti e una RTX 5060 Ti. **Il motore supporta le schede AMD e Intel, ma non le ho provate di persona.** Se ne hai una, [dimmi come va](https://github.com/lupanostefano/zanmato/issues/new/choose): aiuta molto.

## Privato, e lo puoi verificare

Zanmato non ha account, pubblicità o statistiche, e a me non arriva niente. Non devi fidarti sulla parola:

- **Stacca internet.** Una volta scaricato il modello, chat e voce continuano a funzionare.
- **Guarda il microfono.** Windows mostra un'icona vicino all'orologio quando un programma ascolta. Con i comandi a voce spenti, Zanmato lo apre solo mentre tieni premuto il microfono nella chat. Puoi anche bloccarlo da Windows, in Impostazioni, Privacy.
- **Leggi l'elenco.** [PRIVACY.md](PRIVACY.md) dice ogni caso in cui qualcosa passa da internet, e chi lo riceve.

## Perché non puoi leggere il suo codice

Il codice aperto mi piace. Di [VersoCon](https://github.com/lupanostefano/versocon) e [Gravitone](https://github.com/lupanostefano/Gravitone) puoi leggere ogni riga. Zanmato è un'eccezione, ed è una scelta.

Questo programma può aprire il microfono, premere tasti al posto tuo e avviare altri programmi. Con una cosa così, la domanda che conta di più è da dove viene la tua copia. Voglio che la risposta sia una sola, e semplice: dal Microsoft Store, dopo i controlli di Microsoft, firmata e sempre aggiornata. Se il codice fosse qui, chiunque potrebbe distribuirne una copia cambiata, con lo stesso nome, lo stesso anello e qualcosa in più dentro, e per te sarebbe difficile accorgertene.

Ha un prezzo, e non lo nascondo: non puoi controllare il mio lavoro riga per riga. Per questo contano le verifiche qui sopra, che puoi fare senza fidarti di me. La parte che fa girare i modelli, [llama.cpp](https://github.com/ggml-org/llama.cpp), resta aperta e chiunque può leggerla.

L'eccezione si ferma al codice. Zanmato resta gratis, sul tuo PC, senza account.

Le versioni fino alla 1.1.0 sono uscite con la licenza GPLv3, e quello che dicono le Opzioni sul codice aperto si riferisce a loro. [Tutte le condizioni](LICENSE.md) stanno in una pagina.

## Domande

<details>
<summary><b>È davvero gratis?</b></summary><br>

Sì, a casa e al lavoro. Nessun periodo di prova, nessuna versione a pagamento, nessuna funzione bloccata. Se ti piace puoi [offrirmi un caffè](https://ko-fi.com/hikari22), ma nell'app non cambia niente.

</details>

<details>
<summary><b>Come si aggiorna?</b></summary><br>

Da solo, dallo Store, quando il modello è spento e la finestra è chiusa. Se hai spento gli aggiornamenti automatici dello Store, o hai una connessione a consumo, Zanmato ti avvisa soltanto. Le novità sono nel [registro delle versioni](CHANGELOG.md), in inglese.

</details>

<details>
<summary><b>Uso già Ollama, LM Studio o Jan. Devo lasciarli?</b></summary><br>

No. Zanmato fa girare il suo llama.cpp accanto a loro e riusa i modelli che hanno scaricato, quando il formato lo permette. Non controlla quei programmi.

</details>

<details>
<summary><b>Le risposte sono sempre giuste?</b></summary><br>

No. Le scrive un modello, e può sbagliare. Se una risposta è offensiva o qualcosa non funziona, usa **Opzioni → Segnala**: si apre questa pagina.

</details>

## Chi lo fa

Sono **Stefano Lupano**. Zanmato lo progetto, lo costruisco e lo provo da solo, e lo firmo con il mio nome.

L'IA locale è già abbastanza buona da servire ogni giorno. A tenere lontane le persone è quello che viene prima della prima risposta: comandi, formati, memoria che finisce senza un perché. Zanmato è nato come un piccolo pannello per accendere e spegnere llama.cpp. Poi si è preso carico del resto, un problema alla volta.

Due regole:

- **Misurato, non promesso.** Zanmato mostra la velocità e la memoria del tuo PC, non del mio. Quello che non ho provato è scritto come non provato.
- **È tuo.** Funziona con i file e i programmi che hai già, e puoi andartene quando vuoi.

Costruisco con strumenti di IA, e li uso molto. Le decisioni, i controlli e gli errori sono miei.

Zanmato fa parte di [Hikari Hasegawa](https://github.com/lupanostefano/hikarihasegawa), il nome che do ai miei programmi gratuiti. Se ti piace, prova [VersoCon](https://github.com/lupanostefano/versocon), che converte i tuoi file senza caricarli da nessuna parte, e [Gravitone](https://github.com/lupanostefano/Gravitone), un vero Dock per Windows 11.

## Crediti

Zanmato si regge su [llama.cpp](https://github.com/ggml-org/llama.cpp), [FFmpeg](https://ffmpeg.org), [Node.js](https://nodejs.org) e [Playwright MCP](https://github.com/microsoft/playwright-mcp). La voce usa [Qwen3-ASR 0.6B](https://huggingface.co/ggml-org/Qwen3-ASR-0.6B-GGUF) del gruppo Qwen. Le loro licenze sono in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Se Zanmato ti è utile, una stella qui o una recensione sul [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV) aiuta altre persone a trovarlo.

Copyright © 2026 Stefano Lupano.
