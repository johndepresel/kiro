# ScreenTranslator

Windows-приложение, которое делает OCR всего экрана, переводит найденные строки на русский через OpenAI-compatible нейросеть и рисует перевод поверх исходного текста. Функцию можно включать/выключать горячей клавишей из настроек.

## Что умеет

- захват всего виртуального экрана, включая несколько мониторов;
- OCR через встроенный Windows OCR, без отдельного Tesseract;
- нейроперевод через OpenAI-compatible Chat Completions API;
- прозрачный click-through overlay поверх экрана;
- системный трей: `Настройки`, `Включить/выключить`, `Выход`;
- настраиваемые модель, endpoint, API key, язык назначения, промпт, интервал обновления, цвет/размер текста и горячая клавиша;
- кэш переводов, чтобы одинаковые строки не отправлялись в API повторно.

## Быстрый запуск готового exe

1. Если у вас нет .NET 8 Desktop Runtime, установите его с сайта Microsoft.
2. Распакуйте архив `ScreenTranslator-win-x64.zip` в любую папку на Windows 10/11.
3. Запустите `ScreenTranslator.exe`.
4. В трее рядом с часами откройте `ScreenTranslator` → `Настройки`.
5. Заполните:
   - `API endpoint`: `https://api.openai.com/v1/chat/completions` или endpoint совместимого сервиса;
   - `API key`: ключ от сервиса;
   - `Model`: например `gpt-4o-mini`, `gpt-4.1-mini` или другая доступная модель;
   - `Target language`: `Russian`;
   - `Toggle hotkey`: например `Ctrl+Shift+T`.
6. Нажмите `Сохранить`.
7. Нажмите горячую клавишу, чтобы отключать/включать перевод.

Настройки хранятся в `%AppData%\ScreenTranslator\settings.json`.

## Как собрать exe самому

Самодостаточный exe, которому не нужен установленный .NET Runtime:

```powershell
dotnet publish .\ScreenTranslator\ScreenTranslator.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true
```

Готовый файл будет здесь:

```text
ScreenTranslator\bin\Release\net8.0-windows10.0.19041.0\win-x64\publish\ScreenTranslator.exe
```

Меньшая сборка, которой нужен установленный .NET 8 Desktop Runtime:

```powershell
dotnet publish .\ScreenTranslator\ScreenTranslator.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=false -o .\publish
```

## Как добиться нормального перевода

1. Используйте модель, которая хорошо переводит контекст UI, а не самый дешевый вариант.
2. В настройках оставьте низкую `Temperature` — по умолчанию приложение просит API не фантазировать и сохранять числа, имена, пути, hotkeys и UI-термины.
3. Если перевод «кривит» конкретную игру/программу, добавьте в `Prompt` стиль:
   - `Это интерфейс игры. Переводи коротко, сохраняй названия предметов.`
   - `Это техническая документация. Не переводи имена функций, классов и путей.`
4. Уменьшите `Refresh interval`, если текст меняется часто, или увеличьте его, чтобы снизить расход API.

## Требования и ограничения

- Windows 10/11.
- В Windows должен быть установлен OCR-язык для текста на экране. Если OCR не видит нужный язык, установите его в `Settings → Time & language → Language & region`.
- Приложение переводит видимый текст по OCR. Текст внутри защищенных DRM/античит окон или аппаратных overlay может быть недоступен для захвата.
- API key хранится локально в профиле пользователя. Не публикуйте файл настроек.
