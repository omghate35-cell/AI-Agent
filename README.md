# Daily Agent

A Windows desktop starter assistant for common daily tasks. It uses Windows' installed speech recognizer and voices, and asks before opening websites or apps and before deleting notes. The microphone is used only after you press **Start listening**.

## Run

Open `AI-Agent.csproj` in Visual Studio on Windows and run the project. A Windows speech recognition engine and microphone are required for voice input; typing commands works without them.

## First-version commands

- `add note buy tea`, `show notes`, `delete all notes`
- `remind me to stretch in 20 minutes`, `show reminders`
- `I prefer concise answers`, `what have you learned`, `forget preferences`
- `open calculator`, `open website https://example.com`
- Answer `confirm` or `cancel` when the agent asks before an action.

Notes, reminders, and preferences are saved as unencrypted JSON under `%LOCALAPPDATA%\DailyAgent`; do not save passwords or other secrets. Reminders notify while the app is running. Preferences are explicit local settings; the assistant does not modify its own code or grant itself permissions.

## Scope and safety

This starter version does not connect to email, calendars, GitHub, or task trackers, and it does not execute arbitrary shell commands. Those integrations need to be added individually with scoped permissions and confirmation before external changes. Review any future integration before enabling it.
