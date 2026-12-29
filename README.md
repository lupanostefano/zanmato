<div align="center">

<img src="grafica/testa.jpg" alt="Zanmato. Your AI. Switch it on. A ring of light around a switch that is on." width="900">

<br><br>

[![Get it free from the Microsoft Store](https://img.shields.io/badge/Get_it_free_from_the_Microsoft_Store-fbfcfd?style=for-the-badge)](https://apps.microsoft.com/detail/9PDPFZQJMQQV)

![Windows 10 and 11](https://img.shields.io/badge/Windows-10_and_11-121418)
![NVIDIA, AMD, Intel](https://img.shields.io/badge/cards-NVIDIA%2C_AMD%2C_Intel-121418)
![Free](https://img.shields.io/badge/price-free-121418)

### Your AI. Switch it on.

Zanmato is an agent harness for local AI models on Windows: the agent that works on files, the terminal and whole projects, and the engine that runs the model (llama.cpp), in one program.<br>
It suggests a model that fits your graphics card, switches it on with one switch, and lays out every engine setting in plain words, with measured speed. Free, on the Microsoft Store.<br>
Already using Claude Code, Codex, OpenCode, Copilot CLI or Pi? The Harness tab connects them to the same local model.

**Designed and built by [Stefano Lupano](https://github.com/lupanostefano)** · [Leggi in italiano](README.it.md)

<sub>This repository is Zanmato's product page: documentation, changelog, privacy policy and issues. Zanmato is free, and its code is not public; the engine that runs the models, <a href="https://github.com/ggml-org/llama.cpp">llama.cpp</a>, is open and readable by anyone.</sub>

</div>

<br>

<table>
<tr>
<td width="33%"><img src="docs/on-en.webp" alt="Overview: the model is on, with the memory it takes"></td>
<td width="33%"><img src="docs/models-en.webp" alt="Models: the ones already on the PC, with their size and their light"></td>
<td width="33%"><img src="docs/tweak-en.webp" alt="Tweak: measured speed and settings, explained"></td>
</tr>
<tr>
<td align="center"><b>One switch</b><br>What is running, and how much memory it takes</td>
<td align="center"><b>Your models</b><br>Local files and the Hugging Face catalog</td>
<td align="center"><b>Tweak</b><br>Plain explanations and measured speed</td>
</tr>
</table>

## New in 1.3.5

- **A project from one sentence.** “Build a management program for the dental practice.” The model picks the language, builds the project across several files, writes the tests and runs them.
- **A memory that keeps the thread.** Zanmato writes a diary of what was asked, which files changed and which commands passed. In a new chat on the same folder, the model picks up where the work stopped.
- **Long jobs reach the end** even when the context fills up: the steps already done become a note of facts and the work goes on.
- **Programs left running** sit on one line above the message box, with a Stop button for each.
- **Off means off.** Closing Zanmato frees the graphics card, and the engine stays off until you turn it on.
- **After an update** Zanmato reopens straight away.

### Also in 1.3.4

- **The terminal in the chat.** The model writes, builds, runs the tests and fixes what fails, with the tools on your PC.
- **Commands written for Linux run on Windows**, with nothing to install.
- **One yes, and the model works.** Every command stays inside its enclosure, and what it changes can be undone.
- **Files across the PC**, the catalog by field, downloads in a queue.

<img src="docs/nasce-en.webp" alt="While the model writes the code, thousands of lights form a planet with its rings" width="900">

<sub>An app coming alive: the lights follow the code the model is writing.</sub>

## Get started

1. Install Zanmato from the [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV). It is free and includes everything it needs.
2. Pick a model. Zanmato recommends the one that best fits your graphics card, starting at 3 GB.
3. Press ON and write.

The Microsoft Store is the only official source.

## The product

**Your video memory, back.** A local model holds many gigabytes even when idle. OFF hands them back to games, rendering and editing. ON brings the model back.

**No command line.** [llama.cpp](https://github.com/ggml-org/llama.cpp), one of the reference engines for local AI, comes built in and configured.

**Everything in view.** Memory used on each card, space taken by other programs, measured speed. When something goes wrong, an explanation in plain words.

**The models you already have.** Zanmato finds compatible GGUF files from Ollama, LM Studio, Jan and Hugging Face and uses them where they are. No second copy.

**A catalogue that knows your PC.** Trends, new releases and categories from Hugging Face, with the real size of each model and the version that best fits your PC.

**Every setting, explained.** Tweak says what each setting does. One button measures the real speed.

**Made to measure.** Simple or Complete view, pocket-sized or full screen, five themes, the font you prefer.

## The chat

<img src="docs/chat-en.webp" alt="The chat: a question, the answer with code, and the context counter. Answer generated locally by Qwen3.8 27B" width="900">

- **Attachments.** PDF, Word, Excel, PowerPoint, OpenDocument, RTF, text, code and images. You see each file’s weight in tokens before sending.
- **Context, accounted for.** How many tokens the conversation uses and what fills them. When it is full you can summarize, and undo the summary.
- **Side-by-side comparison.** Change a setting in Tweak: same question, new answer, measured speed.
- **Reasoning, your way.** If the model has several reasoning levels, you pick one in the chat. Zanmato remembers the choice for each model.
- **Images for every model.** If yours cannot see, another model on your PC looks at photos and videos and describes them to it.
- **Resumable answers.** If the engine stops halfway, the text stays and the answer continues from there.

Conversations are saved only on your PC and can be deleted one by one.

## Beyond the answer

<img src="docs/app-en.webp" alt="The chat on the left and Luna, a moon phases app written by the model, already running on the right. App written locally by Qwen4 35B" width="900">

Choose a folder and the model works in it: reads, searches, creates, edits, moves. Every change shows what changed and can be undone.

- **Longer jobs.** Up to 150 file operations per request. If the model’s memory fills up, the oldest results make room. When it stops, it says what it did and what is left.
- **Line by line.** Every changed file says how many lines were added and removed. One click and you see the full comparison.
- **Projects.** One folder, its rules, its conversations. Say “remember that…” and all of them will know.
- **Apps, beside the chat.** Describe an app: when it is ready it opens right there and you can try it, forms included. It runs isolated, without internet and without your files.
- **Tested before “done”.** Before handing you an app, Zanmato opens it in a hidden test. If something breaks, the model sees the error and can fix it. Small models get a simpler job and up to four tries.
- **Programs, put to the test.** The model can run the JavaScript programs in your folder to see whether they really work, in a closed copy of your files and without internet.

<img src="docs/progetti-en.webp" alt="Zanmato in full screen: projects and conversations on the left, the chat in the middle. Answer generated locally by Qwen4 35B" width="900">

## You decide what it can do

<img src="docs/permessi-en.webp" alt="What the model can do: each function has its own switch, with what it allows and the memory it uses" width="900">

Eight switches in the chat. Each one says what it allows, what it costs in memory and whether anything leaves your PC.

| | |
|---|---|
| **Files** | Works only in the folder you choose: freely, with your confirmation, or read only. The Recycle Bin and scripts always ask, unless you turn on Automatic. Outside it can only read, if you allow it. |
| **Think** | How much the model thinks before it answers. |
| **Images** | Photos and videos, even with a model that cannot see. |
| **Internet** | Off until you turn it on. SilverFly, Zanmato's own page reader, opens pages straight from your PC. Before every search you see the exact words and say yes or no. |
| **Automatic** | Off until you turn it on, for the whole app or one project. The model carries on without asking at every step: in the folder it creates, changes and bins files by itself, and you can undo. It still stops before deleting, sending or paying inside an app. |
| **Use the PC** | Off until you turn it on. Write *open Spotify* or *volume up* and Zanmato does it, even with the model off. With a model on, it can use an app for you: it asks before each new app, and every time before it deletes, sends, pays, saves or closes. |
| **Run programs** | Off until you turn it on. Shows the file and asks before running it. |
| **Instructions** | Your rules and those of the project, including AGENTS.md and CLAUDE.md files. |

## Voice

<img src="docs/voice-en.webp" alt="Voice control in Options: hold Right Ctrl" width="280" align="right">

Hold **Right Ctrl** and speak. Zanmato types what you say where the cursor is, or acts on it: *open YouTube*, *scroll down*, *new tab*, *copy*, *undo*, *volume up*.

Commands work in English and Italian, dictation in about 30 languages. Recognition happens on your PC, with a model of about 1 GB downloaded once.

Always-on listening is optional, and for commands only.

<br clear="right">

## For your tools

When it is on, Zanmato offers an OpenAI-compatible address, reachable only from your PC:

```text
http://127.0.0.1:8080/v1
```

If port 8080 is taken, Zanmato picks another and shows it in Options.

The **Harness** tab finds the terminal agents you have installed, OpenCode, Claude Code, Codex, GitHub Copilot CLI and Pi, and connects them to the local model. Switches decide what the model may do: see images, browse, change files, run commands.

## Requirements

Windows 10 (version 1809 or later) or Windows 11, 64-bit. The more video memory the card has, the larger the model can be.

| Video memory | Recommended model | Download |
|---|---|---|
| 4 GB or more | [Qwen3-VL 4B](https://huggingface.co/Qwen/Qwen3-VL-4B-Instruct-GGUF) | 3.0 GB |
| 8 GB or more | [Qwen3-VL 8B](https://huggingface.co/Qwen/Qwen3-VL-8B-Instruct-GGUF) | 5.8 GB |
| 12 GB or more | [Gemma 4 12B](https://huggingface.co/google/gemma-4-12B-it-qat-q4_0-gguf) | 7.2 GB |
| 24 GB or more | [Qwen3.8 27B](https://huggingface.co/unsloth/Qwen3.8-27B-GGUF) | 17.5 GB |

All of them read images and are licensed under Apache 2.0. Without a graphics card Zanmato uses the processor, at lower speed.

## Privacy you can verify

No accounts, no ads, no data collection.

- **Disconnect the network.** With the model already downloaded, chat and voice keep working.
- **Watch the microphone.** Windows shows an icon beside the clock whenever a program is listening.
- **Read the tests.** The [technical sheet](docs/TECHNICAL-SHEET.md) shows which attacks Zanmato has been through, what is still open and how to try it yourself.
- **Read the policy.** [PRIVACY.md](PRIVACY.md) lists every case where something goes over the internet, and who receives it.

## Questions

<details>
<summary><b>Is it really free?</b></summary><br>

Yes, at home and at work. No trial period, no paid version, no locked features. If you would like to support the project, you can [buy a coffee](https://ko-fi.com/hikari22).

</details>

<details>
<summary><b>How does it update?</b></summary><br>

By itself, from the Microsoft Store, when the model is off and the window is closed. With automatic updates turned off, or on a metered connection, Zanmato only lets you know. What changes is in the [changelog](CHANGELOG.md).

</details>

<details>
<summary><b>Does it work alongside Ollama, LM Studio and Jan?</b></summary><br>

Yes. Zanmato uses its own engine next to them and reuses the models already downloaded, when the format allows it. It does not control those programs.

</details>

<details>
<summary><b>Is the code public?</b></summary><br>

No, by choice. Zanmato can open the microphone, press keys and start programs: every copy should come from one place, the Microsoft Store, checked and signed. The engine that runs the models, [llama.cpp](https://github.com/ggml-org/llama.cpp), is open and readable by anyone.

Versions up to 1.1.0 were released under the GPLv3. All the terms are on [one page](LICENSE.md).

</details>

<details>
<summary><b>Notes and limits</b></summary><br>

- **Models.** Answers are generated by a model and can contain mistakes. Small models make them more often, above all with images, when using apps and when creating new ones: check sums and texts yourself. To report a problem: **Options → Report**.
- **Graphics cards.** Zanmato is verified on NVIDIA GeForce RTX. AMD and Intel cards are supported by the engine, but not yet verified: [every report helps](https://github.com/lupanostefano/zanmato/issues/new/choose).
- **Internet.** Search uses Wikipedia, so recent news can be missing. Exa searches the whole web and may use the words to train its models: it is off until you turn it on. Pages that need JavaScript, or that refuse programs, cannot be read.
- **Run programs.** If you choose Always for a folder, Zanmato stops asking for that folder. A program under test can see the Windows user name and the PC name. It has no internet access.
- **Use the PC.** Browsers, terminals, password managers and Windows settings are excluded.
- **Files.** The permission ends when you close Zanmato. Only projects keep it.
- **Apps on trial.** Data saved by an app opened beside the chat disappears when you close it.
- **Documents.** Scanned PDFs contain pictures, not text. Videos are read as a few frames, without sound.
- **Voice.** With always-on listening, other nearby voices can give commands too. Windows does not allow dictation into windows opened as administrator.
- **Other programs.** Those on your PC can use the local address without a password. The Harness tab covers terminal programs, not desktop apps and VS Code extensions, and warns you when the model’s context is too small.
- **Formats.** Some Ollama formats cannot be opened by llama.cpp.

</details>

## Who is behind it

Zanmato is designed, built and signed by **[Stefano Lupano](https://github.com/lupanostefano)**, with the help of AI tools. It is part of [Hikari Hasegawa](https://github.com/lupanostefano/hikarihasegawa), a collection of free, local and private programs, together with [VersoCon](https://github.com/lupanostefano/versocon), which converts files without uploading them.

Two principles. **Measured, not promised**: Zanmato shows the speed and memory of your PC, not those of a spec sheet. **It is yours**: it works with the files and programs you already have, and you can stop using it whenever you want.

A star here, or a review on the [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV), helps other people find it.

## Credits

[llama.cpp](https://github.com/ggml-org/llama.cpp), [FFmpeg](https://ffmpeg.org), [Node.js](https://nodejs.org), [Playwright MCP](https://github.com/microsoft/playwright-mcp) and, for voice, [Qwen3-ASR 0.6B](https://huggingface.co/ggml-org/Qwen3-ASR-0.6B-GGUF) by the Qwen team. Licenses are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Copyright © 2026 Stefano Lupano.
