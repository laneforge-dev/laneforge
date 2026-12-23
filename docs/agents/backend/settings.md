# Settings

## Purpose

Settings are values the user changes in the app. Each group is one JSON file in the settings folder, never a row in SQLite and never an option.

| Group | Record | Holds |
|---|---|---|
| `general` | `GeneralSettings` | Default mode, editor, session discovery |
| `agents` | `AgentsSettings` | Per agent: executable, home folder, default model and effort |
| `last-used` | `LastUsedAgentSettings` | Agent, model and effort of the last start |

Appearance is stored by the UI per device, not here.

## Rules

- Read and write through `ISettings<T>`. The area that owns a group registers it with `AddSettingsGroup`.
- Agents never read settings. Callers pass `ISettings<AgentsSettings>.Current.For(agentId)`.
- There is no setting for a preferred agent. `StartAgentChooser` takes the requested agent, else the last used one if it is usable, else the first ready one in catalog order.
- Reactions to a change live in `SettingsChangeReactions`. It publishes `settings.changed` with the group name only, and the UI loads the settings again.
- Agent readiness is cached for five minutes per agent and settings, so a changed executable path is checked at once.

## Adding a setting

1. Add the property with its default to the record in `Settings/Models/`. Existing files without it must stay valid.
2. Add it to `SettingsContract`, `UpdateSettingsRequest` and `UpdateSettingsCommand`, and pass it on in `SettingsEndpoints`.
3. Map it in `Mapper.Settings.cs` and handle it in `SettingsViews` and `UpdateSettingsHandler`.
4. Add a rule to `UpdateSettingsValidator` if a value can be invalid.
5. UI: extend `api/types/settings.ts`, `src/test/fixtures.ts` and the page in `features/settings/`, including its search keywords.
