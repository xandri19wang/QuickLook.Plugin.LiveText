# QuickLook.Plugin.LiveText

macOS-style Live Text OCR for QuickLook on Windows. Select and copy text directly from image previews.

## Features

- Local Windows OCR, with English and installed Chinese OCR language support.
- Drag to select text in reading order; Ctrl+A selects all, Ctrl+C copies.
- Progressive magnified OCR for small text.
- Shared image decoding, early file release and cancellable background recognition.
- PNG, JPEG, JFIF, BMP and TIFF previews.

## Build

Requires Windows, .NET SDK 8, .NET Framework 4.6.2 targeting pack and QuickLook.Common.dll from a compatible QuickLook installation.

```powershell
dotnet build -c Release -p:QuickLookCommonPath="C:\path\to\QuickLook.Common.dll"
```

The project was developed against QuickLook 4.6.0. The portable build configuration has not yet been independently validated. A packaged installer is not yet available in this repository.

## Limitations

Very small text and complex layouts may be misrecognized. This is an independent plugin, not an official QuickLook component.

## 中文

在 QuickLook 图片预览中直接选择、复制文字。使用 Windows 本地 OCR，支持后台补识别和关闭时取消任务。
