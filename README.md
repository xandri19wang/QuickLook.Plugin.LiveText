# LiveText for QuickLook

Copy text from a screenshot without leaving QuickLook.

**[Download LiveText v1.0.0](https://github.com/xandri19wang/QuickLook.Plugin.LiveText/raw/main/download/QuickLook.Plugin.LiveText.qlplugin)** · [Releases](https://github.com/xandri19wang/QuickLook.Plugin.LiveText/releases)

## Install

1. Install [QuickLook](https://github.com/QL-Win/QuickLook/releases) if needed.
2. Download the `.qlplugin` file above, select it in File Explorer and press Space.
3. Click Install and restart QuickLook.

## Usage

![Dragging across the message in a sample Windows dialog](assets/readme/window.gif)

Press <kbd>Space</kbd> to preview the screenshot. Drag over the words you want and press <kbd>Ctrl</kbd> + <kbd>C</kbd>. Use <kbd>Ctrl</kbd> + <kbd>A</kbd> for all recognized text.

<sub>Sample Windows dialog captured for this demo. LiveText rendered the selection. The pointer is animated. [Still image](assets/readme/window.png)</sub>

## Compatibility

| | |
|:--|:--|
| QuickLook | 4.6.0 (development and testing baseline) |
| Images | PNG, JPEG, JFIF, BMP, TIFF |
| Languages | English and available Chinese OCR language pack, with a system-language fallback |

Small text, complex backgrounds and unusual layouts can still produce recognition errors.

## Build from source

The package is available above; its archive structure and DLL checksum have been verified. A clean installation through the QuickLook installer has not yet been tested.

Requires Windows, .NET SDK 8, the .NET Framework 4.6.2 targeting pack, and `QuickLook.Common.dll` from a compatible QuickLook installation.

```powershell
dotnet build -c Release -p:QuickLookCommonPath="C:\path\to\QuickLook.Common.dll"
```

The plugin was built and tested locally against QuickLook 4.6.0. The repository's portable build configuration has not yet been independently validated.

## 中文

在 QuickLook 中按空格预览图片，直接拖选文字，再按 Ctrl+C 复制。Ctrl+A 可全选识别结果。识别在本地进行，支持英文及已安装的中文 OCR 语言包。下载安装包后，在资源管理器选中 .qlplugin 文件，按空格，点击安装并重启 QuickLook。

[QuickLook](https://github.com/QL-Win/QuickLook) · [Report an issue](https://github.com/xandri19wang/QuickLook.Plugin.LiveText/issues)

<sub>Independent plugin by <a href="https://github.com/xandri19wang">xandri19wang</a>.</sub>
