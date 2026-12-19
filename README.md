<div align="center">

<img src="grafica/testa.jpg" alt="Zanmato, by Stefano Lupano: local AI on your own graphics card. One switch: on, off." width="900">

<br><br>

[![Get it free from the Microsoft Store](https://img.shields.io/badge/Get_it_free_from_the_Microsoft_Store-f5f1e7?style=for-the-badge&logoColor=0b0d0e)](https://apps.microsoft.com/detail/9PDPFZQJMQQV)

![Windows 10 and 11](https://img.shields.io/badge/Windows-10_and_11-1b1f20)
![NVIDIA, AMD, Intel](https://img.shields.io/badge/cards-NVIDIA%2C_AMD%2C_Intel-1b1f20)
![Free](https://img.shields.io/badge/price-free-1b1f20)

### Your graphics card can run AI. Zanmato gives it a switch.

Pick a model, press ON, and it runs on your PC. Press OFF and the memory is yours again.<br>
No command line, no account, no subscription.

**Designed and built by [Stefano Lupano](https://github.com/lupanostefano)** · [Leggi in italiano](README.it.md)

</div>

<br>

<table>
<tr>
<td width="33%"><img src="docs/on.png" alt="Overview: the model is on, with the memory used on each card"></td>
<td width="33%"><img src="docs/models.png" alt="Models: the versions of a Hugging Face model with their file sizes"></td>
<td width="33%"><img src="docs/tweak.png" alt="Tweak: settings, memory on each card and measured speed"></td>
</tr>
<tr>
<td align="center"><b>One switch</b><br>What is running, and how much memory it takes</td>
<td align="center"><b>Your models</b><br>Local files and the Hugging Face catalog</td>
<td align="center"><b>Tweak</b><br>Plain explanations and measured speed</td>
</tr>
</table>

## Get it

1. Install Zanmato from the [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV). It is free, and everything it needs is inside: about 770 MB.
2. Open it and pick a model. Zanmato suggests one that fits your card, from about 3 GB to download.
3. Press ON, open the chat tab, write.

The Store is the only place where I publish Zanmato. If you find it somewhere else, it does not come from me.

## Why you will like it

**Your graphics card is yours again.** A local model keeps many gigabytes of video memory even when you are not using it. Press OFF before a game or a render and the memory is free. Press ON and it comes back.

**No command line.** [llama.cpp](https://github.com/ggml-org/llama.cpp) is one of the best engines for local AI, but it is made of commands and options. Zanmato brings it along, already set up, and puts it behind a switch.

**You see what is going on.** How much memory the model takes on each card, how much other programs take, how fast it is writing, and what went wrong, in plain words, when something does.

**No second copy of your models.** Zanmato looks in the usual Ollama, LM Studio, Jan and Hugging Face folders and uses compatible GGUF files where they are. Some Ollama formats cannot be opened by llama.cpp.

**Change a setting, see the difference.** Each value in Tweak says what it does and, when your engine and card support it, how much memory it will need. Then one button measures the real speed.

**Light or dark.** Choose a theme, or let Zanmato follow Windows.

## Chat with your model

<img src="docs/chat.png" alt="The chat: a question, the answer with code, and the context counter. Real reply from Qwen3.8 27B on an RTX 3090 Ti and an RTX 5060 Ti" width="900">

Open the tab beside the panel and write. If the model is off, it turns on.

- **Attachments.** Text and code, PDF, Word, Excel, PowerPoint, OpenDocument, RTF, and images if the model can see them. Each one shows its size in tokens before you send it. Scanned PDFs contain pictures of pages, not text, so there is nothing to read.
- **Context counter.** How many tokens the conversation uses, counted by the model itself, and what fills them. When it gets full you can summarise the conversation, and go back if you do not like the summary.
- **Before and after.** Change a value in Tweak and the chat offers to answer the same question again, side by side, with the measured speed. One click puts the old values back.
- **Nothing is lost.** If the engine stops halfway, the text stays and the answer can continue from there.
- **Pages and code.** Code has syntax colours. A page written by the model opens in your browser, with its JavaScript off until you turn it on.

Conversations are saved only on your PC, and you can delete them one by one.

## Talk to your PC

<img src="docs/voice.png" alt="Voice control in Options: hold Right Ctrl, ready on an RTX 5060 Ti" width="280" align="right">

Hold **Right Ctrl** and speak. Zanmato types what you say where the cursor is, or runs the command you said: *open YouTube*, *scroll down*, *new tab*, *copy*, *undo*, *volume up*. Commands work in English and Italian, dictation in the languages the voice model knows (about 30).

You can also keep the microphone always on, for commands only. Anyone speaking near you, or a video, can then give commands too: Zanmato reminds you when you turn it on.

The voice is turned into text on your PC, by a small model that you download once (about 1 GB). Turn voice control off and its memory is free again. Windows does not let a normal program type into windows opened as administrator, so dictation does not reach them.

<br clear="right">

## Use it from your other programs

When it is ON, Zanmato answers at this address, only from your PC:

```text
http://127.0.0.1:8080/v1
```

Use it as the base URL in any app that accepts an OpenAI-compatible address. If port 8080 is taken, Zanmato picks another one: you find it, with a button to copy it, under Options. Other programs on your PC can use this address without a password.

**Coding agents.** The Harness tab finds OpenCode, Claude Code, Codex, GitHub Copilot CLI and Pi on your PC and connects them to your local model. Switches decide what the model may do: see images, browse the web, change files, run commands. It covers the terminal programs, not desktop apps and VS Code extensions. These programs fill part of the context before your first question, and Zanmato warns you when a model's context is too small.

## Which PC do I need?

Windows 10 (version 1809 or later) or Windows 11, 64 bit. A graphics card makes the difference: the more video memory, the larger the model.

| Video memory | Zanmato suggests |
|---|---|
| 4 GB or more | [Qwen3-VL 4B](https://huggingface.co/Qwen/Qwen3-VL-4B-Instruct-GGUF), 3.0 GB to download |
| 8 GB or more | [Qwen3-VL 8B](https://huggingface.co/Qwen/Qwen3-VL-8B-Instruct-GGUF), 5.8 GB to download |
| 12 GB or more | [Gemma 4 12B](https://huggingface.co/google/gemma-4-12B-it-qat-q4_0-gguf), 7.2 GB to download |
| 24 GB or more | [Qwen3.8 27B](https://huggingface.co/unsloth/Qwen3.8-27B-GGUF), 17.5 GB to download |

All of them can see images and have a free license (Apache 2.0). You can also search Hugging Face from inside Zanmato, or use GGUF files you already have. Without a graphics card Zanmato runs on the processor: it works, only slower.

I have tested it on an RTX 3090 Ti and an RTX 5060 Ti. **AMD and Intel cards are supported by the engine, but I have not tried them myself.** If you have one, [tell me how it goes](https://github.com/lupanostefano/zanmato/issues/new/choose): it helps a lot.

## Private, and you can check

Zanmato has no account, no ads and no statistics, and I receive nothing from it. You do not have to take my word for it:

- **Disconnect from the internet.** Once a model is downloaded, the chat and the voice keep working.
- **Watch the microphone.** Windows shows an icon near the clock while a program is listening. With voice control off, Zanmato opens it only while you hold the microphone button in the chat. You can also block it in Windows, under Settings, Privacy.
- **Read the list.** [PRIVACY.md](PRIVACY.md) says every case in which something goes over the internet, and who receives it.

## Why you cannot read its code

I like open code. [VersoCon](https://github.com/lupanostefano/versocon) and [Gravitone](https://github.com/lupanostefano/Gravitone) show every line. Zanmato is an exception, and it is a choice.

This program can open your microphone, press keys for you and start other programs. With something like that, the question that matters most is where your copy comes from. I want one simple answer: from the Microsoft Store, after Microsoft's checks, signed and kept up to date. If the code were here, anyone could hand out a changed copy with the same name, the same ring and something extra inside, and you would have a hard time telling them apart.

It has a price, and I will not hide it: you cannot check my work line by line. That is why the checks above matter, because you can do them without trusting me. The part that runs your models, [llama.cpp](https://github.com/ggml-org/llama.cpp), is still open for everyone to read.

The exception stops at the code. Zanmato stays free, on your PC, with no account.

Versions up to 1.1.0 came out under the GPLv3 license, and what Options says about open code refers to them. [All the terms](LICENSE.md) are on one page.

## Questions

<details>
<summary><b>Is it really free?</b></summary><br>

Yes, at home and at work. No trial period, no paid version, no locked features. If you like it you can [buy me a coffee](https://ko-fi.com/hikari22), but nothing changes in the app.

</details>

<details>
<summary><b>How does it update?</b></summary><br>

By itself, from the Store, when the model is off and the window is closed. If you turned off automatic updates in the Store, or your connection is metered, Zanmato only tells you. What changes is in the [changelog](CHANGELOG.md).

</details>

<details>
<summary><b>I already use Ollama, LM Studio or Jan. Do I have to leave them?</b></summary><br>

No. Zanmato runs its own llama.cpp next to them and reuses the models they downloaded, when the format allows it. It does not control those programs.

</details>

<details>
<summary><b>Are the answers always right?</b></summary><br>

No. A model writes them, and it can be wrong. If an answer is offensive or something does not work, use **Options → Report**: it opens this project page.

</details>

## Who makes it

I am **Stefano Lupano**. I design, build and test Zanmato on my own, and I sign it with my name.

Local AI is already good enough to be useful every day. What keeps people away is the part before the first answer: commands, formats, memory that runs out without a reason. Zanmato started as a small panel to turn llama.cpp on and off. Then it took on the rest, one problem at a time.

Two rules:

- **Measured, not promised.** Zanmato shows the speed and the memory of your PC, not of mine. What I have not tested is written as not tested.
- **It belongs to you.** It works with the files and programs you already have, and you can leave whenever you want.

I build with AI tools, and I use them a lot. The decisions, the checks and the mistakes are mine.

Zanmato is part of [Hikari Hasegawa](https://github.com/lupanostefano/hikarihasegawa), the name I give to my free software. If you like this one, try [VersoCon](https://github.com/lupanostefano/versocon), which converts your files without uploading them, and [Gravitone](https://github.com/lupanostefano/Gravitone), a real Dock for Windows 11.

## Credits

Zanmato stands on [llama.cpp](https://github.com/ggml-org/llama.cpp), [FFmpeg](https://ffmpeg.org), [Node.js](https://nodejs.org) and [Playwright MCP](https://github.com/microsoft/playwright-mcp). Voice control uses [Qwen3-ASR 0.6B](https://huggingface.co/ggml-org/Qwen3-ASR-0.6B-GGUF) by the Qwen team. Their licenses are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

If Zanmato is useful to you, a star here or a review on the [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV) helps other people find it.

Copyright © 2026 Stefano Lupano.
