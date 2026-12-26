<p align="center">
  <img src="assets/readme/hero.png" width="100%" alt="LiveText for QuickLook — select and copy text from image previews on Windows">
</p>

<p align="center">
  <a href="#how-to-use">How to use</a> ·
  <a href="#build-from-source">Build from source</a> ·
  <a href="#中文">中文</a> ·
  <a href="https://github.com/xandri19wang/QuickLook.Plugin.LiveText/issues">Report an issue</a>
</p>

## Turn a preview into selectable text

Open an image with [QuickLook](https://github.com/QL-Win/QuickLook). Drag across the words you need, then copy them straight to your clipboard. Inspired by Live Text on macOS, with recognition performed locally by Windows.

<p align="center">
  <img src="assets/readme/selection.png" width="100%" alt="The running LiveText panel highlights the sentence Collect the details that matter in a sample image">
</p>

<p align="center"><sub>Actual plugin rendering with a test image. The blue highlighted sentence was recognized by Windows OCR and selected by LiveText.</sub></p>

> **Selected text**  
> Collect the details that matter.

### Designed for your existing workflow

| | |
|:--|:--|
| **Select naturally** | Drag across words in reading order. Copy a sentence or select the entire image's recognized text. |
| **Find smaller text** | Background OCR revisits overlapping regions at higher resolution and merges recognition results. |
| **Keep previews responsive** | One image decode feeds both the preview and OCR. Closing the preview cancels recognition and releases the displayed image. |
| **Keep images local** | Uses Windows OCR. Image recognition does not send the image to an online service. |

## How to use

1. Select a supported image in File Explorer and press <kbd>Space</kbd> to open QuickLook.
2. Wait for the text to become selectable, then drag across the text you want.
3. Press <kbd>Ctrl</kbd> + <kbd>C</kbd> to copy. Use <kbd>Ctrl</kbd> + <kbd>A</kbd> to select all recognized text.

| Shortcut | Action |
|:--|:--|
| <kbd>Space</kbd> | Open or close QuickLook |
| Drag | Select recognized text |
| <kbd>Ctrl</kbd> + <kbd>A</kbd> | Select all |
| <kbd>Ctrl</kbd> + <kbd>C</kbd> | Copy selection |

## Availability

This repository currently provides source code. A ready-to-install `.qlplugin` package has not yet been published.

| | Details |
|:--|:--|
| Host | QuickLook 4.6.0 on Windows (development and testing baseline) |
| Image formats | PNG, JPEG, JFIF, BMP, TIFF |
| OCR languages | English, plus an available Chinese OCR language pack; recognition also has a system-language fallback |
| Recognition | Windows OCR, processed locally |

## Build from source

Requirements include Windows, .NET SDK 8, the .NET Framework 4.6.2 targeting pack and the `QuickLook.Common.dll` from a compatible QuickLook installation.

```powershell
dotnet build -c Release -p:QuickLookCommonPath="C:\path\to\QuickLook.Common.dll"
```

The plugin was built and tested locally against QuickLook 4.6.0. The repository's portable project configuration has not yet been independently validated.

## Known limitations

Very small text, complex backgrounds, unusual layouts and some character sequences can cause misses or false positives. Recognition may continue briefly after the preview opens. Other QuickLook versions have not yet been tested.

## 中文

**直接在 QuickLook 图片预览中选择、复制文字。**

- 打开图片后直接拖选文字，按 Ctrl+C 复制，Ctrl+A 全选。
- 使用 Windows 本地 OCR，支持英文及已安装的中文识别语言包。
- 多区域放大补识别，减少小字遗漏。
- 共用图片读取、后台识别可取消，改善文件占用和关闭速度。

目前提供源代码，独立安装包尚未发布。极小文字及复杂背景可能存在识别误差。

---

<p align="center">
  A project by <a href="https://github.com/xandri19wang">xandri19wang</a> · Independent plugin for QuickLook
</p>
