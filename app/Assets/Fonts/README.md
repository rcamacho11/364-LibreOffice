# Bundled fonts

| File | What it is | License |
|---|---|---|
| `LOHomeSans-*.ttf` | Selawik 1.01 (Microsoft's open-source stand-in for Segoe UI), modified: line spacing set to Segoe UI's (1.33× the size), and renamed because "Selawik" is a Reserved Font Name. Built by `app/tools/make-ui-font.py`. | SIL OFL 1.1, `LOHomeSans-LICENSE.txt` |
| `FluentIcons-*.ttf` | The few dozen icons the app uses, cut from Fluent UI System Icons (Microsoft). Built by `app/tools/subset-icons.py`. | MIT, `FluentSystemIcons-LICENSE.txt` |

Windows uses its own Segoe UI Variable instead of LOHomeSans, like the WPF app did.
