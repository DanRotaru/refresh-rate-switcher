# Refresh Rate Switcher

A lightweight Windows desktop app for quickly changing your monitor's refresh rate.

## Screenshot
![Screenshot](https://i.ibb.co/ymbZWW3K/image.png)

## Features

- Detects all available refresh rates for the primary display
- Shows the currently active refresh rate
- Apply a new refresh rate with one click
- Dark-themed UI with rounded controls

## Requirements

- Windows 10/11
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)

## Build

```bash
dotnet build
```

To create a release build:

```bash
dotnet publish -c Release
```

## Usage

Run `RefreshRateSwitcher.exe`. Select a refresh rate from the list and click **Apply**. The change takes effect immediately and persists across reboots.

## How It Works

The app uses the Windows `user32.dll` API (`EnumDisplaySettings` / `ChangeDisplaySettings`) to enumerate supported display modes and apply refresh rate changes directly to the display adapter registry settings.
