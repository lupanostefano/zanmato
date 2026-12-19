# Changelog

## 1.0.1

- Harness: besides OpenCode, Zanmato finds Claude Code, Codex, GitHub Copilot CLI and Pi, and connects them to your local models. Your own configuration of those programs stays as it is.
- A model asks you before it searches the web or opens a page from those four programs. You can change it.
- Finds OpenCode 2.6 and later. Its program changed name, so the Harness tab did not appear.
- Microsoft Store version: updates install by themselves when llama.cpp is off and the window is closed. Before, Windows waited for Zanmato to be closed.

## 1.0.0

First public version.

- One switch turns llama.cpp on and off and gives the graphics memory back.
- Setup with everything inside: llama.cpp for NVIDIA, AMD and Intel cards, plus optional parts (faster NVIDIA engine, ffmpeg for videos, Node.js for web browsing).
- Finds the models you already downloaded with Ollama, LM Studio, Jan or Hugging Face and uses them where they are.
- Offers models that fit your card, with files checked after the download.
- Tweak: change context, memory and speed settings with plain explanations, see the memory they need before loading, then measure. A big number says how much faster or slower the model writes, comparing only real measurements made the same way on the same card.
- Harness: connects OpenCode to your local models and lets you choose what each one may do.
- Updates: it tells you, installs them by itself, or never checks. You choose.
- Voice: hold Right Ctrl to dictate or give commands, or keep the microphone always on to give any command. Runs on your card with a local voice model.
- Guided tour the first time you open it: the real panel goes dark except for the part being explained, with the data of your own PC. It shows up once, and you can take it again from Options.
- English and Italian.
- Free software under the GPLv3. The name and the logo are reserved.
