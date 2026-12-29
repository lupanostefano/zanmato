<div align="center">

<img src="grafica/testa-it.jpg" alt="Zanmato. L’IA è tua. Accendila. Un anello di luce attorno a un interruttore acceso." width="900">

<br><br>

[![Scaricalo gratis dal Microsoft Store](https://img.shields.io/badge/Scaricalo_gratis_dal_Microsoft_Store-fbfcfd?style=for-the-badge)](https://apps.microsoft.com/detail/9PDPFZQJMQQV)

![Windows 10 e 11](https://img.shields.io/badge/Windows-10_e_11-121418)
![NVIDIA, AMD, Intel](https://img.shields.io/badge/schede-NVIDIA%2C_AMD%2C_Intel-121418)
![Gratis](https://img.shields.io/badge/prezzo-gratis-121418)

### L’IA è tua. Accendila.

Zanmato è un harness per modelli di IA locali, su Windows: l’agente che lavora su file, terminale e progetti interi, e il motore che fa girare il modello (llama.cpp), in un solo programma.<br>
Propone il modello adatto alla scheda video, lo accende con un interruttore e mette ogni parametro del motore in chiaro: spiegato a parole, con la velocità misurata. Gratis, dal Microsoft Store.<br>
Usi Claude Code, Codex, OpenCode, Copilot CLI o Pi? La scheda Harness li collega allo stesso modello locale.

**Progettato e costruito da [Stefano Lupano](https://github.com/lupanostefano)** · [Read it in English](README.md)

<sub>Questa pagina su GitHub è la pagina del prodotto: documentazione, novità, privacy e segnalazioni. Zanmato è gratuito e il suo codice non è pubblico; il motore che esegue i modelli, <a href="https://github.com/ggml-org/llama.cpp">llama.cpp</a>, è aperto e leggibile da chiunque.</sub>

</div>

<br>

<table>
<tr>
<td width="33%"><img src="docs/on-it.webp" alt="Riassunto: il modello è acceso, con la memoria che occupa"></td>
<td width="33%"><img src="docs/models-it.webp" alt="Modelli: quelli già sul PC, con il loro peso e la loro luce"></td>
<td width="33%"><img src="docs/tweak-it.webp" alt="Tweak: la velocità misurata e i valori, spiegati"></td>
</tr>
<tr>
<td align="center"><b>Un interruttore</b><br>Cosa è acceso e quanta memoria occupa</td>
<td align="center"><b>I tuoi modelli</b><br>I file che hai già e il catalogo Hugging Face</td>
<td align="center"><b>Tweak</b><br>Spiegazioni semplici e velocità misurata</td>
</tr>
</table>

<sub>Zanmato parla italiano e inglese.</sub>

## Novità della 1.3.5

- **Un progetto da una frase.** «Sviluppa un gestionale per lo studio dentistico.» Il modello sceglie il linguaggio, costruisce il progetto su più file, scrive i test e li esegue.
- **Una memoria che tiene il filo.** Zanmato scrive un diario di ciò che è stato chiesto, dei file cambiati e dei comandi riusciti. In una chat nuova sulla stessa cartella il modello riparte da dove il lavoro si era fermato.
- **I lavori lunghi arrivano in fondo** anche a contesto pieno: i passi già fatti diventano una nota di fatti e il lavoro continua.
- **I programmi lasciati accesi** stanno in una riga sopra il campo di testo, con «Ferma» per ognuno.
- **Spento vuol dire spento.** Chiudere Zanmato libera la scheda video, e il motore resta spento finché non lo accendi.
- **Dopo un aggiornamento** Zanmato si riapre subito.

### Già nella 1.3.4

- **Il terminale nella chat.** Il modello scrive, compila, lancia i test e corregge quello che non passa, con gli strumenti del tuo PC.
- **I comandi scritti per Linux girano su Windows**, senza installare niente.
- **Un sì, e il modello lavora.** Ogni comando resta nel suo recinto, e quello che cambia si annulla.
- **I file di tutto il PC**, il catalogo per mestiere, gli scaricamenti in fila.

<img src="docs/nasce-it.webp" alt="Mentre il modello scrive il codice, migliaia di luci formano un pianeta con i suoi anelli" width="900">

<sub>Un’app mentre nasce: le luci seguono il codice che il modello sta scrivendo.</sub>

## Per iniziare

1. Installa Zanmato dal [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV). È gratuito e include tutto il necessario.
2. Scegli un modello. Zanmato consiglia quello più adatto alla tua scheda video, a partire da 3 GB.
3. Premi ON e scrivi.

Il Microsoft Store è l’unica fonte ufficiale.

## Il prodotto

**La memoria video torna tua.** Un modello locale occupa molti gigabyte anche quando non lo usi. OFF li restituisce a giochi, render e montaggio. ON riporta il modello.

**Nessuna riga di comando.** [llama.cpp](https://github.com/ggml-org/llama.cpp), uno dei motori di riferimento per l’IA locale, è già integrato e configurato.

**Tutto in vista.** La memoria usata su ogni scheda, lo spazio preso dagli altri programmi, la velocità misurata. Se qualcosa non va, una spiegazione in parole semplici.

**I modelli che hai già.** Zanmato riconosce i file GGUF compatibili di Ollama, LM Studio, Jan e Hugging Face e li usa dove sono. Nessuna seconda copia.

**Un catalogo che conosce il tuo PC.** Tendenze, novità e categorie di Hugging Face, con il peso reale di ogni modello e la versione più adatta al tuo PC.

**Ogni valore, spiegato.** Tweak dice a cosa serve ogni impostazione. Un pulsante misura la velocità reale.

**Su misura.** Vista Semplice o Completa, finestra tascabile o a schermo intero, cinque temi, il carattere che preferisci.

## La chat

<img src="docs/chat-it.webp" alt="La chat: una domanda, la risposta con il codice e il contatore del contesto. Risposta generata in locale da Qwen3.8 27B" width="900">

- **Allegati.** PDF, Word, Excel, PowerPoint, OpenDocument, RTF, testo, codice e immagini. Di ogni file vedi il peso in token prima dell’invio.
- **Contesto sotto controllo.** Quanti token usa la conversazione e che cosa li occupa. Quando si riempie puoi riassumere, e annullare il riassunto.
- **Confronto fianco a fianco.** Cambia un valore in Tweak: stessa domanda, nuova risposta, velocità misurata.
- **Ragionamento su misura.** Se il modello ha più livelli di ragionamento, li scegli dalla chat. Zanmato ricorda la scelta per ogni modello.
- **Immagini per ogni modello.** Se il tuo non vede, un altro modello sul tuo PC guarda foto e video e gli descrive che cosa c’è.
- **Ripresa della risposta.** Se il motore si ferma a metà, il testo resta e la risposta riprende da lì.

Le conversazioni sono salvate solo sul tuo PC e si cancellano una per una.

## Oltre la risposta

<img src="docs/app-it.webp" alt="La chat a sinistra e Luna, un’app delle fasi lunari scritta dal modello, già in funzione a destra. App scritta in locale da Qwen4 35B" width="900">

Scegli una cartella e il modello ci lavora: legge, cerca, crea, modifica, sposta. Ogni modifica mostra che cosa è cambiato e si può annullare.

- **Lavori lunghi.** Fino a 150 operazioni sui file per ogni richiesta. Se la memoria del modello si riempie, i risultati più vecchi fanno spazio. Quando si ferma, dice che cosa ha fatto e che cosa resta.
- **Riga per riga.** Ogni file cambiato dice quante righe sono state aggiunte e tolte. Un clic e vedi il confronto intero.
- **Progetti.** Una cartella, le sue regole, le sue conversazioni. Di’ «ricorda che…» e lo sapranno tutte.
- **App, accanto alla chat.** Descrivi un’app: quando è pronta si apre lì accanto e la provi subito, anche se ha moduli da compilare. È isolata, senza internet e senza i tuoi file.
- **Collaudo prima del «fatto».** Prima di consegnarti un’app, Zanmato la apre in una prova nascosta. Se qualcosa si rompe, il modello vede l’errore e può correggerlo. Ai modelli piccoli dà un compito più semplice e fino a quattro tentativi.
- **Programmi alla prova.** Il modello può eseguire i programmi JavaScript della tua cartella per vedere se funzionano davvero, in una copia chiusa dei file e senza internet.

<img src="docs/progetti-it.webp" alt="Zanmato a schermo intero: a sinistra i progetti e le conversazioni, al centro la chat. Risposta generata in locale da Qwen4 35B" width="900">

## Decidi tu cosa può fare

<img src="docs/permessi-it.webp" alt="Cosa può fare il modello: ogni funzione ha il suo interruttore, con quello che permette e la memoria che occupa" width="900">

Otto interruttori nella chat. Ognuno dice che cosa permette, quanto costa in memoria e se qualcosa esce dal PC.

| | |
|---|---|
| **File** | Lavora solo nella cartella che scegli: liberamente, con la tua conferma o in sola lettura. Per il Cestino e gli script chiede sempre, tranne quando accendi Automatica. Fuori può soltanto leggere, se glielo permetti. |
| **Ragiona** | Quanto il modello riflette prima di rispondere. |
| **Immagini** | Foto e video, anche con un modello che non vede. |
| **Internet** | Spento finché non lo accendi. SilverFly, il navigatore di Zanmato, apre le pagine dal tuo PC. Prima di ogni ricerca vedi le parole esatte e dici sì o no. |
| **Automatica** | Spenta finché non l’accendi, per tutta l’app o per un progetto. Il modello va avanti senza chiedere a ogni passo: nella cartella crea, cambia e cestina file da solo, e puoi annullare. Si ferma ancora prima di eliminare, inviare o pagare dentro un’app. |
| **Usa il PC** | Spento finché non lo accendi. Scrivi *apri Spotify* o *alza il volume* e Zanmato lo fa, anche con il modello spento. Con un modello acceso può usare un’app al posto tuo: chiede prima di ogni app nuova, e ogni volta per eliminare, inviare, pagare, salvare o chiudere. |
| **Prova i programmi** | Spento finché non lo accendi. Mostra il file e chiede prima di eseguirlo. |
| **Istruzioni** | Le tue regole e quelle del progetto, compresi i file AGENTS.md e CLAUDE.md. |

## La voce

<img src="docs/voice-it.webp" alt="Comandi a voce in Opzioni: tieni premuto Ctrl destro" width="280" align="right">

Tieni premuto **Ctrl destro** e parla. Zanmato scrive quello che dici dove si trova il cursore, oppure esegue: *apri YouTube*, *scorri giù*, *nuova scheda*, *copia*, *annulla*, *alza il volume*.

I comandi funzionano in italiano e in inglese, la dettatura in circa 30 lingue. Il riconoscimento avviene sul tuo PC, con un modello di circa 1 GB scaricato una sola volta.

L’ascolto continuo è facoltativo e vale solo per i comandi.

<br clear="right">

## Per i tuoi strumenti

Quando è acceso, Zanmato offre un indirizzo compatibile con OpenAI, raggiungibile solo dal tuo PC:

```text
http://127.0.0.1:8080/v1
```

Se la porta 8080 è occupata, Zanmato ne sceglie un’altra e la mostra in Opzioni.

La scheda **Harness** trova gli agenti da terminale installati, OpenCode, Claude Code, Codex, GitHub Copilot CLI e Pi, e li collega al modello locale. Gli interruttori decidono che cosa può fare il modello: vedere immagini, navigare, modificare file, eseguire comandi.

## Requisiti

Windows 10 (versione 1809 o successiva) o Windows 11, a 64 bit. Più memoria video ha la scheda, più grande può essere il modello.

| Memoria video | Modello consigliato | Da scaricare |
|---|---|---|
| 4 GB o più | [Qwen3-VL 4B](https://huggingface.co/Qwen/Qwen3-VL-4B-Instruct-GGUF) | 3,0 GB |
| 8 GB o più | [Qwen3-VL 8B](https://huggingface.co/Qwen/Qwen3-VL-8B-Instruct-GGUF) | 5,8 GB |
| 12 GB o più | [Gemma 4 12B](https://huggingface.co/google/gemma-4-12B-it-qat-q4_0-gguf) | 7,2 GB |
| 24 GB o più | [Qwen3.8 27B](https://huggingface.co/unsloth/Qwen3.8-27B-GGUF) | 17,5 GB |

Tutti leggono le immagini e hanno licenza Apache 2.0. Senza scheda video Zanmato usa il processore, a velocità inferiore.

## Privacy verificabile

Nessun account, nessuna pubblicità, nessuna raccolta di dati.

- **Scollega la rete.** Con il modello già scaricato, chat e voce continuano a funzionare.
- **Osserva il microfono.** Windows mostra un’icona accanto all’orologio ogni volta che un programma ascolta.
- **Leggi le prove.** La [scheda tecnica](docs/SCHEDA-TECNICA.md) mostra quali attacchi ha superato Zanmato, che cosa resta aperto e come provarla da soli.
- **Leggi l’informativa.** [PRIVACY.md](PRIVACY.md) elenca ogni caso in cui qualcosa passa da internet, e chi lo riceve.

## Domande

<details>
<summary><b>È davvero gratuito?</b></summary><br>

Sì, a casa e al lavoro. Nessun periodo di prova, nessuna versione a pagamento, nessuna funzione bloccata. Chi vuole sostenere il progetto può [offrire un caffè](https://ko-fi.com/hikari22).

</details>

<details>
<summary><b>Come si aggiorna?</b></summary><br>

Da solo, dal Microsoft Store, quando il modello è spento e la finestra è chiusa. Con gli aggiornamenti automatici disattivati, o con una connessione a consumo, Zanmato avvisa soltanto. Le novità sono nel [registro delle versioni](CHANGELOG.md), in inglese.

</details>

<details>
<summary><b>Convive con Ollama, LM Studio e Jan?</b></summary><br>

Sì. Zanmato usa il proprio motore accanto a loro e riutilizza i modelli già scaricati, quando il formato lo permette. Non controlla quei programmi.

</details>

<details>
<summary><b>Il codice è pubblico?</b></summary><br>

No, per scelta. Zanmato può aprire il microfono, premere tasti e avviare programmi: la provenienza di ogni copia deve essere una sola, il Microsoft Store, verificata e firmata. Il motore che esegue i modelli, [llama.cpp](https://github.com/ggml-org/llama.cpp), è aperto e leggibile da chiunque.

Le versioni fino alla 1.1.0 sono uscite con licenza GPLv3. Tutte le condizioni sono in [una pagina](LICENSE.md).

</details>

<details>
<summary><b>Note e limiti</b></summary><br>

- **Modelli.** Le risposte sono generate da un modello e possono contenere errori. I modelli piccoli sbagliano più spesso, soprattutto con le immagini, nell’uso delle app e nel crearne di nuove: conti e testi vanno controllati. Per segnalare un problema: **Opzioni → Segnala**.
- **Schede video.** Zanmato è verificato su NVIDIA GeForce RTX. Le schede AMD e Intel sono supportate dal motore, ma non ancora verificate: [ogni esperienza è utile](https://github.com/lupanostefano/zanmato/issues/new/choose).
- **Internet.** La ricerca usa Wikipedia, quindi le notizie recenti possono mancare. Exa cerca su tutto il web e può usare le parole per addestrare i suoi modelli: è spenta finché non la si accende. Le pagine che funzionano solo con JavaScript, o che rifiutano i programmi, non si leggono.
- **Prova i programmi.** Se scegli «Sempre» per una cartella, Zanmato non chiede più per quella cartella. Un programma in prova può vedere il nome utente di Windows e il nome del PC. Non ha accesso a internet.
- **Usa il PC.** Browser, terminali, gestori di password e impostazioni di Windows sono esclusi.
- **File.** Il permesso finisce quando chiudi Zanmato. Solo i progetti lo conservano.
- **App in prova.** I dati salvati da un’app aperta accanto alla chat spariscono quando la chiudi.
- **Documenti.** I PDF scansionati contengono immagini, non testo. Dei video vengono letti alcuni fotogrammi, senza audio.
- **Voce.** Con l’ascolto continuo anche altre voci vicine possono impartire comandi. Windows non permette la dettatura nelle finestre aperte come amministratore.
- **Altri programmi.** Quelli sul tuo PC possono usare l’indirizzo locale senza password. La scheda Harness riguarda i programmi da terminale, non le app e le estensioni di VS Code, e avvisa quando il contesto del modello è troppo piccolo.
- **Formati.** Alcuni formati di Ollama non si aprono con llama.cpp.

</details>

## Chi c’è dietro

Zanmato è progettato, costruito e firmato da **[Stefano Lupano](https://github.com/lupanostefano)**, con l’aiuto di strumenti di IA. Fa parte di [Hikari Hasegawa](https://github.com/lupanostefano/hikarihasegawa), una collezione di programmi gratuiti, locali e privati, insieme a [VersoCon](https://github.com/lupanostefano/versocon), che converte i file senza caricarli da nessuna parte.

Due principi. **Misurato, non promesso**: Zanmato mostra la velocità e la memoria del tuo PC, non quelle di una scheda tecnica. **È tuo**: funziona con i file e i programmi che hai già, e puoi smettere di usarlo quando vuoi.

Una stella qui, o una recensione sul [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV), aiuta altre persone a trovarlo.

## Crediti

[llama.cpp](https://github.com/ggml-org/llama.cpp), [FFmpeg](https://ffmpeg.org), [Node.js](https://nodejs.org), [Playwright MCP](https://github.com/microsoft/playwright-mcp) e, per la voce, [Qwen3-ASR 0.6B](https://huggingface.co/ggml-org/Qwen3-ASR-0.6B-GGUF) del gruppo Qwen. Le licenze sono in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Copyright © 2026 Stefano Lupano.
