# Third-party notices

The terms of Zanmato itself are in [LICENSE.md](LICENSE.md).

The Microsoft Store version of Zanmato contains, or downloads, the programs below.
Each one keeps its own license. None of them has been modified. This list is for version 1.3.0.

| Component | Version | License | How you get it |
|---|---|---|---|
| [llama.cpp](https://github.com/ggml-org/llama.cpp) (Vulkan and CUDA builds) | b13368 | MIT | included |
| [LLVM OpenMP runtime](https://openmp.llvm.org/) (`libomp.dll`, part of llama.cpp builds) | - | Apache 2.0 with LLVM exceptions | included |
| NVIDIA CUDA runtime libraries (`cudart`, `cublas`) | 13.5 | [NVIDIA CUDA EULA](https://docs.nvidia.com/cuda/eula/index.html) | included |
| [FFmpeg](https://ffmpeg.org/) shared libraries, `ffmpeg.exe`, `ffprobe.exe` | 9.1 (`b19b76de55`) | LGPL 2.1 or later / LGPL 3 | included |
| [Node.js](https://nodejs.org/) with npm | 26.15.1 | MIT and others, see `node\LICENSE` | included |
| [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) SDK libraries | - | Microsoft, BSD-style | included |
| Microsoft Edge WebView2 Runtime | current | Microsoft | installed by Microsoft's own installer, only if it is missing |
| Microsoft Visual C++ runtime (`msvcp140.dll`, `vcruntime140*.dll`) | 14 | Microsoft Visual Studio redistributable terms | included |
| [Playwright MCP](https://github.com/microsoft/playwright-mcp) | 0.0.80 | Apache 2.0 | downloaded from npm only when you turn on "Use the browser" |

Models are not part of Zanmato. The ones Zanmato suggests, and the voice model, come from Hugging Face under Apache 2.0. Models you find with the search have the license their authors chose: Zanmato shows it before the download.

The Hugging Face name and logo belong to Hugging Face, Inc. Zanmato shows them only to say where the models come from, with the files Hugging Face publishes on its [brand page](https://huggingface.co/brand). Zanmato is not affiliated with Hugging Face or endorsed by it.

## FFmpeg source code

The FFmpeg files come unchanged from the LGPL shared build
[`autobuild-2026-11-30-12-45`](https://github.com/BtbN/FFmpeg-Builds/releases/tag/autobuild-2026-11-30-12-45) by BtbN.

- Source code: <https://github.com/FFmpeg/FFmpeg/tree/b19b76de55>
- Build scripts and the libraries it includes: <https://github.com/BtbN/FFmpeg-Builds>

Zanmato runs FFmpeg as a separate program. You can replace the files in the `ffmpeg` folder with your own build.
The license text is in `ffmpeg\LICENSE.txt`.

## llama.cpp license

```
MIT License

Copyright (c) 2023-2026 The ggml authors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
