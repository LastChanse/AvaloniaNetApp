# Проектировщик сети

**Проектировщик сети** — это приложение на базе **Avalonia UI** для визуального проектирования и редактирования сетей (графов). Приложение позволяет создавать узлы и рёбра, задавать параметры (координаты, веса, потоки), а также работать с алгоритмами на графах.

Проект реализует базовую функциональность редактора графа с использованием MVVM-архитектуры.

## Как запустить проект

Проект построен на **Avalonia UI** (.NET) и использует мульти-таргетинг для разных платформ.

### Базовый запуск (Desktop)
1. Убедитесь, что установлен **.NET SDK** (рекомендуется версия 8.0 или выше).
2. Склонируйте репозиторий.
3. Откройте решение в **Visual Studio**, **Rider** или **VS Code**.
4. Выберите проект `AvaloniaNetApp.Desktop` и запустите через
```bash
dotnet run --project AvaloniaNetApp.Desktop
```

### Запуск браузерной версии (WebAssembly)
Требуется установка дополнительных workload:
1. Установите workload для WebAssembly:
   ```bash
   dotnet workload install wasm-tools wasm-tools-net8
   ```
2. Запустите браузерный проект:
    ```bash
    dotnet run --project AvaloniaNetApp.Browser
    ```

### Запуск Android-версии

Установите Android workload:
```bash
dotnet workload install android
```
Убедитесь, что установлен Android SDK (через Android Studio или CLI).
Запустите Android-проект на устройстве/эмуляторе:
```bash
dotnet run --project AvaloniaNetApp.Android
```

## Как обновить документацию

Документация генерируется с помощью **DocFX**.

1. Установите DocFX (если не установлен): `choco install docfx` или через dotnet tool.
2. Запустите сборку документации: `docfx build`.
3. Сгенерированные файлы появятся в папке `_site`.

- Основная документация проекта доступна в `_site/api/index.html`.
- PDF с оглавлением API: `_site/api/toc.pdf` (скачать файл [_site/api/toc.pdf](_site/api/toc.pdf)).

## Структура проекта
```angular2html
AvaloniaNetApp/
├── AvaloniaNetApp.Core/                   # Общий код (модели, VM, логика)
│   ├── AvaloniaNetApp.Core.csproj
│   ├── App.axaml
│   ├── Program.cs
│   ├── Models
│   ├── ViewModels
│   └── Views
├── AvaloniaNetApp.Desktop/                # Desktop-платформа
│   └── AvaloniaNetApp.Desktop.csproj
├── AvaloniaNetApp.Browser/                # WebAssembly (Browser)
│   └── AvaloniaNetApp.Browser.csproj
├── AvaloniaNetApp.Android/                # Android-платформа
│   └── AvaloniaNetApp.Android.csproj
├── AvaloniaNetApp.sln                     # Решение
└── Assets/                                # Общие ресурсы
```
## Цель развития

При развитии проекта стоит ориентироваться на более продвинутый редактор графов:  
[https://github.com/jyswjjgdwtdtj/CsGrafeq/tree/main/CsGrafeq/CsGrafeqApplication/CsGrafeqApplication](https://github.com/jyswjjgdwtdtj/CsGrafeq/tree/main/CsGrafeq/CsGrafeqApplication/CsGrafeqApplication)